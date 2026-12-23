# Módulo 3 — Organizaciones y centros de costo

Estado: **✅ Completo** · Probado el 7 nov 2026 (5 casos de prueba end-to-end, ver [Pruebas realizadas](#pruebas-realizadas))

## Índice

1. [Reglas de negocio](#reglas-de-negocio)
2. [Historias de usuario](#historias-de-usuario)
3. [Modelo de datos](#modelo-de-datos)
4. [Migración de datos existentes](#migración-de-datos-existentes)
5. [API (endpoints)](#api-endpoints)
6. [Pantallas (Angular)](#pantallas-angular)
7. [Desvíos del plan original](#desvíos-del-plan-original)
8. [Pruebas realizadas](#pruebas-realizadas)

---

## Reglas de negocio

- Un **Centro de Costo** pertenece a una sola **Marca** y, opcionalmente, a un **Proyecto** (si no tiene Proyecto, es transversal a toda la Marca).
- Cada **Usuario** pertenece a **un solo Centro de Costo a la vez** (relación 1:1). Si el usuario cambia de Marca o de Proyecto, su asignación a Centro de Costo se libera y debe volver a asignarse.
- **Modelo de presupuesto en dos niveles:**
  - `PresupuestoTotal` — el techo del Centro de Costo completo.
  - `CuotaIndividual` — la porción de ese techo que corresponde a cada Usuario asignado.
  - La suma exacta de todas las `CuotaIndividual` de los usuarios activos asignados **debe ser igual** al `PresupuestoTotal` del Centro de Costo (ni más, ni menos).
- **Tipo de ciclo:**
  - `RecurrenteMensual` — el presupuesto se repite automáticamente cada mes, sin fechas. Es el valor por defecto y el que usan los Centros de Costo migrados.
  - `UnicoUso` — exige `FechaInicioCiclo` y `FechaFinCiclo`, con la fecha fin posterior a la fecha inicio. Pensado para proyectos con presupuesto de una sola vez.
- **Mecanismo de excepción al presupuesto** (documentado para este módulo, su ejecución se construirá en el módulo de Aprobaciones): si un usuario necesita gastar más de su `CuotaIndividual`, un Aprobador Ejecutivo puede autorizar el excedente. Al autorizarlo, tanto la `CuotaIndividual` del usuario como el `PresupuestoTotal` del Centro de Costo **crecen juntos** por la misma diferencia — así el aumento no le quita margen a los demás usuarios del mismo Centro de Costo.
- El **Responsable** de un Centro de Costo es opcional por ahora (campo preparado para flujos de aprobación futuros).
- Solo se pueden asignar a un Centro de Costo usuarios **activos** de la misma Marca que aún no tengan otro Centro de Costo asignado (salvo que ya pertenezcan a ESE mismo Centro de Costo, en edición).
- Un Centro de Costo **no se puede desactivar** si todavía tiene usuarios activos asignados.
- Validación de duplicados: **Nombre + Marca** no se puede repetir, y **Código** (cuando se captura) es único en todo el sistema.

## Historias de usuario

| Como... | Quiero... | Para... |
|---|---|---|
| Administrador | crear un Centro de Costo con su presupuesto total y los usuarios que lo integran, cada uno con su cuota | controlar cuánto puede gastar cada grupo de personas |
| Administrador | que el sistema valide que la suma de las cuotas individuales sea exactamente igual al presupuesto total | evitar que el presupuesto quede descuadrado desde la captura |
| Administrador | elegir si el Centro de Costo es recurrente cada mes o de único uso con fechas definidas | reflejar presupuestos permanentes y presupuestos de proyectos puntuales |
| Administrador | ver en el formulario, en tiempo real, cómo va la suma de cuotas contra el presupuesto total | corregir antes de intentar guardar |
| Administrador | que solo aparezcan en el selector los usuarios activos de la marca elegida que no tengan ya otro Centro de Costo | no asignar por error a alguien que no corresponde |
| Administrador | ver un aviso claro cuando no haya usuarios disponibles para asignar | entender por qué el selector está vacío, en vez de pensar que es un error |
| Administrador | editar un Centro de Costo existente, agregando, quitando o cambiando la cuota de sus usuarios | mantener el presupuesto actualizado mes a mes |
| Administrador | activar o desactivar un Centro de Costo con un toggle desde el listado | gestionar su ciclo de vida sin perder de vista el resto del listado |
| Administrador | que el sistema me impida desactivar un Centro de Costo que aún tiene usuarios activos | no dejar usuarios sin presupuesto asignado por accidente |
| Administrador | ver el detalle completo de un Centro de Costo, incluyendo todos sus usuarios y cuotas, sin poder editarlo | consultar información sin riesgo de modificarla por error |
| Administrador | que mis presupuestos mensuales existentes por usuario se conviertan automáticamente en Centros de Costo por Proyecto al entrar este módulo | no perder la información que ya tenía capturada |

## Modelo de datos

```mermaid
erDiagram
    MARCA ||--o{ CENTRO_COSTO : "tiene"
    PROYECTO ||--o{ CENTRO_COSTO : "agrupa (opcional)"
    USUARIO ||--o| CENTRO_COSTO : "es responsable de (opcional)"
    CENTRO_COSTO ||--o{ USUARIO : "tiene asignados"

    CENTRO_COSTO {
        int Id PK
        string Nombre
        string Codigo "único, opcional"
        int MarcaId FK
        int ProyectoId FK "opcional, transversal si es NULL"
        decimal PresupuestoTotal
        string TipoCiclo "RecurrenteMensual | UnicoUso"
        date FechaInicioCiclo "solo si UnicoUso"
        date FechaFinCiclo "solo si UnicoUso"
        int ResponsableUsuarioId FK "opcional"
        bool Activo
        datetimeoffset FechaCreacion
    }
    USUARIO {
        int Id PK
        int CentroCostoId FK "opcional, nullable"
        decimal CuotaIndividual "opcional, nullable"
    }
```

> Nota: `USUARIO` ya existía desde el módulo de Autenticación/Usuarios; aquí solo se le agregaron las columnas `CentroCostoId` y `CuotaIndividual`.

### Validaciones de duplicados

| Tabla | Combinación que no puede repetirse |
|---|---|
| Centro de Costo | Nombre + Marca |
| Centro de Costo | Código (solo entre los que sí tienen código capturado) |

### Invariante de negocio (validada en la capa de aplicación, no por constraint SQL)

```
SUM(CuotaIndividual de usuarios activos asignados al Centro de Costo) == PresupuestoTotal
```

## Migración de datos existentes

Antes de este módulo, cada Usuario tenía su propio `PresupuestoMensual` individual. Para no perder esa información:

1. Se creó **un Centro de Costo por Proyecto** (no por Usuario), agrupando a todos los usuarios activos de ese Proyecto.
2. El `PresupuestoTotal` del Centro de Costo se calculó como la **suma** de los `PresupuestoMensual` de esos usuarios.
3. Cada usuario migrado recibió como `CuotaIndividual` exactamente su `PresupuestoMensual` anterior — así la suma cuadra automáticamente desde el día uno.
4. Los centros de costo migrados quedaron como `TipoCiclo = RecurrenteMensual` (se repiten igual cada mes).
5. La migración corrió dentro de una transacción con validación posterior (`SUM(CuotaIndividual) == PresupuestoTotal` por cada Centro de Costo); si algo no cuadraba, se revertía todo (`ROLLBACK`) sin dejar datos a medias.

**Resultado real de la migración (5 nov 2026):** 3 Centros de Costo creados, 8 usuarios activos migrados correctamente, 0 usuarios inactivos sin Centro de Costo por revisar.

## API (endpoints)

Base: `/api`

### `CatalogosController` — Centros de Costo

| Método | Ruta | Descripción | Auth |
|---|---|---|---|
| GET | `/catalogos/centros-costo` | Lista resumida (solo activos), para selects | JWT |
| GET | `/catalogos/centros-costo/admin` | Lista completa con usuarios asignados, para la tabla de administración | JWT + Rol Administrador |
| POST | `/catalogos/centros-costo` | Crea un Centro de Costo junto con sus usuarios y cuotas en una sola petición (valida marca/proyecto/responsable, tipo de ciclo y fechas, usuarios elegibles, y que la suma de cuotas sea exacta) | JWT + Rol Administrador |
| PUT | `/catalogos/centros-costo/{id}` | Actualiza un Centro de Costo existente (libera usuarios que ya no estén en la lista, reasigna los que siguen o son nuevos) | JWT + Rol Administrador |
| PATCH | `/catalogos/centros-costo/{id}/activar` | Activa un Centro de Costo | JWT + Rol Administrador |
| PATCH | `/catalogos/centros-costo/{id}/desactivar` | Desactiva un Centro de Costo; rechaza la operación si todavía tiene usuarios activos asignados | JWT + Rol Administrador |

### `UsuariosController` (ajuste)

El listado general de Usuarios (`GET /usuarios`) ahora también expone `marcaId`, `centroCostoId` y `cuotaIndividual` por usuario, para que el formulario de Centro de Costo pueda filtrar usuarios elegibles sin pegarle a un endpoint aparte.

## Pantallas (Angular)

| Pantalla | Ruta / componente | Notas |
|---|---|---|
| Listado de centros de costo | `/centros-costo` | Tabla con búsqueda con autocompletado, orden por columna, paginación, toggle verde/rojo de activar/desactivar en la columna Estado |
| Nuevo / Editar centro de costo | Modal (`CentroCostoDialog`) | Combos en cascada Marca→Proyecto, selector de Tipo de ciclo con fechas condicionales, lista dinámica de usuarios asignados (hasta 15) con su cuota, indicador en vivo de "Suma / Presupuesto" en verde o rojo, aviso cuando no hay usuarios disponibles para asignar; Presupuesto total y Cuota individual con formato de moneda ($X,XXX.XX) igual que el resto del sistema |
| Detalle de centro de costo | Modal (`CentroCostoDetalleDialog`) | Solo lectura: datos generales del centro más la tabla completa de usuarios asignados y sus cuotas |
| Menú lateral | `SidebarNav` | Se agregó la entrada "Centros de Costo" |

## Desvíos del plan original

1. **Diseño re-trabajado en vivo con el usuario dueño del proyecto**: el diseño inicial proponía un Centro de Costo por Usuario; se cambió a **un Centro de Costo por Proyecto** con el modelo de dos niveles (`PresupuestoTotal` + `CuotaIndividual`), que refleja mejor cómo se maneja el presupuesto real de la empresa.
2. **Filtrado NULL en SQL Server**: el índice único de `Codigo` fallaba porque SQL Server trata múltiples `NULL` como duplicados entre sí. Se corrigió con un índice único **filtrado** (`WHERE Codigo IS NOT NULL`), que permite capturar el código opcionalmente sin bloquear a los registros que no lo tienen.
3. **Botón "+ Nuevo centro de costo" no abría el modal**: `MAT_DIALOG_DATA` llega como `null` (no `{}`) cuando el modal se abre sin datos; el código leía una propiedad de `data` antes de validar que existiera. Se corrigió pasando siempre un objeto de datos, aunque esté vacío, al crear.
4. **Usuarios inactivos podían asignarse a un Centro de Costo nuevo**: el filtro de usuarios elegibles no excluía usuarios inactivos. Se agregó esa condición al filtro.
5. **El toggle de desactivar ocultaba todo el listado al fallar**: cuando el backend rechazaba la desactivación (por tener usuarios activos asignados), el mensaje de error se mostraba en el mismo lugar que el mensaje de "no se pudo cargar", ocultando la tabla completa. Se separó en un aviso propio que se muestra encima de la tabla sin ocultarla, y el toggle se revierte visualmente a su estado real.
6. **Se agregó pantalla de Detalle** (solo lectura) para Centros de Costo, no contemplada originalmente, para ser consistente con el patrón ya usado en Usuarios.

## Pruebas realizadas

Checklist de 5 casos de prueba end-to-end, ejecutada el 7 de noviembre de 2026:

| # | Caso | Resultado |
|---|---|---|
| 1 | Validación: la suma de cuotas individuales no coincide con el presupuesto total | ✅ Pasó — bloquea el guardado con mensaje claro |
| 2 | Validación de fechas en Tipo de ciclo "Único uso" (fechas obligatorias, fecha fin posterior a fecha inicio) | ✅ Pasó |
| 3 | Edición de un Centro de Costo (incluyendo los migrados) | ✅ Pasó |
| 4 | Activar / Desactivar — bloqueo si tiene usuarios activos asignados, y usuarios inactivos excluidos del selector al crear | ✅ Pasó tras corregir el manejo del error en el listado y el filtro de usuarios inactivos |
| 5 | Validación de Nombre + Marca duplicados | ✅ Pasó — comportamiento confirmado como correcto (no bug): si todos los usuarios de la marca ya están asignados a otro Centro de Costo, el selector queda vacío con un aviso explicativo |

Con las correcciones aplicadas (toggle sin perder el listado, usuarios inactivos excluidos, aviso de selector vacío, formato de moneda en Presupuesto total y Cuota individual, y pantalla de Detalle agregada), el módulo se da por **cerrado**.
