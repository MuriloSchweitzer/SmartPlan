using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed record PendenciaPlanejamento(int TarefaId, string Titulo, int MinutosNaoAlocados, string Motivo);

public sealed class ResultadoPlanejamento
{
    public List<BlocoAgenda> NovosBlocos { get; } = new();
    public List<PendenciaPlanejamento> Pendencias { get; } = new();
    public int MinutosDisponiveis { get; internal set; }
    public int MinutosPlanejados => NovosBlocos.Sum(x => x.DuracaoMinutos);
    public int MinutosNaoAlocados => Pendencias.Sum(x => x.MinutosNaoAlocados);
}

internal sealed record JanelaLivre(int DisponibilidadeId, DateTime Inicio, DateTime Fim)
{
    public int DuracaoMinutos => Math.Max(0, (int)(Fim - Inicio).TotalMinutes);
}

public sealed record JanelaDisponibilidade(int DisponibilidadeId, DateTime Inicio, DateTime Fim);

public interface IPlanejadorAgenda
{
    ResultadoPlanejamento Gerar(IReadOnlyList<Tarefa> tarefas,
        IReadOnlyList<JanelaDisponibilidade> disponibilidades,
        IReadOnlyList<BlocoAgenda> blocosPreservados,
        IReadOnlyDictionary<int, int> minutosJaExecutados,
        IReadOnlyDictionary<int, int> minutosReservadosForaDaSemana,
        DateTime inicioSemana, DateTime fimSemana, DateTime agora);
}

public sealed class PlanejadorSemanal : IPlanejadorAgenda
{
    private readonly ICalculadoraPrioridade _calculadora;
    public PlanejadorSemanal(ICalculadoraPrioridade calculadora) => _calculadora = calculadora;

    public ResultadoPlanejamento Gerar(IReadOnlyList<Tarefa> tarefas,
        IReadOnlyList<JanelaDisponibilidade> disponibilidades,
        IReadOnlyList<BlocoAgenda> blocosPreservados,
        IReadOnlyDictionary<int, int> minutosJaExecutados,
        IReadOnlyDictionary<int, int> minutosReservadosForaDaSemana,
        DateTime inicioSemana, DateTime fimSemana, DateTime agora)
    {
        var resultado = new ResultadoPlanejamento();
        var limiteInicial = inicioSemana > agora ? inicioSemana : ArredondarParaProximoQuarto(agora);
        var janelas = disponibilidades
            .Select(x => new JanelaLivre(x.DisponibilidadeId, Max(x.Inicio, limiteInicial), Min(x.Fim, fimSemana)))
            .Where(x => x.Fim > x.Inicio)
            .OrderBy(x => x.Inicio)
            .ToList();

        foreach (var bloco in blocosPreservados.Where(x => x.Status is StatusBloco.Executado or StatusBloco.EmExecucao or StatusBloco.Planejado or StatusBloco.AjustadoManualmente))
            janelas = Subtrair(janelas, bloco.Inicio, bloco.Fim);

        resultado.MinutosDisponiveis = janelas.Sum(x => x.DuracaoMinutos);
        var ativas = tarefas.Where(x => x.Status is StatusTarefa.Pendente or StatusTarefa.EmAndamento).ToList();

        foreach (var fixa in ativas.OfType<TarefaFixa>().OrderBy(x => x.InicioFixo))
        {
            if (fixa.FimFixo <= inicioSemana || fixa.InicioFixo >= fimSemana) continue;
            if (fixa.FimFixo <= agora)
            {
                resultado.Pendencias.Add(new(fixa.Id, fixa.Titulo, fixa.TempoEstimadoMinutos, "O horário fixo já passou."));
                continue;
            }
            var janela = janelas.FirstOrDefault(x => fixa.InicioFixo >= x.Inicio && fixa.FimFixo <= x.Fim);
            if (janela is null)
            {
                resultado.Pendencias.Add(new(fixa.Id, fixa.Titulo, fixa.TempoEstimadoMinutos, "O horário fixo está fora da disponibilidade ou em conflito."));
                continue;
            }
            resultado.NovosBlocos.Add(new BlocoAgenda(fixa.Id, janela.DisponibilidadeId, fixa.InicioFixo, fixa.FimFixo));
            janelas = Subtrair(janelas, fixa.InicioFixo, fixa.FimFixo);
        }

        var flexiveis = ativas.OfType<TarefaFlexivel>()
            .OrderByDescending(x => _calculadora.Calcular(x, agora))
            .ThenBy(x => x.Prazo)
            .ThenBy(x => x.Id)
            .ToList();

        foreach (var tarefa in flexiveis)
        {
            minutosJaExecutados.TryGetValue(tarefa.Id, out var executados);
            minutosReservadosForaDaSemana.TryGetValue(tarefa.Id, out var reservados);
            var restante = Math.Max(0, tarefa.TempoEstimadoMinutos - executados - reservados);
            if (restante == 0) continue;
            if (tarefa.Prazo <= agora)
            {
                resultado.Pendencias.Add(new(tarefa.Id, tarefa.Titulo, restante, "O prazo venceu; revise a data antes de replanejar."));
                continue;
            }

            foreach (var janela in janelas.ToList())
            {
                if (restante == 0) break;
                var fimPermitido = Min(janela.Fim, tarefa.Prazo);
                if (fimPermitido <= janela.Inicio) continue;
                var minutos = Math.Min(restante, (int)(fimPermitido - janela.Inicio).TotalMinutes);
                if (minutos <= 0) continue;
                var fimBloco = janela.Inicio.AddMinutes(minutos);
                resultado.NovosBlocos.Add(new BlocoAgenda(tarefa.Id, janela.DisponibilidadeId, janela.Inicio, fimBloco));
                janelas = Subtrair(janelas, janela.Inicio, fimBloco);
                restante -= minutos;
            }

            if (restante > 0)
            {
                var motivo = tarefa.Prazo < fimSemana
                    ? "Não há tempo livre suficiente antes do prazo."
                    : "Saldo para outra semana ou falta de capacidade nesta semana.";
                resultado.Pendencias.Add(new(tarefa.Id, tarefa.Titulo, restante, motivo));
            }
        }

        return resultado;
    }

    // Mantém compatibilidade com exemplos e testes que fornecem períodos concretos.
    public ResultadoPlanejamento Gerar(IReadOnlyList<Tarefa> tarefas,
        IReadOnlyList<Disponibilidade> disponibilidades,
        IReadOnlyList<BlocoAgenda> blocosPreservados,
        IReadOnlyDictionary<int, int> minutosJaExecutados,
        IReadOnlyDictionary<int, int> minutosReservadosForaDaSemana,
        DateTime inicioSemana, DateTime fimSemana, DateTime agora)
        => Gerar(tarefas,
            disponibilidades.Select(x => new JanelaDisponibilidade(x.Id, x.Inicio, x.Fim)).ToList(),
            blocosPreservados, minutosJaExecutados, minutosReservadosForaDaSemana,
            inicioSemana, fimSemana, agora);

    private static List<JanelaLivre> Subtrair(List<JanelaLivre> janelas, DateTime inicio, DateTime fim)
    {
        var novas = new List<JanelaLivre>();
        foreach (var janela in janelas)
        {
            if (fim <= janela.Inicio || inicio >= janela.Fim)
            {
                novas.Add(janela);
                continue;
            }
            if (inicio > janela.Inicio) novas.Add(new(janela.DisponibilidadeId, janela.Inicio, inicio));
            if (fim < janela.Fim) novas.Add(new(janela.DisponibilidadeId, fim, janela.Fim));
        }
        return novas.Where(x => x.Fim > x.Inicio).OrderBy(x => x.Inicio).ToList();
    }

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime ArredondarParaProximoQuarto(DateTime valor)
    {
        var intervalo = TimeSpan.FromMinutes(15).Ticks;
        var arredondado = ((valor.Ticks + intervalo - 1) / intervalo) * intervalo;
        return new DateTime(arredondado, valor.Kind);
    }
}
