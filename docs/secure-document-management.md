# Gestión documental segura

## Alcance

EduNation almacena metadatos en SQL Server y contenido cifrado fuera del directorio público de la aplicación. Cada documento pertenece a una institución y puede estar asociado a un estudiante, a un docente o ser un documento institucional compartido.

- Formatos admitidos: PDF, PNG, JPG/JPEG, WEBP, DOCX, XLSX y CSV.
- Tamaño máximo: 15 MB por archivo.
- Se valida extensión, tipo MIME y firma básica del contenido.
- El nombre original se conserva como metadato; el nombre físico usa identificadores aleatorios.
- El contenido se protege con ASP.NET Core Data Protection antes de escribirlo en almacenamiento.
- SHA-256 se valida al descargar para detectar alteraciones.
- La eliminación es lógica; los eventos de carga, descarga, eliminación y restauración quedan registrados.
- Los documentos institucionales sin StudentId ni TeacherId son visibles para los miembros activos de esa institución.

## Configuración

Desarrollo usa por defecto:

- Archivos: `EduNation.API/App_Data/document-storage`
- Llaves de Data Protection: `%LOCALAPPDATA%/EduNation/DataProtection-Keys`

En producción se deben configurar rutas persistentes y absolutas:

- `Documents:StoragePath`: directorio privado fuera de `wwwroot` y fuera del directorio de despliegue.
- `DataProtection:KeysPath`: directorio persistente fuera del directorio de despliegue.

Ejemplo de variables de entorno:

```powershell
$env:Documents__StoragePath = 'D:\EduNationData\Documents'
$env:DataProtection__KeysPath = 'D:\EduNationData\DataProtection-Keys'
```

Las llaves de Data Protection son necesarias para descifrar archivos existentes. Deben persistirse, respaldarse y protegerse con controles de acceso equivalentes a los archivos cifrados. No se deben borrar ni regenerar durante una actualización.

La implementación actual usa almacenamiento local cifrado detrás de `IInstitutionDocumentStorage`. Puede sustituirse por un proveedor de objetos privado sin cambiar la API ni el modelo documental.

## Validación adicional de archivos Office

Los archivos DOCX y XLSX se validan como paquetes Open XML ZIP: se exige la estructura principal correspondiente al tipo declarado, se rechazan rutas internas inseguras, entradas duplicadas, paquetes con macros VBA y archivos cuyo contenido expandido exceda 60 MB o 2.048 entradas. Una cabecera ZIP por sí sola ya no es suficiente.

El almacenamiento local escribe primero en un archivo temporal cifrado y publica el identificador definitivo mediante un movimiento sin sobrescritura. También rechaza enlaces simbólicos/puntos de reanálisis en las rutas de almacenamiento inspeccionadas y comprueba la ruta de cada clave antes de leer o eliminar.

**Limitaciones antes de producción:** todavía no hay análisis antimalware integrado y el adaptador actual sigue siendo almacenamiento local. Antes de ofrecer cargas de documentos a escala, integrar un escáner de malware (con estado de cuarentena y fallo cerrado) y un proveedor de objetos privado con cifrado, versionado, políticas de acceso, retención y recuperación. El límite de 60 MB es de contenido descomprimido, no un sustituto de un escáner.
## Permisos y rutas

- `documents.read`: consultar el catálogo institucional e historial.
- `documents.manage`: cargar, enviar a papelera y restaurar.
- `GET /api/documents/mine`: documentos propios del estudiante/docente o de estudiantes vinculados a un tutor aprobado, además de documentos institucionales compartidos.
- `GET /api/documents`: listado institucional con filtros por estudiante, docente o categoría.
- `POST /api/documents`: carga multipart.
- `GET /api/documents/{id}/download`: descarga autorizada.
- `DELETE /api/documents/{id}`: eliminación lógica.
- `GET /api/documents/deleted` y `POST /api/documents/{id}/restore`: papelera y restauración.
- `GET /api/documents/{id}/history`: historial de accesos y cambios.

La migración SQL Server añade las tablas, los predicados de seguridad por institución, los permisos y las asignaciones iniciales para Owner, Admin y Coordinator.

## Aplicación de migraciones

La factoría de EF Core exige una conexión dedicada de migraciones:

`ConnectionStrings__MigrationConnection` o `EDUNATION_SQLSERVER_MIGRATION_CONNECTION`.

No debe utilizarse el principal de ejecución de la API para aplicar cambios de esquema. La migración Stage 5 está generada y su script se validó por generación; su aplicación a una base SQL Server requiere configurar ese principal dedicado.
