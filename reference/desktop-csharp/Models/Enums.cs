namespace SmartPlan.Models;

public enum StatusTarefa
{
    Pendente,
    EmAndamento,
    Concluida,
    Cancelada
}

public enum ContextoTarefa
{
    Estudo,
    Trabalho,
    Pessoal
}

public enum StatusBloco
{
    Planejado,
    AjustadoManualmente,
    EmExecucao,
    Executado,
    Cancelado,
    NaoExecutado
}
