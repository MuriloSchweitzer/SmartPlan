using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class DisponibilidadeService
{
    private readonly DatabaseManager _database;
    public DisponibilidadeService(DatabaseManager database) => _database = database;

    public async Task<List<Disponibilidade>> ListarAsync(int usuarioId, DateTime? aPartirDe = null)
    {
        await using var db = _database.CreateContext();
        var itens = await db.Disponibilidades.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        return itens.OrderBy(x => OrdemDoDia(x.DiaSemana)).ThenBy(x => x.HoraInicio).ToList();
    }

    public async Task<Disponibilidade> SalvarAsync(int usuarioId, int? id, DateTime inicio, DateTime fim)
        => await SalvarSemanalAsync(usuarioId, id, inicio.DayOfWeek, inicio.TimeOfDay, fim.TimeOfDay);

    public async Task<Disponibilidade> SalvarSemanalAsync(int usuarioId, int? id, DayOfWeek diaSemana, TimeSpan horaInicio, TimeSpan horaFim)
    {
        if (horaFim <= horaInicio) throw new ArgumentException("O horário final deve ser posterior ao horário inicial.");
        await using var db = _database.CreateContext();
        var existentes = await db.Disponibilidades.Where(x => x.UsuarioId == usuarioId && x.Id != id).ToListAsync();
        var sobrepoe = existentes.Any(x => x.DiaSemana == diaSemana && horaInicio < x.HoraFim && x.HoraInicio < horaFim);
        if (sobrepoe) throw new InvalidOperationException("Este período se sobrepõe a outra disponibilidade.");

        Disponibilidade item;
        if (id.HasValue)
        {
            item = await db.Disponibilidades.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
                ?? throw new InvalidOperationException("Disponibilidade não encontrada.");
            var blocosFuturos = await db.BlocosAgenda.Where(x => x.DisponibilidadeId == id &&
                x.Inicio >= DateTime.Now && (x.Status == StatusBloco.Planejado || x.Status == StatusBloco.AjustadoManualmente)).ToListAsync();
            db.BlocosAgenda.RemoveRange(blocosFuturos);
            item.AlterarRotina(diaSemana, horaInicio, horaFim);
        }
        else
        {
            item = new Disponibilidade(usuarioId, DateTime.Today.AddHours(8), DateTime.Today.AddHours(9));
            item.AlterarRotina(diaSemana, horaInicio, horaFim);
            db.Disponibilidades.Add(item);
        }
        await db.SaveChangesAsync();
        return item;
    }

    public async Task ExcluirAsync(int usuarioId, int id)
    {
        await using var db = _database.CreateContext();
        var item = await db.Disponibilidades.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Disponibilidade não encontrada.");
        var blocosSemHistorico = await db.BlocosAgenda
            .Where(x => x.DisponibilidadeId == id && x.Historico == null).ToListAsync();
        db.BlocosAgenda.RemoveRange(blocosSemHistorico);
        if (await db.BlocosAgenda.AnyAsync(x => x.DisponibilidadeId == id && x.Historico != null))
            throw new InvalidOperationException("Esta disponibilidade possui execuções no histórico e não pode ser excluída; você ainda pode editar seus dias e horários.");
        db.Disponibilidades.Remove(item);
        await db.SaveChangesAsync();
    }

    public static List<JanelaDisponibilidade> ExpandirSemana(IEnumerable<Disponibilidade> rotinas, DateTime inicioSemana)
    {
        var janelas = rotinas.Select(x =>
        {
            var periodo = x.ObterPeriodoNaSemana(inicioSemana);
            return new JanelaDisponibilidade(x.Id, periodo.Inicio, periodo.Fim);
        }).OrderBy(x => x.Inicio).ToList();

        // Registros antigos podem representar datas diferentes no mesmo dia da semana.
        // A união evita janelas sobrepostas e, consequentemente, blocos duplicados.
        var unificadas = new List<JanelaDisponibilidade>();
        foreach (var janela in janelas)
        {
            var ultima = unificadas.LastOrDefault();
            if (ultima is not null && janela.Inicio <= ultima.Fim)
                unificadas[^1] = ultima with { Fim = janela.Fim > ultima.Fim ? janela.Fim : ultima.Fim };
            else
                unificadas.Add(janela);
        }
        return unificadas;
    }

    private static int OrdemDoDia(DayOfWeek dia) => ((int)dia - (int)DayOfWeek.Monday + 7) % 7;
}
