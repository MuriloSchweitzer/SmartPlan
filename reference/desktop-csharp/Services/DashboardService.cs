using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed record DashboardResumo(int Pendentes, int Concluidas, int Atrasadas,
    int MinutosPlanejadosHoje, int MinutosDisponiveisHoje,
    int MinutosNecessariosSemana, int MinutosDisponiveisSemana,
    int MinutosPlanejadosSemana, List<BlocoAgenda> BlocosHoje);

public sealed class DashboardService
{
    private readonly DatabaseManager _database;
    public DashboardService(DatabaseManager database) => _database = database;

    public async Task<DashboardResumo> ObterAsync(int usuarioId, DateTime agora)
    {
        await using var db = _database.CreateContext();
        var tarefas = await db.Tarefas.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        var inicioSemana = AgendaService.InicioDaSemana(agora);
        var fimSemana = inicioSemana.AddDays(7);
        var blocos = await db.BlocosAgenda.Include(x => x.Tarefa)
            .Where(x => x.Tarefa!.UsuarioId == usuarioId && x.Inicio >= agora.Date && x.Inicio < agora.Date.AddDays(1) && x.Status != StatusBloco.Cancelado)
            .OrderBy(x => x.Inicio).ToListAsync();
        var rotinas = await db.Disponibilidades.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        var disponibilidadesSemana = DisponibilidadeService.ExpandirSemana(rotinas, inicioSemana);
        var disponiveis = disponibilidadesSemana.Where(x => x.Inicio.Date == agora.Date).ToList();
        var blocosSemana = await db.BlocosAgenda.Include(x => x.Tarefa)
            .Where(x => x.Tarefa!.UsuarioId == usuarioId && x.Inicio >= inicioSemana && x.Inicio < fimSemana &&
                x.Status != StatusBloco.Cancelado && x.Status != StatusBloco.NaoExecutado)
            .ToListAsync();
        var historicos = await db.HistoricosTarefa.Where(x => x.Tarefa!.UsuarioId == usuarioId).ToListAsync();
        var minutosExecutados = historicos.GroupBy(x => x.TarefaId).ToDictionary(g => g.Key, g => g.Sum(x => x.MinutosExecutados));
        var ativas = tarefas.Where(x => x.Status is StatusTarefa.Pendente or StatusTarefa.EmAndamento).ToList();
        var necessarios = ativas.Sum(x => x.CalcularTempoRestante(minutosExecutados.GetValueOrDefault(x.Id)));
        return new(
            tarefas.Count(x => x.Status is StatusTarefa.Pendente or StatusTarefa.EmAndamento),
            tarefas.Count(x => x.Status == StatusTarefa.Concluida),
            tarefas.Count(x => x.EstaAtrasada(agora)),
            blocos.Where(x => x.Status is StatusBloco.Planejado or StatusBloco.EmExecucao).Sum(x => x.DuracaoMinutos),
            disponiveis.Sum(x => Math.Max(0, (int)(x.Fim - (x.Inicio < agora ? agora : x.Inicio)).TotalMinutes)),
            necessarios,
            disponibilidadesSemana.Sum(x => Math.Max(0, (int)(x.Fim - (x.Inicio < agora ? agora : x.Inicio)).TotalMinutes)),
            blocosSemana.Sum(x => x.DuracaoMinutos),
            blocos);
    }
}
