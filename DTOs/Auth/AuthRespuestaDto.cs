using System.Text.Json.Serialization;

namespace Warmth_API.DTOs.Auth;

// Nombres estándar de OAuth; sin JsonPropertyName saldrían en camelCase (accessToken) y el frontend lee access_token
public class AuthRespuestaDto
{
  [JsonPropertyName("access_token")] public string AccessToken {get; set;} = string.Empty;
  [JsonPropertyName("token_type")] public string TokenType {get; set;} = "Bearer";
  [JsonPropertyName("expires_in")] public int ExpiresIn {get; set;} // Segundos
  public UsuarioDto Usuario {get; set;} = new();
}
