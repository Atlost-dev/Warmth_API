# Direcciones y Carrito — API REST

Rama `feat/direcciones-y-carrito` · Issue #4 · Fases 4 y 5 de la [guía](../Guia_de_desarrollo_API.md) (sección 11).

## Qué se hizo

| Capa | Archivos | Qué hace |
| :--- | :--- | :--- |
| Extensión | `Controllers/ClaimsPrincipalExtensions.cs` | Extrae `User.ObtenerUsuarioId()` como método de extensión compartido para todos los controladores, evitando duplicar la lectura de `ClaimTypes.NameIdentifier` (reutilizado también en `AuthController`). |
| DTOs | `DTOs/Carrito/AgregarItemDto.cs`, `ActualizarCantidadDto.cs`, `DetalleCarritoDto.cs`, `CarritoDto.cs` | Contratos exactos de la sección 4 de la guía: entradas mínimas (`productoId`, `cantidad`) y salida completa del carrito con `items`, `cantidadArticulos`, `subtotal`, `costoEnvio` y `total`. |
| Repositorios | `Repositories/IDireccionRepository.cs` + `DireccionPostgresRepository.cs` | Consultas de direcciones filtradas por `UsuarioId`, ordenadas con la predeterminada primero (`OrderByDescending(Predeterminada).ThenByDescending(Id)`), y manejo atómico de `Predeterminada` en alta, edición y borrado físico. |
| Repositorios | `Repositories/ICarritoRepository.cs` + `CarritoPostgresRepository.cs` | Carga el `Carrito` del usuario con `Include(Detalles).ThenInclude(Producto)`, lo crea vacío bajo demanda si no existiera, consulta productos con su categoría (`Include(Categoria)`) y persiste altas, cambios y bajas de `DetalleCarrito`. |
| Servicios | `Services/IDireccionService.cs` + `DireccionService.cs` | Valida campos obligatorios (`Calle`, `NumeroExterior`, `Colonia`, `Ciudad`, `Estado`), valida código postal de 5 dígitos (`^[0-9]{5}\z`), aplica `Trim()`, convierte opcionales vacíos (`NumeroInterior`, `Referencias`) a `null` y fuerza `UsuarioId` desde el token. |
| Servicios | `Services/ICarritoService.cs` + `CarritoService.cs` | Aplica las reglas de negocio del carrito: `cantidad >= 1`, validación de producto existente, activo, categoría activa y stock disponible (también al sumar cantidades sobre un producto ya agregado), actualiza `FechaActualizacion` en UTC y calcula totales y envío usando `ReglasNegocio`. |
| Controladores | `Controllers/DireccionesController.cs`, `Controllers/CarritoController.cs` | Exponen todos los endpoints de `/api/direcciones` y `/api/carrito` protegidos con `[Authorize]`, traduciendo `ArgumentException` a `400 { mensaje }` y recursos no encontrados o ajenos a `404 { mensaje }`. |
| Configuración | `Program.cs` | Registra con `AddScoped` a `IDireccionRepository`, `IDireccionService`, `ICarritoRepository` y `ICarritoService`. |
| Pruebas | `Warmth_API.http` | Agrega las peticiones de prueba para Direcciones y Carrito cubriendo casos exitosos y validaciones (`200`, `201`, `204`, `400`, `404`). |

---

## Endpoints implementados

### Direcciones (`[Authorize]`, ruta base `/api/direcciones`)

| Método | Ruta | Cuerpo | Respuestas |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/direcciones` | — | `200` `Direccion[]` del usuario (la predeterminada primero) · `401` |
| `POST` | `/api/direcciones` | `Direccion` (`usuarioId` ignorado) | `201` `Direccion` creada · `400 { mensaje }` · `401` |
| `PUT` | `/api/direcciones/{id}` | `Direccion` | `204 No Content` · `400 { mensaje }` · `404 { mensaje }` · `401` |
| `DELETE` | `/api/direcciones/{id}` | — | `204 No Content` · `404 { mensaje }` · `401` |

### Carrito (`[Authorize]`, ruta base `/api/carrito`)

| Método | Ruta | Cuerpo | Respuestas |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/carrito` | — | `200` `CarritoDto` (vacío si no hay ítems) · `401` |
| `POST` | `/api/carrito/items` | `AgregarItemDto { productoId, cantidad }` | `200` `CarritoDto` · `400 { mensaje }` · `404 { mensaje }` · `401` |
| `PUT` | `/api/carrito/items/{id}` | `ActualizarCantidadDto { cantidad }` | `200` `CarritoDto` · `400 { mensaje }` · `404 { mensaje }` · `401` |
| `DELETE` | `/api/carrito/items/{id}` | — | `200` `CarritoDto` · `404 { mensaje }` · `401` |

---

## Reglas de negocio y validaciones aplicadas

### Direcciones
- **Campos obligatorios:** `Calle`, `NumeroExterior`, `Colonia`, `Ciudad` y `Estado` no pueden estar vacíos ni contener solo espacios (`ArgumentException` → `400`).
- **Código postal:** validado con `^[0-9]{5}\z` (exactamente 5 dígitos ASCII, sin aceptar `\n` al final ni dígitos de otros alfabetos, siguiendo la convención de `AuthService`).
- **Campos opcionales:** `NumeroInterior` y `Referencias` se guardan como `null` si llegan vacíos o en blanco.
- **Regla de dirección predeterminada (en un solo `SaveChanges`):**
  1. Si es la primera dirección del usuario, se marca `Predeterminada = true` aunque el cuerpo envíe `false`.
  2. Si se agrega o actualiza una dirección con `Predeterminada = true`, se desmarcan todas las demás del mismo usuario.
  3. Si se intenta desmarcar la dirección predeterminada al editar, la dirección más reciente del usuario toma su lugar (y si es la única dirección, se mantiene predeterminada).
  4. Si se elimina la dirección predeterminada, la dirección más reciente restante pasa a ser `Predeterminada = true`.
- **Borrado físico seguro:** las direcciones se eliminan de la tabla `Direcciones`; los pedidos históricos conservan `DireccionId = null` (`OnDelete(SetNull)`) y su copia de texto en `DireccionEnvio`.

### Carrito
- **Cantidad mínima:** tanto `POST /carrito/items` como `PUT /carrito/items/{id}` rechazan `cantidad < 1` con `400`.
- **Producto y categoría activos:** al agregar un ítem se verifica que el producto exista (`404` si no existe), que `producto.Activo == true`, que su categoría esté activa y que `producto.Stock > 0` (`400` en caso contrario).
- **Suma sobre producto repetido:** en lugar de duplicar renglones (índice único `(CarritoId, ProductoId)`), `POST /carrito/items` suma la nueva cantidad a la existente y valida que el total no supere `producto.Stock`.
- **Control de stock en actualización:** `PUT /carrito/items/{id}` verifica que el ítem pertenezca al carrito del usuario (`404` si no), que el producto siga activo y que la nueva cantidad no exceda `producto.Stock`.
- **Productos desactivados en lectura:** `GET /api/carrito` sigue devolviendo productos que se hayan desactivado después de agregarse (`activo: false`) para que el cliente pueda quitarlos con `DELETE`.
- **Cálculo de costos en servidor:** usa exclusivamente `ReglasNegocio.CostoEnvio` (`$99`) y `ReglasNegocio.UmbralEnvioGratis` (`$999`). Si el carrito está vacío (`subtotal <= 0`) o `subtotal >= 999`, `costoEnvio` es `0`.
- **Orden estable:** los ítems se devuelven ordenados por `DetalleCarrito.Id` para que la lista no cambie de orden en React al actualizar cantidades.
- **Fechas en UTC:** cada alta, cambio o baja actualiza `Carrito.FechaActualizacion = DateTime.UtcNow`.

---

## Seguridad aplicada ([Seguridad_API.md](../Seguridad_API.md))

- **Autorización (§1.4):** `[Authorize]` en ambos controladores. El `usuarioId` siempre se obtiene del JWT mediante `User.ObtenerUsuarioId()` (nunca del cuerpo ni de la URL). Intentar leer, modificar o eliminar una dirección o un ítem de carrito de otro usuario responde `404`.
- **Integridad de precios y totales (§1.5):** `AgregarItemDto` y `ActualizarCantidadDto` no reciben `precio`, `subtotal`, `costoEnvio` ni `total`; la API lee el precio actual desde `Productos` y calcula todo en servidor.
- **Consultas parametrizadas (§1.7):** todas las consultas usan LINQ / EF Core sin SQL concatenado.
- **Respuesta única de error:** todos los errores de validación y recursos no encontrados responden `{ "mensaje": "..." }`.

---

## A considerar e integración con el frontend

- **Compatibilidad con `Warmth_E-commerce`:**
  - `CartContext.jsx` ya lee `data.items` directamente de la respuesta de `GET`, `POST`, `PUT` y `DELETE /carrito/...` y actualiza el estado global en una sola petición.
  - `CartItem.jsx` ya contempla el formato plano de `DetalleCarritoDto` (`nombre`, `imagenUrl`, `precio`, `stock`, `activo`, `cantidad`).
  - `direccionesService.js` y `carritoService.js` consumen exactamente estas rutas (`/direcciones`, `/carrito`, `/carrito/items`, `/carrito/items/{id}`).
- **Helper compartido `User.ObtenerUsuarioId()`:** queda disponible en `Warmth_API.Controllers` para que `PedidosController` lo utilice directamente sin volver a implementarlo.
- **Pendiente para pruebas completas:** los endpoints de Carrito (`POST`/`PUT`/`DELETE`) requieren al menos un producto activo con stock en la tabla `Productos` (se poblarán con el módulo de Catálogo o insertando un producto de prueba en Postgres).
