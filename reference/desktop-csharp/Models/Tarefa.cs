namespace SmartPlan.Models;

public abstract class Tarefa
{
    public int Id { get; protected set; }
    public int UsuarioId { get; protected set; }
    public int CategoriaId { get; protected set; }
    public string Titulo { get; protected set; } = string.Empty;
    public string? Descricao { get; protected set; }
    public DateTime Prazo { get; protected set; }
    public int Criticidade { get; protected set; }
    public int Impacto { get; protected set; }
    public int TempoEstimadoMinutos { get; protected set; }
    public ContextoTarefa Contexto { get; protected set; }
    public StatusTarefa Status { get; protected set; } = StatusTarefa.Pendente;
    public DateTime CriadaEm { get; protected set; }
    public DateTime? ConcluidaEm { get; protected set; }

    public Usuario? Usuario { get; protected set; }
    public Categoria? Categoria { get; protected set; }
    public ICollection<BlocoAgenda> Blocos { get; protected set; } = new List<BlocoAgenda>();
    public ICollection<HistoricoTarefa> Historicos { get; protected set; } = new List<HistoricoTarefa>();

    protected Tarefa() { }

    protected Tarefa(int usuarioId, int categoriaId, string titulo, string? descricao,
        DateTime prazo, int criticidade, int impacto, int tempoEstimadoMinutos,
        ContextoTarefa contexto, DateTime criadaEm)
    {
        if (usuarioId <= 0 || categoriaId <= 0) throw new ArgumentException("Usuário ou categoria inválidos.");
        UsuarioId = usuarioId;
        CriadaEm = criadaEm;
        EditarDados(categoriaId, titulo, descricao, prazo, criticidade, impacto, tempoEstimadoMinutos, contexto);
    }

    public abstract bool PodeDividir { get; }

    public virtual void EditarDados(int categoriaId, string titulo, string? descricao,
        DateTime prazo, int criticidade, int impacto, int tempoEstimadoMinutos,
        ContextoTarefa contexto)
    {
        if (Status is StatusTarefa.Concluida or StatusTarefa.Cancelada)
            throw new InvalidOperationException("Uma tarefa finalizada não pode ser editada.");
        if (categoriaId <= 0) throw new ArgumentException("Selecione uma categoria.");
        if (string.IsNullOrWhiteSpace(titulo)) throw new ArgumentException("Informe o título da tarefa.");
        if (prazo <= DateTime.MinValue) throw new ArgumentException("Informe o prazo.");
        if (criticidade is < 1 or > 5) throw new ArgumentException("A criticidade deve estar entre 1 e 5.");
        if (impacto is < 1 or > 5) throw new ArgumentException("O impacto deve estar entre 1 e 5.");
        if (tempoEstimadoMinutos <= 0) throw new ArgumentException("O tempo estimado deve ser maior que zero.");

        CategoriaId = categoriaId;
        Titulo = titulo.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Prazo = prazo;
        Criticidade = criticidade;
        Impacto = impacto;
        TempoEstimadoMinutos = tempoEstimadoMinutos;
        Contexto = contexto;
    }

    public void Iniciar()
    {
        if (Status != StatusTarefa.Pendente)
            throw new InvalidOperationException("Apenas tarefas pendentes podem ser iniciadas.");
        Status = StatusTarefa.EmAndamento;
    }

    public void Concluir(DateTime agora)
    {
        if (Status is StatusTarefa.Concluida or StatusTarefa.Cancelada)
            throw new InvalidOperationException("A tarefa já foi finalizada.");
        Status = StatusTarefa.Concluida;
        ConcluidaEm = agora;
    }

    public void Cancelar()
    {
        if (Status is StatusTarefa.Concluida or StatusTarefa.Cancelada)
            throw new InvalidOperationException("A tarefa já foi finalizada.");
        Status = StatusTarefa.Cancelada;
    }

    public bool EstaAtrasada(DateTime agora) =>
        (Status is StatusTarefa.Pendente or StatusTarefa.EmAndamento) && Prazo < agora;

    public int CalcularTempoRestante(int minutosExecutados) =>
        Math.Max(0, TempoEstimadoMinutos - Math.Max(0, minutosExecutados));
}

public sealed class TarefaFlexivel : Tarefa
{
    private TarefaFlexivel() { }

    public TarefaFlexivel(int usuarioId, int categoriaId, string titulo, string? descricao,
        DateTime prazo, int criticidade, int impacto, int tempoEstimadoMinutos,
        ContextoTarefa contexto, DateTime criadaEm)
        : base(usuarioId, categoriaId, titulo, descricao, prazo, criticidade, impacto,
            tempoEstimadoMinutos, contexto, criadaEm) { }

    public override bool PodeDividir => true;
}

public sealed class TarefaFixa : Tarefa
{
    public DateTime InicioFixo { get; private set; }
    public DateTime FimFixo { get; private set; }

    private TarefaFixa() { }

    public TarefaFixa(int usuarioId, int categoriaId, string titulo, string? descricao,
        DateTime prazo, int criticidade, int impacto, ContextoTarefa contexto,
        DateTime inicioFixo, DateTime fimFixo, DateTime criadaEm)
        : base(usuarioId, categoriaId, titulo, descricao, prazo, criticidade, impacto,
            MinutosEntre(inicioFixo, fimFixo), contexto, criadaEm)
    {
        AlterarHorario(inicioFixo, fimFixo);
    }

    public override bool PodeDividir => false;

    public void AlterarHorario(DateTime inicio, DateTime fim)
    {
        if (fim <= inicio) throw new ArgumentException("O fim da tarefa fixa deve ser posterior ao início.");
        if (fim > Prazo) throw new ArgumentException("A tarefa fixa precisa terminar até o prazo.");
        InicioFixo = inicio;
        FimFixo = fim;
        TempoEstimadoMinutos = MinutosEntre(inicio, fim);
    }

    private static int MinutosEntre(DateTime inicio, DateTime fim)
    {
        if (fim <= inicio) throw new ArgumentException("O fim deve ser posterior ao início.");
        return (int)Math.Ceiling((fim - inicio).TotalMinutes);
    }
}
