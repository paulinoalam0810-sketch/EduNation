# EduNation

EduNation es una plataforma de gestión educativa multiinstitución. El backend está construido con ASP.NET Core y aplica aislamiento de datos por institución, identidad global, membresías, roles y permisos institucionales.

## Documentación

- [Índice de documentación](docs/README.md): arquitectura, configuración, operación, auditorías y estado del proyecto.
- [Auditoría de la Tarea 2](docs/audits/EduNation-task2-implementation-2026-12-14.md).
- [Cierre final de la Tarea 3 — 16/12/2026](docs/audits/EduNation-task3-final-2026-12-16.md).
- [Validación de aislamiento multiinstitucional - 17/12/2026](docs/audits/EduNation-tenant-isolation-validation-2026-12-17.md).
- [Publicación y smoke test - 17/12/2026](docs/audits/EduNation-release-2026-12-17.md).
- [Auditoría histórica de despliegue de la Tarea 3 — 14/12/2026](docs/audits/EduNation-task3-deployment-2026-12-14.md).
- [Configuración de producción](docs/deployment/production-configuration.md).
- [Lista de preparación para producción](docs/deployment/production-readiness-checklist.md).

## Funcionalidades implementadas

- API para gestionar estudiantes, profesores, cursos, secciones, períodos académicos, matrículas, horarios semanales, asistencia y calificaciones.
- Arquitectura multiinstitución con aislamiento por `InstitutionId`, filtros globales de EF Core y SQL Server Row-Level Security.
- Integridad referencial entre instituciones mediante claves y relaciones compuestas.
- Identidad global con ASP.NET Core Identity y correo único global.
- Membresías de usuarios en varias instituciones; cada usuario mantiene un único rol por institución. Owner es un rol exclusivo y no se combina con Admin.
- Roles iniciales: Owner, Admin, Coordinator, Teacher, Student y Guardian.
- Catálogo de permisos y autorización validada en el backend.
- Invitaciones de un solo uso, con expiración, revocación y aceptación segura.
- JWT de 15 minutos y refresh tokens de 7 días con rotación, revocación y detección de reutilización.
- MFA obligatorio para SuperAdmin y para membresías institucionales con permisos efectivos sensibles (cualquier permiso más allá del catálogo limitado `courses.read`); la exigencia depende de los permisos efectivos, no únicamente del nombre del rol.
- Acceso de SuperAdmin a una institución únicamente mediante autorización temporal, motivo obligatorio y auditoría.
- Recuperación y cambio de contraseña, confirmación de correo y envío de correo mediante SMTP configurable.
- Manejo centralizado de excepciones con `ProblemDetails`.

## Arquitectura

| Proyecto | Responsabilidad |
|---|---|
| `EduNation.Domain` | Entidades y reglas de negocio. |
| `EduNation.Application` | Casos de uso, contratos y abstracciones. |
| `EduNation.Infrastructure` | EF Core, SQL Server, repositorios, configuraciones y migraciones. |
| `EduNation.API` | Endpoints, autenticación, autorización, tenancy y configuración. |
| `EduNation.Web` | Interfaz web construida con React y TypeScript. |
| `EduNation.Application.Tests` | Pruebas unitarias y de integración. |

## Tecnologías

- Frontend: React 19, TypeScript, Vite, React Router y TanStack Query.
- Pruebas frontend: Vitest y Playwright con Brave.
- Backend: C# y .NET 10.
- ASP.NET Core Web API.
- ASP.NET Core Identity.
- Entity Framework Core 10.
- SQL Server.
- SQLite en memoria para pruebas.
- xUnit y Moq.

## Requisitos previos

- .NET 10 SDK.
- SQL Server.
- Git.
- Herramienta `dotnet-ef` 10.0.16, alineada con Entity Framework Core 10.0.16.

Instalación de la herramienta:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

## Instalación y ejecución

1. Clona el repositorio:

   ```powershell
   git clone https://github.com/paulinoalam0810-sketch/EduNation.git EduNation
   Set-Location EduNation
   ```

2. Restaura los paquetes:

   ```powershell
   dotnet restore EduNation.slnx
   ```

3. Configura la conexión de ejecución en User Secrets. Debe utilizar el login SQL restringido `edunation_app`; sustituye el marcador por la contraseña local:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=ALAM-PC\SQLEXPRESS;Database=EduNation;User Id=edunation_app;Password=TU_PASSWORD;Encrypt=True;MultipleActiveResultSets=True;TrustServerCertificate=True;" --project EduNation.API
   ```

   No guardes contraseñas en archivos versionados.

4. Aplica las migraciones usando una conexión administrativa separada. `ApplicationDbContextFactory` lee la variable de entorno `ConnectionStrings__MigrationConnection` para operaciones de EF:

   ```powershell
   $env:ConnectionStrings__MigrationConnection = "Server=ALAM-PC\SQLEXPRESS;Database=EduNation;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
   dotnet ef database update --project EduNation.Infrastructure --startup-project EduNation.API
   Remove-Item Env:ConnectionStrings__MigrationConnection
   ```

   Usa una cuenta de Windows autorizada para modificar el esquema de la base de datos.

5. Después de aplicar las migraciones, ejecuta el script de privilegios mínimos desde una sesión de PowerShell con permisos administrativos en SQL Server:

   ```powershell
   .\scripts\Configure-ApplicationSqlLogin.ps1
   ```

   El script configura y verifica `edunation_app`, concede los permisos necesarios para las tablas nuevas y deja preparada la sesión para las pruebas de integración SQL Server.

6. Ejecuta la API:

   ```powershell
   dotnet run --project EduNation.API
   ```

## Configuración de autenticación y correo

### Primer SuperAdmin

El sistema no crea un SuperAdmin por defecto ni permite el autorregistro público. Para crear el primer SuperAdmin:

1. Ejecuta:

   ```powershell
   .\scripts\Initialize-SuperAdminBootstrap.ps1
   ```

2. El script genera una clave aleatoria, la guarda en User Secrets y la muestra una sola vez.
3. Con la API iniciada, envía esa clave junto con el correo y la contraseña elegidos a `POST /api/bootstrap/superadmin`.
4. Configura MFA para esa cuenta.
5. Elimina la clave de User Secrets:

   ```powershell
   dotnet user-secrets remove Security:SuperAdminBootstrapKey --project EduNation.API/EduNation.API.csproj
   ```

El endpoint de bootstrap queda cerrado después de crear el primer SuperAdmin.

### Correo electrónico

La entrega de correo está desactivada por defecto, incluso si hay credenciales SMTP configuradas. Para habilitarla intencionalmente, establece `Email:Smtp:Enabled=true` y configura estos valores en User Secrets o variables de entorno:

- `App:PublicBaseUrl`
- `Email:Smtp:Host`
- `Email:Smtp:Port`
- `Email:Smtp:From`
- `Email:Smtp:EnableSsl=true`
- `Email:Smtp:Username` y `Email:Smtp:Password` (juntos cuando el proveedor requiera autenticación)

El puerto predeterminado es 587 y TLS debe permanecer habilitado. La contraseña SMTP nunca debe guardarse en `appsettings.json`. Cuando la entrega está desactivada, el trabajador no se inicia y el remitente rechaza cualquier intento de envío; el Outbox conserva los mensajes pendientes. La API nunca devuelve el token de invitación.

La configuración de producción y sus variables obligatorias están documentadas en [docs/deployment/production-configuration.md](docs/deployment/production-configuration.md). La lista de aceptación previa al lanzamiento está en [docs/deployment/production-readiness-checklist.md](docs/deployment/production-readiness-checklist.md).

## Flujo de autenticación multiinstitución

- El login inicial identifica al usuario y devuelve las instituciones a las que pertenece.
- Para iniciar sesión dentro de una institución, el cliente debe enviar `X-Institution-Id` con el identificador elegido.
- Las solicitudes autenticadas de una institución deben conservar ese contexto.
- La renovación de una sesión institucional también requiere el identificador de institución.
- Cambiar de institución emite un nuevo token contextual.
- SuperAdmin inicia sesión globalmente. Para entrar en una institución debe solicitar un alcance temporal indicando un motivo; ese acceso queda auditado y expira en 15 minutos.
- El token de acceso dura 15 minutos. El refresh token dura 7 días, rota en cada uso y se revoca ante cambios sensibles.

## Horarios institucionales

Los horarios se definen por sección y período académico, con día de la semana, hora de inicio y fin, campus, aula/ubicación y modalidad presencial, virtual o híbrida. El backend rechaza solapamientos de una misma sección, de un docente asignado o de una misma ubicación dentro de períodos académicos que coinciden.

| Método | Endpoint | Permiso |
|---|---|---|
| GET | `/api/course-schedules` | `courses.read` |
| POST | `/api/course-schedules` | `courses.manage` |
| PUT | `/api/course-schedules/{scheduleId}` | `courses.manage` |
| DELETE | `/api/course-schedules/{scheduleId}` | `courses.manage` |

La desactivación conserva el registro histórico. Estudiantes, docentes y tutores consultan únicamente los horarios que les corresponden mediante las rutas de autoservicio descritas abajo.

## Reportes y autoservicio académico

### Estudiantes
- `GET /api/my-academic/student/sections`: secciones activas del estudiante autenticado.
- `GET /api/my-academic/student/schedule`: horario semanal de sus matrículas activas.
- `GET /api/my-academic/student/sections/{courseSectionId}/results`: promedio ponderado e historial detallado de evaluaciones publicadas, incluidas las pendientes.
- `GET /api/my-academic/student/sections/{courseSectionId}/attendance`: resumen de asistencia propio.

La identidad se resuelve mediante el correo confirmado de la cuenta y la institución activa; el cliente no puede indicar otro `studentId`.

### Docentes
- `GET /api/my-academic/teacher/sections`: secciones asignadas al docente autenticado.
- `GET /api/my-academic/teacher/schedule`: horario semanal de sus secciones asignadas.
- `GET /api/my-academic/teacher/sections/{courseSectionId}/report`: reporte académico y de asistencia de una sección asignada.
- `GET /api/my-academic/teacher/sections/{courseSectionId}/roster`: lista de matrículas activas y estudiantes de una sección asignada.
- `GET /api/my-academic/teacher/sections/{courseSectionId}/evaluations`: evaluaciones de una sección asignada.
- `POST /api/my-academic/teacher/sections/{courseSectionId}/attendance`: registra asistencia únicamente para matrículas activas de una sección asignada.
- `POST /api/my-academic/teacher/sections/{courseSectionId}/grades`: registra calificaciones únicamente para evaluaciones y matrículas activas de una sección asignada.

Las rutas docentes de autoservicio delimitan el acceso por la asignación vigente de la sección. Los endpoints institucionales generales de asistencia y calificaciones siguen bloqueados para los perfiles docentes, estudiantes y tutores.

### Tutores
- `GET /api/my-academic/guardian/students`: estudiantes vinculados mediante una relación aprobada.
- `GET /api/my-academic/guardian/students/{studentId}/schedule`: horario semanal de un estudiante vinculado y aprobado.
- `GET /api/my-academic/guardian/students/{studentId}/sections/{courseSectionId}/results`: promedio ponderado e historial de evaluaciones publicadas del estudiante vinculado.
- `GET /api/my-academic/guardian/students/{studentId}/sections/{courseSectionId}/attendance`: asistencia del estudiante vinculado.

### Reportes institucionales
- `GET /api/reports/academic-periods/{academicPeriodId}/academic`: matrícula activa, secciones, resultados publicados y promedios; requiere `grades.read`.
- `GET /api/reports/academic-periods/{academicPeriodId}/attendance`: resumen de asistencia del período; requiere `attendance.read`.
- `GET /api/grades/reports/course-section/{courseSectionId}`: reporte académico por sección; requiere `grades.read`.

Los endpoints institucionales generales de calificaciones y asistencia no conceden acceso amplio a estudiantes, docentes ni tutores. Estos perfiles utilizan rutas de autoservicio con validación de identidad, relación, matrícula o asignación docente.

## Pruebas

Ejecuta todas las pruebas:

```powershell
dotnet test EduNation.slnx
```

Las pruebas de integración de aplicación usan SQLite en memoria. Las pruebas específicas de SQL Server requieren estas variables de entorno y deben apuntar a una base de datos de pruebas aislada, nunca a producción:

- `EDUNATION_SQLSERVER_TEST_CONNECTION`: pruebas de Row-Level Security.
- `EDUNATION_SQLSERVER_SESSION_CONTEXT_TEST_CONNECTION`: pruebas de `SESSION_CONTEXT` y conexiones agrupadas.
- `EDUNATION_SQLSERVER_APP_TEST_CONNECTION`: pruebas de privilegios del usuario SQL `edunation_app`.

Configura las cadenas de conexión en la sesión de PowerShell antes de ejecutar `dotnet test`. Si no están definidas, las pruebas específicas de SQL Server se omiten.

## Autor

**Alam Paulino**

GitHub: [paulinoalam0810-sketch](https://github.com/paulinoalam0810-sketch)

## Health checks

- `GET /health/live`: anonymous process-liveness endpoint; it does not query the database.
- `GET /health/ready`: anonymous readiness endpoint; it checks database connectivity and returns only a generic status.

Use the readiness endpoint for load-balancer routing and the liveness endpoint for process/container restart decisions. Neither endpoint exposes connection details or exception messages.

## Invitation email delivery (Transactional Outbox)

Institution invitations and their outbound email are committed in the same database transaction. The email payload (including the one-time invitation link) is protected with ASP.NET Core Data Protection before it is stored; the API never returns the raw invitation token. A background worker claims messages with an optimistic lease so multiple application instances can share the queue safely.

Delivery is at-least-once: a process interruption after SMTP accepts a message but before the sent marker is committed can result in a duplicate email. Failed deliveries use exponential backoff (up to 12 attempts); messages that exceed the invitation expiry or exhaust retries are dead-lettered. Sent messages are retained for 30 days and dead-lettered messages for 90 days. Revoking an invitation cancels its unsent outbox message.

Required application configuration:

- App:PublicBaseUrl: URL base HTTPS del frontend público que implementa la ruta `/accept-invitation` y procesa los parámetros `institutionId` y `token` del fragmento del enlace. HTTP se acepta únicamente para desarrollo loopback. No configures la URL de la API como URL pública de invitaciones.
- Email:Smtp:Host, Email:Smtp:Port, Email:Smtp:From, Email:Smtp:Username, Email:Smtp:Password, and Email:Smtp:EnableSsl: configure through environment variables or a secret provider; do not commit credentials.
- DataProtection:KeysPath: persistent writable directory shared by all API instances that process the same outbox.
- DataProtection:CertificateThumbprint: thumbprint of a certificate with a private key installed in CurrentUser\My. Production startup refuses to run without this setting so the persistent key ring is encrypted at rest.

The Data Protection key ring is essential: losing it makes queued payloads undecryptable. Back it up securely and share it across all instances. Keep the key-ring directory outside source control and outside disposable deployment storage.

Apply the AddEmailOutbox migration using the dedicated migration principal/connection before deploying the API. Then run scripts/Configure-ApplicationSqlLogin.ps1 against the target database to grant the runtime principal access to EmailOutboxMessages. The queue is an application-wide operational table (not covered by institution RLS); its payload is encrypted and it is not exposed through tenant-facing API endpoints.

El panel institucional obtiene sus indicadores del período académico activo mediante los reportes de matrícula, rendimiento y asistencia. No utiliza cifras de demostración; cuando no existe un período activo, solicita configurarlo antes de mostrar estadísticas.

## Mensajería institucional

La plataforma incluye conversaciones internas por institución, con participantes activos, bandeja de entrada, envío y marcado de lectura. Los permisos `messages.read` y `messages.send` se asignan a Owner, Admin, Coordinator y Teacher; Student y Guardian no tienen acceso a este módulo. Las reglas de comunicación y límites se describen en la [auditoría de la Tarea 2](docs/audits/EduNation-task2-implementation-2026-12-14.md).

## Finanzas

**Estado de esta entrega: Próximamente / deshabilitado en el entorno alojado auditado.** El módulo financiero no forma parte del alcance habilitado actualmente. Las rutas `/api/finance` y `/api/my-finance` respondieron HTTP 404 en las verificaciones de ese despliegue. El código las deshabilita por defecto fuera de `Testing`, pero una configuración explícita `Features:FinanceEnabled=true` puede habilitarlas en cualquier entorno; mantenerla sin establecer o en `false` hasta una decisión y validación específicas. Los requisitos financieros de etapas anteriores no representan funcionalidades disponibles en esta versión.

## Estado de despliegue y verificación

La versión alojada en `https://edunation.runasp.net` se desplegó en MonsterASP el 14-12-2026. La auditoría de la Tarea 3 registra 52 migraciones aplicadas, el estado de RLS, la provisión de roles, las pruebas HTTP y los límites de la validación autenticada. **Este despliegue no debe confundirse con una puesta en producción comercial:** la guía de MonsterASP describe el plan Free como entorno de demostración, limitado a datos sintéticos y no apto para procesar datos personales reales ni para operar una institución. La disponibilidad pública tampoco equivale a una aceptación autenticada completa de todas las cuentas y roles.
