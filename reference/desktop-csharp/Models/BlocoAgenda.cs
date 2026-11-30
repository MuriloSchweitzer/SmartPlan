namespace SmartPlan.Models;

public class BlocoAgenda
{
    public int Id { get; private set; }
    public int TarefaId { get; private set; }
    public int DisponibilidadeId { get; private set; }
    public DateTime Inicio { get; private set; }
    public DateTime Fim { get; private set; }
    public StatusBloco Status { get; private set; } = StatusBloco.Planejado;

    public Tarefa? Tarefa { get; private set; }
    public Disponibilidade? Disponibilidade { get; private set; }
    public HistoricoTarefa? Historico { get; private set; }

    private BlocoAgenda() { }

    public BlocoAgenda(int tarefaId, int disponibilidadeId, DateTime inicio, DateTime fim)
    {
        if (tarefaId <= 0 || disponibilidadeId <= 0) throw new ArgumentException("Tarefa ou disponibilidade inválida.");
        if (fim <= inicio) throw new ArgumentException("O fim do bloco deve ser posterior ao início.");
        TarefaId = tarefaId;
        DisponibilidadeId = disponibilidadeId;
        Inicio = inicio;
        Fim = fim;
    }

    public int DuracaoMinutos => (int)(Fim - Inicio).TotalMinutes;

    public void Iniciar()
    {
        if (Status != StatusBloco.Planejado) throw new InvalidOperationException("O bloco não está planejado.");
        Status = StatusBloco.EmExecucao;
    }

    public void MarcarExecutado() => Status = StatusBloco.Executado;
    public void Cancelar() => Status = StatusBloco.Cancelado;
    public void MarcarNaoExecutado() => Status = StatusBloco.NaoExecutado;

    public void Reagendar(int disponibilidadeId, DateTime inicio, DateTime fim)
    {
        if (Status is not (StatusBloco.Planejado or StatusBloco.AjustadoManualmente))
            throw new InvalidOperationException("Este bloco não pode mais ser reagendado.");
        if (disponibilidadeId <= 0) throw new ArgumentException("Disponibilidade inválida.");
        if (fim <= inicio) throw new ArgumentException("O fim do bloco deve ser posterior ao início.");
        DisponibilidadeId = disponibilidadeId;
        Inicio = inicio;
        Fim = fim;
        Status = StatusBloco.AjustadoManualmente;
    }
}
