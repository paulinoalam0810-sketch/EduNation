# EduNation — Tarea 3: despliegue y aceptación

Fecha: 14 de diciembre de 2026

## Estado
Preparación técnica y validación local completadas. Despliegue de producción pendiente de autenticación en MonsterASP y backup reciente. No se modificó la base de datos ni los archivos del sitio en producción.

## Verificaciones de producción (solo lectura)
- Sitio público `https://edunation.runasp.net`: HTTP 200.
- `/api/auth/me` sin token: HTTP 401, comportamiento esperado.
- Base de datos `db84142`: 49 migraciones aplicadas.
- Única migración pendiente: `20261214161540_AddInstitutionMessaging`.
- Política `Security.TenantIsolationPolicy`: habilitada.
- Predicados existentes: 180 en total; las ocho tablas financieras/académicas comprobadas mantienen cinco predicados cada una.
- No se ejecutaron escrituras en producción.

## Validación local de migración
- Herramienta EF CLI 10.0.16 instalada en ruta temporal, sin cambiar la herramienta global.
- Base local dedicada: `EduNationE2E_Validation_20261213` (SQL Server Express).
- Se aplicó únicamente `20261214161540_AddInstitutionMessaging` en esa base local.
- Resultado: 50 migraciones registradas; existen las tres tablas de mensajería; política de aislamiento habilitada con 195 predicados.
- La base de producción no se usó para esta prueba.

## Pruebas y compilación
- Backend: 371 aprobadas, 0 omitidas, 0 errores; incluye las siete pruebas de integración SQL Server.
- Frontend: 70 aprobadas en 21 archivos.
- Lint: 0 advertencias y 0 errores.
- Build frontend y publicación Release del API: correctos.

## Paquete de despliegue preparado
- ZIP: `artifacts/EduNation-MonsterAsp-task3-20261214.zip`
- Tamaño: 30,041,782 bytes.
- SHA-256: `9BE076FF623F3AA56EE640B6D3D6375EF841401EC953F86C61C90C870F3E5D85`
- Incluye `wwwroot/index.html` y `appsettings.Demo.json`.
- Publicación preparada en `artifacts/task3-publish-20261214`.

## Pendiente para cerrar la tarea
1. Iniciar sesión en el panel MonsterASP y completar la verificación humana.
2. Generar y verificar un backup reciente de la base de producción.
3. Aplicar la migración de mensajería en producción y confirmar 50 migraciones, tres tablas y 195 predicados con la política habilitada.
4. Subir el ZIP y verificar la aplicación desplegada.
5. Ejecutar pruebas autenticadas de Owner, Admin, Coordinator, Teacher, Student y Guardian; comprobar reportes, exportación, mensajería, notificaciones y bloqueo de finanzas.
6. Actualizar este informe con los resultados finales.

## Protección de cambios
No se hizo reset, limpieza ni commit. Se conservaron todos los cambios locales preexistentes.
