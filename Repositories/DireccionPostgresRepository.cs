using Warmth_API.Data;
using Warmth_API.Models;

namespace Warmth_API.Repositories;

public class DireccionPostgresRepository : IDireccionRepository
{
    private readonly PostgresDbContext _context;

    public DireccionPostgresRepository(PostgresDbContext context)
    {
        _context = context;
    }

    public List<Direccion> ObtenerPorUsuario(int usuarioId)
    {
        return _context.Direcciones
        .Where(d => d.UsuarioId == usuarioId)
        .OrderByDescending(d => d.Predeterminada)
        .ThenByDescending(d => d.Id)
        .ToList();
    }

    public Direccion Agregar(Direccion direccion)
    {
        direccion.Id = 0;

        var existentes = _context.Direcciones
            .Where(d => d.UsuarioId == direccion.UsuarioId)
            .ToList();

        //La primera direccion siempre se vuelve predeterminada
        if (existentes.Count == 0)
        {
            direccion.Predeterminada = true;
        }
        else if (direccion.Predeterminada)
        {
            foreach(var item in existentes)
                item.Predeterminada = false;
        }

        _context.Direcciones.Add(direccion);
        _context.SaveChanges();
        return direccion;
    }

    public bool Actualizar(int usuarioId, int id, Direccion datos)
    {
        var existente = _context.Direcciones  
            .FirstOrDefault(d => d.Id == id && d.UsuarioId == usuarioId);

        if(existente == null)
            return false;
        
        existente.Calle = datos.Calle;
        existente.NumeroExterior = datos.NumeroExterior;
        existente.NumeroInterior = datos.NumeroInterior;
        existente.Colonia = datos.Colonia;
        existente.Ciudad = datos.Ciudad;
        existente.Estado = datos.Estado;
        existente.CodigoPostal = datos.CodigoPostal;
        existente.Referencias = datos.Referencias;

        if(datos.Predeterminada)
        {
            var otras = _context.Direcciones
                .Where(d => d.UsuarioId == usuarioId && d.Id != id && d.Predeterminada)
                .ToList();
            
            foreach(var item in otras)
                item.Predeterminada = false;

            existente.Predeterminada = true;
        }
        else if(existente.Predeterminada)
        {
            //Si intenta desmarcar la predeterminada, pasa el rol a la mas reciente (o la mantiene si es la unica)
            var reemplazo = _context.Direcciones   
                .Where(d => d.UsuarioId == usuarioId && d.Id != id)
                .OrderByDescending(D => D.Id)
                .FirstOrDefault();

            if(reemplazo != null)
            {
                existente.Predeterminada = false;
                reemplazo.Predeterminada = true;
            }
        }

        _context.SaveChanges();
        return true;
    }

    public bool Eliminar(int usuarioId, int id)
    {
        var existente = _context.Direcciones
            .FirstOrDefault(d => d.Id == id && d.UsuarioId == usuarioId);

        if(existente == null)
            return false;

        var eraPredeterminada = existente.Predeterminada;
        _context.Direcciones.Remove(existente);

        if (eraPredeterminada)
        {
            var reemplazo = _context.Direcciones
                .Where(d => d.UsuarioId == usuarioId && d.Id != id)
                .OrderByDescending(d => d.Id)
                .FirstOrDefault();

            if(reemplazo != null)
                reemplazo.Predeterminada = true;
        }

        _context.SaveChanges();
        return true;
    }
}