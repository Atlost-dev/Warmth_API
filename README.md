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

3. Crea una base de datos vacía llamada `warmth` en Postgres (cómo hacerlo según tu instalación en [Configurar PostgreSQL](#configurar-postgresql)).

4. Guarda tus secretos con _user-secrets_. Se quedan en tu equipo y nunca se suben a GitHub. La cadena de conexión cambia según cómo instalaste Postgres; copia la tuya de [Configurar PostgreSQL](#configurar-postgresql):

```bash
dotnet user-secrets set "ConnectionStrings:PostgreSqlConnection" "Host=localhost;Port=5432;Database=warmth;Username=...;Password=..."
```

Después guarda la llave del JWT y el administrador inicial: los comandos para Mac, Linux y Windows están en [Secretos en desarrollo](#secretos-en-desarrollo).

5. Arranca la API:

```bash
dotnet run
```

Al arrancar, la API aplica sola las migraciones pendientes (crea las tablas y las 4 categorías) y crea el administrador si todavía no existe. Queda en `http://localhost:5131` y Swagger en `http://localhost:5131/swagger`. Todas las rutas llevan el prefijo `/api`.

## Secretos en desarrollo

Cada integrante crea los suyos en su equipo: tu base es local, así que tu llave y tu administrador solo sirven ahí. Se guardan con _user-secrets_ en tu carpeta de usuario, fuera del repositorio. En producción (Railway) se usan otros valores, nuevos y distintos a los de desarrollo (ver [Seguridad](Docs/Seguridad_API.md), sección 4).

| Secreto | Para qué |
| :--- | :--- |
| `ConnectionStrings:PostgreSqlConnection` | Conexión a tu Postgres ([Configurar PostgreSQL](#configurar-postgresql)) |
| `Jwt:Key` | Llave aleatoria de 256 bits en Base64 con la que se firman los tokens. Sin ella la API no arranca. |
| `Admin:Email` y `Admin:Password` | Cuenta del administrador inicial. La contraseña debe cumplir las mismas reglas que la de un cliente (8 a 64 caracteres, mayúscula, minúscula, número y símbolo). |

### Llave del JWT

**Mac o Linux** (terminal), y también **Git Bash** en Windows (viene con Git for Windows y trae `openssl`):

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 32)"
```

**Windows con PowerShell** (funciona en Windows PowerShell 5.1 y en PowerShell 7, no hay que instalar nada):

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes))
```

No uses `Get-Random` ni `System.Random` para la llave: no son aleatorios de verdad y la llave se podría adivinar. **En CMD no hay forma sencilla; usa PowerShell o Git Bash.**

### Administrador inicial

Igual en todas las terminales. Pon los valores entre **comillas simples**: con comillas dobles, PowerShell y bash interpretan `$` y `!`, y la contraseña se guarda incompleta (`"Warm$th1!"` en PowerShell se guarda como `Warm1!`).

```bash
dotnet user-secrets set "Admin:Email" 'admin@tu-correo.com'
```

```bash
dotnet user-secrets set "Admin:Password" 'Tu-Contraseña1!'
```

Revisa que se guardaron completos con `dotnet user-secrets list`.

> **Solo se usan la primera vez.** Si ya hay un administrador en tu base, la API no vuelve a leer estos valores: cambiar `Admin:Password` después no cambia la contraseña del admin. Para empezar de nuevo, borra ese usuario de la tabla `Usuarios` y reinicia la API.

## Configurar PostgreSQL

### Si vienes de SQL Server

Piezas que cambian a comparación de SQL Server:

| | SQL Server | PostgreSQL (este proyecto) |
| :--- | :--- | :--- |
| Paquete de EF | `Microsoft.EntityFrameworkCore.SqlServer` | `Npgsql.EntityFrameworkCore.PostgreSQL` |
| En `Program.cs` | `options.UseSqlServer(...)` | `options.UseNpgsql(...)` (ya está configurado) |
| Cadena de conexión | `Server=...;Database=...;Trusted_Connection=True` | `Host=localhost;Port=5432;Database=warmth;Username=...;Password=...` |
| Extensión de VS Code para ver tablas | mssql | PostgreSQL |

### Cadena de conexión según tu instalación

El usuario y la contraseña dependen de cómo instalaste Postgres. Usa la fila que te toca:

| Instalación | Usuario | Contraseña | Cadena de conexión |
| :--- | :--- | :--- | :--- |
| **Postgres.app** (Mac) | Tu usuario de la Mac (el que sale con `whoami`) | Ninguna | `Host=localhost;Port=5432;Database=warmth;Username=TU_USUARIO_MAC` |
| **Instalador oficial** (Windows o Mac, trae pgAdmin) | `postgres` | La que pusiste al instalar | `Host=localhost;Port=5432;Database=warmth;Username=postgres;Password=TU_CONTRASEÑA` |

### Crear la base `warmth`

- **Postgres.app:** abre la app, da doble clic en cualquier base para abrir la terminal de `psql` y escribe `CREATE DATABASE warmth;`.
- **Instalador oficial:** en pgAdmin, clic derecho en _Databases → Create → Database_ y ponle `warmth`.
- **Desde VS Code:** conéctate con la extensión de PostgreSQL a la base `postgres` y ejecuta `CREATE DATABASE warmth;`.

No hace falta crear tablas: la API las crea al arrancar, con las 4 categorías iniciales (también puedes hacerlo a mano con `dotnet ef database update`).

### Problemas comunes

| Error | Causa y solución |
| :--- | :--- |
| `Postgres.app failed to verify "trust" authentication` | Postgres.app no pide contraseña, pero la primera vez que un programa se conecta te muestra una ventana para permitirlo. Dale **OK**; si ya no está, ve a Postgres.app → _Settings → App Permissions_. Puede volver a salir la primera vez que corras la API. |
| `password authentication failed for user` | El usuario o la contraseña de tu cadena no coinciden. Revísalos con la tabla de arriba y vuelve a correr `dotnet user-secrets set ...`. |
| `Connection refused` | El servidor de Postgres no está encendido. Abre Postgres.app y dale _Start_, o en Windows inicia el servicio `postgresql`. |
| `database "warmth" does not exist` | Falta crear la base (paso anterior). |
| `NU1202` al instalar paquetes | Instalaste una versión 11.x. Los paquetes de EF Core y JWT van en `10.0.*` (ver la [guía, sección 1](Docs/Guia_de_desarrollo_API.md)). |

Para revisar qué secretos tienes guardados:

```bash
dotnet user-secrets list
```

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
