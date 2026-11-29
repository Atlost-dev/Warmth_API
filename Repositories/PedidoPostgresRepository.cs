using Microsoft.EntityFrameworkCore;
using Warmth_API.Data;
using Warmth_API.Models;
using Warmth_API.DTOs.Admin;

namespace Warmth_API.Repositories;

public class PedidoPostgresRepository : IPedidoRepository
{

    public int ContarPedidos()
{
    return _context.Pedidos.Count();
}

public decimal SumarVentas(string estadoExcluido)
{
    return _context.Pedidos
        .Where(pedido => pedido.Estado != estadoExcluido)
        .Sum(pedido => (decimal?)pedido.Total) ?? 0m;
}

public ProductoStockBajoDto[] ObtenerProductosStockBajo(int limite)
{
    return _context.Productos
        .Where(producto => producto.Activo && producto.Stock <= limite)
        .OrderBy(producto => producto.Stock)
        .ThenBy(producto => producto.Id)
        .Select(producto => new ProductoStockBajoDto
        {
            Id = producto.Id,
            Nombre = producto.Nombre,
            Categoria = producto.Categoria != null
                ? producto.Categoria.Nombre
                : string.Empty,
            Stock = producto.Stock
        })
        .ToArray();
}
    private readonly PostgresDbContext _context;

    public PedidoPostgresRepository(PostgresDbContext context)
    {
        _context = context;
    }

    public List<Pedido> ObtenerPorUsuario(int usuarioId)
    {
        return ConsultarPedidosDelUsuario(usuarioId)
            .OrderByDescending(pedido => pedido.FechaCreacion)
            .ThenByDescending(pedido => pedido.Id)
            .ToList();
    }

    public Pedido? ObtenerPorIdYUsuario(int id, int usuarioId)
    {
        return ConsultarPedidosDelUsuario(usuarioId)
            .FirstOrDefault(pedido => pedido.Id == id);
    }

    private IQueryable<Pedido> ConsultarPedidosDelUsuario(int usuarioId)
    {
        return _context.Pedidos
            .AsNoTracking()
            .Where(pedido => pedido.UsuarioId == usuarioId)
            .Include(pedido => pedido.Usuario)
            .Include(pedido => pedido.Detalles)
                .ThenInclude(detalle => detalle.Producto);
    }
}