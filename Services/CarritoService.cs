using Warmth_API.DTOs.Carrito;
using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class CarritoService : ICarritoService
{
  private readonly ICarritoRepository _repository;

  public CarritoService(ICarritoRepository repository)
  {
    _repository = repository;
  }

  public CarritoDto Obtener(int usuarioId)
  {
    var carrito = _repository.ObtenerOCrearPorUsuario(usuarioId);
    return ADto(carrito);
  }

  public CarritoDto? AgregarItem(int usuarioId, AgregarItemDto dto)
  {
    if (dto.Cantidad < 1)
      throw new ArgumentException("La cantidad debe ser al menos 1.");

    var producto = _repository.ObtenerProductoPorId(dto.ProductoId);
    if (producto == null)
      return null;

    if (!producto.Activo || (producto.Categoria != null && !producto.Categoria.Activo))
      throw new ArgumentException("Este producto no está disponible.");

    if (producto.Stock <= 0)
      throw new ArgumentException("Este producto está agotado.");

    var carrito = _repository.ObtenerOCrearPorUsuario(usuarioId);
    var existente = carrito.Detalles.FirstOrDefault(d => d.ProductoId == dto.ProductoId);
    var nuevaCantidad = (existente?.Cantidad ?? 0) + dto.Cantidad;

    if (nuevaCantidad > producto.Stock)
      throw new ArgumentException($"Solo hay {producto.Stock} unidades disponibles en stock.");

    if (existente != null)
    {
      existente.Cantidad = nuevaCantidad;
      existente.Producto = producto;
    }
    else
    {
      carrito.Detalles.Add(new DetalleCarrito
      {
        CarritoId = carrito.Id,
        ProductoId = producto.Id,
        Cantidad = dto.Cantidad,
        Producto = producto
      });
    }

    carrito.FechaActualizacion = DateTime.UtcNow;
    _repository.GuardarCambios();
    return ADto(carrito);
  }

  public CarritoDto? ActualizarCantidad(int usuarioId, int detalleId, int cantidad)
  {
    if (cantidad < 1)
      throw new ArgumentException("La cantidad debe ser al menos 1.");

    var carrito = _repository.ObtenerOCrearPorUsuario(usuarioId);
    var detalle = carrito.Detalles.FirstOrDefault(d => d.Id == detalleId);
    if (detalle == null)
      return null;

    if (detalle.Producto == null || !detalle.Producto.Activo)
      throw new ArgumentException("Este producto ya no está disponible.");

    if (cantidad > detalle.Producto.Stock)
      throw new ArgumentException($"Solo hay {detalle.Producto.Stock} unidades disponibles en stock.");

    detalle.Cantidad = cantidad;
    carrito.FechaActualizacion = DateTime.UtcNow;
    _repository.GuardarCambios();
    return ADto(carrito);
  }

  public CarritoDto? EliminarItem(int usuarioId, int detalleId)
  {
    var carrito = _repository.ObtenerOCrearPorUsuario(usuarioId);
    var detalle = carrito.Detalles.FirstOrDefault(d => d.Id == detalleId);
    if (detalle == null)
      return null;

    carrito.Detalles.Remove(detalle);
    _repository.EliminarDetalle(detalle);
    carrito.FechaActualizacion = DateTime.UtcNow;
    _repository.GuardarCambios();
    return ADto(carrito);
  }

  private static CarritoDto ADto(Carrito carrito)
  {
    var items = carrito.Detalles
      .OrderBy(d => d.Id)
      .Select(d =>
      {
        var precio = d.Producto?.Precio ?? 0m;
        return new DetalleCarritoDto
        {
          Id = d.Id,
          ProductoId = d.ProductoId,
          Nombre = d.Producto?.Nombre ?? string.Empty,
          ImagenUrl = d.Producto?.ImagenUrl ?? string.Empty,
          Precio = precio,
          Stock = d.Producto?.Stock ?? 0,
          Activo = d.Producto?.Activo ?? false,
          Cantidad = d.Cantidad,
          Subtotal = precio * d.Cantidad
        };
      })
      .ToList();

    var cantidadArticulos = items.Sum(i => i.Cantidad);
    var subtotal = items.Sum(i => i.Subtotal);
    var costoEnvio = subtotal <= 0 || subtotal >= ReglasNegocio.UmbralEnvioGratis
      ? 0m
      : ReglasNegocio.CostoEnvio;

    return new CarritoDto
    {
      Id = carrito.Id,
      FechaActualizacion = carrito.FechaActualizacion,
      Items = items,
      CantidadArticulos = cantidadArticulos,
      Subtotal = subtotal,
      CostoEnvio = costoEnvio,
      Total = subtotal + costoEnvio
    };
  }
}