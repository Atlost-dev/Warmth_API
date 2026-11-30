using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Warmth_API.DTOs.Auth;
using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class AuthService : IAuthService
{
  // Mismas expresiones que Warmth_E-commerce/src/pages/Auth.jsx.
  // \z en lugar de $: en .NET, $ también acepta un "\n" al final; en JavaScript no.
  private const string RegexEmail = @"^[^\s@]+@[^\s@]+\.[^\s@]+\z";
  private const string RegexPermitidos = @"^[\p{L}\p{N}\p{P}\p{S}]+\z";
  private const string RegexMayuscula = @"\p{Lu}";
  private const string RegexMinuscula = @"\p{Ll}";
  private const string RegexNumero = @"\p{N}";
  private const string RegexSimbolo = @"[\p{P}\p{S}]";
  private const string RegexTelefono = @"^[0-9]{10}\z"; // [0-9] y no \d: en .NET \d acepta dígitos de otros alfabetos

  private readonly IUsuarioRepository _repository;
  private readonly IPasswordHasher<Usuario> _hasher;
  private readonly IConfiguration _configuration;

  public AuthService(IUsuarioRepository repository, IPasswordHasher<Usuario> hasher, IConfiguration configuration)
  {
    _repository = repository;
    _hasher = hasher;
    _configuration = configuration;
  }

  public AuthRespuestaDto Registrar(RegistroDto dto)
  {
    var email = NormalizarEmail(dto.Email);
    if (!Regex.IsMatch(email, RegexEmail))
      throw new ArgumentException("El correo no es válido.");

    ValidarDatosPersonales(dto.Nombre, dto.Apellidos, dto.Telefono);
    ValidarPassword(dto.Password, dto.ConfirmarPassword);

    if (_repository.ObtenerPorEmail(email) != null)
      throw new InvalidOperationException("Ya existe una cuenta con ese correo.");

    var usuario = new Usuario
    {
      Nombre = dto.Nombre.Trim(),
      Apellidos = dto.Apellidos.Trim(),
      Email = email,
      Telefono = dto.Telefono.Trim(),
      Rol = ReglasNegocio.RolCliente, // Nunca del cuerpo
      FechaRegistro = DateTime.UtcNow,
      Activo = true
    };
    usuario.PasswordHash = _hasher.HashPassword(usuario, dto.Password); // La contraseña tal cual, sin Trim

    _repository.Agregar(usuario);
    return CrearRespuesta(usuario);
  }

  public AuthRespuestaDto? IniciarSesion(LoginDto dto)
  {
    var usuario = _repository.ObtenerPorEmail(NormalizarEmail(dto.Email));

    // Correo inexistente, cuenta inactiva o contraseña mala dan el mismo null → mismo 401
    if (usuario == null || !usuario.Activo)
      return null;

    var resultado = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Password);
    if (resultado == PasswordVerificationResult.Failed)
      return null;

    // El hash se hizo con parámetros viejos (p. ej. tras actualizar .NET): se guarda uno nuevo
    if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
    {
      usuario.PasswordHash = _hasher.HashPassword(usuario, dto.Password);
      _repository.Actualizar(usuario);
    }

    return CrearRespuesta(usuario);
  }

  public UsuarioDto? ObtenerPerfil(int usuarioId)
  {
    var usuario = _repository.ObtenerPorId(usuarioId);
    return usuario == null ? null : ADto(usuario);
  }

  public UsuarioDto? ActualizarPerfil(int usuarioId, ActualizarPerfilDto dto)
  {
    ValidarDatosPersonales(dto.Nombre, dto.Apellidos, dto.Telefono);

    var usuario = _repository.ObtenerPorId(usuarioId);
    if (usuario == null)
      return null;

    usuario.Nombre = dto.Nombre.Trim();
    usuario.Apellidos = dto.Apellidos.Trim();
    usuario.Telefono = dto.Telefono.Trim();
    _repository.Actualizar(usuario);
    return ADto(usuario);
  }

  private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

  private static void ValidarDatosPersonales(string nombre, string apellidos, string telefono)
  {
    if (string.IsNullOrWhiteSpace(nombre))
      throw new ArgumentException("El nombre es obligatorio.");

    if (string.IsNullOrWhiteSpace(apellidos))
      throw new ArgumentException("Los apellidos son obligatorios.");

    if (!Regex.IsMatch(telefono.Trim(), RegexTelefono))
      throw new ArgumentException("El teléfono debe tener 10 dígitos.");
  }

  private static void ValidarPassword(string password, string confirmarPassword)
  {
    if (password.Length < 8 || password.Length > 64)
      throw new ArgumentException("La contraseña debe tener entre 8 y 64 caracteres.");

    if (!Regex.IsMatch(password, RegexPermitidos))
      throw new ArgumentException("La contraseña no puede tener espacios ni caracteres invisibles.");

    if (!Regex.IsMatch(password, RegexMayuscula) || !Regex.IsMatch(password, RegexMinuscula) ||
        !Regex.IsMatch(password, RegexNumero) || !Regex.IsMatch(password, RegexSimbolo))
      throw new ArgumentException("La contraseña debe tener al menos una mayúscula, una minúscula, un número y un símbolo.");

    if (password != confirmarPassword)
      throw new ArgumentException("Las contraseñas no coinciden.");
  }

  private AuthRespuestaDto CrearRespuesta(Usuario usuario)
  {
    var minutos = int.Parse(_configuration["Jwt:ExpirationMinutes"] ?? "120");
    return new AuthRespuestaDto
    {
      AccessToken = GenerarToken(usuario, minutos),
      ExpiresIn = minutos * 60,
      Usuario = ADto(usuario)
    };
  }
  
  private string GenerarToken(Usuario usuario, int minutos)
  {
    var jwt = _configuration.GetSection("Jwt");
    var key = Convert.FromBase64String(jwt["Key"] ?? throw new InvalidOperationException("No se configuró Jwt:Key"));

    var claims = new[]
    {
      new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
      new Claim(ClaimTypes.Role, usuario.Rol)
    };

    var credentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
      issuer: jwt["Issuer"],
      audience: jwt["Audience"],
      claims: claims,
      expires: DateTime.UtcNow.AddMinutes(minutos),
      signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
  }

  private static UsuarioDto ADto(Usuario usuario) => new()
  {
    Id = usuario.Id,
    Nombre = usuario.Nombre,
    Apellidos = usuario.Apellidos,
    Email = usuario.Email,
    Telefono = usuario.Telefono,
    Rol = usuario.Rol
  };
}
