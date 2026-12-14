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
- Límite de 20 participantes en total (remitente incluido; 1–19 destinatarios), asunto de 160 caracteres y cuerpo de 5,000 caracteres.
- Docentes pueden comunicarse con miembros de tipo `Staff` y `Teacher`; el servicio impide agregar estudiantes o tutores como destinatarios. El límite es de 20 participantes en total (remitente incluido), por lo que se aceptan entre 1 y 19 destinatarios.
- Estudiantes y tutores no tienen acceso al módulo de mensajería.
- El envío genera notificaciones internas a los demás participantes.
- Se añadió migración 20261214161540_AddInstitutionMessaging, con permisos messages.read/messages.send y 15 predicados RLS (cinco por tabla).

### Módulo financiero
- La interfaz financiera muestra exclusivamente el estado «Próximamente».
- Las rutas API `/api/finance` y `/api/my-finance` se deshabilitan por defecto en todos los entornos excepto `Testing`: el código calcula `Features:FinanceEnabled` y, si no se configura, solo lo habilita automáticamente en `Testing`.
- Una configuración explícita `Features:FinanceEnabled=true` prevalece en cualquier entorno; por eso debe permanecer sin establecer o en `false` en Demo/Production mientras Finanzas siga fuera del alcance.
- No se eliminaron datos, entidades ni lógica financiera existentes.

## Validación realizada
- Backend: dotnet test EduNation.slnx -m:1 /p:BuildInParallel=false — 371 pruebas aprobadas, 0 omitidas, 0 errores.
- Las siete pruebas SQL Server que antes se omitían se ejecutaron contra la base local EduNationE2E_Validation_20261213 en SQL Server Express; las siete pasaron. Las pruebas RLS y permisos usan transacciones revertidas; la prueba de session context verifica reutilización del pool. No se usó producción.
- Frontend: npm test -- --run — 70 pruebas aprobadas.
- Frontend: npm run build — compilación correcta.
- Frontend: npm run lint — 0 advertencias, 0 errores.

## Cierre y continuidad
- La Tarea 3 aplicó la migración de mensajería en la base alojada, desplegó la aplicación y verificó los endpoints públicos; el resultado se documenta en [la auditoría de la Tarea 3](./EduNation-task3-deployment-2026-12-14.md).
- La migración adicional `20261214190000_ProvisionRolesForExistingInstitutionMemberships` provisionó roles para membresías existentes.
- El estado financiero permanece deliberadamente fuera del alcance funcional de esta entrega: la interfaz muestra «Próximamente» y las rutas financieras respondieron HTTP 404 en el despliegue alojado auditado.
- La validación de esta auditoría corresponde al cierre de la Tarea 2. Los resultados del despliegue alojado se detallan por separado en la auditoría de la Tarea 3.

## Trazabilidad del repositorio
- Los cambios de las tareas 1, 2 y 3 quedaron sincronizados en `main` mediante el commit `cd962ff0f819bbffd6bfc341e5d3e91ba10b0d4a` (`feat: complete messaging reports and production role provisioning`).
- Esta auditoría conserva el resultado de las pruebas ejecutadas al cerrar la Tarea 2; no debe interpretarse como el resultado de la última ejecución global.
