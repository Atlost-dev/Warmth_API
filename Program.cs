using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Warmth_API.Data;
using Warmth_API.Models;
using Warmth_API.Repositories;
using Warmth_API.Services;

var builder = WebApplication.CreateBuilder(args);

// La API solo recibe JSON pequeño (las imágenes son URLs)
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_000_000); // 1 MB

builder.Services
  .AddControllers(options =>
  {
    // Permite que cadenas vacías ("") lleguen a la capa Service (mensajes en español y 401 genérico en login)
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
  })
  .ConfigureApiBehaviorOptions(options =>
  {
    // Unifica cualquier error automático de ModelState ([MaxLength], JSON inválido) en formato { mensaje }
    options.InvalidModelStateResponseFactory = context =>
    {
      var detalle = context.ModelState.Values
        .SelectMany(v => v.Errors)
        .Select(e => e.ErrorMessage)
        .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

      return new BadRequestObjectResult(new
      {
        mensaje = string.IsNullOrWhiteSpace(detalle)
          ? "Los datos enviados no son válidos."
          : detalle
      });
    };
  });
// Esquema Bearer en el documento OpenAPI: agrega el botón "Authorize" de Swagger para mandar el token
builder.Services.AddOpenApi(options =>
{
  options.AddDocumentTransformer((document, context, cancellationToken) =>
  {
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
      Type = SecuritySchemeType.Http,
      Scheme = "bearer",
      BearerFormat = "JWT"
    };
    document.Security ??= [];
    document.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] });
    return Task.CompletedTask;
  });
});
builder.Services.AddRouting(options => options.LowercaseUrls = true); // Swagger muestra /api/productos

builder.Services.AddDbContext<PostgresDbContext>(options =>
  options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSqlConnection")));

builder.Services.AddScoped<IPedidoRepository, PedidoPostgresRepository>();
builder.Services.AddScoped<IPedidoService, PedidoService>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioPostgresRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<ICategoriaRepository, CategoriaPostgresRepository>();
builder.Services.AddScoped<ICategoriaService, CategoriaService>();
builder.Services.AddScoped<IProductoRepository, ProductoPostgresRepository>();
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<IDireccionRepository, DireccionPostgresRepository>();
builder.Services.AddScoped<IDireccionService, DireccionService>();
builder.Services.AddScoped<ICarritoRepository, CarritoPostgresRepository>();
builder.Services.AddScoped<ICarritoService, CarritoService>();

// JWT: se validan emisor, audiencia, expiración y firma
var jwt = builder.Configuration.GetSection("Jwt");
var key = Convert.FromBase64String(jwt["Key"] ?? throw new InvalidOperationException("Falta configurar Jwt:Key"));
// HS256 rechaza llaves de menos de 256 bits al firmar; se valida aquí para que falle al arrancar y no en el primer login
if (key.Length < 32)
  throw new InvalidOperationException("Jwt:Key debe tener al menos 256 bits (32 bytes en Base64)");
builder.Services
  .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options =>
  {
    options.TokenValidationParameters = new TokenValidationParameters
    {
      ValidateIssuer = true,
      ValidIssuer = jwt["Issuer"],
      ValidateAudience = true,
      ValidAudience = jwt["Audience"],
      ValidateLifetime = true,
      ClockSkew = TimeSpan.Zero,
      ValidateIssuerSigningKey = true,
      IssuerSigningKey = new SymmetricSecurityKey(key)
    };
  });
builder.Services.AddAuthorization();

// CORS: solo los orígenes exactos de Cors:Origenes (nunca AllowAnyOrigin)
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
  options.AddPolicy("WarmthFrontend", policy =>
  {
    policy.WithOrigins(origenes)
          .AllowAnyHeader()
          .AllowAnyMethod();
  });
});

// IP real del cliente detrás del proxy de Railway
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
  o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
  // shortcut: confía en cualquier proxy porque en Railway solo se llega a la app a través de su borde; revisar si se cambia de hosting
  o.KnownIPNetworks.Clear();
  o.KnownProxies.Clear();
});

// Límite de peticiones por IP: global 100/min y "login" 5/min (registro y login)
builder.Services.AddRateLimiter(o =>
{
  o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

  static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "desconocida";

  o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
    RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));

  o.AddPolicy("login", c =>
    RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Al arrancar: aplica migraciones pendientes y crea el admin si no existe
using (var scope = app.Services.CreateScope())
{
  var servicios = scope.ServiceProvider;
  servicios.GetRequiredService<PostgresDbContext>().Database.Migrate();
  InicializadorDatos.CrearAdministrador(
    servicios.GetRequiredService<IUsuarioRepository>(),
    servicios.GetRequiredService<IPasswordHasher<Usuario>>(),
    app.Configuration);
}

app.UseForwardedHeaders();

app.Use(async (ctx, next) =>
{
  ctx.Response.Headers.XContentTypeOptions = "nosniff";
  ctx.Response.Headers.XFrameOptions = "DENY";
  ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
  await next();
});

if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();
  app.UseSwaggerUI(options =>
  {
    options.SwaggerEndpoint("/openapi/v1.json", "Warmth API");
  });
}

app.UseHttpsRedirection();
app.UseCors("WarmthFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
