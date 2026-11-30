using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class AgendaService
{
    private readonly DatabaseManager _database;
    private readonly IPlanejadorAgenda _planejador;

    public AgendaService(DatabaseManager database, IPlanejadorAgenda planejador)
    {
        _database = database;
        _planejador = planejador;
    }

    public static DateTime InicioDaSemana(DateTime data)
    {
        var diferenca = (7 + (data.Date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return data.Date.AddDays(-diferenca);
    }

    public async Task<ResultadoPlanejamento> RecalcularAsync(int usuarioId, DateTime dataDaSemana, DateTime agora)
    {
        var inicio = InicioDaSemana(dataDaSemana);
        var fim = inicio.AddDays(7);
        await using var db = _database.CreateContext();
        await using var transacao = await db.Database.BeginTransactionAsync();

        var tarefas = await db.Tarefas.Include(x => x.Categoria)
            .Where(x => x.UsuarioId == usuarioId && (x.Status == StatusTarefa.Pendente || x.Status == StatusTarefa.EmAndamento))
            .ToListAsync();
        var rotinas = await db.Disponibilidades.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        var disponibilidades = DisponibilidadeService.ExpandirSemana(rotinas, inicio);
        var todosBlocos = await db.BlocosAgenda.Include(x => x.Tarefa)
            .Where(x => x.Tarefa!.UsuarioId == usuarioId).ToListAsync();

        foreach (var antigo in todosBlocos.Where(x => x.Status is StatusBloco.Planejado or StatusBloco.AjustadoManualmente && x.Fim <= agora))
            antigo.MarcarNaoExecutado();
        foreach (var substituido in todosBlocos.Where(x => x.Status == StatusBloco.Planejado && x.Inicio >= agora && x.Inicio < fim && x.Fim > inicio))
            substituido.Cancelar();

        var preservados = todosBlocos.Where(x => x.Inicio < fim && x.Fim > inicio &&
            x.Status is StatusBloco.Executado or StatusBloco.EmExecucao or StatusBloco.Planejado or StatusBloco.AjustadoManualmente).ToList();
        var historicos = await db.HistoricosTarefa.Where(x => x.Tarefa!.UsuarioId == usuarioId).ToListAsync();
        var executados = historicos.GroupBy(x => x.TarefaId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.MinutosExecutados));
        var reservados = todosBlocos.Where(x =>
            x.Status is StatusBloco.Planejado or StatusBloco.EmExecucao or StatusBloco.AjustadoManualmente)
            .GroupBy(x => x.TarefaId).ToDictionary(g => g.Key, g => g.Sum(x => x.DuracaoMinutos));

        var resultado = _planejador.Gerar(tarefas, disponibilidades, preservados, executados,
            reservados, inicio, fim, agora);
        db.BlocosAgenda.AddRange(resultado.NovosBlocos);
        await db.SaveChangesAsync();
        await transacao.CommitAsync();
        return resultado;
    }

    public async Task<List<BlocoAgenda>> ListarBlocosAsync(int usuarioId, DateTime dataDaSemana)
    {
        var inicio = InicioDaSemana(dataDaSemana);
        var fim = inicio.AddDays(7);
        await using var db = _database.CreateContext();
        return await db.BlocosAgenda.Include(x => x.Tarefa).ThenInclude(x => x!.Categoria)
            .Where(x => x.Tarefa!.UsuarioId == usuarioId && x.Inicio >= inicio && x.Inicio < fim &&
                x.Status != StatusBloco.Cancelado && x.Status != StatusBloco.NaoExecutado)
            .OrderBy(x => x.Inicio).ToListAsync();
    }

    public async Task MoverBlocoAsync(int usuarioId, int blocoId, DateTime novoInicio)
    {
        if (novoInicio < DateTime.Now)
            throw new InvalidOperationException("Não é possível mover uma tarefa para um horário que já passou.");

        await using var db = _database.CreateContext();
        var bloco = await db.BlocosAgenda.Include(x => x.Tarefa)
            .SingleOrDefaultAsync(x => x.Id == blocoId && x.Tarefa!.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Bloco da agenda não encontrado.");
        var novoFim = novoInicio.AddMinutes(bloco.DuracaoMinutos);
        if (bloco.Tarefa is null || novoFim > bloco.Tarefa.Prazo)
            throw new InvalidOperationException("O novo horário ultrapassa o prazo da tarefa.");

        var inicioSemana = InicioDaSemana(novoInicio);
        var rotinas = await db.Disponibilidades.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        var janela = DisponibilidadeService.ExpandirSemana(rotinas, inicioSemana)
            .FirstOrDefault(x => novoInicio >= x.Inicio && novoFim <= x.Fim)
            ?? throw new InvalidOperationException("Solte a tarefa dentro de um período disponível.");

        var conflito = await db.BlocosAgenda.Include(x => x.Tarefa).AnyAsync(x => x.Id != blocoId &&
            x.Tarefa!.UsuarioId == usuarioId && x.Status != StatusBloco.Cancelado &&
            x.Status != StatusBloco.NaoExecutado && novoInicio < x.Fim && x.Inicio < novoFim);
        if (conflito) throw new InvalidOperationException("Este horário já está ocupado por outra tarefa.");

        bloco.Reagendar(janela.DisponibilidadeId, novoInicio, novoFim);
        if (bloco.Tarefa is TarefaFixa fixa) fixa.AlterarHorario(novoInicio, novoFim);
        await db.SaveChangesAsync();
    }
}
