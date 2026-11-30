namespace SmartPlan.Models;

public class Categoria
{
    public int Id { get; private set; }
    public int UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string NomeNormalizado { get; private set; } = string.Empty;
    public Usuario? Usuario { get; private set; }
    public ICollection<Tarefa> Tarefas { get; private set; } = new List<Tarefa>();

    private Categoria() { }

    public Categoria(int usuarioId, string nome)
    {
        if (usuarioId <= 0) throw new ArgumentException("Usuário inválido.");
        UsuarioId = usuarioId;
        Renomear(nome);
    }

    public void Renomear(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("Informe o nome da categoria.");
        Nome = nome.Trim();
        NomeNormalizado = Nome.ToUpperInvariant();
    }
}
