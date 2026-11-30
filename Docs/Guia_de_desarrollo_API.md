# Guía de Desarrollo de la API — Warmth, E-commerce de Audio Hi-Fi

> **Documento temporal de planeación.** Define la estructura, los modelos, los endpoints y las reglas de negocio de la API REST antes de comenzar a programar. Se irá ajustando conforme se tomen decisiones; las que siguen abiertas están en la sección 12.

Esta API corresponde a la materia de _Desarrollo de Servicios Web_ y es el backend del frontend descrito en `Warmth_E-commerce/Docs/Guia_de_desarrollo_frontend_tienda_audio_hi_fi.md`.

**Documento rector:** _Proyecto Final – E-commerce Full Stack_ (PDF del docente). De ahí salen las **8 entidades mínimas**, los **endpoints mínimos** (se pueden agregar, no quitar) y las reglas de negocio. **Nombres de campo:** el frontend renombró algunos campos del PDF para simplificar su código; la API usa **los nombres del frontend**, porque el JSON debe coincidir con lo que lee React. Son los mismos datos con otro nombre (equivalencias en la sección 3.9). Lo que esta guía agrega por encima del mínimo se marca como _(extra)_. La estructura es **Controller → Service → Repository → DbContext**, con JWT, CORS, Swagger y Entity Framework Core.

> **Regla de oro (compartida con el frontend):** toda la información que muestra o modifica la tienda sale de esta API y se guarda en PostgreSQL. La API es la que valida y aplica las reglas de negocio; las validaciones del frontend solo guían al usuario.

---

## 1. Stack Tecnológico

| Elemento | Elección |
| :--- | :--- |
| Framework | **ASP.NET Core Web API (.NET 10)** con controladores (`[ApiController]`). |
| Base de datos | **PostgreSQL 18** mediante **Entity Framework Core** (`Npgsql.EntityFrameworkCore.PostgreSQL`). Solo Postgres, sin otros proveedores ni repositorios en archivos JSON. |
| Migraciones | `dotnet ef` (`Microsoft.EntityFrameworkCore.Design`). |
| Autenticación | **JWT Bearer** (`Microsoft.AspNetCore.Authentication.JwtBearer`), con roles `Cliente` y `Administrador`. |
| Contraseñas | `PasswordHasher<Usuario>` de ASP.NET Core (ya viene en el framework, no agrega paquetes). |
| Documentación | OpenAPI + **Swagger UI** (`Swashbuckle.AspNetCore.SwaggerUI`) en desarrollo. |
| Límite de intentos | Rate limiter integrado de ASP.NET Core (`AddRateLimiter`) en `POST /auth/login`. |
| Despliegue | **Railway** (API + PostgreSQL en el mismo proyecto). Ver sección 10. |

### Paquetes NuGet

```bash
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version '10.0.*'
dotnet add package Microsoft.EntityFrameworkCore.Design --version '10.0.*'
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version '10.0.*'
dotnet add package Swashbuckle.AspNetCore.SwaggerUI
```

> **Importante:** los tres primeros paquetes deben ir en la versión `10.0.*`. Sin `--version`, NuGet instala la 11.x, que solo admite .NET 11, y falla con el error `NU1202`. Swashbuckle no depende de la versión del framework, por eso no lleva `--version`.

---

## 2. Arquitectura y Estructura de Carpetas

- **Controllers:** reciben la petición HTTP, leen el usuario del token, llaman al servicio y traducen el resultado a códigos HTTP. No contienen reglas de negocio ni consultas.
- **Services:** reglas de negocio y validaciones (lanzan `ArgumentException` / `InvalidOperationException`).
- **Repositories:** acceso a datos con EF Core. Una interfaz por entidad y una implementación Postgres.
- **Data:** el `DbContext` y la configuración de las tablas.
- **Models:** entidades que se convierten en tablas.
- **DTOs:** objetos de entrada/salida cuando el modelo no se puede exponer tal cual (sección 4).

```text
Warmth_API/
├── Controllers/
│   ├── AuthController.cs           # /api/auth
│   ├── CategoriasController.cs     # /api/categorias
│   ├── ProductosController.cs      # /api/productos
│   ├── DireccionesController.cs    # /api/direcciones
│   ├── CarritoController.cs        # /api/carrito
│   ├── PedidosController.cs        # /api/pedidos
│   └── AdminController.cs          # /api/admin
├── Data/
│   ├── PostgresDbContext.cs        # DbSets, índices, precisión de decimales, datos semilla
│   └── InicializadorDatos.cs       # Crea el usuario Administrador al arrancar si no existe
├── Docs/
│   ├── Guia_de_desarrollo_API.md    # Este documento
│   ├── Proyecto Final — E-commerce Full Stack.pdf # Documento que establece los requisitos del proyecto
│   └── Seguridad_API.md             # Elementos de seguridad que deben tenerse en cuenta para el desarrollo del proyecto
├── DTOs/
│   ├── Auth/                       # LoginDto, RegistroDto, ActualizarPerfilDto, UsuarioDto, AuthRespuestaDto
│   ├── Carrito/                    # AgregarItemDto, ActualizarCantidadDto, CarritoDto, DetalleCarritoDto
│   ├── Pedidos/                    # CrearPedidoDto, PedidoDto, DetallePedidoDto, ActualizarEstadoDto
│   └── Admin/                      # ResumenDto, ProductoStockBajoDto
├── Models/
│   ├── Usuario.cs
│   ├── Categoria.cs
│   ├── Producto.cs
│   ├── Direccion.cs
│   ├── Carrito.cs
│   ├── DetalleCarrito.cs
│   ├── Pedido.cs
│   └── DetallePedido.cs
├── Repositories/
│   ├── IUsuarioRepository.cs        + UsuarioPostgresRepository.cs
│   ├── ICategoriaRepository.cs      + CategoriaPostgresRepository.cs
│   ├── IProductoRepository.cs       + ProductoPostgresRepository.cs
│   ├── IDireccionRepository.cs      + DireccionPostgresRepository.cs
│   ├── ICarritoRepository.cs        + CarritoPostgresRepository.cs
│   └── IPedidoRepository.cs         + PedidoPostgresRepository.cs
├── Services/
│   ├── ReglasNegocio.cs             # Constantes: envío, stock bajo, estados, métodos de pago, roles
│   ├── IAuthService.cs              + AuthService.cs        # Registro, login, JWT, perfil
│   ├── ICategoriaService.cs         + CategoriaService.cs
│   ├── IProductoService.cs          + ProductoService.cs
│   ├── IDireccionService.cs         + DireccionService.cs
│   ├── ICarritoService.cs           + CarritoService.cs
│   └── IPedidoService.cs            + PedidoService.cs      # Checkout, cancelación, estados, resumen
├── Migrations/                      # Generadas por dotnet ef (no se editan a mano)
├── Properties/launchSettings.json
├── appsettings.json                 # Sin secretos (ver sección 9)
├── appsettings.Development.json
├── Program.cs
├── Warmth_API.csproj
└── Warmth_API.http                  # Peticiones de prueba para cada endpoint
```

### Convenciones

- **Nombres en español**, como el frontend: `ObtenerTodos`, `Agregar`, `Actualizar`, `Eliminar`.
- **Repositorios:** `{Entidad}PostgresRepository`, implementando `I{Entidad}Repository`. Se registran en `Program.cs` con `AddScoped`.
- **Rutas:** `[Route("api/[controller]")]` y `builder.Services.AddRouting(o => o.LowercaseUrls = true)` para que Swagger muestre `/api/productos`. La `VITE_API_URL` del frontend termina en `/api`.
- **JSON en camelCase:** es el formato por defecto de ASP.NET Core y coincide con las propiedades que lee React (`imagenUrl`, `categoriaId`, `precioUnitario`…).
- **Respuesta de error única:** `{ "mensaje": "..." }` en todos los controladores.
- **Propiedades de navegación** (`Producto.Categoria`, `Pedido.Detalles`…) llevan `[JsonIgnore]` cuando el modelo se devuelve directamente, para evitar ciclos al serializar.
- **Fechas en UTC:** siempre `DateTime.UtcNow`. Npgsql guarda `timestamp with time zone` y rechaza fechas que no sean UTC.
- **Sin borrado físico** de productos, categorías ni usuarios: se desactivan (`Activo = false`). Los pedidos nunca se borran.

---

## 3. Modelos (Tablas)

Diagrama de relaciones:

```text
Usuario 1 ──< Direccion
Usuario 1 ──── 1 Carrito 1 ──< DetalleCarrito >── 1 Producto
Usuario 1 ──< Pedido 1 ──< DetallePedido >── 1 Producto
Direccion 1 ──< Pedido
Categoria 1 ──< Producto
```

Son las 8 entidades del PDF, con sus atributos mínimos y los mismos nombres (en C# en PascalCase; en el JSON salen en camelCase y coinciden con el PDF). El tipo de la columna es el que genera Npgsql a partir del tipo de C#. Las restricciones se configuran en `OnModelCreating` o con atributos (`[MaxLength]`, `[Precision]`).

### 3.1 `Usuario`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `Nombre` | `string` | `varchar(100)` | Obligatorio. |
| `Apellidos` | `string` | `varchar(100)` | Obligatorio. |
| `Email` | `string` | `varchar(150)` | Obligatorio, **único**. Se guarda en minúsculas y sin espacios. No se puede cambiar. |
| `Telefono` | `string` | `varchar(10)` | Obligatorio, 10 dígitos. |
| `PasswordHash` | `string` | `text` | Hash de `PasswordHasher`. **Nunca** sale en una respuesta. |
| `Rol` | `string` | `varchar(20)` | `Cliente` (por defecto al registrarse) o `Administrador`. |
| `FechaRegistro` | `DateTime` | `timestamptz` | La asigna la API. |
| `Activo` | `bool` | `boolean`, defecto `true` | Un usuario inactivo no puede iniciar sesión (401 con el mismo mensaje genérico). |

### 3.2 `Categoria`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `Nombre` | `string` | `varchar(100)` | Obligatorio, **único**. |
| `Descripcion` | `string?` | `varchar(300)` | Opcional. Texto breve de la categoría. |
| `Activo` | `bool` | `boolean`, defecto `true` | El admin desactiva en lugar de borrar. (El PDF lo llama `activa`; el frontend usa `activo`.) |

Datos semilla (`HasData`): **Audífonos In-Ear**, **Audífonos Tipo Diadema**, **DACs**, **DAPs** (Id 1 a 4).

### 3.3 `Producto`

Campos del PDF más `Destacado` _(extra)_, que usa la portada del frontend:

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `Nombre` | `string` | `varchar(150)` | Obligatorio. |
| `Descripcion` | `string` | `text` | Obligatorio. Incluye las especificaciones Hi-Fi. |
| `Precio` | `decimal` | `numeric(10,2)` | Obligatorio, `> 0`. |
| `Stock` | `int` | `integer` | Obligatorio, `>= 0`. |
| `ImagenUrl` | `string` | `varchar(500)` | Obligatorio, URL `http`/`https` válida. |
| `CategoriaId` | `int` | `integer` FK → `Categorias` | Obligatorio; la categoría debe existir. |
| `Activo` | `bool` | `boolean`, defecto `true` | Solo los activos salen en el catálogo público. |
| `Destacado` | `bool` | `boolean`, defecto `false` | _(extra)_ Producto de la portada. |
| `FechaCreacion` | `DateTime` | `timestamptz` | La asigna la API. (El PDF la llama `fechaAlta`.) |
| `Categoria` | `Categoria?` | — | Navegación (`[JsonIgnore]`). |

### 3.4 `Direccion`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `UsuarioId` | `int` | `integer` FK → `Usuarios` | Lo toma la API del token, nunca del cuerpo (`[JsonIgnore]`). |
| `Calle` | `string` | `varchar(150)` | Obligatorio. |
| `NumeroExterior` | `string` | `varchar(20)` | Obligatorio (texto: admite `"S/N"` o `"12-B"`). |
| `NumeroInterior` | `string?` | `varchar(20)` | Opcional. |
| `Colonia` | `string` | `varchar(100)` | Obligatorio. |
| `Ciudad` | `string` | `varchar(100)` | Obligatorio. |
| `Estado` | `string` | `varchar(100)` | Obligatorio. |
| `CodigoPostal` | `string` | `varchar(5)` | Obligatorio, 5 dígitos. |
| `Referencias` | `string?` | `varchar(250)` | Opcional. |
| `Predeterminada` | `bool` | `boolean` | Solo una por usuario. |

### 3.5 `Carrito`

Un carrito por usuario. Se crea vacío al registrarse (o la primera vez que se usa) y nunca se borra, así que se conserva aunque se cierre sesión.

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `UsuarioId` | `int` | `integer` FK → `Usuarios`, **único** | Un solo carrito por usuario. |
| `FechaActualizacion` | `DateTime` | `timestamptz` | Se actualiza en cada alta, cambio o baja de un renglón. |
| `Detalles` | `List<DetalleCarrito>` | — | Navegación. |

### 3.6 `DetalleCarrito`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria (es el `{id}` de `/carrito/items/{id}`). |
| `CarritoId` | `int` | `integer` FK → `Carritos` | En cascada con el carrito. |
| `ProductoId` | `int` | `integer` FK → `Productos` | |
| `Cantidad` | `int` | `integer` | `>= 1` y `<=` stock del producto. |

Índice **único** `(CarritoId, ProductoId)`: agregar un producto que ya está en el carrito suma la cantidad en lugar de crear otro renglón.

### 3.7 `Pedido`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `Folio` | `string` | `varchar(20)`, **único** | `W-` + `Id` a 6 dígitos (`W-000042`). Se asigna dentro de la transacción del checkout, justo después de obtener el `Id`. |
| `UsuarioId` | `int` | `integer` FK → `Usuarios` | Del token. |
| `DireccionId` | `int?` | `integer` FK → `Direcciones`, `OnDelete(SetNull)` | La dirección elegida. Queda en `null` si el cliente la borra después. |
| `FechaCreacion` | `DateTime` | `timestamptz` | La asigna la API. (El PDF la llama `fecha`; `MisPedidosTab` lee `fechaCreacion`.) |
| `Estado` | `string` | `varchar(20)` | `Pendiente`, `Pagado`, `Enviado`, `Entregado`, `Cancelado`. Inicia en `Pendiente`. |
| `MetodoPago` | `string` | `varchar(30)` | `Tarjeta`, `Transferencia` o `Pago contra entrega` (simulado). |
| `DireccionEnvio` | `string` | `text` | _(extra)_ **Copia** en texto de la dirección al confirmar. Si el cliente edita o borra la dirección, el pedido sigue mostrando a dónde se envió. |
| `Subtotal` | `decimal` | `numeric(10,2)` | Suma de los detalles. |
| `CostoEnvio` | `decimal` | `numeric(10,2)` | `99` o `0` (sección 5). |
| `Total` | `decimal` | `numeric(10,2)` | `Subtotal + CostoEnvio`. |
| `Detalles` | `List<DetallePedido>` | — | Navegación. |

### 3.8 `DetallePedido`

| Propiedad | Tipo C# | Columna Postgres | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `integer` identidad | Llave primaria. |
| `PedidoId` | `int` | `integer` FK → `Pedidos` | Se borra en cascada con el pedido (aunque los pedidos no se borran). |
| `ProductoId` | `int` | `integer` FK → `Productos` | `OnDelete(Restrict)`: los productos con ventas no se borran. |
| `Cantidad` | `int` | `integer` | `>= 1`. |
| `PrecioUnitario` | `decimal` | `numeric(10,2)` | **Precio congelado** al momento de la compra. Cambiar `Producto.Precio` no altera pedidos anteriores. |
| `Subtotal` | `decimal` | `numeric(10,2)` | `Cantidad × PrecioUnitario`, se guarda al crear el pedido. |

### 3.9 Equivalencias de nombres (PDF → API / frontend)

Solo cambian los nombres; el dato es el mismo. Todo lo que no aparece aquí se llama igual en los tres lados.

| Entidad | PDF | API y frontend | Motivo |
| :--- | :--- | :--- | :--- |
| Categoria | `activa` | `activo` | Mismo nombre que en Producto; `CategoriaForm` ya usa `activo`. |
| Producto | `fechaAlta` | `fechaCreacion` | Nombre de la guía del frontend. |
| Pedido | `fecha` | `fechaCreacion` | Lo lee `MisPedidosTab` (rama `mi-cuenta`). |
| Carrito (JSON) | `DetalleCarrito[]` | `items` | Coincide con la ruta `/carrito/items`. Las tablas sí se llaman `Carritos` y `DetallesCarrito`. |
| Pedido (JSON) | `DetallePedido[]` | `items` | Lo lee `MisPedidosTab` (`pedidoDetalle.items`). La tabla sí se llama `DetallesPedido`. |

Extras de la API que no están en el PDF: `Producto.destacado`, `Pedido.direccionEnvio` y `PedidoDto.cliente` (los usa el frontend), y los endpoints marcados _(extra)_.

---

## 4. DTOs

Regla: **los modelos se usan directamente cuando se pueden exponer tal cual**; se usa un DTO cuando el modelo tiene datos que no deben salir (hash de contraseña), campos que el cliente no debe mandar (rol, precio, total) o cuando la respuesta junta varias tablas.

| Recurso | Entrada | Salida |
| :--- | :--- | :--- |
| Categorías | `Categoria` (modelo) | `Categoria` (modelo) |
| Productos | `Producto` (modelo) | `Producto` (modelo) |
| Direcciones | `Direccion` (modelo; la API ignora `UsuarioId` del cuerpo) | `Direccion` (modelo) |
| Auth | `RegistroDto`, `LoginDto`, `ActualizarPerfilDto` | `AuthRespuestaDto`, `UsuarioDto` |
| Carrito | `AgregarItemDto`, `ActualizarCantidadDto` | `CarritoDto` (junta `Carrito`, `DetalleCarrito` y `Producto`) |
| Pedidos | `CrearPedidoDto`, `ActualizarEstadoDto` | `PedidoDto` |
| Admin | — | `ResumenDto` |

### Contenido de cada DTO

```text
RegistroDto           { nombre, apellidos, email, telefono, password, confirmarPassword }
LoginDto              { email, password }
ActualizarPerfilDto   { nombre, apellidos, telefono }
UsuarioDto            { id, nombre, apellidos, email, telefono, rol }
AuthRespuestaDto      { access_token, token_type: "Bearer", expires_in, usuario: UsuarioDto }

AgregarItemDto        { productoId, cantidad }
ActualizarCantidadDto { cantidad }
DetalleCarritoDto     { id, productoId, nombre, imagenUrl, precio, stock, activo, cantidad, subtotal }
CarritoDto            { id, fechaActualizacion, items: DetalleCarritoDto[], cantidadArticulos, subtotal, costoEnvio, total }

CrearPedidoDto        { direccionId, metodoPago }
ActualizarEstadoDto   { estado }
DetallePedidoDto      { productoId, nombre, imagenUrl, cantidad, precioUnitario, subtotal }
PedidoDto             { id, folio, usuarioId, direccionId, fechaCreacion, estado, metodoPago, direccionEnvio,
                        subtotal, costoEnvio, total, cliente, items: DetallePedidoDto[] }

ProductoStockBajoDto  { id, nombre, categoria, stock }
ResumenDto            { totalPedidos, ventasTotales, productosStockBajo: ProductoStockBajoDto[] }
```

- `AuthRespuestaDto` usa los nombres estándar de OAuth (`access_token`, `token_type`, `expires_in`) y agrega `usuario` con el `rol`, que es lo que el frontend guarda en `AuthContext`.
- `PedidoDto.cliente` es `"Nombre Apellidos"`; lo usa la tabla de pedidos del admin (`pedido.cliente`).
- `DetalleCarritoDto.id` es el `Id` del `DetalleCarrito` (el `{id}` de `/carrito/items/{id}`). `precio` es el precio **actual** del producto; el precio se congela hasta crear el pedido.

---

## 5. Reglas de Negocio

Las constantes viven en `Services/ReglasNegocio.cs`, compartidas entre servicios:

```csharp
public static class ReglasNegocio
{
  public const decimal CostoEnvio = 99m;
  public const decimal UmbralEnvioGratis = 999m;
  public const int StockBajo = 5;

  public const string RolCliente = "Cliente";
  public const string RolAdministrador = "Administrador";

  public static readonly string[] EstadosPedido = ["Pendiente", "Pagado", "Enviado", "Entregado", "Cancelado"];
  public static readonly string[] MetodosPago = ["Tarjeta", "Transferencia", "Pago contra entrega"];
}
```

### Envío
- `Subtotal < 999` → `CostoEnvio = 99`. `Subtotal >= 999` → `CostoEnvio = 0`. Se calcula **en la API**, en el carrito y al crear el pedido; el frontend solo lo muestra.

### Catálogo
- `GET /productos` público devuelve solo productos `Activo = true` cuya categoría también tenga `Activo = true`.
- Un producto inactivo o con `Stock = 0` no se puede agregar al carrito.
- `DELETE /productos/{id}` y `DELETE /categorias/{id}` **desactivan** (`activo = false`); se reactivan con `PUT` enviando `activo: true`.
- No se puede desactivar una categoría que tenga productos activos (409), para no dejar productos huérfanos en el catálogo.

### Carrito
- La cantidad de un renglón va de 1 al stock disponible. Agregar un producto existente suma cantidades sin pasar del stock (400 si se pasa).
- Al leer el carrito, los productos que se desactivaron siguen apareciendo para que el cliente los quite, pero el checkout los rechaza.

### Checkout (`POST /pedidos`)
Todo en **una transacción** (`_context.Database.BeginTransaction()` en el repositorio):
1. El carrito no puede estar vacío (400).
2. La dirección debe existir y ser del usuario (400). `MetodoPago` debe ser uno de los tres válidos (400).
3. Cada producto debe estar activo y tener stock suficiente (409 con el nombre del producto que falló).
4. Se crea el `Pedido` en `Pendiente` con `DireccionId`, los `DetallePedido` (con `PrecioUnitario` y `Subtotal` congelados) y la copia en `DireccionEnvio`. Tras el primer `SaveChanges` se asigna el `Folio`.
5. Se descuenta el stock con una actualización condicionada (`ExecuteUpdate` donde `Stock >= cantidad`); si no se afecta ningún renglón, otro cliente compró antes → se revierte todo (409).
6. Se borran los `DetalleCarrito` (el `Carrito` se queda, vacío, con `FechaActualizacion` nueva) y se confirma la transacción. Responde `201` con el `PedidoDto`.

### Estados del pedido

```text
Pendiente ──> Pagado ──> Enviado ──> Entregado
    │            │
    └────────────┴──> Cancelado
```

- **Cliente:** solo puede cancelar sus pedidos en `Pendiente` (`PUT /pedidos/{id}/cancelar`).
- **Administrador:** avanza un paso a la vez (`Pendiente → Pagado → Enviado → Entregado`) o cancela desde `Pendiente` o `Pagado`. `Entregado` y `Cancelado` son finales. Cualquier otra transición → 400.
- **Al cancelar** se devuelve el stock de cada detalle (en la misma transacción).

### Resumen del administrador
- `totalPedidos`: todos los pedidos. `ventasTotales`: suma de `Total` de los pedidos **no cancelados**. `productosStockBajo`: productos activos con `Stock <= 5`, ordenados de menor a mayor stock.

### Usuarios y contraseñas
- **Reglas de contraseña idénticas al frontend** (sección 7 de su guía), validadas en `AuthService` con las mismas expresiones (.NET las soporta tal cual):
  - Caracteres y longitud: `^[\p{L}\p{N}\p{P}\p{S}]{8,64}$`
  - Al menos una mayúscula `\p{Lu}`, una minúscula `\p{Ll}`, un número `\p{N}` y un símbolo `[\p{P}\p{S}]`.
  - `confirmarPassword == password`. La contraseña **nunca** se recorta ni se transforma.
- El correo se normaliza (`Trim().ToLowerInvariant()`) antes de guardar y de comparar; si ya existe → 409.
- El registro siempre crea `Rol = "Cliente"`, `Activo = true` y su `Carrito` vacío; el rol no viene del cuerpo.
- El login responde 401 con el mismo mensaje (`"Correo o contraseña incorrectos"`) si el correo no existe o la contraseña no coincide, para no revelar qué correos están registrados.
- **Límite de intentos:** 5 intentos de login por minuto por IP (`AddRateLimiter` + `[EnableRateLimiting("login")]`), responde 429.
- **Administrador inicial:** `InicializadorDatos` lo crea al arrancar si no existe ningún `Administrador`, con `Admin:Email` y `Admin:Password` de la configuración (secretos, sección 9). No se puede registrar un admin desde la API.

---

## 6. Autenticación y Autorización (JWT)

Configuración en `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` (en Base64) y `Jwt:ExpirationMinutes`, con `ClockSkew = TimeSpan.Zero` (validación completa en [Seguridad_API.md](Seguridad_API.md), sección 1.3). Además:

- El token se genera en `AuthService` (no en el controlador) y lleva estos _claims_:
  - `ClaimTypes.NameIdentifier` → `Usuario.Id`
  - `ClaimTypes.Role` → `Usuario.Rol`
- Los controladores obtienen el usuario con `int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)` y lo pasan al servicio; **ningún endpoint recibe el `usuarioId` por el cuerpo o la URL**. Un cliente solo ve y modifica sus propias direcciones, carrito y pedidos (si pide un recurso ajeno, 404).
- Atributos:
  - `[AllowAnonymous]`: registro, login, `GET` de categorías y productos.
  - `[Authorize]`: perfil, direcciones, carrito, pedidos.
  - `[Authorize(Roles = "Administrador")]`: escrituras de categorías y productos, y todo `AdminController`.
- Expiración: **120 minutos** (con menos, como 30 minutos, el cliente tendría que volver a iniciar sesión a media compra). El frontend ya limpia la sesión y redirige a `/auth` cuando recibe 401.

---

## 7. Endpoints

Todas las rutas llevan el prefijo `/api`. Códigos: `200 OK`, `201 Created`, `204 No Content`, `400` validación, `401` sin token o token inválido, `403` rol insuficiente, `404` no existe (o no es del usuario), `409` conflicto (correo repetido, sin stock, transición inválida por concurrencia), `429` demasiados intentos.

### Auth — `AuthController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| POST | `/auth/registro` | Público | `RegistroDto` | `201` `AuthRespuestaDto` (queda con sesión iniciada) · `400` · `409` correo repetido |
| POST | `/auth/login` | Público | `LoginDto` | `200` `AuthRespuestaDto` · `401` · `429` |
| GET | `/auth/perfil` | Token | — | `200` `UsuarioDto` |
| PUT | `/auth/perfil` | Token | `ActualizarPerfilDto` | `200` `UsuarioDto` · `400` |

### Categorías — `CategoriasController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/categorias` | Público | — | `200` categorías **activas** |
| POST | `/categorias` | Admin | `Categoria` | `201` · `400` · `409` nombre repetido |
| PUT | `/categorias/{id}` | Admin | `Categoria` (incluye `activo`) | `204` · `400` · `404` · `409` |
| DELETE | `/categorias/{id}` | Admin | — | `204` (desactiva) · `404` · `409` tiene productos activos |

### Productos — `ProductosController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/productos?categoriaId=&buscar=` | Público | — | `200` productos activos (filtros opcionales; `buscar` compara el nombre sin distinguir mayúsculas con `EF.Functions.ILike`) |
| GET | `/productos/{id}` | Público | — | `200` · `404` (también si está inactivo) |
| POST | `/productos` | Admin | `Producto` | `201` · `400` |
| PUT | `/productos/{id}` | Admin | `Producto` (incluye `activo` y `destacado`) | `204` · `400` · `404` |
| DELETE | `/productos/{id}` | Admin | — | `204` (desactiva) · `404` |

### Direcciones — `DireccionesController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/direcciones` | Token | — | `200` direcciones del usuario (la predeterminada primero) |
| POST | `/direcciones` | Token | `Direccion` | `201` · `400` |
| PUT | `/direcciones/{id}` | Token | `Direccion` | `204` · `400` · `404` |
| DELETE | `/direcciones/{id}` | Token | — | `204` · `404` |

Reglas: la primera dirección se vuelve predeterminada; marcar una como `predeterminada` desmarca las demás; si se borra la predeterminada, la más reciente toma su lugar. Las direcciones sí se borran físicamente: los pedidos que la usaban quedan con `direccionId = null` y conservan su copia en `direccionEnvio`.

### Carrito — `CarritoController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/carrito` | Token | — | `200` `CarritoDto` (vacío si no hay renglones) |
| POST | `/carrito/items` | Token | `AgregarItemDto` | `200` `CarritoDto` · `400` sin stock / inactivo · `404` producto |
| PUT | `/carrito/items/{id}` | Token | `ActualizarCantidadDto` | `200` `CarritoDto` · `400` · `404` |
| DELETE | `/carrito/items/{id}` | Token | — | `200` `CarritoDto` · `404` |

`{id}` es el `Id` del `DetalleCarrito`. Las escrituras devuelven el carrito completo para que `CartContext` actualice lista, totales y contador con una sola petición.

### Pedidos (cliente) — `PedidosController`

| Método | Ruta | Acceso | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- | :--- |
| POST | `/pedidos` | Token | `CrearPedidoDto` | `201` `PedidoDto` · `400` · `409` sin stock |
| GET | `/pedidos` | Token | — | `200` `PedidoDto[]` del usuario, del más reciente al más antiguo |
| GET | `/pedidos/{id}` | Token | — | `200` `PedidoDto` · `404` |
| PUT | `/pedidos/{id}/cancelar` | Token | — | `200` `PedidoDto` · `400` si no está `Pendiente` · `404` |

### Administración — `AdminController` (`[Authorize(Roles = "Administrador")]`)

| Método | Ruta | Cuerpo | Respuesta |
| :--- | :--- | :--- | :--- |
| GET | `/admin/resumen` | — | `200` `ResumenDto` |
| GET | `/admin/pedidos?estado=` | — | `200` `PedidoDto[]` de todos los clientes (sin `estado` = todos) |
| PUT | `/admin/pedidos/{id}/estado` | `ActualizarEstadoDto` | `200` `PedidoDto` · `400` transición inválida · `404` |
| GET | `/admin/productos` | — | _(extra)_ `200` **todos** los productos, activos e inactivos |
| GET | `/admin/categorias` | — | _(extra)_ `200` **todas** las categorías, activas e inactivas |

Todos los endpoints de las tablas anteriores son los mínimos del PDF, salvo los marcados _(extra)_. Los dos últimos responden la duda abierta en la guía del frontend (sección 5, _"cómo consultar y reactivar productos y categorías inactivos sin alterar el catálogo público"_): las pestañas Productos y Categorías del panel leen de `/admin/...` y reactivan con `PUT`.

### Alta de productos desde el panel — lo que necesita la API (29/11/2026)

El panel de administración va a crear productos con `POST /productos`. La imagen sigue siendo solo una URL (`ImagenUrl`): el administrador la consigue fuera de la tienda, en Wikimedia Commons (licencia Creative Commons) o en el bucket público `productos` de Supabase Storage, y la pega en el formulario. **La API no recibe ni guarda archivos.**

**Lo que ya existe y no cambia:**

| Pieza | Estado |
| :--- | :--- |
| `POST /productos` | Ya implementado (Admin). Fuerza `Activo = true`, asigna `FechaCreacion` y responde `201` con el producto creado. |
| Validación de `ImagenUrl` | `ProductoService.Validar` ya exige una URL absoluta `http`/`https` (bloquea `javascript:`, Seguridad §1.6), y el modelo limita la columna a 500 caracteres. |
| Validación de categoría | Ya rechaza con `400` una categoría inexistente o desactivada. Como todo producto nuevo nace activo, solo puede crearse en una categoría activa (las que ya devuelve `GET /categorias`). |
| Modelo `Producto` | Sin cambios: no hace falta migración. |

**Lo que hay que agregar:**

- **`AdminController`** (`Controllers/AdminController.cs`), con `[Authorize(Roles = ReglasNegocio.RolAdministrador)]` a nivel de clase y `[Route("api/[controller]")]`. Para esta entrega solo necesita una acción: `GET /admin/productos`, que devuelve `_productoService.ObtenerTodos()`. `ObtenerTodos()` ya existe en `IProductoService`, `ProductoService` y el repositorio (ordenado por `Id`, incluye inactivos), pero ningún endpoint lo expone. Sin él, la tabla del panel solo vería los activos (`GET /productos`). El resto de `AdminController` (resumen, pedidos, `GET /admin/categorias`) sigue en la fase 7 del plan.

**Lo que no se hace (decidido):**

- **Sin integración con Supabase en la API:** sin claves, sin paquetes NuGet nuevos y sin variables de entorno. La subida de imágenes es manual.
- **Sin restricción de dominios en `ImagenUrl`:** se acepta cualquier URL `http`/`https`. Solo el administrador puede escribirla, así que el riesgo es bajo. Si más adelante se quiere limitar a `upload.wikimedia.org` y `*.supabase.co`, se agrega en `Validar`.

**Cómo probarlo en Swagger:**

1. Iniciar sesión como administrador con `POST /api/auth/login` y pulsar _Authorize_ con el `access_token`.
2. `GET /api/admin/productos` → `200` con todos los productos, activos e inactivos. Sin token → `401`; con token de un cliente → `403`.
3. `POST /api/productos` con una `imagenUrl` directa de Wikimedia Commons (`https://upload.wikimedia.org/...`) y una categoría activa → `201`. Volver a llamar a `GET /api/admin/productos`: el producto nuevo aparece con `activo: true`.
4. `POST /api/productos` con `imagenUrl: "javascript:alert(1)"` → `400` con `{ mensaje }`.
5. `POST /api/productos` con el `categoriaId` de una categoría desactivada → `400`.

---

## 8. Capas: qué método tiene cada una

Una interfaz y una implementación por entidad en cada capa. El servicio valida y aplica reglas; el repositorio solo consulta y guarda. Los métodos que no encuentran algo devuelven `null` o `false` (el controlador responde 404), y los errores de validación lanzan excepciones que el controlador convierte en código HTTP:

```csharp
try { ... }
catch (ArgumentException ex)         { return BadRequest(new { mensaje = ex.Message }); }  // 400
catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }    // 409
```

Ejemplo de interfaces (Producto):

```csharp
public interface IProductoRepository
{
  List<Producto> ObtenerActivos(int? categoriaId, string? buscar);
  List<Producto> ObtenerTodos();               // Admin
  Producto? ObtenerPorId(int id);
  Producto Agregar(Producto producto);
  bool Actualizar(int id, Producto producto);
  bool Desactivar(int id);
  List<Producto> ObtenerStockBajo(int limite); // Resumen
}

public interface IProductoService
{
  List<Producto> ObtenerCatalogo(int? categoriaId, string? buscar);
  List<Producto> ObtenerTodos();
  Producto? ObtenerPorId(int id, bool soloActivos);
  Producto Agregar(Producto nuevo);
  bool Actualizar(int id, Producto actualizado);
  bool Desactivar(int id);
}
```

Resto de servicios (los repositorios exponen las consultas que cada método necesita):

| Servicio | Métodos |
| :--- | :--- |
| `AuthService` | `Registrar(RegistroDto)`, `IniciarSesion(LoginDto)`, `ObtenerPerfil(usuarioId)`, `ActualizarPerfil(usuarioId, dto)`; privados `ValidarPassword`, `GenerarToken` |
| `CategoriaService` | `ObtenerActivas()`, `ObtenerTodas()`, `Agregar`, `Actualizar`, `Desactivar` |
| `DireccionService` | `ObtenerDelUsuario(usuarioId)`, `Agregar(usuarioId, dir)`, `Actualizar(usuarioId, id, dir)`, `Eliminar(usuarioId, id)` |
| `CarritoService` | `Obtener(usuarioId)`, `AgregarItem(usuarioId, dto)`, `ActualizarCantidad(usuarioId, detalleId, cantidad)`, `EliminarItem(usuarioId, detalleId)` |
| `PedidoService` | `Crear(usuarioId, dto)`, `ObtenerDelUsuario(usuarioId)`, `ObtenerPorId(usuarioId, id)`, `Cancelar(usuarioId, id)`, `ObtenerTodos(estado)`, `CambiarEstado(id, estado)`, `ObtenerResumen()` |

`AdminController` no tiene servicio propio: usa `IPedidoService`, `IProductoService` y `ICategoriaService`.

---

## 9. Configuración (`Program.cs` y `appsettings`)

Orden de `Program.cs`:

1. `AddControllers()`, `AddOpenApi()`, `AddRouting(LowercaseUrls)`.
2. `AddDbContext<PostgresDbContext>(o => o.UseNpgsql(ConnectionStrings:PostgreSqlConnection))`.
3. `AddScoped` de cada repositorio y servicio.
4. JWT con `AddAuthentication().AddJwtBearer(...)` (sección 6).
5. CORS con la política `"WarmthFrontend"`, orígenes leídos de `Cors:Origenes` (en desarrollo `http://localhost:5173`, el puerto de Vite; en producción la URL de Vercel).
6. `AddRateLimiter` con la política `"login"`.
7. `app`: `UseForwardedHeaders` (Railway pasa la IP real del cliente en un encabezado), Swagger solo en desarrollo, `UseCors`, `UseRateLimiter`, `UseAuthentication`, `UseAuthorization`, `MapControllers`. Orden exacto y configuración de cada paso en [Seguridad_API.md](Seguridad_API.md), sección 3.
8. Al arrancar: `Database.Migrate()` y `InicializadorDatos` (aplica migraciones pendientes y crea el admin).

`appsettings.json` (sin secretos; se sube al repositorio):

```json
{
  "ConnectionStrings": { "PostgreSqlConnection": "" },
  "Jwt": { "Issuer": "Warmth_API", "Audience": "Warmth_Frontend", "ExpirationMinutes": 120 },
  "Cors": { "Origenes": ["http://localhost:5173"] },
  "Admin": { "Email": "", "Password": "" },
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*"
}
```

**Secretos en desarrollo** (nunca en `appsettings.json` ni en GitHub), con _user-secrets_. Los comandos para Windows (PowerShell y Git Bash) y el aviso de las comillas en las contraseñas están en el [README, sección _Secretos en desarrollo_](../README.md#secretos-en-desarrollo):

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:PostgreSqlConnection" "Host=localhost;Port=5432;Database=warmth;Username=postgres;Password=..."
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 32)"
dotnet user-secrets set "Admin:Email" "..."
dotnet user-secrets set "Admin:Password" "..."
```

Migraciones:

```bash
dotnet ef migrations add Inicial
dotnet ef database update
```

---

## 10. Despliegue en Railway

_Pasos a verificar al momento de desplegar._ Antes de publicar, revisar [Seguridad_API.md](Seguridad_API.md).

1. Crear un proyecto en Railway con un servicio **PostgreSQL** y un servicio conectado al repositorio de GitHub de la API (Railway detecta el `.csproj` y compila con .NET).
2. En el servicio de la API, variables de entorno (en .NET, `:` se escribe `__`):
   - `ConnectionStrings__PostgreSqlConnection` = `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}}` (Npgsql no acepta el formato `postgresql://` de `DATABASE_URL`).
   - `Jwt__Key`, `Admin__Email`, `Admin__Password`.
   - `Cors__Origenes__0` = URL del frontend en Vercel.
   - `ASPNETCORE_HTTP_PORTS` = `${{PORT}}` para escuchar en el puerto que asigna Railway.
3. Las migraciones se aplican solas al arrancar (`Database.Migrate()`).
4. Generar el dominio público del servicio y ponerlo en Vercel como `VITE_API_URL=https://<dominio>/api`.

---

## 11. Plan de Desarrollo

Orden sugerido (cada fase en su rama, con Pull Request a `main`, igual que el frontend):

1. **Base:** paquetes, `PostgresDbContext`, los 8 modelos, semilla de categorías, migración `Inicial`, `Program.cs` con CORS y Swagger.
2. **Auth:** `UsuarioRepository`, `AuthService` (contraseñas, JWT), `AuthController`, admin inicial, rate limiter.
3. **Catálogo:** categorías y productos (público + admin).
4. **Direcciones.**
5. **Carrito.**
6. **Pedidos:** checkout con transacción, historial, cancelación.
7. **Admin:** resumen, pedidos con cambio de estado, listados completos.
8. **Despliegue** en Railway y conexión con Vercel.

Las fases 3 a 5 son independientes entre sí una vez terminadas la 1 y la 2, así que pueden repartirse entre integrantes. Cada fase agrega sus peticiones a `Warmth_API.http` y se prueba en Swagger antes del PR.

### Avance de Pedidos y Administración (Issue #5)

Estado de la rama `feature/pedidos-y-admin`.

| Ruta | Estado actual | Comportamiento |
| :--- | :--- | :--- |
| `GET /api/pedidos` | Implementada | Devuelve el historial del usuario autenticado, del pedido más reciente al más antiguo. |
| `GET /api/pedidos/{id}` | Implementada | Consulta el pedido por ID y por usuario. Devuelve `404` si el pedido no existe o pertenece a otra cuenta. |
| `GET /api/admin/resumen` | Implementada | Requiere el rol `Administrador`. Devuelve el total de pedidos, la suma de ventas sin pedidos cancelados y los productos activos con stock de 5 o menos. |

- `PedidoPostgresRepository` consulta PostgreSQL mediante Entity Framework Core. `PedidoService` convierte los pedidos a `PedidoDto` y reúne las métricas en `ResumenDto`. El repositorio y el servicio están registrados en `Program.cs`.
- `Warmth_API.http` contiene cinco peticiones preparadas para validar el historial, el detalle y el acceso al resumen con un token de administrador, con un token de cliente y sin token. JWT ya está integrado en esta rama mediante la fusión de `main`. Queda pendiente ejecutar estas peticiones con JWT contra la API.
- Quedan por implementar el checkout, la cancelación del cliente, el listado de pedidos de administración con filtro por estado, el cambio de estado y los listados administrativos de productos y categorías.

### Lista de cotejo

- [ ] Las 8 entidades del PDF creadas por migración en Postgres, con todos sus atributos mínimos; categorías semilla presentes.
- [ ] Todos los endpoints mínimos del PDF responden en las rutas exactas.
- [ ] Contraseñas con hash; ninguna respuesta incluye `passwordHash`.
- [ ] Reglas de contraseña idénticas a las del frontend.
- [ ] Un cliente no puede leer ni modificar datos de otro usuario (probar con dos cuentas).
- [ ] Un cliente recibe 403 en todos los endpoints de administrador.
- [ ] Catálogo público sin productos ni categorías inactivas.
- [ ] `GET /admin/productos` devuelve activos e inactivos y responde 401/403 sin token o con un cliente.
- [ ] Carrito respeta el stock y calcula subtotal, envío ($99 / gratis desde $999) y total.
- [ ] Checkout en transacción: genera folio, descuenta stock, congela precios y subtotales, guarda la dirección y vacía el carrito.
- [ ] Cancelación solo en `Pendiente` (cliente) y devuelve stock.
- [ ] Transiciones de estado del admin validadas.
- [ ] Resumen con total de pedidos, ventas (sin cancelados) y stock ≤ 5.
- [ ] Errores con formato `{ mensaje }` y códigos HTTP correctos.
- [ ] Sin secretos en el repositorio.
- [ ] Lista de cotejo de [Seguridad_API.md](Seguridad_API.md) (sección 4) completa antes de publicar.
- [ ] API publicada en Railway y consumida por el frontend en Vercel.
- [ ] Recorrido de la evaluación presencial probado de punta a punta: registro, login, compra completa, consulta del pedido y cambio de estado desde el admin.

---

## 12. Decisiones Tomadas y Cambios para el Frontend

### Decisiones del equipo

| Tema | Decisión | Descartado y por qué |
| :--- | :--- | :--- |
| Código síncrono o asíncrono | **Síncrono** en todas las capas (sección 8). | Asíncrono: no cambia nada para el frontend y agrega `async`/`await` en todas las capas sin beneficio con el tráfico del proyecto. |
| Desactivar una categoría con productos activos | **Se rechaza con 409**; el admin primero desactiva o cambia de categoría esos productos. | En cascada: al reactivar la categoría no se sabría qué productos estaban activos. Permitirlo sin más: productos "activos" que no salen en la tienda. |
| Cancelación por el admin | **Desde `Pendiente` o `Pagado`** (simula un reembolso); el cliente solo desde `Pendiente`. Siempre devuelve stock. | Solo `Pendiente`: no habría forma de cancelar un pedido pagado. Desde `Enviado`: devolvería stock de algo que ya salió. |
| Formato del folio | **`W-` + `Id` a 6 dígitos** (`W-000042`). | Con fecha o aleatorio: más lógica sin beneficio para el proyecto. |
| Imágenes de productos | **Solo URL.** El admin sube la imagen a mano (Wikimedia Commons con licencia Creative Commons, o el bucket público `productos` de Supabase Storage) y la API guarda la URL. | Endpoint de subida en la API hacia Supabase: más código, claves `service_role` y configuración; para el proyecto basta el paso manual. Subida directa desde el navegador: la app no usa Supabase Auth, así que el bucket tendría que aceptar escrituras anónimas. |
| Expiración del token | **120 minutos.** | 30 min: la sesión se cerraría a media compra o en la presentación. Más de un día: un token robado dura demasiado. _Refresh token_: no lo pide el proyecto. |

### Lo que el frontend debe ajustar o confirmar

- La tabla `Productos` de la guía del frontend usa tipos de SQL Server; en Postgres son los de la sección 3.3.
- Los nombres del JSON ya siguen al frontend (sección 3.9). `MisPedidosTab` puede quitar los respaldos `|| pedido.fecha` y `|| pedidoDetalle.detalles`: la API siempre manda `fechaCreacion` e `items`.
- Categoría trae `descripcion` (opcional, viene del PDF). El frontend puede ignorarla o agregarla a `CategoriaForm` más adelante.
- Respuesta de login/registro: `{ access_token, token_type, expires_in, usuario }`. `AuthContext` guarda `access_token` en `localStorage` con la clave `token` y `usuario` con la clave `usuario` (ya definidas en `api.js`).
- Las pestañas Productos y Categorías del admin deben leer de `GET /admin/productos` y `GET /admin/categorias` para ver también los inactivos.
- `PUT /admin/pedidos/{id}/estado` recibe `{ estado }`, como ya lo envía `adminService.js`, y responde el `PedidoDto` actualizado.
- Las escrituras del carrito devuelven el `CarritoDto` completo.
- El costo de envío lo calcula la API (`CarritoDto.costoEnvio`); `utils/envio.js` del frontend puede quedarse solo para la barra de progreso hacia el envío gratis.
