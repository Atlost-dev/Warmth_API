using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Productos;

// Cuerpo del PUT: sin Stock (se ajusta con PATCH /stock), Id ni FechaCreacion
public class ActualizarProductoDto
{
    [MaxLength(150)] public string Nombre {get; set;} = string.Empty;
    public string Descripcion {get; set;} = string.Empty;
    public decimal Precio {get; set;}
    [MaxLength(500)] public string ImagenUrl {get; set;} = string.Empty;
    public int CategoriaId {get; set;}

    // bool? + [Required]: un bool normal que falta llega como true/false y reactivaría o desmarcaría el producto sin querer
    [Required(ErrorMessage = "El campo activo es obligatorio.")] public bool? Activo {get; set;}
    [Required(ErrorMessage = "El campo destacado es obligatorio.")] public bool? Destacado {get; set;}
}
