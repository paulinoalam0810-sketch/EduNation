# Gestión documental segura

## Alcance

EduNation almacena metadatos en SQL Server y contenido cifrado fuera del directorio público de la aplicación. Cada documento pertenece a una institución y puede estar asociado a un estudiante, a un docente o ser un documento institucional compartido.

- Formatos admitidos: PDF, PNG, JPG/JPEG, WEBP, DOCX, XLSX y CSV.
- Tamaño máximo: 15 MB por archivo.
- Se valida extensión, tipo MIME, firma y estructura de paquetes Office.
- El nombre original se conserva como metadato; el nombre físico usa identificadores aleatorios.
- El contenido se cifra con ASP.NET Core Data Protection antes de salir hacia el almacenamiento.
- SHA-256 se valida al descargar para detectar alteraciones.
- La eliminación es lógica; los eventos de carga, descarga, eliminación y restauración quedan registrados.
- Los documentos institucionales sin StudentId ni TeacherId son visibles para los miembros activos de esa institución.

## Análisis antimalware

El proveedor de producción es ClamAV mediante su protocolo TCP INSTREAM. El contenido se analiza antes de escribirlo en almacenamiento o crear sus metadatos en SQL Server.

- Solo una respuesta explícita `OK` permite continuar.
- Una detección `FOUND` rechaza la carga con HTTP 422.
- Respuestas inválidas, timeout o indisponibilidad bloquean la carga (fail closed); no se guarda el documento.
- El servicio se configura con `Documents:MalwareScanning:Provider=ClamAV`, host, puerto (3310 por defecto) y timeout (30 segundos por defecto).
- El escáner deshabilitado solo se registra en Development y Testing. Production no inicia si ClamAV no está configurado.

ClamAV debe ejecutarse como servicio aislado, actualizado automáticamente con firmas recientes y accesible únicamente desde la red privada de la API. La API no instala ni administra el daemon.

## Almacenamiento de objetos S3-compatible

Existe un adaptador S3-compatible basado en AWS SDK for .NET. Puede conectarse a Cloudflare R2, AWS S3, MinIO u otro servicio compatible mediante endpoint configurable. No se ha elegido ni creado una cuenta de proveedor.

Configuración (usar variables de entorno o gestor de secretos; nunca guardar credenciales en appsettings ni Git):

- `Documents:StorageProvider=S3`
- `Documents:S3:ServiceUrl`: endpoint HTTPS del proveedor.
- `Documents:S3:Bucket`: bucket privado creado previamente.
- `Documents:S3:Region`: región de firma (R2 suele usar `auto`; otros proveedores indican la suya).
- `Documents:S3:AccessKey` y `Documents:S3:SecretKey`: credenciales limitadas al bucket.

El adaptador cifra cada objeto con Data Protection antes de enviarlo y descifra al leerlo. El bucket debe permanecer privado, sin acceso público, con versionado, política de ciclo de vida/retención, auditoría del proveedor y protección contra eliminación accidental. Configurar respaldos y probar restauración. Mantener persistentes y respaldadas las llaves de Data Protection: perderlas impide descifrar documentos existentes.

Production exige S3-compatible con HTTPS y ClamAV; no inicia con almacenamiento local ni análisis antimalware deshabilitado. El bucket no se crea automáticamente: debe aprovisionarse y probarse antes del despliegue. Las credenciales deben tener únicamente permisos necesarios sobre ese bucket.

## Configuración local

Development usa almacenamiento local cifrado por defecto:

- Archivos: `EduNation.API/App_Data/document-storage`
- Llaves de Data Protection: `%LOCALAPPDATA%/EduNation/DataProtection-Keys`

En producción no se debe usar almacenamiento local. El adaptador local permanece disponible para desarrollo y pruebas.

## Validación de archivos Office

Los archivos DOCX y XLSX se validan como paquetes Open XML ZIP: se exige la estructura principal correspondiente al tipo declarado, se rechazan rutas internas inseguras, entradas duplicadas, paquetes con macros VBA y archivos cuyo contenido expandido exceda 60 MB o 2.048 entradas. Una cabecera ZIP por sí sola no es suficiente.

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

## Operación y limitaciones

El escaneo reduce el riesgo de distribuir archivos maliciosos, pero no garantiza que todo archivo sea seguro. Mantener ClamAV y sus firmas actualizados, restringir el acceso de red, registrar fallos y establecer alertas. Los archivos existentes antes de activar el escáner no se vuelven a analizar automáticamente; planificar un barrido de inventario antes de habilitar descargas en un entorno migrado.
