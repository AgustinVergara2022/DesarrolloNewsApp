# NewsApp

Proyecto para la materia Desarrollo de Software (2023).

Aplicación web para buscar noticias, organizarlas en listas de lectura y recibir alertas por correo
cuando aparecen novedades sobre los temas que le interesan al usuario. Las noticias se obtienen de
[NewsAPI](https://newsapi.org).

## Funcionalidades

- **Búsqueda de noticias** en NewsAPI por palabra clave e idioma, con paginación y enlace al
  artículo original.
- **Listas de lectura** por usuario: crear, renombrar, eliminar, agregar y quitar noticias, y ver el
  contenido de cada lista.
- **Alertas** por palabra clave: un proceso automático consulta NewsAPI cada 60 minutos, guarda las
  noticias detectadas y envía un correo al usuario.
- **Notificaciones:** todas las noticias detectadas para las alertas del usuario. Se leen de la base
  de datos, sin consultar la API externa.
- **Estadísticas de monitoreo:** consultas a NewsAPI (total, de hoy, de los últimos 7 días,
  rechazadas por cupo y con error), cantidad de alertas y de notificaciones.

## Tecnologías

| Capa | Tecnologías |
|---|---|
| Backend | .NET 7, ABP Framework 7.3, Entity Framework Core 7, SQL Server, OpenIddict, MailKit |
| Frontend | Angular 16, Angular Material 16, ABP Angular 7.3 (tema LeptonX Lite) |
| Servicios externos | NewsAPI (noticias), Gmail SMTP (correos de alertas) |

## Estructura del repositorio

```
backend/     Solución ABP (NewsApp.sln): API, dominio, persistencia y proceso de alertas
frontend/    Aplicación Angular
```

## Requisitos

- SDK de .NET (el proyecto apunta a `net7.0`).
- SQL Server en `localhost` con autenticación de Windows. La cadena de conexión por defecto está en
  `backend/src/NewsApp.DbMigrator/appsettings.json`.
- Node.js 18 LTS. Con versiones más nuevas (por ejemplo 22) Angular CLI 16 muestra un aviso de
  "no soportado", aunque suele funcionar.
- ABP CLI 7.3.3, solo para regenerar el cliente de la API:
  `dotnet tool install -g Volo.Abp.Cli --version 7.3.3`
- Una API key gratuita de NewsAPI.
- Una cuenta de Gmail con **contraseña de aplicación**, para el envío de correos.

## Puesta en marcha

### 1. Backend

```powershell
cd backend
dotnet tool restore          # instala dotnet-ef 7.0.20 (herramienta local del repositorio)
dotnet dev-certs https --trust
```

**Secretos** (se guardan en User Secrets, nunca en archivos del repositorio):

```powershell
cd src\NewsApp.HttpApi.Host
dotnet user-secrets set "ExternalNewsApi:ApiKey" "<tu API key de NewsAPI>"
dotnet user-secrets set "Smtp:SenderEmail" "<cuenta de Gmail>"
dotnet user-secrets set "Smtp:SenderPassword" "<contraseña de aplicación de Gmail>"
cd ..\..
```

**Configuración del host.** El archivo `backend/src/NewsApp.HttpApi.Host/appsettings.json` **no se
versiona** (está en `.gitignore`). En la misma carpeta hay una plantilla sin secretos,
`appsettings.example.json`: copiala con el nombre `appsettings.json` y completá los valores
marcados con `<...>`:

```powershell
copy src\NewsApp.HttpApi.Host\appsettings.example.json src\NewsApp.HttpApi.Host\appsettings.json
```

Hay que completar `StringEncryption:DefaultPassPhrase` (una cadena aleatoria propia) y
`Abp:MailKit:SmtpUserName`. La clave de NewsAPI y las credenciales de Gmail **no** van en este
archivo: se cargan con `dotnet user-secrets`, como se indica arriba.

**Base de datos y ejecución:**

```powershell
dotnet run --project src\NewsApp.DbMigrator\NewsApp.DbMigrator.csproj
dotnet run --project src\NewsApp.HttpApi.Host\NewsApp.HttpApi.Host.csproj
```

La API queda en `https://localhost:44319` y Swagger en `/swagger`.

### 2. Frontend

```powershell
cd frontend
npm install
npx ng serve
```

La aplicación queda en `http://localhost:4200`. El backend tiene que estar corriendo. Para iniciar
sesión se usa el usuario `admin` con la contraseña inicial de ABP (ver la documentación de ABP);
conviene cambiarla antes de publicar la aplicación en un servidor.

Las listas de lectura, las alertas, las notificaciones y las estadísticas requieren sesión iniciada.
La búsqueda de noticias se puede usar sin sesión, pero agregar noticias a una lista sí la exige.

## Cliente TypeScript de la API

El cliente (`frontend/src/app/proxy`) se genera a partir de la API. Con el backend corriendo:

```powershell
cd frontend
abp generate-proxy -t ng -u https://localhost:44319
```

Hay que repetirlo cada vez que cambie un endpoint o un DTO.

## Migraciones de base de datos

```powershell
cd backend\src\NewsApp.EntityFrameworkCore
dotnet ef migrations add <NombreDeLaMigracion>
cd ..\..\..
dotnet run --project backend\src\NewsApp.DbMigrator\NewsApp.DbMigrator.csproj
```

Se usa `dotnet-ef` 7.0.20 como herramienta local del repositorio (`backend/.config`). Una versión
global más nueva de `dotnet ef` no es compatible con un proyecto en .NET 7.

## Límites y notas

- **NewsAPI (plan Developer):** 100 consultas por período de 24 horas (50 disponibles cada 12
  horas), noticias con 24 horas de retraso y uso solo para desarrollo y pruebas. Si se agota el
  cupo, el buscador muestra un aviso y el proceso de alertas reintenta en la siguiente pasada.
- **Proceso de alertas:** corre cada 60 minutos y hace una consulta a NewsAPI por cada alerta. Esa
  frecuencia está elegida para no agotar el cupo diario.
- **Estadísticas:** el contador de consultas a NewsAPI empieza desde que se activó el registro de
  accesos; las consultas anteriores no figuran.
- **Secretos:** `appsettings.json` del host y los archivos `appsettings.secrets.json` están
  ignorados por Git. No subir claves, contraseñas ni cadenas de conexión al repositorio. El frontend
  no debe contener secretos: todo lo que hay en él es legible desde el navegador.

## Condiciones mínimas de aprobación

| # | Condición | Dónde está |
|---|---|---|
| 1 | Búsqueda en NewsAPI | Pantalla **Noticias** |
| 2 | Crear y actualizar una lista de lectura | Pantalla **Listas de lectura** |
| 3 | Eliminar una lista de lectura | Pantalla **Listas de lectura** |
| 4 | Agregar un resultado de búsqueda a una lista | Botón "Agregar a lista" en **Noticias** |
| 5 | Crear una alerta desde un texto de búsqueda | Pantalla **Alertas** |
| 6 | Obtener las notificaciones de las alertas del usuario, sin consultar la API | Pantalla **Notificaciones** |
| 7 | Ejecución asincrónica que busca en la API, persiste notificaciones y envía mail | Proceso en segundo plano `AlertNewsBackgroundWorker` |
| 8 | Información estadística de monitoreo de accesos a la API | Pantalla **Estadísticas** |
