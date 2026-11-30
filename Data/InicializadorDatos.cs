using Microsoft.AspNetCore.Identity;
using Warmth_API.Models;
using Warmth_API.Repositories;
using Warmth_API.Services;

namespace Warmth_API.Data;

// Crea el Administrador al arrancar; no se puede registrar uno desde la API
public static class InicializadorDatos
{
  public static void CrearAdministrador(IUsuarioRepository repository, IPasswordHasher<Usuario> hasher, IConfiguration configuration)
  {
    if (repository.ExisteAdministrador())
      return;

    var email = configuration["Admin:Email"];
    var password = configuration["Admin:Password"];
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
      throw new InvalidOperationException("No existe un Administrador: configura Admin:Email y Admin:Password");

    string emailNormalizado;
    try
    {
      emailNormalizado = AuthService.NormalizarYValidarEmail(email);
      AuthService.ValidarReglasPassword(password);
    }
    catch (ArgumentException ex)
    {
      throw new InvalidOperationException($"Configuración inválida para el Administrador inicial: {ex.Message}", ex);
    }

    if (repository.ObtenerPorEmail(emailNormalizado) != null)
      throw new InvalidOperationException("Admin:Email ya pertenece a una cuenta existente en Usuarios.");

    var admin = new Usuario
    {
      Nombre = "Administrador",
      Apellidos = "Warmth",
      Email = emailNormalizado,
      Telefono = "0000000000",
      Rol = ReglasNegocio.RolAdministrador,
      FechaRegistro = DateTime.UtcNow,
      Activo = true
    };
    admin.PasswordHash = hasher.HashPassword(admin, password);

    repository.Agregar(admin);
  }
}
