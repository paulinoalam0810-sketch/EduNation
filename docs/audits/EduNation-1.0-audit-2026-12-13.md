# EduNation 1.0 — auditoría técnica

> **Nota histórica:** este informe refleja el estado observado el 13-12-2026, antes de completar las tareas 2 y 3. Sus pendientes de informes, mensajería, migraciones y despliegue fueron superados o actualizados por las auditorías posteriores. Para el estado vigente consulta [Tarea 2](EduNation-task2-implementation-2026-12-14.md), [Tarea 3](EduNation-task3-deployment-2026-12-14.md) y la [lista de preparación](../deployment/production-readiness-checklist.md). No interpretes este snapshot como estado actual.


**Fecha:** 2026-12-13
**Alcance:** repositorio local, SQL Server local, pruebas automatizadas y disponibilidad pública.
**Límite:** no se aplicaron migraciones ni se desplegó código en MonsterASP.

## Resumen ejecutivo

EduNation tiene una base funcional sólida. La solución compila y las pruebas automatizadas pasan, incluyendo pruebas específicas de SQL Server. No obstante, todavía no se puede declarar lista la versión 1.0 para producción: la base de datos desplegada no fue inspeccionada directamente, falta una validación UI completa por rol y quedan pendientes operativos y funcionalidades de informes/comunicación.

## 1. Base de datos y migraciones

- SQL Server local EduNation: 49 migraciones registradas y aplicadas.
- SQL Server local EduNationE2E: 49 migraciones registradas.
- Los dos catálogos locales corresponden a SQL Server Express del equipo de desarrollo.
- GET /health/ready en el despliegue público respondió HTTP 200; esto confirma conectividad con la base de datos, no la correspondencia exacta de migraciones.
- **Pendiente:** consultar __EFMigrationsHistory en la base de datos de MonsterASP con una identidad de solo lectura o de migración autorizada. No se dispone de esa conexión desde el equipo local.

No se ejecutó database update ni se alteró el esquema de ninguna base de datos.

## 2. Pruebas SQL Server y aislamiento multiinstitucional

Resultado final del conjunto backend con los tres grupos de pruebas SQL Server habilitados:

- 365 pruebas superadas.
- 0 fallidas.
- 0 omitidas.
- Incluye pruebas de Row-Level Security, bloqueo de escrituras entre tenants, contexto de sesión SQL y permisos del principal de aplicación.

Las pruebas SQL que escriben datos usan transacciones y revierten los cambios al terminar.

## 3. Roles, permisos y MFA

La suite backend cubre, entre otros:

- Matriz de permisos de roles institucionales.
- Restricciones de Owner, Admin, Coordinator, Teacher, Student y Guardian.
- Protección contra escalamiento de privilegios.
- Transferencia de propiedad y protección del último Owner.
- MFA para SuperAdmin y roles con permisos sensibles.
- Aislamiento de membresías y datos institucionales.

**Pendiente:** completar la verificación visual de los siete perfiles en un entorno E2E limpio. Los E2E administrativos existentes usan cuentas locales @edunation.test; el seeder de la demo pública utiliza @access.edunation.test. Las bases locales de E2E inspeccionadas tienen registros de outbox y no tienen catálogo/asignaciones de roles listo para que el seeder las complete; el seeder se niega deliberadamente a continuar cuando el outbox no está vacío. No se ejecutaron pruebas administrativas que pudieran dejar cambios de roles o MFA sin restaurar.

## 4. Interfaz y operaciones

Comprobaciones ejecutadas:

- 69 pruebas frontend superadas en 19 archivos.
- Oxlint: 0 errores y 0 advertencias.
- Build TypeScript/Vite: correcto.
- Playwright/Brave: prueba de acceso a la pantalla de inicio de sesión, 1/1 superada.

Rutas existentes revisadas: estudiantes, docentes, académico, secciones, horarios, matrículas, asistencia, calificaciones, documentos, privacidad, finanzas, institución, miembros, roles y SuperAdmin.

Hallazgos:
- La barra global Buscar... aparece como campo visual sin interacción implementada.
- No se encontró una pantalla dedicada de informes.
- No se encontró una pantalla ni API de conversaciones/mensajería interna.
- La interfaz de notificaciones sí está integrada en la barra superior.

La prueba de login no equivale a una validación funcional completa de cada formulario, botón y operación de cada módulo.

## 5. Informes y comunicación

Implementado:
- API de resumen académico por período.
- API de resumen de asistencia por período.
- Indicadores académicos y de asistencia en el dashboard.
- Centro de notificaciones institucionales.
- Cola de salida de correo y servicio SMTP configurable.

Pendiente de producto:
- Pantalla de informes con filtros y exportación PDF/Excel.
- Informes financieros y estados de cuenta institucionales consolidados.
- Historiales académicos imprimibles.
- Mensajería/conversaciones entre docentes, estudiantes y tutores.

La mensajería interna no debe confundirse con las notificaciones automáticas existentes.

## 6. Seguridad y preparación de producción

### Dependencias locales

Se actualizaron referencias .NET a 10.0.16 en API, Infrastructure, pruebas y proyecto de validación EF; también se fijó Microsoft.Bcl.Cryptography en 10.0.16.

Resultado de dotnet list package --vulnerable --include-transitive:
- API: sin paquetes vulnerables.
- Application.Tests: sin paquetes vulnerables.
- Application: sin paquetes vulnerables.
- Domain: sin paquetes vulnerables.
- Infrastructure: sin paquetes vulnerables.
- TestDataSeeder: sin paquetes vulnerables.

npm audit --omit=dev: 0 vulnerabilidades.

**Importante:** esto es una corrección local del código. No se ha desplegado. El runtime instalado en Windows sigue mostrando .NET 10.0.12; la instalación local del runtime 10.0.16 no se completó. La versión del runtime de MonsterASP tampoco se pudo verificar.

### Disponibilidad pública

Comprobaciones HTTP:
- Página principal: 200.
- /health/live: 200.
- /health/ready: 200.
- /api/auth/me sin autenticar: 401.
- /api/students sin autenticar: 401.

Se observaron HSTS, X-Frame-Options: DENY y Content-Security-Policy. /swagger devolvió el HTML de la SPA, no una interfaz Swagger; /openapi/v1.json no expuso el documento sin autenticación.

### Pendientes de go-live

- Verificar migraciones y permisos SQL en la base de datos desplegada.
- Confirmar AllowedHosts efectivo en producción; el valor base de appsettings.json es *.
- Confirmar secretos, JWT, Data Protection persistente y certificados.
- Confirmar almacenamiento privado S3 y análisis ClamAV requeridos por el código de producción.
- Configurar y verificar SMTP, SPF, DKIM y DMARC.
- Entorno staging independiente.
- Backups cifrados fuera del host y prueba real de restauración.
- Monitorización, logs centralizados y alertas.
- Definir RPO/RTO, soporte e incident response.
- Revisión legal/privacidad y prueba de seguridad independiente.
- Aprobación explícita antes de desplegar.

## Cambios realizados durante esta auditoría

- Actualización local de dependencias .NET a 10.0.16 y fijación de Microsoft.Bcl.Cryptography 10.0.16.
- No se crearon commits.
- No se desplegó código.
- No se aplicaron migraciones.
- No se modificaron credenciales ni cuentas de producción.
- Se conservaron los cambios locales que ya existían antes de la auditoría.

## Dictamen

**Estado: base técnica sólida; versión 1.0 aún no aceptada para producción.**

Los siguientes hitos prioritarios son: validar la base desplegada, completar pruebas UI por rol en un staging/E2E limpio, decidir e implementar informes/mensajería y cerrar backups, secretos, runtime y monitorización.


## Addendum — validación E2E aislada (2026-12-13)

Se creó la base local desechable `EduNationE2E_Validation_20261213` en SQL Server Express, con las 49 migraciones aplicadas. La política `Security.TenantIsolationPolicy` permaneció habilitada durante la siembra y las pruebas. No se modificaron las bases existentes `EduNation` ni `EduNationE2E`, y no se tocaron datos ni cuentas de producción.

La preparación de datos se ajustó únicamente en una copia temporal bajo `.validation`, para crear cada institución con su contexto de tenant correspondiente. Se generaron seis cuentas sintéticas `.test`, dos instituciones de prueba y datos académicos. Se verificó que el rol `Owner` tiene membresía en ambas instituciones y que `Coordinator`, `Teacher`, `Student` y `Guardian` solo pertenecen a la institución A.

Resultados Playwright/Brave contra la API y la base aislada:

- Owner: login y MFA correctos; administración de miembros, cambio/restauración de rol de Student, suspensión/reactivación e invitación/revocación superados.
- Coordinator: login y MFA correctos; acceso denegado a administración de miembros según permisos.
- SuperAdmin: login y MFA correctos.
- Transferencia de propiedad y retorno al Owner original: superado; se verificó que no se acumulan roles.
- Teacher: login, espacio docente y restricción de acceso administrativo superados.
- Student: login, espacio académico y restricción de acceso administrativo superados.
- Guardian: login, portal familiar y restricción de acceso administrativo superados.
- Admin: prueba intentada mediante promoción temporal de Coordinator; el flujo alcanzó la pantalla de códigos de recuperación, pero la confirmación MFA terminó en `Unauthorized`. No se marca como superado. La membresía de Coordinator se restauró a su rol original y se reinició su estado MFA.

El primer lote administrativo tuvo un fallo de secuenciación en la prueba de transferencia porque reutilizó una cuenta cuya MFA ya había quedado activada por una prueba anterior. La prueba de transferencia se ejecutó de forma independiente tras restablecer el estado MFA y pasó.

Las pruebas automatizadas previas siguen vigentes: 365 backend tests y 69 frontend tests aprobados; build, TypeScript y lint correctos. La suite de backend cubre permisos y seguridad de los siete roles.

**Pendientes que impiden cerrar completamente la Tarea 1:**

1. Repetir y aprobar el flujo visual del rol Admin; investigar el `Unauthorized` del paso de confirmación MFA.
2. Verificar `__EFMigrationsHistory` directamente en la base de producción. Las conexiones locales `DefaultConnection` y `MigrationConnection` apuntan a `ALAM-PC\\SQLEXPRESS`; no hay una conexión de solo lectura a la base MonsterASP configurada en User Secrets.

No se desplegó código, no se aplicaron migraciones en producción y no se creó ningún commit.


### Seguimiento posterior — perfil Admin y limpieza de pruebas

Se repitió el flujo Admin con el usuario sintético Coordinator promovido temporalmente a Admin en la base aislada. Esta vez el alta MFA y el inicio de sesión terminaron correctamente; la prueba falló después porque el enlace `Miembros y accesos` no apareció en la navegación. Por tanto, el problema anterior de `Unauthorized` no se reprodujo tras restablecer el estado de bloqueo, pero la visibilidad/acceso UI de Admin sigue sin aprobarse y requiere diagnóstico adicional de los claims `/auth/me` y la condición de navegación.

Al terminar, se restableció la cuenta sintética a `Coordinator`, `TwoFactorEnabled=0`, `AccessFailedCount=0`; se verificó la asignación en `UserInstitutionRoles` y `UserInstitutions`. Se detuvo la API local. No se modificó ningún usuario real ni ninguna base existente.


### Addendum — cierre de validaciones Admin y migraciones de producción (2026-12-13)

**Admin UI — aprobado en entorno aislado.** Se identificó que el intento anterior de Playwright levantaba Vite, pero no la API (`playwright.config.ts` solo inicia el servidor web y el proxy `/api` requiere `http://localhost:5261`). Por eso el fallo previo no demostraba un defecto de permisos o navegación: la API no estaba disponible para ese intento. Se inició la API apuntando explícitamente a la base local `EduNationE2E` y se ejecutó `Run-AdminUiAccessE2E.ps1` contra esa misma base. Resultado: `1 passed` (Brave, 11.4 s). La prueba verificó MFA, enlace `Miembros y accesos`, pantalla de administración de miembros y ausencia de la sección de transferencia de propiedad para Admin.

La limpieza del script terminó con código 0. Se verificó directamente en `EduNationE2E` que `coordinator@edunation.test` volvió a tener el rol `Coordinator` y `TwoFactorEnabled=0`. La API local se detuvo. No se cambiaron cuentas reales ni datos de producción.

**Migraciones de producción — discrepancia confirmada mediante conexión SQL de solo lectura.** Se configuró localmente `ConnectionStrings:ProductionReadOnly` en User Secrets y se consultó únicamente `dbo.__EFMigrationsHistory` en `db84142`. Resultado: producción tiene 46 migraciones; el proyecto local contiene 49. Las tres migraciones locales ausentes del historial de producción son:

- `20261203190000_AddTenantIsolationToFinanceAndSchedules`
- `20261204172909_EnforceSingleInstitutionRole`
- `20261204183106_PreservePreviousRoleForOwnershipTransfers`

Las 46 entradas registradas en producción muestran `ProductVersion=10.0.14`. La consulta no modificó datos ni esquema. No se ejecutó `database update`, no se aplicaron scripts SQL y no se desplegó código.

**Estado actualizado de la Tarea 1:** validación visual Admin completada y aprobada; paridad de migraciones de producción inspeccionada y discrepancia identificada. La base de producción no está sincronizada con las 49 migraciones locales. La Tarea 1 queda documentada, pero no se debe considerar la producción lista para go-live ni aplicar las tres migraciones sin revisar primero el plan de despliegue, backups y compatibilidad.
