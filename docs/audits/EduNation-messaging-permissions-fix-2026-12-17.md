# Corrección de permisos de Mensajería — 2026-12-17

## Incidencia

La bandeja de Mensajería devolvía HTTP 500 al solicitar `GET /api/messages`. El registro SQL identificó el error 229: el principal de ejecución carecía de permiso `SELECT` sobre `dbo.InstitutionConversationParticipants`.

## Causa raíz

La migración `20261214161540_AddInstitutionMessaging` creó las tablas de mensajería y sus predicados de Row-Level Security, pero no concedió permisos de datos al rol técnico `edunation_app_role`. La autorización de aplicación (`messages.read` / `messages.send`) se evaluaba correctamente; el fallo ocurría al ejecutar la consulta SQL.

## Corrección

Se agregó `20261217090000_GrantInstitutionMessagingPermissions` con privilegios mínimos:

- `SELECT` e `INSERT` sobre `InstitutionConversations`, `InstitutionConversationParticipants` e `InstitutionMessages`.
- `UPDATE` únicamente sobre `InstitutionConversations.LastMessageAt`.
- `UPDATE` únicamente sobre `InstitutionConversationParticipants.LastReadAt`.
- Sin permisos `DELETE`, `ALTER` ni permisos amplios sobre el esquema.
- Se conservan las políticas RLS y el aislamiento por institución.

## Validación local registrada

- Migración aplicada únicamente en `.\SQLEXPRESS` / `EduNation` y registrada en `__EFMigrationsHistory`.
- `GET /api/messages`: HTTP 200.
- `GET /api/messages/recipients`: HTTP 200.
- Se verificaron los permisos del rol técnico y el alcance por columna de los permisos `UPDATE`.
- Pruebas backend (17/12/2026): 374/374 aprobadas, 0 omitidas y 0 fallidas. Se ejecutaron también las ocho pruebas SQL Server reales contra .\SQLEXPRESS / EduNation; código de salida 0.
- Pruebas frontend Vitest: 79/79 aprobadas en 22 archivos.
- Pruebas E2E Playwright con Brave headless: 11/11 aprobadas; incluye los siete perfiles, MFA, transferencia/recuperación de propiedad, mensajería y responsive en escritorio/tablet/móvil.
- Lint: 0 advertencias y 0 errores en 96 archivos. TypeScript y build de producción correctos (2,381 módulos).
- Las ocho pruebas SQL Server se ejecutaron y aprobaron: cuatro de Row-Level Security (incluida la cobertura de las 39 tablas protegidas), una de SESSION_CONTEXT y conexiones agrupadas, y tres de permisos mínimos del principal edunation_app. Se configuraron EDUNATION_SQLSERVER_TEST_CONNECTION, EDUNATION_SQLSERVER_SESSION_CONTEXT_TEST_CONNECTION y EDUNATION_SQLSERVER_APP_TEST_CONNECTION con el inicio de sesión de ejecución; EDUNATION_SQLSERVER_ADMIN_TEST_CONNECTION utilizó autenticación integrada de Windows únicamente para consultar metadatos de seguridad. La configuración se mantuvo en el proceso de pruebas y no se guardaron credenciales en el repositorio.
- La migración y las comprobaciones HTTP de mensajería se realizaron únicamente en la instancia local; no se aplicaron cambios a MonsterASP.

## Alcance de publicación

La migración está aplicada únicamente en la base de datos local. No se ejecutó en MonsterASP ni en otra base de datos remota. Al publicar, debe incluirse esta migración y aplicarse con la conexión administrativa de migraciones, nunca con el principal de ejecución de la aplicación. No se enviaron mensajes de prueba ni se modificaron conversaciones o datos de usuarios.
