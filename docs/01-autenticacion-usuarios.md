# Módulo 2 — Autenticación, usuarios, roles y permisos

Estado: **✅ Completo** · Probado el 4 nov 2026 (8 casos de prueba end-to-end, ver [Pruebas realizadas](#pruebas-realizadas))

## Índice

1. [Reglas de negocio](#reglas-de-negocio)
2. [Historias de usuario](#historias-de-usuario)
3. [Modelo de datos](#modelo-de-datos)
4. [API (endpoints)](#api-endpoints)
5. [Pantallas (Angular)](#pantallas-angular)
6. [Desvíos del plan original](#desvíos-del-plan-original)
7. [Pruebas realizadas](#pruebas-realizadas)

---

## Reglas de negocio

- El login se hace con **correo corporativo + contraseña**, nunca con nombre de usuario.
- La contraseña exige: mínimo 7 y máximo 21 caracteres, al menos una mayúscula, una minúscula, un número y un carácter especial permitido (`$ _ * . # -`). Se almacena con hash, nunca en texto plano.
- Un usuario **inactivo** no puede iniciar sesión, sin importar que la contraseña sea correcta.
- Al solicitar recuperación de contraseña, la cuenta se desactiva temporalmente hasta que el usuario complete el flujo con el código recibido.
- Cada usuario pertenece a **una sola** Compañía → Marca → Proyecto, y tiene una cuenta bancaria obligatoria (Banco, número de cuenta, CLABE) para depósito de su presupuesto mensual.
- Cada usuario se liga opcionalmente a un `JobCandidateId` de un sistema externo.
- Los 5 roles (Administrador, Aprobador Coordinador, Aprobador Ejecutivo, Supervisor, Usuario) determinan qué puede ver y hacer cada persona; no se documentan permisos finos aquí porque el flujo de aprobaciones (módulo 6) es quien los consume.
- Ningún catálogo permite duplicados dentro de su propio alcance (ver tabla de validaciones en la sección de API).

## Historias de usuario

| Como... | Quiero... | Para... |
|---|---|---|
| Usuario | iniciar sesión con mi correo corporativo y contraseña | acceder al sistema |
| Usuario | que el sistema me diga si mi correo existe mientras lo escribo | no equivocarme al capturarlo |
| Usuario | poder "recordar" mi correo en el navegador | no tener que escribirlo cada vez que entro |
| Usuario | recuperar mi contraseña si la olvido, con un código enviado a mi correo | no quedar bloqueado del sistema |
| Usuario desactivado | no poder iniciar sesión | mantener la seguridad de la cuenta |
| Administrador | dar de alta un usuario nuevo desde un formulario modal | no perder el contexto de la pantalla donde estaba |
| Administrador | editar los datos de un usuario existente, incluyendo cambiar su compañía/marca/proyecto | corregir o actualizar su información |
| Administrador | activar o desactivar un usuario con un solo clic (toggle) desde el listado | gestionar accesos rápidamente |
| Administrador | ver el detalle completo de un usuario sin poder editarlo | consultar información sin riesgo de modificarla por error |
| Administrador | administrar los catálogos de apoyo (Compañías, Marcas, Proyectos, Bancos, Roles, Tipos de gasto, Productos SAT, Gasto por trabajador) | mantener el sistema configurado |
| Administrador | dar de alta varios registros de catálogo en una sola acción (hasta 11 a la vez) | ahorrar tiempo en captura masiva |
| Cualquier usuario autenticado | ver siempre el mismo menú de navegación lateral, sin importar en qué pantalla esté | moverme por el sistema de forma consistente |

## Modelo de datos

```mermaid
erDiagram
    COMPANIA ||--o{ MARCA : "tiene"
    MARCA ||--o{ PROYECTO : "tiene"
    ROL ||--o{ USUARIO : "asigna"
    COMPANIA ||--o{ USUARIO : "pertenece a"
    MARCA ||--o{ USUARIO : "pertenece a"
    PROYECTO ||--o{ USUARIO : "pertenece a"
    BANCO ||--o{ USUARIO : "cuenta de"
    USUARIO ||--o{ CODIGO_RECUPERACION_PASSWORD : "solicita"
    USUARIO ||--o{ CATALOGO_GASTO_TRABAJADOR : "tiene asignado"
    TIPO_DE_GASTO ||--o{ CATALOGO_GASTO_TRABAJADOR : "clasifica"
    PROYECTO ||--o{ CATALOGO_GASTO_TRABAJADOR : "se carga a"
    TIPO_DE_GASTO ||--o{ CATALOGO_PRODUCTO_SAT : "homologa"

    COMPANIA {
        int Id PK
        string Nombre
        string NombreCorto
        string RFC "único"
        string Actividad
        bool Activo
        datetimeoffset FechaCreacion
    }
    MARCA {
        int Id PK
        string Nombre
        string NombreCorto
        string RFC "único"
        int CompaniaId FK
        bool Activo
        datetimeoffset FechaCreacion
    }
    PROYECTO {
        int Id PK
        string Nombre
        string Notificacion "correo, opcional"
        int MarcaId FK
        bool Activo
        datetimeoffset FechaCreacion
    }
    ROL {
        int Id PK
        string Nombre "único"
        bool Activo
        datetimeoffset FechaCreacion
    }
    BANCO {
        int Id PK
        string Nombre "único"
        bool Activo
        datetimeoffset FechaCreacion
    }
    USUARIO {
        int Id PK
        string NombreCompleto
        string CorreoCorporativo "único"
        string PasswordHash
        int RolId FK
        int CompaniaId FK
        int MarcaId FK
        int ProyectoId FK
        decimal PresupuestoMensual
        int BancoId FK
        string NumeroCuenta "10 dígitos"
        string ClabeInterbancaria "18 dígitos"
        bool Activo
        int JobCandidateId "opcional, de sistema externo"
        datetimeoffset FechaCreacion
    }
    CODIGO_RECUPERACION_PASSWORD {
        int Id PK
        int UsuarioId FK
        string Codigo
        datetimeoffset FechaExpiracion
        bool Usado
        datetimeoffset FechaUso
        datetimeoffset FechaCreacion
    }
    TIPO_DE_GASTO {
        int Id PK
        string Nombre "único"
        bool Activo
        datetimeoffset FechaCreacion
    }
    CATALOGO_PRODUCTO_SAT {
        int Id PK
        string ClaveServicio "del CFDI"
        string Nombre
        int TipoDeGastoId FK
        bool Activo
    }
    CATALOGO_GASTO_TRABAJADOR {
        int Id PK
        int UsuarioId FK
        int TipoDeGastoId FK
        int ProyectoId FK
        decimal Monto
        datetimeoffset FechaCreacion
    }
```

### Validaciones de duplicados por tabla

| Tabla | Combinación que no puede repetirse |
|---|---|
| Compañía | RFC |
| Marca | RFC |
| Proyecto | Nombre + Marca (agregado el 4 nov 2026, ver [Desvíos](#desvíos-del-plan-original)) |
| Rol | Nombre |
| Banco | Nombre |
| Tipo de gasto | Nombre |
| Catálogo producto SAT | Clave de servicio + Tipo de gasto |
| Catálogo gasto trabajador | Usuario + Tipo de gasto |
| Usuario | Correo corporativo |

## API (endpoints)

Base: `/api`

### `AuthController`

| Método | Ruta | Descripción | Auth |
|---|---|---|---|
| POST | `/auth/login` | Inicia sesión; devuelve token JWT, nombre, correo y rol | Anónimo |
| POST | `/auth/olvide-contrasena` | Inicia el flujo de recuperación: genera código, desactiva la cuenta temporalmente y envía el código por correo (hoy: se consulta directo en BD). Devuelve error si el correo no existe. | Anónimo |
| GET | `/auth/existe-correo?correo=...` | Valida en vivo si un correo ya está registrado (usado por el Login para el ✓/✗) | Anónimo |
| POST | `/auth/activar-cuenta` | Valida código + nueva contraseña, reactiva la cuenta | Anónimo |
| GET | `/auth/me` | Devuelve los datos del usuario autenticado (del token) | JWT |
| GET | `/auth/solo-admin` | Endpoint de prueba, solo rol Administrador | JWT + Rol Administrador |

### `UsuariosController` (CRUD)

| Método | Acción | Descripción |
|---|---|---|
| GET | Listar | Lista de usuarios (vista resumida para tabla) |
| GET | Obtener por id / Detalle | Datos completos de un usuario (para el modal de solo lectura y para precargar el modal de edición) |
| POST | Crear | Alta de usuario (valida correo único, rol/compañía/marca/proyecto/banco existentes) |
| PUT | Actualizar | Edición de usuario (valida correo único, permite cambiar compañía/marca/proyecto) |
| PATCH | Cambiar estado | Activa o desactiva un usuario (usado por el toggle del listado) |

### Catálogos (`CatalogosController`, uno por catálogo: Compañías, Marcas, Proyectos, Roles, Bancos, Tipos de gasto, Productos SAT, Gasto por trabajador)

Cada catálogo expone el mismo patrón:

| Método | Acción |
|---|---|
| GET | Listar (solo activos, para selects) |
| GET | Listar admin (todos, para la tabla de administración) |
| POST | Crear |
| PUT | Actualizar |
| PATCH | Cambiar estado (activar/desactivar) |

## Pantallas (Angular)

| Pantalla | Ruta / componente | Notas |
|---|---|---|
| Login | `/login` | Rediseñado: validación en vivo del correo (✓/✗ contra BD con debounce de 450ms), contraseña se marca en verde al perder el foco si tiene contenido, toggle "Recordar/No recordar" que guarda el correo en `localStorage` |
| Recuperar contraseña | `/recuperar-contrasena` | Flujo de 2 pasos: solicitar código → capturar código y nueva contraseña, con barra de nivel de seguridad y validación de coincidencia |
| Inicio | `/inicio` | Pantalla de bienvenida tras el login |
| Listado de usuarios | `/usuarios` | Tabla con búsqueda con autocompletado, orden por columna, paginación de 21, toggle verde/rojo de activar-desactivar en la columna Estado |
| Alta de usuario | Modal (`UsuarioAltaDialog`) | Se abre desde "+ Nuevo usuario" en el listado; combos en cascada Compañía→Marca→Proyecto, reglas de contraseña en vivo, Presupuesto mensual con formato de moneda |
| Editar usuario | Modal (`UsuarioEditarDialog`) | Mismo formulario que Alta (sin contraseña), precargado; Presupuesto mensual con el mismo formato de moneda |
| Detalle de usuario | Modal (`UsuarioDetalleDialog`) | Solo lectura |
| Catálogos (8) | Modal por catálogo (`*-dialog`) | Mismo patrón: modo edición de un registro o alta de hasta 11 registros en una sola acción con el botón "+" |
| Menú lateral | `SidebarNav` dentro de `Layout` | Colapsable, ícono hamburguesa fijo a la derecha, se muestra en todas las rutas protegidas |

## Desvíos del plan original

Estos 6 elementos no estaban contemplados en el alcance original de 27 días y alargaron el cierre a 37 días (ver tablero):

1. **Corrección de bug de compilación** en el backend.
2. **Recuperación de contraseña** (backend + pantallas) — no estaba separada como tarea propia.
3. **Corrección de modelo de datos**: se quitó una llave foránea compuesta (`UsuarioId`, `ProyectoId`) en `CatalogoGastoTrabajador` que bloqueaba editar el proyecto de un usuario.
4. **Menú lateral de navegación global** (colapsable, aplicado a todas las pantallas vía un componente `Layout` compartido).
5. **Alta de usuario convertida de pantalla a modal**, para ser consistente con el resto de catálogos.
6. **Formato de moneda + 2 decimales forzados** (Presupuesto mensual / Monto) y **toggle verde/rojo** para activar/desactivar, en vez de botones de icono.

Adicionalmente, durante las pruebas de cierre del módulo (4 nov 2026) se encontraron y corrigieron 3 pendientes más:

7. **"Recordar usuario"** no existía — se agregó como toggle en el Login.
8. **Recuperar contraseña con correo inexistente** dejaba avanzar sin avisar — ahora valida contra la base de datos y devuelve `"Ese usuario no existe, verificar nuevamente o contacta al Administrador"`.
9. **Proyecto duplicado** (mismo nombre + misma marca) se podía insertar sin error — se agregó la misma validación de duplicados que ya tenían Banco, Rol, etc.

## Pruebas realizadas

Checklist de 8 casos de prueba end-to-end, ejecutada el 4 de noviembre de 2026:

| # | Caso | Resultado |
|---|---|---|
| 1 | Login (correcto, contraseña incorrecta, correo incorrecto) | ✅ Pasó |
| 2 | Usuario inactivo no puede iniciar sesión | ✅ Pasó |
| 3 | Recuperar contraseña (código inválido, contraseñas que no coinciden, flujo completo) | ✅ Pasó tras corregir el caso de correo inexistente |
| 4 | Menú lateral en todas las pantallas | ✅ Pasó |
| 5 | Alta de usuario en modal | ✅ Pasó |
| 6 | Editar usuario y cambiar compañía/marca/proyecto | ✅ Pasó |
| 7 | Activar/Desactivar desde el toggle del listado | ✅ Pasó |
| 8 | Catálogos con alta múltiple (+) | ✅ Pasó tras corregir la validación de Proyecto duplicado |

Con las 3 correcciones aplicadas (recordar usuario, correo inexistente, proyecto duplicado), el módulo se da por **cerrado**.
