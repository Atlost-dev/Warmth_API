# Seguridad de la API — Warmth

**Complementa a:** [Guía de desarrollo de la API](Guia_de_desarrollo_API.md). Varias medidas ya están en la guía y aquí solo se resumen con su porqué; las que **no** estaban se marcan como _(nueva)_ e incluyen el código.

> **Por qué importa aunque los datos sean de prueba:** en cuanto Railway publica el dominio, bots automáticos lo encuentran (en horas, a veces minutos) y prueban siempre lo mismo: contraseñas comunes en `/login`, rutas como `/.env` o `/wp-admin`, secretos filtrados en GitHub, bases de datos expuestas. No buscan *tus* datos: buscan **servidores que puedan usar** (minar criptomonedas, mandar spam, atacar a otros) o **cuentas que gasten tu saldo** (Railway cobra por uso). Además, el proyecto se evalúa: un atacante que borre el catálogo o cambie precios el día de la presentación es suficiente daño.

---

## 1. Medidas obligatorias

### 1.1 Secretos fuera del repositorio

**Qué:** `Jwt:Key`, la cadena de conexión y la contraseña del admin viven solo en `dotnet user-secrets` (desarrollo) y en las variables de Railway (producción). `appsettings.json` lleva esos campos **vacíos** (guía, sección 9). Del lado del frontend, `.env` está en `.gitignore` y **toda variable `VITE_` es pública**: termina dentro del JavaScript que descarga cualquiera, así que ahí nunca va un secreto.

**Si no:** hay bots que leen cada *push* público de GitHub buscando llaves. Con la `Jwt:Key`, cualquiera firma su propio token con `Rol = "Administrador"` y la API lo acepta como válido. Con la cadena de conexión, se conectan directo a Postgres y saltan todas las reglas.

**Si un secreto llega a subirse:** borrar el archivo o el commit **no basta** (queda en el historial y en copias). Se **cambia** el secreto: nueva `Jwt:Key` (invalida todos los tokens), nueva contraseña de Postgres en Railway, nueva contraseña del admin.

### 1.2 Contraseñas con hash y login a prueba de adivinanzas

**Qué (ya en la guía, sección 5):** `PasswordHasher<Usuario>`, `PasswordHash` nunca sale en una respuesta, mismo mensaje 401 para correo inexistente y contraseña mala, 5 intentos por minuto por IP.

**Si no:** sin hash, una sola fuga de la base expone las contraseñas reales (la gente las reutiliza en su correo y su banco). Sin límite de intentos, un bot prueba miles de contraseñas por minuto contra el correo del admin. Con mensajes distintos, el bot primero averigua qué correos existen y luego solo ataca esos.

**Admin inicial:** `Admin__Password` en Railway debe ser larga, única y **distinta** a la de desarrollo. Es la cuenta que más vale robar.

### 1.3 JWT validado completo

**Qué:** al configurar `AddJwtBearer`, validar las cuatro cosas, y que la llave tenga al menos 256 bits (`openssl rand -base64 32` ya los da):

```csharp
options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,           ValidIssuer = jwt["Issuer"],
    ValidateAudience = true,         ValidAudience = jwt["Audience"],
    ValidateLifetime = true,         ClockSkew = TimeSpan.Zero,
    ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwt["Key"]!))
};
```

**Si no:** si se apaga `ValidateLifetime`, un token robado sirve para siempre. Con una llave corta (`"secreto123"`), se adivina por fuerza bruta sin tocar tu servidor: basta con un token tuyo.

### 1.4 Autorización en cada endpoint y sin IDs ajenos

**Qué (ya en la guía, sección 6):** `[Authorize]` / `[Authorize(Roles = "Administrador")]` en cada controlador; el `usuarioId` sale **siempre del token**, nunca del cuerpo ni de la URL; recurso ajeno → 404.

**Si no:** es la falla más común en APIs reales (OWASP API #1, *Broken Object Level Authorization*). Si `GET /pedidos/15` no revisa el dueño, un bot recorre `/pedidos/1`, `/pedidos/2`… y descarga los pedidos con nombres, teléfonos y direcciones de todos. Si un `DELETE` de producto olvida el rol, cualquier cliente registrado vacía el catálogo.

**Cómo probarlo:** con el token de un cliente, pedir un pedido de otro cliente (debe dar 404) y llamar a un endpoint de `/admin` (debe dar 403).

### 1.5 La API decide precios, totales y roles

**Qué (ya en la guía, secciones 4 y 5):** los DTOs de entrada **no traen** `precio`, `total`, `costoEnvio`, `rol` ni `activo` cuando el cliente no debe controlarlos. La API los toma de la base o los calcula.

**Si no:** cualquiera abre las herramientas del navegador, copia la petición y la reenvía con `"precio": 1` o `"rol": "Administrador"`. Las validaciones de React no protegen nada: se saltan sin abrir la página (*mass assignment*, OWASP API #3).

### 1.6 Validar toda entrada, incluidos límites numéricos y de longitud

**Qué:** además de las reglas de negocio, cada texto tiene `[MaxLength]` igual al de su columna, los números tienen rango (`cantidad >= 1`, `precio > 0`, `stock >= 0`) y `ImagenUrl` solo acepta `http`/`https` (ya en la guía). _(nueva)_ Limitar el tamaño del cuerpo de cualquier petición, porque la API solo recibe JSON pequeño (las imágenes son URLs):

```csharp
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_000_000); // 1 MB
```

**Si no:** `cantidad: -5` en el carrito resta del total o **suma** stock. Un nombre de 10 MB por petición, repetido por un bot, llena la base y la memoria. Una `ImagenUrl` con `javascript:...` se ejecuta en el navegador del admin al hacer clic.

### 1.7 Consultas siempre parametrizadas (inyección SQL)

**Qué:** usar LINQ / EF Core (que parametriza solo). Si alguna vez se necesita SQL a mano, usar `FromSql($"... {valor}")` o `ExecuteSql`, **nunca** `FromSqlRaw` con texto concatenado.

**Si no:** el buscador (`GET /productos?buscar=`) es el primer lugar donde los bots prueban `' OR 1=1 --`. Una consulta concatenada permite leer la tabla de usuarios o borrar tablas.

### 1.8 CORS con la lista exacta de orígenes

**Qué (ya en la guía, sección 9):** política `"WarmthFrontend"` con `WithOrigins(origenes)` leídos de `Cors:Origenes`. **Nunca** `AllowAnyOrigin()`. La URL va exacta, sin `/` final.

**Si no:** con `AllowAnyOrigin`, cualquier página de internet puede usar tu API desde el navegador de una víctima. **Ojo:** CORS solo protege navegadores; un bot con `curl` lo ignora. Por eso CORS no sustituye a 1.4: es una capa extra, no la cerradura.

### 1.9 Proxy de Railway, IP real y límite global _(nueva)_

**Qué:** Railway recibe la petición y se la pasa a tu app; la IP del cliente viene en el encabezado `X-Forwarded-For`. .NET **ignora** ese encabezado salvo que venga de localhost, así que hay que decirle que confíe en el proxy. `UseForwardedHeaders()` va **primero** en el *pipeline*.

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // shortcut: confía en cualquier proxy porque en Railway solo se llega a la app a través de su borde; revisar si se cambia de hosting
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});
```

Y un **límite global** por IP además del de login (las dos se aplican a la vez), con el registro también protegido:

```csharp
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "desconocida";

    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
        RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));

    o.AddPolicy("login", c =>
        RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});
// [EnableRateLimiting("login")] en POST /auth/login y POST /auth/registro
```

**Si no:** sin *forwarded headers*, todos los clientes parecen la misma IP (la de Railway): el límite de login bloquea a todo el mundo a la vez cuando un bot lo agota, o no bloquea a nadie. Sin límite global, un bot que manda miles de peticiones por minuto consume CPU, conexiones de Postgres y **saldo de Railway**. Sin límite en registro, un bot crea miles de cuentas basura.

### 1.10 Errores sin detalles internos en producción

**Qué:** en Railway, `ASPNETCORE_ENVIRONMENT` debe quedar en `Production` (el valor por defecto: **no** crear esa variable con `Development`). Los controladores convierten en `{ mensaje }` solo las excepciones **propias** de validación; cualquier otra se deja pasar y .NET responde un 500 sin cuerpo. Swagger/OpenAPI solo en desarrollo (ya en la guía).

**Si no:** en `Development`, un error muestra la traza completa: rutas de archivos, nombres de tablas, a veces la cadena de conexión. Copiar `ex.Message` de una excepción de Postgres a la respuesta le dice al atacante cómo es tu base. Swagger público es el mapa de todos tus endpoints para el bot.

### 1.11 Base de datos solo en la red privada de Railway

**Qué:** la API se conecta con `${{Postgres.PGHOST}}` (dominio privado `*.railway.internal`, como en la guía, sección 10), **no** con `DATABASE_PUBLIC_URL`. Si el servicio Postgres tiene un *TCP Proxy* público y no lo usas, quítalo; si lo necesitas para conectarte desde tu máquina, la contraseña generada por Railway es suficiente, pero no la copies a ningún archivo del repo.

**Si no:** los bots recorren internet probando el puerto de Postgres con contraseñas comunes; una base expuesta con una contraseña débil se borra y se "secuestra" (dejan una tabla pidiendo rescate).

### 1.12 Solo HTTPS

**Qué:** el dominio de Railway ya sirve HTTPS. `VITE_API_URL` en Vercel empieza con `https://`. `UseHttpsRedirection()` se queda, **después** de `UseForwardedHeaders()` (así sabe que la petición original ya era HTTPS y no entra en bucle).

**Si no:** por HTTP, la contraseña del login y el token viajan en texto plano; cualquiera en la misma red Wi-Fi los lee.

---

## 2. Medidas recomendadas

| Medida | Por qué |
|---|---|
| _(nueva)_ Encabezados de seguridad en la API: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` (código abajo). | Evitan que el navegador interprete una respuesta como otro tipo de archivo o que tu sitio se incruste en otro para engañar clics. Cuestan tres líneas. |
| _(nueva)_ Los mismos encabezados en el frontend, con `"headers"` en `vercel.json`, más una `Content-Security-Policy` cuyo `connect-src` sea el dominio de la API. | El token vive en `localStorage`: si alguna vez entra un script ajeno (XSS), lo lee. React ya escapa el texto y hoy no hay `dangerouslySetInnerHTML`; la CSP es el respaldo. **Mantener esa regla:** nada de `dangerouslySetInnerHTML` con datos de la API. |
| _(nueva)_ Revisar dependencias: `dotnet list package --vulnerable` y `pnpm audit` antes de cada entrega; activar Dependabot en GitHub. | Las fallas conocidas de paquetes viejos son lo primero que prueban los bots. |
| _(nueva)_ No registrar en logs contraseñas, tokens ni DTOs completos de auth. | Los logs de Railway los lee cualquiera con acceso al proyecto y se guardan días. |
| _(nueva)_ Respaldo de la base antes de la presentación (`pg_dump` con la URL pública, a un archivo fuera del repo). | Si algo borra el catálogo, se restaura en minutos en vez de recargarlo a mano. |
| _(nueva)_ Alerta de uso / límite de gasto en Railway. | Un ataque de tráfico se nota primero en la factura. |

```csharp
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    ctx.Response.Headers.XFrameOptions = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
```

**Riesgo aceptado, a sabiendas:** `POST /auth/registro` responde 409 si el correo ya existe, así que revela qué correos están registrados. Se acepta porque el frontend necesita ese mensaje; el límite de intentos del registro (1.9) lo vuelve lento de explotar.

---

## 3. Orden del *pipeline* en `Program.cs`

Sustituye al punto 7 de la sección 9 de la guía. El orden importa: cada paso confía en lo que dejó el anterior.

```csharp
app.UseForwardedHeaders();     // 1.9 — primero: IP y esquema reales
app.Use(/* encabezados */);    // 2
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseHttpsRedirection();     // 1.12
app.UseCors("WarmthFrontend"); // 1.8
app.UseRateLimiter();          // 1.9
app.UseAuthentication();       // 1.3
app.UseAuthorization();        // 1.4
app.MapControllers();
```

---

## 4. Lista de cotejo antes de publicar

- [ ] `git log -p` no muestra ninguna llave, contraseña ni cadena de conexión con valores.
- [ ] Variables de Railway: `Jwt__Key` nueva (no la de desarrollo), `Admin__Password` fuerte y única, **sin** `ASPNETCORE_ENVIRONMENT=Development`.
- [ ] La cadena de conexión usa `PGHOST` (red privada).
- [ ] `https://<api>/openapi/v1.json` responde 404 en producción.
- [ ] Sin token → 401; token de cliente en `/admin/...` → 403; pedido de otro cliente → 404.
- [ ] Sexto login fallido en un minuto → 429; registro también limitado.
- [ ] Un cuerpo con `"precio"`, `"total"` o `"rol"` se ignora; `cantidad: 0` o negativa → 400.
- [ ] Desde otro origen (p. ej. la consola en `https://example.com`), el navegador bloquea la petición por CORS.
- [ ] Un error forzado devuelve 500 sin traza ni mensaje de Postgres.
- [ ] `dotnet list package --vulnerable` y `pnpm audit` sin hallazgos altos.
