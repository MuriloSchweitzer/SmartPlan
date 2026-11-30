using SmartPlan.Data;

namespace SmartPlan.Services;

public sealed class AppServices
{
    public DatabaseManager Database { get; }
    public PasswordHasher PasswordHasher { get; } = new();
    public ICalculadoraPrioridade CalculadoraPrioridade { get; }
    public IPlanejadorAgenda PlanejadorAgenda { get; }
    public AuthService Auth { get; }
    public CategoriaService Categorias { get; }
    public DisponibilidadeService Disponibilidades { get; }
    public AgendaService Agenda { get; }
    public TarefaService Tarefas { get; }
    public ExecucaoService Execucoes { get; }
    public DashboardService Dashboard { get; }

    public AppServices(DatabaseManager? database = null)
    {
        Database = database ?? new DatabaseManager();
        CalculadoraPrioridade = new CalculadoraPrioridadePadrao();
        PlanejadorAgenda = new PlanejadorSemanal(CalculadoraPrioridade);
        Auth = new AuthService(Database, PasswordHasher);
        Categorias = new CategoriaService(Database);
        Disponibilidades = new DisponibilidadeService(Database);
        Agenda = new AgendaService(Database, PlanejadorAgenda);
        Tarefas = new TarefaService(Database, CalculadoraPrioridade, Agenda);
        Execucoes = new ExecucaoService(Database, Agenda);
        Dashboard = new DashboardService(Database);
    }
}
