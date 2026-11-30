# Auth — registro, login con JWT y perfil

Rama `auth-y-usuario` · Issue #2 · Fase 2 de la [guía](../Guia_de_desarrollo_API.md) (sección 11).

## Qué se hizo

| Capa | Archivos | Qué hace |
| :--- | :--- | :--- |
| DTOs | `DTOs/Auth/` (`RegistroDto`, `LoginDto`, `ActualizarPerfilDto`, `UsuarioDto`, `AuthRespuestaDto`) | Entrada sin `rol` ni `activo`; salida sin `passwordHash`. `AuthRespuestaDto` usa `access_token`, `token_type` y `expires_in` con `[JsonPropertyName]`. |
| Repositorio | `IUsuarioRepository` + `UsuarioPostgresRepository` | Consultas de usuarios. `Agregar` crea también el carrito vacío en el mismo `SaveChanges`. |
| Servicio | `IAuthService` + `AuthService` | Reglas de contraseña (las mismas de `Auth.jsx`), correo normalizado, rol siempre `Cliente`, hash con `PasswordHasher`, mismo 401 para cualquier login fallido y generación del JWT. |
| Controlador | `AuthController` | `POST /api/auth/registro` · `POST /api/auth/login` · `GET` y `PUT /api/auth/perfil`. El usuario sale del token (`ClaimTypes.NameIdentifier`). |
| Arranque | `Data/InicializadorDatos.cs` | Crea el Administrador con `Admin:Email` / `Admin:Password` si no existe ninguno. |
| Configuración | `Program.cs`, `appsettings.json` | JWT; rate limiter global (100/min) y `"login"` (5/min, también en el registro); forwarded headers; encabezados de seguridad; cuerpo de máximo 1 MB; botón **Authorize** en Swagger; `Database.Migrate()` al arrancar. Pipeline en el orden de [Seguridad](../Seguridad_API.md), sección 3. |
| Pruebas | `Warmth_API.http` | 10 peticiones con la respuesta esperada (201, 400, 401, 409, 429). |
| Documentación | `README.md` | Sección _Secretos en desarrollo_, con comandos para Mac/Linux, PowerShell y Git Bash. |

**Probado:** todas las peticiones del `.http` con curl y el flujo login → Authorize → perfil en Swagger.

## A considerar

**Para las siguientes fases**
- **`UsuarioId()`** está en `AuthController`. Direcciones, carrito y pedidos lo van a necesitar: muévanlo a un lugar compartido en vez de copiarlo en cada controlador.
- **Regex en .NET:** usen `\z` en lugar de `$` (en .NET, `$` acepta un `\n` al final) y `[0-9]` en lugar de `\d` (en .NET, `\d` acepta dígitos de otros alfabetos).
- **`[MaxLength]` en un DTO** hace que `[ApiController]` responda 400 solo, en formato `ProblemDetails` y no `{ mensaje }`. Solo pasa con peticiones manipuladas, porque el frontend ya limita la longitud.
- **El candado de Swagger** aparece en todos los endpoints, también en los públicos. Es normal: con `[AllowAnonymous]` se ignora el token.

**Comportamiento que conviene conocer**
- **Registro y login comparten el límite** de 5 por minuto por IP. Al probar, 4 registros seguidos y luego un login dan 429: esperen un minuto.
- **El rol viaja dentro del token.** Un usuario promovido a admin tiene que volver a iniciar sesión. A uno que se le quita el rol, o que se desactiva, su token sigue sirviendo hasta que expire (máximo 120 min).
- **Para más administradores**, la opción recomendada es registrarlos como cliente y cambiar su rol en la base: `UPDATE "Usuarios" SET "Rol" = 'Administrador' WHERE "Email" = '...';`. No hay endpoint para eso.
- **`Admin:Email` y `Admin:Password` solo se usan la primera vez.** Cambiarlos después no cambia la contraseña del admin existente.
- **El admin también tiene un carrito**, porque usa el mismo `Agregar` que el registro. Es inofensivo.

**Riesgos aceptados**
- Si dos personas se registran con el mismo correo al mismo instante, el índice único de la base rechaza la segunda, pero responde **500** en vez de 409.
- Una contraseña con emoji la acepta el frontend, pero la API la rechaza: .NET revisa el emoji como dos caracteres sueltos.
- `POST /auth/registro` responde 409 si el correo ya existe, así que revela qué correos están registrados (ya aceptado en Seguridad, sección 2).
- `ForwardedHeaders` confía en cualquier proxy. Es correcto en Railway, pero hay que revisarlo si se cambia de hosting.

**Pendientes**
- La lista de cotejo de [Seguridad](../Seguridad_API.md), sección 4, se completa al desplegar (llave y contraseña nuevas en Railway, `openapi.json` con 404 en producción).
- El aviso `Failed to determine the https port for redirect` al correr con el perfil `http` es normal en desarrollo.

## Corrección de errores o bugs

Observaciones de la revisión del PR.

| Observación | Qué pasaba | Corrección |
| :--- | :--- | :--- |
| `Jwt:Key` válida en Base64 pero de menos de 32 bytes | La API arrancaba normal, pero la librería de JWT se negaba a firmar con HS256 (`IDX10720`). El error salía hasta el primer login o registro, como un 500. En el registro el usuario sí quedaba guardado, así que al reintentar recibía 409 sin haber podido entrar. | `Program.cs` revisa que la llave tenga al menos 32 bytes (256 bits) y, si no, la API no arranca y avisa: `Jwt:Key debe tener al menos 256 bits`. Probado con una llave de 16 bytes (no arranca) y con la llave real (arranca). |
| `CreatedAtAction(nameof(ObtenerPerfil), respuesta)` en el registro: se pensó que `respuesta` iba como route values y el token terminaba en el `Location` | No era un bug: es la sobrecarga de 2 parámetros `(actionName, value)`, así que `respuesta` va en el body. Comprobado con `curl -i`: 201 con el `AuthRespuestaDto` en el body y `Location: /api/auth/perfil`, sin el token. | Se dejó igual. |
| Issue #10: validaciones automáticas de `[ApiController]` devolvían `ProblemDetails` en inglés; `InicializadorDatos` no validaba formato/fortaleza de `Admin`; usuarios inactivos en perfil | Con `<Nullable>enable</Nullable>` y `[MaxLength(10)]` en `Telefono`, cadenas vacías o teléfonos con formato largo devolvían `400 ProblemDetails` sin `{ mensaje }` (y `400` en vez de `401` en login). | En `Program.cs` se configuraron `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true` e `InvalidModelStateResponseFactory` para responder siempre `{ mensaje }`; se delegó `Telefono` a `AuthService`; `InicializadorDatos` reutiliza `AuthService` para validar `Admin:Email`, `Admin:Password` y colisión de correo; y `ObtenerPerfil` / `ActualizarPerfil` rechazan cuentas con `Activo = false`. |
