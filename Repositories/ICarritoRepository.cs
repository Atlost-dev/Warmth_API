using Warmth_API.Models;

namespace Warmth_API.Repositories;

public interface ICarritoRepository
{
    Carrito ObtenerOCrearPorUsuario(int usuarioId);
    Producto? ObtenerProductoPorId(int productoId);
    void EliminarDetalle(DetalleCarrito detalle);
    void GuardarCambios();
}