# Control de Gastos — Documentación del proyecto

Sistema propio de control de gastos (reemplazo del portal de Mendel), construido con:

- **Front end:** Angular 17+ (standalone components, signals, Angular Material)
- **Back end:** C# / .NET 10, arquitectura limpia (Domain, Application, Infrastructure, Api), Entity Framework Core, JWT
- **Base de datos:** SQL Server (`LeGrandGastos` en `EMEMTYPRO1121\SQLEXPRESS`)

Cada módulo del sistema sigue el mismo orden de construcción: reglas de negocio e historias de usuario → modelo de datos y script SQL → API en C# → pantallas en Angular → pruebas y documentación.

## Estado del proyecto

El avance día a día, con checklist, Gantt y pruebas realizadas, se lleva en el tablero de seguimiento (HTML, fuera de este repo).

## Módulos

| # | Módulo | Estado | Documentación |
|---|--------|--------|----------------|
| 1 | Preparación de entorno | ✅ Completo | — |
| 2 | Autenticación, usuarios, roles y permisos | ✅ Completo | [`01-autenticacion-usuarios.md`](./01-autenticacion-usuarios.md) |
| 3 | Organizaciones y centros de costo | 🔜 Próximo | — |
| 4 | Tarjetas y límites | ⏳ Pendiente | — |
| 5 | Gastos y comprobantes | ⏳ Pendiente | — |
| 6 | Flujo de aprobaciones | ⏳ Pendiente | — |
| 7 | Reportes y dashboard | ⏳ Pendiente | — |
| 8 | Cierre y documentación final | ⏳ Pendiente | — |

## Decisiones técnicas generales

- El backend corre sobre **.NET 10** (no .NET 8 como se planeó originalmente), porque es la versión ya instalada en la máquina de desarrollo.
- El envío real de correo (SMTP) se deja a propósito para el final del proyecto. Mientras tanto, los códigos de recuperación de contraseña se consultan directo en la tabla `CodigosRecuperacionPassword`.
- Estructura organizacional: **Compañía → Marca (con RFC propio) → Proyecto**. Cada usuario pertenece a una sola Marca y un solo Proyecto.
- 5 roles: Administrador, Aprobador Coordinador, Aprobador Ejecutivo, Supervisor, Usuario.
