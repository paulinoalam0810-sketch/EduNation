# EduNation — Implementación de la Tarea 2
Fecha: 2026-12-14

## Alcance implementado

### Reportes académicos
- Se añadió una sección independiente de Reportes académicos.
- Permite seleccionar período académico.
- Presenta indicadores académicos: estudiantes, matrículas, secciones, calificaciones publicadas y pendientes, promedio y rango de resultados.
- Presenta indicadores de asistencia: tasa, presentes, ausentes, tardanzas y justificadas.
- Exportación PDF mediante el diálogo de impresión del navegador (Guardar como PDF).
- Exportación Excel mediante libro SpreadsheetML con hojas de Rendimiento y Asistencia.
- Reutiliza los endpoints institucionales de reportes ya existentes, protegidos por permisos grades.read y attendance.read.

### Mensajería interna
- Se añadieron entidades de conversación, participantes y mensajes.
- Se añadieron contratos de aplicación, servicio de persistencia y endpoints API.
- Bandeja de conversaciones, detalle, envío de mensajes y marcado de lectura.
- Solo permite iniciar conversaciones con miembros activos de la institución.
- Límite de 20 participantes, asunto de 160 caracteres y mensajes de 5,000 caracteres.
- Docentes pueden comunicarse con personal institucional y otros docentes; no con estudiantes ni tutores.
- Estudiantes y tutores no tienen acceso al módulo de mensajería.
- El envío genera notificaciones internas a los demás participantes.
- Se añadió migración 20261214161540_AddInstitutionMessaging, con permisos messages.read/messages.send y 15 predicados RLS (cinco por tabla).

### Módulo financiero
- La interfaz financiera muestra exclusivamente el estado «Próximamente».
- Las rutas API /api/finance y /api/my-finance quedan deshabilitadas por defecto fuera del entorno Testing.
- Se puede habilitar en una etapa futura mediante Features:FinanceEnabled=true.
- No se eliminaron datos, entidades ni lógica financiera existentes.

## Validación realizada
- Backend: dotnet test EduNation.slnx -m:1 /p:BuildInParallel=false — 371 pruebas aprobadas, 0 omitidas, 0 errores.
- Las siete pruebas SQL Server que antes se omitían se ejecutaron contra la base local EduNationE2E_Validation_20261213 en SQL Server Express; las siete pasaron. Las pruebas RLS y permisos usan transacciones revertidas; la prueba de session context verifica reutilización del pool. No se usó producción.
- Frontend: npm test -- --run — 70 pruebas aprobadas.
- Frontend: npm run build — compilación correcta.
- Frontend: npm run lint — 0 advertencias, 0 errores.

## Pendiente para Tarea 3
- La migración de mensajería se generó, pero NO se aplicó a la base de datos de producción. También se generó el script de despliegue en artifacts/task2-messaging-production.sql.
- EF CLI local reportó versión 10.0.14 frente al runtime 10.0.16; alinear las herramientas o confirmar compatibilidad antes de ejecutar la migración en producción.
- La Tarea 3 debe desplegar y verificar esta migración, revisar la configuración de Features:FinanceEnabled en producción y realizar pruebas de aceptación autenticadas de Owner/Admin/Coordinator/Teacher.
- Las siete pruebas SQL Server de integración ya no quedan omitidas: se configuraron las cadenas de conexión de prueba para SQL Server Express y se ejecutaron correctamente (7/7).
- No se hizo commit ni push. Se conservaron los cambios locales que ya existían antes de esta tarea.
