namespace SmartPlan.Models;

public class HistoricoTarefa
{
    public int Id { get; private set; }
    public int TarefaId { get; private set; }
    public int? BlocoAgendaId { get; private set; }
    public DateTime InicioReal { get; private set; }
    public DateTime FimReal { get; private set; }
    public Tarefa? Tarefa { get; private set; }
    public BlocoAgenda? BlocoAgenda { get; private set; }

    private HistoricoTarefa() { }

    public HistoricoTarefa(int tarefaId, int? blocoAgendaId, DateTime inicioReal, DateTime fimReal)
    {
        if (tarefaId <= 0) throw new ArgumentException("Tarefa inválida.");
        if (fimReal <= inicioReal) throw new ArgumentException("O fim da execução deve ser posterior ao início.");
        TarefaId = tarefaId;
        BlocoAgendaId = blocoAgendaId;
        InicioReal = inicioReal;
        FimReal = fimReal;
    }

    public int MinutosExecutados => (int)Math.Ceiling((FimReal - InicioReal).TotalMinutes);
}
