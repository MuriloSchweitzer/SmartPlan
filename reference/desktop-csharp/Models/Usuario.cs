namespace SmartPlan.Models;

public class Usuario
{
    public int Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string EmailNormalizado { get; private set; } = string.Empty;
    public string SenhaHash { get; private set; } = string.Empty;

    public ICollection<Categoria> Categorias { get; private set; } = new List<Categoria>();
    public ICollection<Tarefa> Tarefas { get; private set; } = new List<Tarefa>();
    public ICollection<Disponibilidade> Disponibilidades { get; private set; } = new List<Disponibilidade>();

    private Usuario() { }

    public Usuario(string nome, string emailNormalizado, string senhaHash)
    {
        AtualizarPerfil(nome, emailNormalizado);
        AlterarSenhaHash(senhaHash);
    }

    public void AtualizarPerfil(string nome, string emailNormalizado)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("Informe o nome.");
        if (string.IsNullOrWhiteSpace(emailNormalizado) || !emailNormalizado.Contains('@'))
            throw new ArgumentException("Informe um e-mail válido.");

        Nome = nome.Trim();
        EmailNormalizado = emailNormalizado.Trim().ToLowerInvariant();
    }

    public void AlterarSenhaHash(string senhaHash)
    {
        if (string.IsNullOrWhiteSpace(senhaHash))
            throw new ArgumentException("A senha protegida é obrigatória.");
        SenhaHash = senhaHash;
    }
}
