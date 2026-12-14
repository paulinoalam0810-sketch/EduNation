# Documentación de EduNation

Este índice organiza la documentación técnica y operativa del repositorio. El estado publicado corresponde a la entrega desplegada el 14 de diciembre de 2026.

## Guías principales

- [README principal](../README.md): descripción del producto, módulos, arquitectura, requisitos y ejecución local.
- [Configuración de producción](deployment/production-configuration.md): variables y secretos requeridos para el entorno productivo.
- [Lista de preparación para producción](deployment/production-readiness-checklist.md): verificaciones operativas y de seguridad previas a una publicación.

## Auditorías de implementación

- [Tarea 2 — reportes académicos y mensajería](audits/EduNation-task2-implementation-2026-12-14.md): alcance, reglas funcionales y validación de los módulos entregados.
- [Tarea 3 — despliegue y verificación](audits/EduNation-task3-deployment-2026-12-14.md): migraciones aplicadas, provisión de roles, RLS, publicación en MonsterASP, pruebas y límites de la validación.

## Estado funcional de la entrega

- **Disponible:** gestión académica multiinstitución, identidad y acceso por roles/permisos, horarios, autoservicio académico, reportes académicos y mensajería institucional.
- **Finanzas:** marcado como «Próximamente» y deshabilitado en producción. Los endpoints financieros responden HTTP 404 en la entrega auditada.
- **Validación:** las auditorías distinguen pruebas locales, automatizadas y verificaciones directas en producción. Una respuesta HTTP 200 de la aplicación no sustituye pruebas autenticadas completas para cada rol.

## Historial y trazabilidad

Las auditorías conservan los resultados de cada etapa. Para el estado final del despliegue y del repositorio, consulta primero la [auditoría de la Tarea 3](audits/EduNation-task3-deployment-2026-12-14.md).
