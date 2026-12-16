# EduNation — Tarea 3: despliegue y verificación del entorno alojado

Fecha: 2026-12-14
Entorno: MonsterASP — `https://edunation.runasp.net` (sitio público alojado; ver límite del plan en `docs/deployment/monsterasp-demo.md`)
Base de datos: `db84142`

## Resultado

**Tarea 3 completada para el despliegue alojado.** Se aplicó la migración de mensajería, se corrigió la provisión de roles para instituciones existentes y futuras, se publicó el paquete actualizado y se verificaron la aplicación, la base de datos, los permisos y los endpoints públicos. Este resultado no constituye aprobación para uso comercial ni para almacenar datos personales reales.

## Base de datos y migraciones

- Historial de EF Core: 51 migraciones aplicadas.
- Última migración: `20261214190000_ProvisionRolesForExistingInstitutionMemberships`.
- Tablas de mensajería presentes: `InstitutionConversations`, `InstitutionConversationParticipants`, `InstitutionMessages`.
- Roles del sistema provisionados en `DEFAULT` y `EDUNATION-DEMO`: Owner, Admin, Coordinator, Teacher, Student y Guardian.
- En `EDUNATION-DEMO`, las seis membresías existentes quedaron vinculadas a su rol correspondiente; no se cambiaron los usuarios ni sus membresías.
- Owner, Admin, Coordinator y Teacher tienen `messages.read` y `messages.send`; Student y Guardian no reciben esos permisos.
- `Security.TenantIsolationPolicy` permanece habilitada con 195 predicados.

## Despliegue del sitio alojado en MonsterASP

- Paquete publicado: `EduNation-MonsterAsp-task3-role-fix-20261214.zip`.
- ZIP cargado y extraído en `/wwwroot`; MonsterASP confirmó `Done`, 124 archivos, 87.3 MB.
- Se activaron las opciones de sobrescritura y reinicio del application pool durante la extracción.
- El archivo `EduNation.API.dll` y la configuración del sitio permanecen presentes en el directorio de aplicación.
- La aplicación y la pantalla `/login` responden HTTP 200 después del despliegue.

## Pruebas

- Backend: 372 pruebas, 365 aprobadas, 7 omitidas, 0 fallidas.
- Se añadió una prueba de integración que verifica los endpoints de mensajería: Owner/Admin/Coordinator/Teacher reciben acceso; Student/Guardian reciben 403.
- Frontend: 70 pruebas aprobadas; compilación de producción correcta; lint con 0 advertencias y 0 errores.
- Newman contra el sitio alojado: 4 solicitudes, 5 aserciones, 0 fallos.
  - `/` — HTTP 200.
  - `/api/messages` sin autenticación — HTTP 401.
  - `/api/finance` — HTTP 404.
  - `/api/my-finance` — HTTP 404.
- Playwright confirmó la carga de la pantalla de inicio de sesión y los campos de acceso.

## Backup

- Archivo: `artifacts/db84142-production-pre-task3-20261214.bak` (10,670,080 bytes).
- `RESTORE VERIFYONLY` en SQL Server Express confirmó: `The backup set on file 1 is valid.`
- SQL Server mostró avisos sobre las rutas originales `D:\Services\MSSQL\Data`; para restaurar en otra instancia habrá que especificar rutas destino con `WITH MOVE`.

## Alcance financiero

Finanzas continúa deshabilitado y marcado como **«Próximamente»**. Los endpoints `/api/finance` y `/api/my-finance` no están publicados (HTTP 404). No se habilitó ni se amplió el módulo financiero.

## Seguridad y repositorio

- No se imprimieron ni incorporaron secretos al informe.
- Los cambios de las tareas 1, 2 y 3 se publicaron en GitHub en la rama `main` mediante el commit `cd962ff0f819bbffd6bfc341e5d3e91ba10b0d4a` (`feat: complete messaging reports and production role provisioning`).
- En esa sincronización, `main` quedó alineada con el repositorio local y el árbol de trabajo quedó limpio.
- Se excluyeron archivos auxiliares de sesión local de Brave/Playwright, capturas temporales y secretos; no se versionó el backup de la base alojada.
- La migración de backfill no elimina roles ni asignaciones en `Down`, para evitar borrar cambios administrativos posteriores.

## Clasificación del entorno y límites del hosting

La guía operativa `docs/deployment/monsterasp-demo.md` identifica el plan MonsterASP Free como un entorno de demostración, no apto para cargas de producción ni para procesar datos personales reales. Por tanto, esta auditoría acredita el despliegue técnico y las comprobaciones descritas para el sitio alojado, pero no certifica un go-live comercial. Mantener únicamente datos sintéticos y completar una migración a un hosting/plan autorizado antes de operar con instituciones reales.

## Alcance y límites de la validación autenticada

La correspondencia de roles y permisos se verificó directamente en la base alojada bajo el contexto RLS de `EDUNATION-DEMO`. La respuesta HTTP esperada por rol (Owner/Admin/Coordinator/Teacher permitidos; Student/Guardian denegados) se verificó mediante la prueba de integración automatizada en el host de pruebas. No se inició sesión en las seis cuentas demo reales del sitio alojado durante esta ejecución, porque sus contraseñas/MFA no están disponibles en los secretos locales; no se generaron tokens de suplantación ni se eludió MFA.

## Revalidación de cierre — 2026-12-16

- Backend: dotnet build EduNation.slnx -m:1 /p:BuildInParallel=false — compilación correcta, 0 advertencias y 0 errores.
- Backend: dotnet test EduNation.slnx -m:1 /p:BuildInParallel=false --no-build — 373 pruebas totales: 366 aprobadas, 7 omitidas, 0 fallidas. Las siete omitidas son pruebas que requieren SQL Server y configuración de integración específica; no se cuentan como verificadas por esta ejecución local.
- Frontend: npm run build — compilación de producción correcta.
- Frontend: Vitest — 21 archivos y 73 pruebas aprobadas.
- Frontend: npm run lint — 0 advertencias y 0 errores.
- Playwright en Brave con API local y base EduNationE2E: 9/9 pruebas aprobadas. Incluye MFA y acceso de Owner, Admin, Coordinator y SuperAdmin; acceso de Student, Guardian y Teacher; y transferencia/recuperación de propiedad. Una respuesta 429 temporal durante el acceso de Teacher fue recuperada por el reintento automático, y la suite terminó con código 0.
- MFA E2E: validación del almacén local DPAPI completada con un secreto sintético; escritura/cifrado y generación TOTP de seis dígitos aprobados. Las credenciales MFA reales del sitio alojado no se utilizaron ni se modificaron.
- SuperAdmin: pruebas de integración de endpoints globales 2/2 aprobadas y pruebas de componente del panel 5/5 aprobadas. El panel incorpora edición y desactivación lógica de instituciones, consulta/revocación de accesos temporales y motivos obligatorios auditables. Los endpoints globales rechazan el contexto SuperAdmin con alcance institucional.
- Newman contra el sitio alojado: 4 solicitudes, 5 aserciones, 0 fallos. / respondió HTTP 200; /api/messages sin autenticación respondió 401; /api/finance y /api/my-finance respondieron 404.
- La prueba del sitio alojado fue de solo lectura. No se iniciaron sesiones con cuentas demo reales, no se crearon ni modificaron datos de la base alojada y no se aplicaron migraciones a esa base.
- La migración 20261215023341_AllowEmailReuseAfterTeacherDeactivation permanece pendiente de aplicación en el sitio alojado. Debe desplegarse junto con la versión que la requiere, tras el procedimiento habitual de respaldo y verificación.
- Finanzas continúa fuera del alcance de esta entrega y debe mostrarse como «Próximamente». No implementar informes financieros ni consolidación de movimientos.
- No se ha desplegado esta nueva versión en MonsterASP. El smoke test público confirma el estado del paquete actualmente alojado, no las nuevas funciones locales.

## Estado posterior a la sincronización y preparación de despliegue — 2026-12-16

- Commit de cierre: d84106e5fc4e0fd589175843bc2d76beac2e4bf6 (feat: complete SuperAdmin controls and Task 3 validation).
- Push completado a origin/main. La rama local main y origin/main quedaron en el mismo commit; árbol de trabajo limpio en el momento de la sincronización.
- La revisión de archivos modificados no detectó patrones de credenciales y git diff --cached --check terminó sin errores. No se incluyeron vaults, secretos, resultados de pruebas ni artefactos locales.
- Paquete MonsterASP preparado localmente en artifacts/EduNation-MonsterAsp.zip: 30,052,688 bytes y 134 entradas. Se verificó que contiene EduNation.API.dll, wwwroot/index.html y los assets de React. Los tres appsettings publicados no contienen cadenas de conexión ni claves JWT.
- Script SQL idempotente preparado en artifacts/monsterasp-database.sql: 227,283 bytes. Incluye la migración 20261215023341_AllowEmailReuseAfterTeacherDeactivation y no contiene credenciales de conexión. La herramienta dotnet-ef se alineó con EF Core 10.0.16 y el script se regeneró sin advertencias de versión.
- Los artefactos de despliegue permanecen en artifacts/, excluidos de Git. No se han cargado al panel MonsterASP ni se ha ejecutado el SQL contra la base alojada.

## Pendientes para el cierre definitivo

1. Recibir autorización explícita para sustituir la versión del sitio público de demostración en MonsterASP.
2. Antes de importar el SQL idempotente, verificar el backup reciente de la base alojada y aprobar la aplicación de la migración pendiente. No ejecutar cambios de esquema sin esa autorización.
3. Tras el despliegue aprobado, verificar /, /login, /health/live, /health/ready, el panel SuperAdmin y los endpoints públicos con pruebas de solo lectura.
4. Mantener la demo limitada a datos sintéticos según las restricciones del plan MonsterASP Free. Finanzas e informes financieros continúan marcados como «Próximamente».