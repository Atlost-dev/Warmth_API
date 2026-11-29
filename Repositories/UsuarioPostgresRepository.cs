using Warmth_API.Data;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Repositories;

public class UsuarioPostgresRepository : IUsuarioRepository
{
  private readonly PostgresDbContext _context;

  public UsuarioPostgresRepository(PostgresDbContext context)
  {
    _context = context;
  }

  public Usuario? ObtenerPorId(int id)
  {
    return _context.Usuarios.Find(id);
  }

  public Usuario? ObtenerPorEmail(string email)
  {
    return _context.Usuarios.FirstOrDefault(u => u.Email == email);
  }

  public bool ExisteAdministrador()
  {
    return _context.Usuarios.Any(u => u.Rol == ReglasNegocio.RolAdministrador);
  }

  public Usuario Agregar(Usuario usuario)
  {
    usuario.Id = 0;
    _context.Usuarios.Add(usuario);
    // Mismo SaveChanges: o se guardan usuario y carrito juntos, o ninguno
    _context.Carritos.Add(new Carrito { Usuario = usuario, FechaActualizacion = DateTime.UtcNow });
    _context.SaveChanges();
    return usuario;
  }

  public void Actualizar(Usuario usuario)
  {
    _context.Usuarios.Update(usuario);
    _context.SaveChanges();
  }
}
