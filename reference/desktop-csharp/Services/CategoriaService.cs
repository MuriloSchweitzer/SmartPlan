using Microsoft.EntityFrameworkCore;
using SmartPlan.Data;
using SmartPlan.Models;

namespace SmartPlan.Services;

public sealed class CategoriaService
{
    private readonly DatabaseManager _database;
    public CategoriaService(DatabaseManager database) => _database = database;

    public async Task<List<Categoria>> ListarAsync(int usuarioId)
    {
        await using var db = _database.CreateContext();
        return await db.Categorias.Where(x => x.UsuarioId == usuarioId).OrderBy(x => x.Nome).ToListAsync();
    }

    public async Task<Categoria> SalvarAsync(int usuarioId, int? id, string nome)
    {
        await using var db = _database.CreateContext();
        var normalizado = nome.Trim().ToUpperInvariant();
        if (await db.Categorias.AnyAsync(x => x.UsuarioId == usuarioId && x.NomeNormalizado == normalizado && x.Id != id))
            throw new InvalidOperationException("Já existe uma categoria com este nome.");
        Categoria categoria;
        if (id.HasValue)
        {
            categoria = await db.Categorias.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
                ?? throw new InvalidOperationException("Categoria não encontrada.");
            categoria.Renomear(nome);
        }
        else
        {
            categoria = new Categoria(usuarioId, nome);
            db.Categorias.Add(categoria);
        }
        await db.SaveChangesAsync();
        return categoria;
    }

    public async Task ExcluirAsync(int usuarioId, int id)
    {
        await using var db = _database.CreateContext();
        var categoria = await db.Categorias.SingleOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw new InvalidOperationException("Categoria não encontrada.");
        if (await db.Tarefas.AnyAsync(x => x.CategoriaId == id))
            throw new InvalidOperationException("Reclassifique as tarefas antes de excluir esta categoria.");
        db.Categorias.Remove(categoria);
        await db.SaveChangesAsync();
    }
}
