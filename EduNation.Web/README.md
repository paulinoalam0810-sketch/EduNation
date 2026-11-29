# EduNation Web

Frontend de EduNation, construido con React, TypeScript y Vite.

## Tecnologías

- React 19 y TypeScript.
- Vite para desarrollo y compilación.
- Tailwind CSS 4 para estilos.
- React Router para navegación.
- TanStack Query para estado del servidor y caché.
- React Hook Form y Zod para formularios y validación de módulos.
- Vitest, Testing Library y jsdom para pruebas.
- Oxlint para análisis estático.

## Requisitos

- Node.js 22.12 o superior.
- npm.

## Desarrollo local

Desde esta carpeta:

```powershell
npm install
npm run dev
```

Vite inicia normalmente en http://localhost:5173.

El proxy de desarrollo reenvía las rutas `/api/*` a la API ASP.NET Core en http://localhost:5261. Inicia primero la API con el perfil HTTP de Development:

```powershell
dotnet run --project ..\EduNation.API\EduNation.API.csproj --launch-profile http
```

La URL pública local de enlaces de correo se configura mediante User Secrets:

```powershell
dotnet user-secrets set "App:PublicBaseUrl" "http://localhost:5173" --project ..\EduNation.API\EduNation.API.csproj
```

El proxy solo aplica en desarrollo. En despliegue, el frontend y la API deben exponerse preferiblemente bajo el mismo origen mediante un reverse proxy que enrute `/api` al backend.

## Seguridad de sesión

- El access token JWT se mantiene solo en memoria; nunca se guarda en `localStorage`.
- El refresh token se entrega únicamente en una cookie `HttpOnly`, `SameSite=Strict`, limitada a `/api/auth`; en producción usa el prefijo `__Secure-` y atributo `Secure`.
- La renovación rota el refresh token. Logout revoca sesiones y limpia la cookie incluso cuando el access token ya expiró.
- Las solicitudes web incluyen `X-EduNation-Client: web` para proteger los endpoints que usan la cookie contra solicitudes CSRF simples.
- El identificador de institución activa se conserva en `sessionStorage`; no es un secreto ni un token.
- Las rutas internas requieren una sesión válida y la sesión se restaura mediante el endpoint de refresh.
- MFA para cuentas administrativas, selección y cambio de institución, invitaciones y recuperación/confirmación de correo utilizan los endpoints existentes de la API.

No habilites CORS abierto ni alojes la API en un origen distinto sin definir y probar una política explícita de CORS/CSRF.

## Validación

```powershell
npm run build
npm test
npm run lint
```

## Estructura

- `src/app`: router, providers, contexto de autenticación y protección de rutas.
- `src/components`: componentes compartidos.
- `src/layouts`: estructuras de página.
- `src/features`: módulos organizados por funcionalidad.
- `src/services`: integración con la API y estado efímero de sesión.
- `src/hooks`: hooks reutilizables.
- `src/types`: tipos compartidos.
- `src/test`: configuración de pruebas.
