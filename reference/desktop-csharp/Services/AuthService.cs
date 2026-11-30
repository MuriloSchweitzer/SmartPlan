using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class AuthService
{
    private readonly DatabaseManager _database;
    private readonly PasswordHasher _hasher;

    public AuthService(DatabaseManager database, PasswordHasher hasher)
    {
        _database = database;
        _hasher = hasher;
    }

    public async Task<Usuario> CadastrarAsync(string nome, string email, string senha)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        await using var db = _database.CreateContext();
        if (await db.Usuarios.AnyAsync(x => x.EmailNormalizado == normalizado))
            throw new InvalidOperationException("Já existe uma conta com este e-mail.");

        var usuario = new Usuario(nome, normalizado, _hasher.Hash(senha));
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        db.Categorias.AddRange(
            new Categoria(usuario.Id, "Estudos"),
            new Categoria(usuario.Id, "Trabalho"),
            new Categoria(usuario.Id, "Pessoal"));
        await db.SaveChangesAsync();
        return usuario;
    }

    public async Task<Usuario> EntrarAsync(string email, string senha)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        await using var db = _database.CreateContext();
        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.EmailNormalizado == normalizado);
        if (usuario is null || !_hasher.Verificar(senha, usuario.SenhaHash))
            throw new InvalidOperationException("E-mail ou senha inválidos.");
        return usuario;
    }

    public async Task<Usuario> AtualizarPerfilAsync(int usuarioId, string nome, string email, string? novaSenha)
    {
        await using var db = _database.CreateContext();
        var usuario = await db.Usuarios.FindAsync(usuarioId) ?? throw new InvalidOperationException("Usuário não encontrado.");
        var normalizado = email.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(x => x.Id != usuarioId && x.EmailNormalizado == normalizado))
            throw new InvalidOperationException("Este e-mail já está em uso.");
        usuario.AtualizarPerfil(nome, normalizado);
        if (!string.IsNullOrWhiteSpace(novaSenha)) usuario.AlterarSenhaHash(_hasher.Hash(novaSenha));
        await db.SaveChangesAsync();
        return usuario;
    }
}
