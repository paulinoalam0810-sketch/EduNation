# EduNation — cierre final de la Tarea 3

Fecha de verificación: 2026-12-16
Entorno alojado: MonsterASP — https://edunation.runasp.net
Repositorio: rama `main` — commit base `c98f98b`

## Dictamen

**La versión actualizada de EduNation está publicada y responde correctamente en MonsterASP.** La compilación y las suites automatizadas locales terminaron sin fallos. Esta verificación acredita el despliegue técnico y las pruebas descritas; no equivale a certificar el hosting gratuito como entorno comercial o apto para datos personales reales.

## Publicación y comprobaciones HTTP

- Se cargó el paquete `EduNation-MonsterAsp-task3-final-20261216.zip` y se extrajo en el directorio de aplicación `/wwwroot`.
- La extracción reemplazó los archivos de la versión anterior y reinició el application pool.
- La respuesta pública de `/` es HTTP 200 y entrega el nuevo `index.html`.
- Los assets de la compilación publicada `/assets/index-Czs0xrDH.js` y `/assets/index-D5wSyGJj.css` responden HTTP 200.
- `/login` responde HTTP 200; los health checks `/health/live` y `/health/ready` responden HTTP 200 Healthy.
- Newman, ejecutado después del despliegue: 4 solicitudes, 5 aserciones, 0 fallos.
  - `GET /`: 200; contenido de EduNation servido.
  - `GET /api/messages` sin autenticación: 401.
  - `GET /api/finance`: 404.
  - `GET /api/my-finance`: 404.

## Base de datos y respaldo

- La base alojada `db84142` reportó 52 migraciones aplicadas; la última es `20261215023341_AllowEmailReuseAfterTeacherDeactivation`.
- El backup más reciente aportado por el usuario, `db84142_custom_16.12.2026_639330399959593036.bak`, tiene 13,094,912 bytes.
- `RESTORE VERIFYONLY` en SQL Server local concluyó: `The backup set on file 1 is valid.`
- El despliegue de esta versión no ejecutó migraciones ni realizó escrituras en la base alojada. No se crearon, editaron ni eliminaron registros productivos durante estas comprobaciones.

## Pruebas automatizadas locales

| Área | Resultado |
|---|---:|
| Backend build | 0 advertencias, 0 errores |
| Backend xUnit | 366 aprobadas, 7 omitidas, 0 fallidas (373 total) |
| Frontend build | Correcta |
| Frontend Vitest | 21 archivos, 73 pruebas aprobadas |
| Frontend lint | 0 advertencias, 0 errores |
| Playwright + Brave | 9/9 escenarios aprobados |
| SuperAdmin — integración | 2/2 aprobadas |
| SuperAdmin — panel | 5/5 aprobadas |

Playwright ejecutó los escenarios contra la API local y la base aislada `EduNationE2E`, con cuentas sintéticas `.test`: Owner, Admin, Coordinator, SuperAdmin, Student, Guardian y Teacher; también se verificó la transferencia y recuperación de propiedad. El limitador de autenticación produjo una respuesta 429 temporal durante la prueba del docente; el reintento configurado esperó el reinicio de la ventana y la prueba finalizó correctamente con HTTP 200. La preparación de datos indicó expresamente que no aplicó migraciones ni envió correos y preservó la muestra académica existente.

Las siete pruebas omitidas del backend requieren configuración específica de integración con SQL Server. No se cuentan como aprobadas ni como evidencia de una ejecución completa de las pruebas de RLS y del principal SQL de aplicación. La base alojada mantiene la política de aislamiento habilitada; la validación automatizada completa de esas siete pruebas queda como comprobación técnica pendiente en una instancia SQL Server preparada para ese propósito.

## Seguridad, privacidad y límites operativos

- Los escenarios de roles y MFA se probaron localmente con cuentas sintéticas. El smoke test alojado fue de solo lectura y no inició sesión en las siete cuentas reales de producción ni eludió MFA.
- El backup se verificó sin restaurarlo sobre la base productiva.
- No se incluyeron contraseñas, tokens, secretos MFA, connection strings ni backups en GitHub.
- El plan gratuito de MonsterASP debe considerarse un entorno de demostración. Mantener únicamente datos sintéticos; no procesar expedientes ni datos personales reales de instituciones.
- Finanzas, informes financieros y consolidación de movimientos permanecen fuera del alcance y deben mostrarse como **Próximamente**. Las rutas públicas de finanzas continúan respondiendo 404.

## Repositorio y documentación

La documentación vigente se enlaza desde el README principal y el índice de `docs/`. Los informes anteriores de Tarea 3 conservan su fecha y contexto histórico; este documento registra el estado posterior a la publicación del 16 de diciembre.

## Estado final

**Despliegue técnico: completado.** **Build y suites locales: aprobados**, con las siete pruebas SQL Server indicadas explícitamente como omitidas. **Smoke test público: aprobado.** No se realizaron cambios de esquema ni de datos en producción durante el cierre.
