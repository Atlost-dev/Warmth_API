using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Warmth_API.Data;
using Warmth_API.Models;
using Warmth_API.Repositories;
using Warmth_API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddRouting(options => options.LowercaseUrls = true); // Swagger muestra /api/productos

builder.Services.AddDbContext<PostgresDbContext>(options =>
  options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSqlConnection")));

builder.Services.AddScoped<IUsuarioRepository, UsuarioPostgresRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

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

var app = builder.Build();

// Swagger solo en desarrollo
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

app.MapControllers();

app.Run();
