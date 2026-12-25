# NewsApp

Proyecto para la materia Desarrollo de Software (2023).

Aplicación web para buscar noticias, organizarlas en listas de lectura y recibir alertas por correo
cuando aparecen novedades sobre los temas que le interesan al usuario. Las noticias se obtienen de
[NewsAPI](https://newsapi.org).

## Funcionalidades

- **Búsqueda de noticias** en NewsAPI por palabra clave e idioma, con paginación y enlace al artículo
  original. Los resultados se guardan en memoria durante 10 minutos, así que repetir una búsqueda no
  consume cupo de NewsAPI. Desde los resultados se puede **crear una alerta** con ese mismo texto.
- **Listas de lectura** por usuario: crear, renombrar, eliminar, agregar y quitar noticias, y ver el
  contenido de cada lista.
- **Alertas** por palabra clave: un proceso automático consulta NewsAPI cada 60 minutos, guarda las
  noticias detectadas y envía un correo al usuario.
- **Notificaciones:** todas las noticias detectadas para las alertas del usuario. Se leen de la base
  de datos, sin consultar la API externa.
- **Portada** con la actividad del usuario (alertas activas y noticias detectadas) y las estadísticas
  generales de la aplicación.
- **Estadísticas de monitoreo:** consultas a NewsAPI (total, de hoy, de los últimos 7 días,
  rechazadas por cupo y con error), cantidad de alertas y de notificaciones.

## Cómo funciona

1. El usuario busca noticias: el backend consulta NewsAPI (con una caché de 10 minutos) y devuelve los
   resultados.
2. Desde un resultado puede agregarlo a una lista de lectura (la noticia se guarda en la base) o crear
   una alerta con ese mismo texto.
3. Cada 60 minutos, un proceso en segundo plano (`AlertNewsBackgroundWorker`) consulta NewsAPI por
   cada alerta, guarda en la base las noticias nuevas como notificaciones y envía un correo al usuario.
4. La pantalla de Notificaciones lee esas noticias de la base, sin volver a consultar NewsAPI.
5. Cada consulta saliente a NewsAPI se registra (fecha, texto buscado y código de respuesta); con eso
   se arman las estadísticas de monitoreo.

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
conviene cambiarla antes de publicar la aplicación en un servidor. También se puede crear un usuario
propio desde la opción de registro de la página de inicio de sesión.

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
- **Caché de búsquedas:** el resultado de cada búsqueda (mismo texto, idioma y tamaño) se guarda 10
  minutos en la memoria del servidor. Se pierde al reiniciar el backend y no se comparte entre
  instancias.
- **Proceso de alertas:** corre cada 60 minutos y hace una consulta a NewsAPI por cada alerta. Esa
  frecuencia está elegida para no agotar el cupo diario.
- **Estadísticas:** el contador de consultas a NewsAPI empieza desde que se activó el registro de
  accesos; las consultas anteriores no figuran.
- **Secretos:** `appsettings.json` del host y los archivos `appsettings.secrets.json` están
  ignorados por Git. No subir claves, contraseñas ni cadenas de conexión al repositorio. El frontend
  no debe contener secretos: todo lo que hay en él es legible desde el navegador.

## Pruebas automatizadas

Las pruebas del backend están en `backend/test/NewsApp.Application.Tests` y se ejecutan con:

```powershell
cd backend
dotnet test test\NewsApp.Application.Tests
```

Usan xUnit, Shouldly y NSubstitute, junto con la infraestructura de pruebas de ABP. Hay tres tipos:

- **Integración (57 pruebas):** ejecutan el método real de un servicio de aplicación sobre una base de
  datos SQLite en memoria, que se crea de cero para cada prueba, con usuarios simulados. No tocan la
  base de datos real.
- **Unitarias (30 pruebas):** aíslan una clase reemplazando sus dependencias por dobles de prueba.
  Las respuestas de NewsAPI son simuladas, así que **no consumen cupo** ni necesitan internet, y el
  servicio de listas se simula para probar el controlador.
- **Verificación de atributos (5 pruebas):** en las demás pruebas la autorización está desactivada,
  así que estas comprueban por reflexión que los `[Authorize]` estén realmente puestos.

Cada prueba verifica una sola regla de un método y sigue tres pasos: preparar los datos, ejecutar el
método y comprobar el resultado. Se cubren los casos correctos y los casos de error (sin sesión, otro
usuario, datos inexistentes).

### Cobertura por método

Las clases de pruebas están en la carpeta indicada de `NewsApp.Application.Tests`.

| Clase probada | Método | Qué se verifica | Pruebas | Tipo |
|---|---|---|---|---|
| `ReadingListAppService` (`ReadingLists/`) | `GetListAsync` | solo las listas del usuario; sin sesión lanza excepción | 2 | Integración |
| | `GetNewsAsync` | noticias en el orden de la lista; otro usuario; lista inexistente | 3 | Integración |
| | `CreateAsync` | crea con sus noticias en orden; crea vacía | 2 | Integración |
| | `UpdateAsync` | el dueño actualiza; otro usuario no modifica; inexistente | 3 | Integración |
| | `DeleteAsync` | el dueño elimina; otro usuario no elimina; inexistente | 3 | Integración |
| | `AddNewsAsync` | agrega al final; no duplica; noticia inexistente; otro usuario; sin sesión | 5 | Integración |
| | `RemoveNewsAsync` | quita la noticia; si no estaba no cambia; otro usuario | 3 | Integración |
| `NewsAppService` (`News/`) | `SearchAsync` | texto vacío; por título; por contenido; ambas; sin coincidencias | 6 | Integración |
| | `SaveExternalAsync` | guarda y devuelve el `Id`; detecta duplicados (con y sin fecha); otra fecha crea una nueva; contenido nulo; sin título; sin sesión | 8 | Integración |
| `NewsExternalAppService` (`News/`) | `SearchExternalAsync` | texto vacío no consulta; conversión de artículos; URL e idiomas permitidos; error 429 (cupo), otro error y falla de conexión; caché de búsquedas (repetida, mayúsculas, otro idioma, errores sin guardar) | 19 | Unitaria |
| `NewsApiClient` (`Services/`) | `GetArticlesAsync` | conversión de artículos; URL; sin artículos; errores 429 y 500; falla de conexión | 6 | Unitaria |
| `ApiAccessLogHandler` (`Services/`) | registro de cada consulta a NewsAPI | consulta exitosa; rechazo por cupo; sin respuesta; texto recortado; un fallo al guardar no rompe la consulta | 5 | Integración |
| `AlertAppService` (`Alerts/`) | `CreateAsync` | guarda con el usuario y su email | 1 | Integración |
| | `GetNotificationsAsync` | solo las alertas del usuario; sin sesión | 2 | Integración |
| | `GetNewsAsync` | noticias de la alerta, la más reciente primero; otro usuario; inexistente; sin sesión | 4 | Integración |
| | `GetUserNotificationsAsync` | noticias de todas sus alertas; usuario sin alertas; sin sesión | 3 | Integración |
| | `DeleteAsync` | borra la alerta y sus noticias; otro usuario; inexistente; sin sesión | 4 | Integración |
| `StatsAppService` (`Stats/`) | `GetStatsAsync` | sin datos; alertas y notificaciones globales; consultas por fecha y estado | 3 | Integración |
| `ReadingListsController` (`Controllers/`) | `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `AddNewsAsync` | cada acción delega en el servicio; las excepciones no se ocultan | 5 | Unitaria |
| Atributos `[Authorize]` (`Security/`) | servicios y controlador | exigen sesión; el buscador es público | 5 | Verificación |

### Qué no cubren las pruebas automáticas

- **Proceso de alertas (`AlertNewsBackgroundWorker`):** el envío SMTP está dentro del propio método y no
  se puede reemplazar por un doble de prueba. Se decidió no refactorizarlo para no arriesgar el envío
  de correos, que funciona. Sus componentes sí están cubiertos (`NewsApiClient`,
  `ApiAccessLogHandler` y el guardado y la consulta de notificaciones en `AlertAppService`), y el
  flujo completo se verificó a mano, recibiendo los correos.
- **Frontend:** no tiene pruebas automáticas; se verificó manualmente.
- **Diferencias con la base real:** las pruebas usan SQLite y la aplicación usa SQL Server. Por
  ejemplo, la búsqueda por texto distingue mayúsculas en SQLite pero no en SQL Server, por eso las
  pruebas no dependen de eso.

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
