# Catálogo — categorías y productos

Rama `catálogo-categoría-y-producto` · Issue #3 · Fase 3 de la [guía](../Guia_de_desarrollo_API.md) (sección 11).

## Qué se hizo

| Capa | Archivos | Qué hace |
| :--- | :--- | :--- |
| Repositorios | `ICategoriaRepository` + `CategoriaPostgresRepository`, `IProductoRepository` + `ProductoPostgresRepository` | Consultas con EF Core. `Actualizar` copia campo por campo (el `Id` y la `FechaCreacion` del cuerpo se ignoran). `Desactivar` pone `Activo = false`, nunca borra. El de productos incluye `ObtenerTodos()` y `ObtenerStockBajo(limite)` para el Issue 4. |
| Servicios | `ICategoriaService` + `CategoriaService`, `IProductoService` + `ProductoService` | Reglas de la guía, sección 5 "Catálogo": nombre de categoría único sin distinguir mayúsculas; no desactivar una categoría con productos activos (por `DELETE` o por `PUT` con `activo: false`); precio `> 0`, stock `>= 0`, `imagenUrl` solo `http`/`https`, la categoría debe existir; `FechaCreacion` la pone la API. |
| Controladores | `CategoriasController`, `ProductosController` | `GET /api/categorias` · `GET /api/productos?categoriaId=&buscar=` · `GET /api/productos/{id}` son públicos (`[AllowAnonymous]`). `POST`, `PUT {id}` y `DELETE {id}` llevan `[Authorize(Roles = ReglasNegocio.RolAdministrador)]`. |
| Configuración | `Program.cs` | 4 `AddScoped` (repositorios y servicios). No hubo migración: los modelos ya estaban en `Inicial`. |
| Pruebas | `Warmth_API.http` | Login de admin (`@adminEmail` / `@adminPassword`) y peticiones de categorías y productos con la respuesta esperada (200, 201, 204, 400, 401, 403, 404, 409). |

**Probado:** todas las peticiones con curl y en Swagger (login de admin → **Authorize**), incluido el 403 con un token de cliente.

## A considerar

**Para las siguientes fases**
- **El admin necesita ver lo inactivo.** `GET /categorias` y `GET /productos` solo devuelven lo activo. El Issue 7 (`AdminController`) usa `ICategoriaService.ObtenerTodas()`, `IProductoService.ObtenerTodos()` y `ObtenerPorId(id, soloActivos: false)`, que ya existen.
- **Carrito y pedidos** deben revisar `Activo` y `Stock` del producto con `IProductoRepository.ObtenerPorId`, que ya trae su `Categoria`.
- **`ObtenerStockBajo(limite)`** devuelve solo productos activos con `Stock <= limite`, ordenados de menor a mayor stock y con su `Categoria` cargada (para `ProductoStockBajoDto.categoria`). Pásenle `ReglasNegocio.StockBajo`.

**Comportamiento que conviene conocer**
- **Un producto inactivo "no existe" en lo público:** `GET /productos/{id}` responde 404, igual que si no existiera. Lo mismo si su categoría está inactiva.
- **Búsqueda vacía → `200 []`**, no 404: la petición salió bien, solo no hubo coincidencias.
- **`buscar`** compara solo el nombre con `EF.Functions.ILike`. Los caracteres `%` y `_` se escapan, así que se buscan como texto (buscar `%` no devuelve todo el catálogo).
- **Regla extra:** no se puede crear ni dejar activo un producto en una categoría inactiva (400). Sin ella, el admin podría saltarse el 409 de categorías y tener productos "activos" que no salen en la tienda. Para editar un producto de una categoría inactiva hay que reactivarla, moverlo a otra o mandarlo con `activo: false`.
- **Reactivar** es un `PUT` con `"activo": true`. En los dos `PUT`, si no se manda `activo`, vale `true` (es el valor inicial del modelo); `destacado` vale `false`.
- **Largo máximo:** lo valida `[ApiController]` con los `[MaxLength]` del modelo y responde 400 en formato `ProblemDetails`, no `{ mensaje }` (igual que en Auth).
- **Precio** entre 0.01 y 99,999,999.99 (lo que cabe en `numeric(10,2)`) y con máximo dos decimales; fuera de eso, 400.

**Riesgos aceptados**
- Si dos `POST` crean al mismo instante una categoría con el mismo nombre, el índice único rechaza la segunda, pero responde **500** en vez de 409 (comentario `shortcut:` en `CategoriaService`).

## Corrección de errores o bugs

Observaciones de la revisión del PR.

| Observación | Qué pasaba | Corrección |
| :--- | :--- | :--- |
| Un precio como `0.001` pasaba la validación | Solo se revisaba `Precio > 0`. La columna `numeric(10,2)` redondea sin avisar, así que `0.001` se guardaba como `0.00` (un producto gratis) y `15.999` como `16.00`. | `ProductoService` exige un precio de al menos 0.01 y con máximo dos decimales (`decimal.Round(precio, 2) != precio` → 400). Como `Agregar` y `Actualizar` usan el mismo `Validar`, aplica a los dos. Probado con curl: `0`, `0.001`, `0.009`, `15.999`, `-5` y `100000000` dan 400 en `POST` y en `PUT`; `0.01`, `15.990` y `99999999.99` pasan. Las peticiones quedaron en `Warmth_API.http`. |
