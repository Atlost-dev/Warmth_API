# Warmth API

API REST del e-commerce **Warmth**, una tienda de audio Hi-Fi. Es el backend del frontend en React ([Warmth_E-commerce](https://github.com/Atlost-dev/Warmth_E-commerce)) y corresponde al proyecto final de _Desarrollo de Servicios Web_.

La API guarda todo en PostgreSQL y es la que valida las reglas de negocio: catálogo de productos y categorías, cuentas de usuario con JWT, direcciones, carrito, pedidos y un panel de administrador.

## Tecnologías

- ASP.NET Core Web API (.NET 10) con controladores
- PostgreSQL 18 con Entity Framework Core (Npgsql)
- Autenticación JWT con roles `Cliente` y `Administrador`
- Swagger UI para probar los endpoints en desarrollo
- Despliegue en Railway

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- PostgreSQL 18 corriendo en tu equipo
- La herramienta de migraciones (una sola vez por equipo):

```bash
dotnet tool install --global dotnet-ef --version '10.0.*'
```

## Puesta en marcha

1. Clona el repositorio y entra a la carpeta:

```bash
git clone https://github.com/Atlost-dev/Warmth_API.git
```

```bash
cd Warmth_API
```

2. Descarga los paquetes NuGet (ya están en `Warmth_API.csproj`, no hay que instalarlos uno por uno):

```bash
dotnet restore
```

3. Crea una base de datos vacía llamada `warmth` en Postgres.

4. Guarda tus secretos con _user-secrets_. Se quedan en tu equipo y nunca se suben a GitHub. Cambia los `...` por tus datos:

```bash
dotnet user-secrets set "ConnectionStrings:PostgreSqlConnection" "Host=localhost;Port=5432;Database=warmth;Username=postgres;Password=..."
```

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 32)"
```

```bash
dotnet user-secrets set "Admin:Email" "..."
```

```bash
dotnet user-secrets set "Admin:Password" "..."
```

5. Crea las tablas aplicando las migraciones:

```bash
dotnet ef database update
```

6. Arranca la API:

```bash
dotnet run
```

La API queda en `http://localhost:5131` y Swagger en `http://localhost:5131/swagger`. Todas las rutas llevan el prefijo `/api`.

## Estructura

La petición pasa por **Controller → Service → Repository → DbContext**:

| Carpeta | Qué contiene |
| :--- | :--- |
| `Controllers/` | Reciben la petición HTTP y responden con el código adecuado |
| `Services/` | Reglas de negocio y validaciones |
| `Repositories/` | Consultas a la base de datos con EF Core |
| `Data/` | El `DbContext` y la configuración de las tablas |
| `Models/` | Las 8 entidades que se convierten en tablas |
| `DTOs/` | Objetos de entrada y salida de los endpoints |
| `Docs/` | Guía de desarrollo, guía de seguridad y requisitos del proyecto |

## Cómo trabajamos

- Cada tarea va en su propia rama y entra a `main` con un Pull Request.
- Antes del PR, prueba tus endpoints en Swagger y agrega sus peticiones a `Warmth_API.http`.
- Si cambias un modelo, crea una migración nueva (`dotnet ef migrations add NombreDelCambio`) y súbela junto con tu cambio.
- Nunca subas contraseñas ni claves a `appsettings.json`: van en _user-secrets_.

## Documentación

- [Guía de desarrollo](Docs/Guia_de_desarrollo_API.md): modelos, endpoints, reglas de negocio y plan de trabajo
- [Seguridad](Docs/Seguridad_API.md): lo que hay que cuidar antes de publicar
