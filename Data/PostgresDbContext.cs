using Microsoft.EntityFrameworkCore;
using Warmth_API.Models;

namespace Warmth_API.Data;

public class PostgresDbContext : DbContext
{
  public PostgresDbContext(DbContextOptions<PostgresDbContext> options) : base(options)
  {
    
  }

  public DbSet<Usuario> Usuarios => Set<Usuario>();
  public DbSet<Categoria> Categorias => Set<Categoria>();
  public DbSet<Producto> Productos => Set<Producto>();
  public DbSet<Direccion> Direcciones => Set<Direccion>();
  public DbSet<Carrito> Carritos => Set<Carrito>();
  public DbSet<DetalleCarrito> DetallesCarrito => Set<DetalleCarrito>();
  public DbSet<Pedido> Pedidos => Set<Pedido>();
  public DbSet<DetallePedido> DetallesPedido => Set<DetallePedido>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    // Índices únicos
    modelBuilder.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
    modelBuilder.Entity<Categoria>().HasIndex(c => c.Nombre).IsUnique();
    modelBuilder.Entity<Pedido>().HasIndex(p => p.Folio).IsUnique();
    modelBuilder.Entity<Carrito>().HasIndex(c => c.UsuarioId).IsUnique(); // Un carrito por usuario
    modelBuilder.Entity<DetalleCarrito>().HasIndex(d => new { d.CarritoId, d.ProductoId }).IsUnique(); // Un renglón por producto

    // Si el cliente borra la dirección, el pedido se queda con DireccionId = null
    modelBuilder.Entity<Pedido>()
      .HasOne(p => p.Direccion)
      .WithMany()
      .HasForeignKey(p => p.DireccionId)
      .OnDelete(DeleteBehavior.SetNull);

    // Un producto con ventas no se puede borrar
    modelBuilder.Entity<DetallePedido>()
      .HasOne(d => d.Producto)
      .WithMany()
      .HasForeignKey(d => d.ProductoId)
      .OnDelete(DeleteBehavior.Restrict);

    // Categorías semilla
    modelBuilder.Entity<Categoria>().HasData(
      new Categoria { Id = 1, Nombre = "Audífonos In-Ear" },
      new Categoria { Id = 2, Nombre = "Audífonos Tipo Diadema" },
      new Categoria { Id = 3, Nombre = "DACs" },
      new Categoria { Id = 4, Nombre = "DAPs" }
    );
  }
}
