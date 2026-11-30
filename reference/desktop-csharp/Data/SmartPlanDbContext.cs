using Microsoft.EntityFrameworkCore;
using SmartPlan.Models;

namespace SmartPlan.Data;

public class SmartPlanDbContext : DbContext
{
    public SmartPlanDbContext(DbContextOptions<SmartPlanDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Tarefa> Tarefas => Set<Tarefa>();
    public DbSet<TarefaFixa> TarefasFixas => Set<TarefaFixa>();
    public DbSet<TarefaFlexivel> TarefasFlexiveis => Set<TarefaFlexivel>();
    public DbSet<Disponibilidade> Disponibilidades => Set<Disponibilidade>();
    public DbSet<BlocoAgenda> BlocosAgenda => Set<BlocoAgenda>();
    public DbSet<HistoricoTarefa> HistoricosTarefa => Set<HistoricoTarefa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuario");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(120).IsRequired();
            e.Property(x => x.EmailNormalizado).HasMaxLength(160).IsRequired();
            e.Property(x => x.SenhaHash).HasMaxLength(400).IsRequired();
            e.HasIndex(x => x.EmailNormalizado).IsUnique();
        });

        modelBuilder.Entity<Categoria>(e =>
        {
            e.ToTable("categoria");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(80).IsRequired();
            e.Property(x => x.NomeNormalizado).HasMaxLength(80).IsRequired();
            e.HasIndex(x => new { x.UsuarioId, x.NomeNormalizado }).IsUnique();
            e.HasOne(x => x.Usuario).WithMany(x => x.Categorias).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tarefa>(e =>
        {
            e.ToTable("tarefa");
            e.HasKey(x => x.Id);
            e.HasDiscriminator<string>("Modalidade")
                .HasValue<TarefaFixa>("Fixa")
                .HasValue<TarefaFlexivel>("Flexivel");
            e.Property(x => x.Titulo).HasMaxLength(160).IsRequired();
            e.Property(x => x.Descricao).HasMaxLength(1000);
            e.Property(x => x.Contexto).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.UsuarioId, x.Status, x.Prazo });
            e.HasOne(x => x.Usuario).WithMany(x => x.Tarefas).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Categoria).WithMany(x => x.Tarefas).HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Disponibilidade>(e =>
        {
            e.ToTable("disponibilidade");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UsuarioId, x.Inicio });
            e.HasOne(x => x.Usuario).WithMany(x => x.Disponibilidades).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BlocoAgenda>(e =>
        {
            e.ToTable("bloco_agenda");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.TarefaId, x.Inicio });
            e.HasOne(x => x.Tarefa).WithMany(x => x.Blocos).HasForeignKey(x => x.TarefaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Disponibilidade).WithMany(x => x.Blocos).HasForeignKey(x => x.DisponibilidadeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HistoricoTarefa>(e =>
        {
            e.ToTable("historico_tarefa");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TarefaId);
            e.HasIndex(x => x.BlocoAgendaId).IsUnique();
            e.HasOne(x => x.Tarefa).WithMany(x => x.Historicos).HasForeignKey(x => x.TarefaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BlocoAgenda).WithOne(x => x.Historico).HasForeignKey<HistoricoTarefa>(x => x.BlocoAgendaId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
