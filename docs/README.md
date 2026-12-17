# Documentación de EduNation

Este índice organiza la documentación técnica y operativa del repositorio. El estado vigente incorpora el despliegue verificado el 16 de diciembre y la validación local de roles, MFA y aislamiento multiinstitucional del 17 de diciembre de 2026. Las auditorías anteriores conservan el contexto histórico de sus fechas. Para el estado vigente, consulta la auditoría de la Tarea 3 y la validación multiinstitucional del 17 de diciembre; los documentos históricos conservan el contexto de sus fechas.

## Guías principales

- [README principal](../README.md): descripción del producto, módulos, arquitectura, requisitos y ejecución local.
- [Guía de demo MonsterASP](deployment/monsterasp-demo.md): pasos de publicación y restricciones del hosting gratuito.
- [Privacidad y tratamiento de datos](security/privacy-data-handling.md): exportación, solicitudes de privacidad, retención y controles.
- [Configuración de producción](deployment/production-configuration.md): variables y secretos requeridos para el entorno productivo.
- [Lista de preparación para producción](deployment/production-readiness-checklist.md): verificaciones operativas y de seguridad previas a una publicación.

## Auditorías de implementación

- [Tarea 2 — reportes académicos y mensajería](audits/EduNation-task2-implementation-2026-12-14.md): alcance, reglas funcionales y validación de los módulos entregados.
- [Cierre final de la Tarea 3 — 16/12/2026](audits/EduNation-task3-final-2026-12-16.md): despliegue actual, backup verificado, Newman, suites automatizadas, límites de seguridad y estado final.
- [Validación de aislamiento multiinstitucional - 17/12/2026](audits/EduNation-tenant-isolation-validation-2026-12-17.md): pruebas dirigidas de tenancy, roles, MFA, E2E y límites de esta ronda.
- [Publicación y smoke test - 17/12/2026](audits/EduNation-release-2026-12-17.md): commit, paquete MonsterASP, extracción y comprobaciones HTTP posteriores.
- [Auditoría histórica de despliegue de la Tarea 3 — 14/12/2026](audits/EduNation-task3-deployment-2026-12-14.md): contexto de la publicación anterior.

## Estado funcional de la entrega

- **Disponible:** gestión académica multiinstitución, identidad y acceso por roles/permisos, horarios, autoservicio académico, reportes académicos y mensajería institucional.
- **Finanzas:** marcado como «Próximamente» y deshabilitado en el entorno alojado auditado. El código permite habilitarlo con `Features:FinanceEnabled=true`, por lo que esa configuración debe permanecer ausente o en `false`.
- **Validación:** las auditorías distinguen pruebas locales, automatizadas y verificaciones directas en el entorno alojado. Una respuesta HTTP 200 de la aplicación no sustituye pruebas autenticadas completas para cada rol.

## Historial y trazabilidad

Las auditorías conservan los resultados de cada etapa. Para el estado final del despliegue alojado y del repositorio, consulta primero el [cierre final de la Tarea 3](audits/EduNation-task3-final-2026-12-16.md).
