using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class TarefaService
{
    private readonly DatabaseManager _database;
    private readonly ICalculadoraPrioridade _calculadora;
    private readonly AgendaService _agenda;

    public TarefaService(DatabaseManager database, ICalculadoraPrioridade calculadora, AgendaService agenda)
    {
        _database = database;
        _calculadora = calculadora;
        _agenda = agenda;
    }

    public async Task<List<Tarefa>> ListarAsync(int usuarioId, bool incluirFinalizadas = true)
    {
        await using var db = _database.CreateContext();
        var consulta = db.Tarefas.Include(x => x.Categoria).Where(x => x.UsuarioId == usuarioId);
        if (!incluirFinalizadas)
            consulta = consulta.Where(x => x.Status == StatusTarefa.Pendente || x.Status == StatusTarefa.EmAndamento);
        var lista = await consulta.ToListAsync();
        var agora = DateTime.Now;
        return lista.OrderBy(x => x.Status is StatusTarefa.Concluida or StatusTarefa.Cancelada)
            .ThenByDescending(x => _calculadora.Calcular(x, agora)).ThenBy(x => x.Prazo).ToList();
    }

    public double Pontuacao(Tarefa tarefa, DateTime agora) => _calculadora.Calcular(tarefa, agora);

    public async Task<Tarefa> CriarFlexivelAsync(int usuarioId, int categoriaId, string titulo,
        string? descricao, DateTime prazo, int criticidade, int impacto, int minutos, ContextoTarefa contexto)
    {
        await ValidarCategoriaAsync(usuarioId, categoriaId);
        var tarefa = new TarefaFlexivel(usuarioId, categoriaId, titulo, descricao, prazo,
            criticidade, impacto, minutos, contexto, DateTime.Now);
        await using var db = _database.CreateContext();
        db.Tarefas.Add(tarefa);
        await db.SaveChangesAsync();
        await RecalcularAtualSePossivel(usuarioId);
        return tarefa;
    }

    public async Task<Tarefa> CriarFixaAsync(int usuarioId, int categoriaId, string titulo,
        string? descricao, DateTime prazo, int criticidade, int impacto, ContextoTarefa contexto,
        DateTime inicio, DateTime fim)
    {
        await ValidarCategoriaAsync(usuarioId, categoriaId);
        await ValidarConflitoFixoAsync(usuarioId, null, inicio, fim);
        var tarefa = new TarefaFixa(usuarioId, categoriaId, titulo, descricao, prazo,
            criticidade, impacto, contexto, inicio, fim, DateTime.Now);
        await using var db = _database.CreateContext();
        db.Tarefas.Add(tarefa);
        await db.SaveChangesAsync();
        await RecalcularAtualSePossivel(usuarioId);
        return tarefa;
    }

    public async Task AtualizarAsync(int usuarioId, int tarefaId, int categoriaId, string titulo,
        string? descricao, DateTime prazo, int criticidade, int impacto, int minutos,
        ContextoTarefa contexto, DateTime? inicioFixo, DateTime? fimFixo)
    {
        await ValidarCategoriaAsync(usuarioId, categoriaId);
        await using var db = _database.CreateContext();
        var tarefa = await db.Tarefas.SingleOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Tarefa não encontrada.");
        if (tarefa is TarefaFixa fixa)
        {
            if (!inicioFixo.HasValue || !fimFixo.HasValue) throw new ArgumentException("Informe o horário fixo.");
            await ValidarConflitoFixoAsync(usuarioId, tarefaId, inicioFixo.Value, fimFixo.Value);
            tarefa.EditarDados(categoriaId, titulo, descricao, prazo, criticidade, impacto,
                (int)(fimFixo.Value - inicioFixo.Value).TotalMinutes, contexto);
            fixa.AlterarHorario(inicioFixo.Value, fimFixo.Value);
        }
        else
        {
            tarefa.EditarDados(categoriaId, titulo, descricao, prazo, criticidade, impacto, minutos, contexto);
        }
        var blocosAnteriores = await db.BlocosAgenda.Where(x => x.TarefaId == tarefaId &&
            x.Inicio >= DateTime.Now && (x.Status == StatusBloco.Planejado || x.Status == StatusBloco.AjustadoManualmente)).ToListAsync();
        foreach (var bloco in blocosAnteriores) bloco.Cancelar();
        await db.SaveChangesAsync();
        await RecalcularAtualSePossivel(usuarioId);
    }

    public async Task CancelarAsync(int usuarioId, int tarefaId)
    {
        await using var db = _database.CreateContext();
        var tarefa = await db.Tarefas.SingleOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Tarefa não encontrada.");
        tarefa.Cancelar();
        var blocos = await db.BlocosAgenda.Where(x => x.TarefaId == tarefaId &&
            (x.Status == StatusBloco.Planejado || x.Status == StatusBloco.AjustadoManualmente)).ToListAsync();
        foreach (var bloco in blocos) bloco.Cancelar();
        await db.SaveChangesAsync();
        await RecalcularAtualSePossivel(usuarioId);
    }

    public async Task ConcluirAsync(int usuarioId, int tarefaId)
    {
        await using var db = _database.CreateContext();
        var tarefa = await db.Tarefas.SingleOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Tarefa não encontrada.");
        tarefa.Concluir(DateTime.Now);
        var blocos = await db.BlocosAgenda.Where(x => x.TarefaId == tarefaId &&
            (x.Status == StatusBloco.Planejado || x.Status == StatusBloco.AjustadoManualmente)).ToListAsync();
        foreach (var bloco in blocos) bloco.Cancelar();
        await db.SaveChangesAsync();
        await RecalcularAtualSePossivel(usuarioId);
    }

    public async Task ExcluirAsync(int usuarioId, int tarefaId)
    {
        await using var db = _database.CreateContext();
        await using var transacao = await db.Database.BeginTransactionAsync();
        var tarefa = await db.Tarefas.SingleOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Tarefa não encontrada.");
        var historicos = await db.HistoricosTarefa.Where(x => x.TarefaId == tarefaId).ToListAsync();
        var blocos = await db.BlocosAgenda.Where(x => x.TarefaId == tarefaId).ToListAsync();
        db.HistoricosTarefa.RemoveRange(historicos);
        db.BlocosAgenda.RemoveRange(blocos);
        db.Tarefas.Remove(tarefa);
        await db.SaveChangesAsync();
        await transacao.CommitAsync();
        await RecalcularAtualSePossivel(usuarioId);
    }

    private async Task ValidarCategoriaAsync(int usuarioId, int categoriaId)
    {
        await using var db = _database.CreateContext();
        if (!await db.Categorias.AnyAsync(x => x.Id == categoriaId && x.UsuarioId == usuarioId))
            throw new InvalidOperationException("A categoria não pertence ao usuário atual.");
    }

    private async Task ValidarConflitoFixoAsync(int usuarioId, int? tarefaId, DateTime inicio, DateTime fim)
    {
        await using var db = _database.CreateContext();
        var conflito = await db.TarefasFixas.AnyAsync(x => x.UsuarioId == usuarioId && x.Id != tarefaId &&
            x.Status != StatusTarefa.Cancelada && x.Status != StatusTarefa.Concluida && inicio < x.FimFixo && x.InicioFixo < fim);
        if (conflito) throw new InvalidOperationException("Já existe uma tarefa fixa neste horário.");
    }

    private async Task RecalcularAtualSePossivel(int usuarioId)
    {
        try
        {
            var agora = DateTime.Now;
            await using var db = _database.CreateContext();
            var ultimoPrazo = await db.Tarefas.Where(x => x.UsuarioId == usuarioId &&
                    (x.Status == StatusTarefa.Pendente || x.Status == StatusTarefa.EmAndamento))
                .MaxAsync(x => (DateTime?)x.Prazo) ?? agora;
            var inicio = AgendaService.InicioDaSemana(agora);
            var ultimaSemana = AgendaService.InicioDaSemana(ultimoPrazo);
            var limite = inicio.AddDays(7 * 11);
            if (ultimaSemana > limite) ultimaSemana = limite;
            for (var semana = inicio; semana <= ultimaSemana; semana = semana.AddDays(7))
                await _agenda.RecalcularAsync(usuarioId, semana, agora);
        }
        catch (Exception) { /* O cadastro permanece salvo; a tela de agenda exibirá conflitos. */ }
    }
}
