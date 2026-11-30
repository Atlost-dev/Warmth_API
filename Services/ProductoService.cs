using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class ProductoService : IProductoService
{
  private const decimal PrecioMinimo = 0.01m;
  private const decimal PrecioMaximo = 99_999_999.99m; // Lo que cabe en numeric(10,2)

  private readonly IProductoRepository _repository;
  private readonly ICategoriaRepository _categorias;

  public ProductoService(IProductoRepository repository, ICategoriaRepository categorias)
  {
    _repository = repository;
    _categorias = categorias;
  }

  public List<Producto> ObtenerCatalogo(int? categoriaId, string? buscar)
  {
    return _repository.ObtenerActivos(categoriaId, buscar);
  }

  public List<Producto> ObtenerTodos()
  {
    return _repository.ObtenerTodos();
  }

  public Producto? ObtenerPorId(int id, bool soloActivos)
  {
    var producto = _repository.ObtenerPorId(id);

    // En el catálogo público, un producto inactivo (o de una categoría inactiva) "no existe"
    if (producto != null && soloActivos && (!producto.Activo || !producto.Categoria!.Activo))
      return null;

    return producto;
  }

  public Producto Agregar(Producto nuevo)
  {
    nuevo.Activo = true; // Todo producto nuevo nace activo
    Validar(nuevo);
    nuevo.FechaCreacion = DateTime.UtcNow; // La asigna la API, nunca el cuerpo
    return _repository.Agregar(nuevo);
  }

  public bool Actualizar(int id, Producto actualizado)
  {
    if (_repository.ObtenerPorId(id) == null)
      return false;

    Validar(actualizado);
    return _repository.Actualizar(id, actualizado);
  }

  public bool Desactivar(int id)
  {
    return _repository.Desactivar(id);
  }

  public int? AjustarStock(int id, int ajuste)
  {
    if (ajuste == 0)
      throw new ArgumentException("El ajuste debe ser distinto de 0.");

    return _repository.AjustarStock(id, ajuste);
  }

  // Largos máximos y campos presentes ya los valida [ApiController] con el modelo; aquí lo que no ve
  private void Validar(Producto producto)
  {
    if (string.IsNullOrWhiteSpace(producto.Nombre))
      throw new ArgumentException("El nombre del producto es obligatorio.");

    if (string.IsNullOrWhiteSpace(producto.Descripcion))
      throw new ArgumentException("La descripción del producto es obligatoria.");

    if (producto.Precio < PrecioMinimo || producto.Precio > PrecioMaximo)
      throw new ArgumentException("El precio debe estar entre 0.01 y 99,999,999.99.");

    // numeric(10,2) redondea en silencio: 0.001 se guardaría como 0.00 y 15.999 como 16.00
    if (decimal.Round(producto.Precio, 2) != producto.Precio)
      throw new ArgumentException("El precio puede tener como máximo dos decimales.");

    if (producto.Stock < 0)
      throw new ArgumentException("El stock no puede ser negativo.");

    // Solo http/https: una URL "javascript:..." se ejecutaría al hacer clic (Seguridad §1.6)
    if (!Uri.TryCreate(producto.ImagenUrl?.Trim(), UriKind.Absolute, out var url)
        || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
      throw new ArgumentException("La URL de la imagen debe empezar con http:// o https://.");

    var categoria = _categorias.ObtenerPorId(producto.CategoriaId)
      ?? throw new ArgumentException("La categoría no existe.");

    // Mismo motivo que el 409 de categorías: no dejar productos activos escondidos en una categoría inactiva
    if (producto.Activo && !categoria.Activo)
      throw new ArgumentException("La categoría está desactivada; reactívala o elige otra.");

    producto.Nombre = producto.Nombre.Trim();
    producto.Descripcion = producto.Descripcion.Trim();
    producto.ImagenUrl = producto.ImagenUrl!.Trim();
  }
}
