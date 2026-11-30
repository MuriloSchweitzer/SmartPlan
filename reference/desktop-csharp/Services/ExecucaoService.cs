using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class ExecucaoService
{
    private readonly DatabaseManager _database;
    private readonly AgendaService _agenda;
    public ExecucaoService(DatabaseManager database, AgendaService agenda)
    {
        _database = database;
        _agenda = agenda;
    }

    public async Task RegistrarAsync(int usuarioId, int tarefaId, int? blocoId,
        DateTime inicioReal, DateTime fimReal, bool concluir)
    {
        if (fimReal > DateTime.Now.AddMinutes(1)) throw new ArgumentException("A execução não pode terminar no futuro.");
        await using var db = _database.CreateContext();
        await using var transacao = await db.Database.BeginTransactionAsync();
        var tarefa = await db.Tarefas.SingleOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Tarefa não encontrada.");
        if (tarefa.Status is StatusTarefa.Concluida or StatusTarefa.Cancelada)
            throw new InvalidOperationException("Não é possível registrar execução numa tarefa finalizada.");
        if (await db.HistoricosTarefa.AnyAsync(x => x.Tarefa!.UsuarioId == usuarioId && inicioReal < x.FimReal && x.InicioReal < fimReal))
            throw new InvalidOperationException("Este período se sobrepõe a outra execução registrada.");

        BlocoAgenda? bloco = null;
        if (blocoId.HasValue)
        {
            bloco = await db.BlocosAgenda.Include(x => x.Tarefa)
                .SingleOrDefaultAsync(x => x.Id == blocoId && x.TarefaId == tarefaId && x.Tarefa!.UsuarioId == usuarioId)
                ?? throw new InvalidOperationException("Bloco inválido para esta tarefa.");
            if (await db.HistoricosTarefa.AnyAsync(x => x.BlocoAgendaId == blocoId))
                throw new InvalidOperationException("Este bloco já possui uma execução registrada.");
        }

        db.HistoricosTarefa.Add(new HistoricoTarefa(tarefaId, blocoId, inicioReal, fimReal));
        bloco?.MarcarExecutado();
        if (concluir) tarefa.Concluir(DateTime.Now);
        else if (tarefa.Status == StatusTarefa.Pendente) tarefa.Iniciar();

        if (concluir)
        {
            var futuros = await db.BlocosAgenda.Where(x => x.TarefaId == tarefaId &&
                (x.Status == StatusBloco.Planejado || x.Status == StatusBloco.AjustadoManualmente)).ToListAsync();
            foreach (var futuro in futuros) futuro.Cancelar();
        }
        await db.SaveChangesAsync();
        await transacao.CommitAsync();
        try { await _agenda.RecalcularAsync(usuarioId, DateTime.Today, DateTime.Now); } catch (Exception) { }
    }

    public async Task<List<HistoricoTarefa>> ListarAsync(int usuarioId)
    {
        await using var db = _database.CreateContext();
        return await db.HistoricosTarefa.Include(x => x.Tarefa)
            .Where(x => x.Tarefa!.UsuarioId == usuarioId).OrderByDescending(x => x.InicioReal).ToListAsync();
    }
}
