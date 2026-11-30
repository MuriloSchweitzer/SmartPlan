using SmartPlan.Models;

namespace SmartPlan.Services;

public interface ICalculadoraPrioridade
{
    double Calcular(Tarefa tarefa, DateTime agora);
    int CalcularUrgencia(Tarefa tarefa, DateTime agora);
}

public sealed class CalculadoraPrioridadePadrao : ICalculadoraPrioridade
{
    public double Calcular(Tarefa tarefa, DateTime agora)
    {
        var urgencia = CalcularUrgencia(tarefa, agora);
        return Math.Round(0.4 * tarefa.Criticidade + 0.4 * urgencia + 0.2 * tarefa.Impacto, 1);
    }

    public int CalcularUrgencia(Tarefa tarefa, DateTime agora)
    {
        var horas = (tarefa.Prazo - agora).TotalHours;
        if (horas <= 24) return 5;
        if (horas <= 72) return 4;
        if (horas <= 168) return 3;
        if (horas <= 336) return 2;
        return 1;
    }
}
