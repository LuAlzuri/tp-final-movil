# Turnero Peluquería

Sistema de gestión de turnos para una peluquería canina, compuesto por una aplicación móvil .NET MAUI Blazor Hybrid y una API REST con ASP.NET Core y SQL Server. Permite que los tutores soliciten atención para sus perros, que los veterinarios organicen la disponibilidad y registren los servicios realizados, y que la administración consulte la actividad del establecimiento.

El proceso abarca desde la solicitud hasta la finalización del turno, con control de cupos diarios, antecedentes de cada mascota y restricciones de reserva por cancelaciones reiteradas.

## Funcionalidades por rol

| Rol | Funcionalidades disponibles en la aplicación |
| --- | --- |
| **Tutor** | Consultar sus perros, ver cupos disponibles, solicitar turnos con uno a diez servicios, cancelar solicitudes normales pendientes o aprobadas y consultar estados e historial. |
| **Veterinario** | Gestionar tutores y teléfonos, registrar y editar perros, subir o reemplazar sus fotos, consultar patologías, administrar cupos diarios y catálogos de servicios, tratamientos y patologías; aprobar, rechazar, cancelar y completar turnos indicando servicios realizados y observaciones; consultar, aplicar y levantar vetos y registrar reservas presenciales. |
| **Administrador** | Gestionar veterinarios y catálogos, consultar movimientos de auditoría y errores de la API, consultar informes por período y generar sus PDF. |

El administrador crea las cuentas de los veterinarios y estos registran a los tutores. Los permisos se comprueban en la API; las consultas del tutor se restringen a sus propias mascotas y turnos.

**Alcance actual de la interfaz.** La app permite cambiar la contraseña propia y quitar la foto de una mascota. El cambio de contraseña está disponible en el menú de administrador y veterinario y mediante el botón de candado del inicio del tutor; exige la contraseña actual y repetir la nueva, y solicita iniciar sesión nuevamente. No incluye restablecer contraseñas de otras cuentas.

## Cómo se gestiona un turno

```mermaid
stateDiagram-v2
    [*] --> Pendiente: Solicitud del tutor
    Pendiente --> Aprobado: Aprobación veterinaria
    Pendiente --> Rechazado: Rechazo veterinario
    Pendiente --> CanceladoPorTutor: Cancelación del tutor
    Aprobado --> CanceladoPorTutor: Cancelación del tutor
    Aprobado --> CanceladoPorVeterinario: Cancelación veterinaria
    Aprobado --> Completado: Registro de la atención
```

- **Disponibilidad por día.** Cada solicitud reserva inicialmente un cupo. Al aprobarla, el veterinario puede ajustar la cantidad ocupada si existe disponibilidad. Los turnos pendientes, aprobados y completados consumen capacidad; rechazar o cancelar libera la reserva.
- **Validación de la solicitud.** No se admiten fechas pasadas, servicios repetidos ni más de un turno activo del mismo perro para el mismo día. Si para la fecha solicitada el perro tendrá menos de 45 días y no tiene el calendario de vacunación completo, la solicitud se rechaza.
- **Finalización de la atención.** Solo puede completarse un turno aprobado cuya fecha ya haya llegado. Se distinguen los servicios solicitados de los efectivamente realizados y se conservan las observaciones y los tratamientos registrados.
- **Vetos de reserva.** Tres cancelaciones del tutor generan un veto automático, con un conteo que se reinicia tras una atención completada o el levantamiento de un veto. El veterinario también puede aplicar vetos manuales. Un tutor vetado conserva la posibilidad de recibir una reserva presencial gestionada por un veterinario desde el detalle del tutor.

### Circuito de la reserva presencial

Cuando un tutor tiene un veto vigente, debe comunicarse con el establecimiento para coordinar la reserva. El veterinario ingresa a **Turnos → Turnos presenciales**, elige un tutor con veto vigente y selecciona una mascota del tutor, un día con cupos disponibles y entre uno y diez servicios. También puede acceder desde **Listado de tutores → Detalle del tutor → Reserva presencial**.

```mermaid
stateDiagram-v2
    [*] --> Aprobado: Reserva presencial registrada por el veterinario
    Aprobado --> Completado: Registro de la atención
    Aprobado --> CanceladoPorVeterinario: Cancelación veterinaria
```

- **Aprobación directa.** La reserva se crea aprobada, ocupa inicialmente un cupo y registra al veterinario responsable. No pasa por el estado pendiente ni requiere una segunda aprobación.
- **Cancelación.** El tutor puede consultar el turno, pero no cancelarlo desde la app, incluso si posteriormente se levanta su veto. Para cambios o cancelaciones debe comunicarse con el establecimiento; la cancelación la realiza el veterinario.
- **Atención e historial.** Al llegar la fecha, el veterinario registra los servicios realizados, tratamientos y observaciones y completa el turno. La atención queda disponible en el historial de la mascota. Completarla reinicia el conteo de cancelaciones, pero no levanta un veto vigente.

La API conserva las validaciones de disponibilidad, mascota y veto vigente y registra la creación, aprobación y posteriores operaciones en auditoría.

## Arquitectura y persistencia

```mermaid
flowchart LR
    App[App MAUI / componentes Razor] -->|HTTP / JSON y JWT| API[API ASP.NET Core]
    API --> Servicios[Servicios de negocio]
    Servicios --> EF[EF Core]
    EF --> SQL[(SQL Server)]
    Servicios --> Archivos[Fotos en wwwroot/uploads]
    Servicios --> PDF[Informes PDF]
    API --> Logs[Registro de errores]
```

La app ejecuta sus componentes Razor dentro de una vista web nativa. Sus clientes por módulo utilizan `HttpClient`; `SesionService` administra el estado de autenticación y guarda el token y su vencimiento en el almacenamiento seguro del dispositivo. Al restaurar una sesión, consulta el perfil en la API.

La pantalla nativa de arranque y el ícono de instalación usan la patita de VeteApp del login, con fondo turquesa `#9BE1E3` y los acentos oscuros y rosados de la app. Los recursos están en `Turnero.App/Resources/Splash` y `Resources/AppIcon`; el tamaño y fondo se configuran con `MauiSplashScreen` y `MauiIcon` en el proyecto. El logo conserva margen para los recortes de Android. Los cambios se incorporan al compilar e instalar la app; no dependen de la API ni requieren migraciones.

En el backend, los controladores exponen los recursos y aplican permisos por rol. Los servicios concentran procesos como las transiciones de turnos, los vetos, las bajas, las imágenes y los informes. Los DTO definen los datos intercambiados y `AppDbContext` aplica las configuraciones del modelo relacional.

El modelo contiene **20 entidades**. Separa las cuentas de usuario de los perfiles de tutor y veterinario; vincula cada perro con su tutor, sus patologías y su imagen; y relaciona los turnos con los cupos, servicios y tratamientos. Las migraciones definen el esquema y la carga inicial de catálogos. Las relaciones restringen los borrados en cascada para proteger la información vinculada.

## Tecnologías principales

| Responsabilidad | Tecnología |
| --- | --- |
| Aplicación móvil | .NET MAUI Blazor Hybrid, componentes Razor y C#; destino Android `net10.0-android`, mínimo Android 7.0 / API 24. |
| API REST | ASP.NET Core sobre `net10.0`. |
| Persistencia | SQL Server y Entity Framework Core **10.0.14**; herramienta local `dotnet-ef` **10.0.14**. |
| Autenticación | JwtBearer **10.0.14**, JWT firmado con HMAC-SHA256 y `PasswordHasher<Usuario>`. |
| Documentación de API | Swagger/OpenAPI con Swashbuckle **10.3.1**. |
| Informes e imágenes | QuestPDF **2026.9.1** y SkiaSharp **4.153.1**, con assets nativos para Linux. |
| Registro de errores | Serilog.Extensions.Logging **10.0.0** y Serilog.Sinks.File **7.0.0**. |
| Verificación funcional | ASP.NET Core MVC Testing y EF Core SQLite **10.0.14**; pruebas opcionales con SQL Server y Kestrel. |

El proyecto MAUI declara además destinos para iOS, Mac Catalyst y Windows según el sistema de compilación. El flujo de ejecución móvil documentado en el repositorio es Android; las versiones de MAUI se resuelven mediante `$(MauiVersion)`.

## Decisiones técnicas destacadas

- **Consistencia de cupos y estados.** Las solicitudes y los cambios de turno se ejecutan en transacciones con aislamiento `Serializable`. Los conflictos de concurrencia de SQL Server contemplados por los servicios se convierten en respuestas HTTP 409 para que el cliente consulte el estado y reintente.
- **Sesiones vinculadas a la cuenta vigente.** Además de validar firma, emisor, audiencia y vencimiento del JWT, la API consulta que la cuenta siga activa y que su rol y versión de credenciales coincidan. Cambiar la contraseña invalida los tokens anteriores.
- **Protección del inicio de sesión.** Las contraseñas se almacenan mediante hash; los errores no distinguen entre una cuenta inexistente y una contraseña incorrecta. Un limitador por IP controla los intentos de acceso sin confiar en la cabecera `X-Forwarded-For` enviada por el cliente.
- **Historial y trazabilidad.** Las bajas de tutores, veterinarios y perros son lógicas y se bloquean si existen turnos pendientes o aprobados desde el día actual. La auditoría registra acciones y también permite ordenar cancelaciones y reinicios del conteo cuando coinciden sus fechas.
- **Fechas del negocio.** Los instantes se almacenan y se devuelven por la API en UTC; la app muestra las fechas y horas de errores y movimientos de auditoría en la zona America/Argentina/Buenos_Aires, independientemente de la zona del dispositivo o servidor. Los días de atención y los períodos de informes se interpretan con la fecha de Argentina.
- **Validación real de imágenes.** La API comprueba extensión, tipo de contenido y decodificación con SkiaSharp. Admite JPG, PNG y WebP estáticos de hasta 5 MiB, con límites de dimensiones y píxeles. Coordina el reemplazo del archivo con la transacción de sus metadatos.
- **Errores separados de la auditoría.** Un middleware devuelve errores JSON y evita exponer detalles internos en las respuestas inesperadas. Serilog escribe los errores en archivos JSON con rotación, consultables por el administrador.

## Informes de administración

La API entrega los datos en JSON para las grillas de la app y genera PDF para tres consultas por período:

- **Frecuencia de solicitudes:** cantidad de solicitudes por día de creación, independientemente del estado posterior.
- **Turnos con servicio completo:** atenciones finalizadas con al menos un servicio y todos los servicios realizados.
- **Turnos con servicios incompletos:** atenciones finalizadas con algún servicio sin realizar, con sus observaciones y las patologías actuales de los perros asociados. Estas patologías no constituyen una captura histórica de su estado al momento de la atención.

Las grillas consumen `/api/reportes/{tipo}/datos`; el PDF se obtiene desde `/api/reportes/{tipo}`. Ambos formatos están restringidos al administrador.

Después de **Generar PDF**, la app ofrece **Previsualizar PDF**, **Descargar PDF** y **Compartir PDF**, con el mismo estilo del módulo. Previsualizar abre el archivo con el visor instalado en el teléfono; si no hay uno disponible, se muestra un aviso y se conservan las otras acciones. Descargar en Android abre el selector del sistema para elegir nombre y ubicación, por ejemplo Descargas. Solo muestra éxito después de copiar el archivo completo; cancelar el selector no se presenta como error ni como descarga completada. Estas acciones reutilizan el PDF ya generado y no vuelven a consultar la API. Cambiar las fechas del formulario no modifica el archivo existente hasta generar otro.

La copia temporal se conserva en `CacheDirectory/sharing-root` y no equivale a una descarga permanente. La exportación usa `ACTION_CREATE_DOCUMENT`, sin pedir permisos generales de almacenamiento; el archivo queda en el destino elegido por la persona. El proveedor de archivos de MAUI para abrir/compartir queda limitado a `sharing-root`. El guardado con selección de destino se implementó para Android; la vista previa y compartir usan las API de MAUI. No hay cambios de API, endpoints ni migraciones para estas opciones.

Estas acciones compilan para Android y se revisaron con los componentes reales en 320, 390 y 844 píxeles, simulando falta de visor, cancelación del selector, error de destino, copia correcta y compartir. La validación del visor y del selector nativo en un teléfono/emulador sigue pendiente: no había un dispositivo conectado durante esta revisión.

Los informes de servicios completos e incompletos incluyen `turnos`: número de turno, fecha reservada, fecha de finalización en Argentina, mascota, tutor, veterinario y todos los servicios solicitados con su resultado **Realizado / Sin realizar**. La grilla permite desplazamiento horizontal en pantallas angostas y el PDF incluye una ficha por atención. El período se sigue filtrando por finalización; la fecha reservada se muestra aparte y el total cuenta turnos, sin duplicarlos por servicio.

El veterinario de la atención se obtiene del autor de la auditoría **Completar**, no del veterinario que aprobó el turno. Se conservan las referencias de profesionales dados de baja. Si un registro histórico no tiene esa auditoría, se devuelve el responsable nulo y se muestra **Veterinario no identificado**; no se deduce su identidad. Los nombres y descripciones corresponden a los registros actuales vinculados, no a una copia histórica de sus textos.

Este detalle requiere publicar la API actualizada y actualizar la app; **no requiere migraciones ni cambios de esquema**. La respuesta agrega datos y conserva los campos anteriores. Una app nueva contra una API anterior conserva el total y avisa que el detalle no está disponible en esa versión del servidor.

Verificación de esta ampliación: 398 comprobaciones de API con SQLite, 78 de clientes/formularios y 27 con SQL Server LocalDB y Kestrel. Incluyen distinción entre aprobador y autor de la atención, profesional dado de baja, ausencia de auditoría, fechas del período argentino y resultados de cada servicio. Los PDF generados se revisaron visualmente y las grillas se comprobaron con componentes reales y datos simulados en 320, 390 y 844 píxeles. Android compila; falta recorrer esta ampliación en un dispositivo contra la API publicada.

## Estructura del repositorio

```text
tp-final-movil/
├── Turnero.App/                    Aplicación móvil MAUI Blazor Hybrid
│   ├── Components/                 Páginas Razor, navegación y componentes
│   ├── Seguridad/                  Sesión, roles y comunicación autenticada
│   ├── Turnos/, Cupos/, Perros/     Clientes y modelos de los módulos
│   ├── Platforms/                  Integración con las plataformas nativas
│   └── wwwroot/                    Estilos, imágenes y recursos de la interfaz
├── turnero_peluqueria/             API REST
│   ├── Controllers/                Rutas HTTP y autorización
│   ├── Services/                   Reglas y procesos de negocio
│   ├── Data/                       Contexto, configuraciones y migraciones
│   ├── Entities/                   Entidades del dominio
│   ├── DTOs/                       Contratos de solicitudes y respuestas
│   ├── Security/                   JWT y configuración de autenticación
│   └── Exceptions/                 Manejo centralizado de errores
├── tests/
│   ├── VerificacionModelo/         Modelo relacional y generación de SQL
│   ├── VerificacionAutenticacion/  Verificaciones funcionales de la API
│   ├── VerificacionVetosApp/       Clientes y formularios de la app con HTTP simulado
│   └── VerificacionDialogosApp/    Diálogos de la interfaz (Node.js)
├── docs/                           Documentación del proyecto
│   ├── diagramas-casos-de-uso/     Casos de uso UML (PlantUML y PNG)
│   ├── diagramas-flujo/            Estados y actividades (PlantUML y PNG)
│   ├── diagramas-navegacion/       Navegación de pantallas (PlantUML y PNG)
│   └── capturas/                   Capturas de pantalla por rol
├── .config/dotnet-tools.json       Versión local de dotnet-ef
├── DER-turnero.svg                 Diagrama entidad-relación
└── trabajo_final.sln               Solución de backend, app y verificadores
```

## Instalación y ejecución local

1. **Preparar las herramientas.** Instalar el SDK de .NET 10 y disponer de una instancia de SQL Server. Para ejecutar la app Android, agregar la carga de trabajo de .NET MAUI, el SDK de Android y un emulador o dispositivo. Los comandos siguientes se ejecutan desde la raíz del repositorio en **PowerShell 7**.

2. **Crear la configuración local de la API.**

   ```powershell
   if (-not (Test-Path turnero_peluqueria/appsettings.json)) {
       Copy-Item turnero_peluqueria/appsettings.example.json turnero_peluqueria/appsettings.json
   }
   $env:Jwt__Key = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

   Ajustar `ConnectionStrings:DefaultConnection` en el archivo local para la instancia de SQL Server. El ejemplo usa autenticación integrada: si el entorno requiere otro método, adaptar la cadena. `Jwt:Issuer`, `Jwt:Audience` y el resto de los valores de referencia están en `appsettings.example.json`. La clave JWT debe tener al menos 32 bytes; conservarla entre reinicios permite mantener vigentes las sesiones existentes. El archivo local está ignorado por Git.

3. **Restaurar y preparar la base de datos.** Con los requisitos de MAUI instalados para restaurar la solución completa:

   ```powershell
   dotnet restore trabajo_final.sln
   dotnet tool restore
   dotnet ef database update --project turnero_peluqueria
   ```

   Para trabajar solo con el backend, se puede restaurar `turnero_peluqueria` en lugar de la solución completa, sin instalar las herramientas móviles.

4. **Crear el administrador inicial.** Completar `Bootstrap:Username`, `Nombre`, `Apellido`, `Email` y `Password` en la configuración local o mediante variables `Bootstrap__...`. La contraseña debe tener entre 12 y 128 caracteres. Ejecutar una sola vez:

   ```powershell
   dotnet run --project turnero_peluqueria -- --crear-administrador
   ```

   El comando rechaza la creación si ya existe un administrador. No guardar estos valores en archivos versionados.

5. **Iniciar la API.**

   ```powershell
   dotnet run --project turnero_peluqueria --launch-profile https
   ```

   El perfil configura `https://localhost:7122` y `http://localhost:5004`. En desarrollo, Swagger está disponible en `https://localhost:7122/swagger`. El entorno debe confiar en el certificado HTTPS de desarrollo. Para obtener un token, usar `POST /api/autenticacion/iniciar-sesion` con `email` y `contrasena`, y enviarlo en las consultas protegidas como `Authorization: Bearer <token>`.

6. **Ejecutar la aplicación Android.** Abrir `trabajo_final.sln` en Visual Studio con soporte para MAUI y .NET 10, seleccionar `Turnero.App` como proyecto de inicio y elegir un emulador o dispositivo Android. La URL de la API se define en `Turnero.App/MauiProgram.cs`. Para usar el backend local, ajustarla a una dirección HTTPS accesible y confiable desde el dispositivo o emulador.

## Verificación del proyecto

Los verificadores son programas de consola y se ejecutan con `dotnet run`:

```powershell
dotnet run --project tests/VerificacionModelo
dotnet run --project tests/VerificacionAutenticacion
```

`VerificacionModelo` construye el modelo y genera SQL sin conectarse a un servidor. Comprueba relaciones, claves, índices, restricciones y migraciones. `VerificacionAutenticacion` inicia la API con SQLite en memoria y comprueba autenticación, permisos, gestión de recursos, turnos, vetos, auditoría, informes e imágenes.

Para comprobar las migraciones y la concurrencia con SQL Server y Kestrel, configurar `TURNERO_SQLSERVER_PRUEBAS` con la conexión a una **instancia de pruebas con permiso para crear y eliminar bases**, y ejecutar:

```powershell
dotnet run --project tests/VerificacionAutenticacion -- --sqlserver
```

Este modo crea y elimina una base con nombre aleatorio. Las comprobaciones con SQLite no sustituyen esta verificación específica de SQL Server.

La compilación de la solución completa, con las herramientas de sus destinos móviles instaladas, se realiza mediante `dotnet build trabajo_final.sln`. Para compilar únicamente el backend: `dotnet build turnero_peluqueria`.

## API configurada y almacenamiento

La app apunta en `MauiProgram.cs` a [la API configurada en MonsterASP](https://trabajo-final-vet-mov.runasp.net/). Esta dirección identifica el destino incluido en el código; su disponibilidad depende del despliegue. Las pantallas de informes requieren que la API publicada incluya también las rutas de datos para sus grillas.

Las fotos se guardan en `turnero_peluqueria/wwwroot/uploads`. Al desplegar, esa carpeta necesita almacenamiento persistente y compartido si hay varias instancias. La subida utiliza `POST /api/perros/{id}/imagen`, con el campo multipart `archivo`; el borrado utiliza `DELETE /api/perros/{id}/imagen`. Ambas operaciones requieren un veterinario autenticado. Las imágenes se sirven públicamente a quien conozca su URL.

## Documentación del proyecto

- [Documentación del proyecto (Word)](docs/Alzuri_Documentacion_proyectoFinal_completado.docx): descripción, alcance, funcionalidad implementada, casos de uso, diagramas de flujo, modelo de datos y navegación.
- [Diagrama entidad-relación](DER-turnero.svg).
- [Diagramas de casos de uso](docs/diagramas-casos-de-uso/): vista general, tutor, veterinario (tutores y perros; agenda y atención; vetos y reservas presenciales), catálogos y administrador. Cada ABMC se modela como un caso «Gestionar …» extendido por sus operaciones.
- [Diagramas de flujo](docs/diagramas-flujo/): ciclo de vida del turno, solicitud, resolución y cierre de la atención, cancelación con veto automático y reserva presencial.
- [Diagramas de navegación de pantallas](docs/diagramas-navegacion/): acceso general y un diagrama por rol.
- [Capturas de pantalla](docs/capturas/): 49 pantallas de la app por rol (acceso, tutor, veterinario y administrador), todas en tamaño de pantalla de teléfono (390 × 844 px) con datos de ejemplo. También están en el Anexo C de la documentación.

Los diagramas se escriben en PlantUML (`.puml`) junto a su imagen PNG. Para regenerarlos se necesita Java y Graphviz:

```powershell
Get-ChildItem docs/diagramas-*/*.puml | ForEach-Object { java -jar plantuml.jar -tpng $_.FullName }
```

### Navegación de la app

| Rol | Pantallas principales |
| --- | --- |
| **Todos** | Iniciar sesión → Inicio del rol. Menú lateral con Inicio, secciones del rol, Cambiar contraseña y Cerrar sesión. |
| **Tutor** | Inicio (sus mascotas) → Menú de la mascota → Solicitar turno (cupos → servicios → confirmar), Estados de turnos (cancelar) e Historial. |
| **Veterinario** | Turnos (Gestionar solicitudes, Completar turno, Turnos presenciales), Listado de tutores (detalle, teléfonos, vetos, perros, reserva presencial), Cupos y Catálogos. |
| **Administrador** | Gestionar veterinarios, Gestionar catálogos, Consultar auditoría (movimientos y errores) y Generar informes (grilla o PDF). |

## Hitos de la aplicación móvil

| Rol | Caso de uso | Pantalla o acción en la app | Estado |
| --- | --- | --- | --- |
| Todos | Iniciar y cerrar sesión. | Inicio de sesión y menú del rol | Realizado |
| Todos | Cambiar la contraseña propia. | Menú → Cambiar contraseña; candado en el inicio del tutor | Realizado |
| Tutor | Consultar sus perros. | Inicio del tutor y menú de cada mascota | Realizado |
| Tutor | Consultar cupos y servicios. | Solicitar turno | Realizado |
| Tutor | Solicitar un turno con uno a diez servicios. | Solicitar turno → Confirmar | Realizado |
| Tutor | Cancelar un turno normal pendiente o aprobado; las reservas presenciales se gestionan con el establecimiento. | Estados de turnos → Cancelar | Realizado |
| Tutor | Consultar el estado y el historial de sus turnos. | Estados de turnos y Consultar historial | Realizado |
| Veterinario | Gestionar tutores y teléfonos. | Listado de tutores → Detalle | Realizado |
| Veterinario | Gestionar perros y agregar o reemplazar sus fotos. | Detalle del tutor → Sus perros → Gestionar | Realizado |
| Veterinario | Quitar la foto de un perro. | Editar perro → Quitar foto → Confirmar → Guardar; permite Deshacer | Realizado |
| Veterinario | Consultar la ficha del perro y sus patologías. | Detalle del perro | Realizado |
| Veterinario | Asignar, editar y quitar patologías de un perro. | Agregar o editar perro → Patologías | Realizado |
| Veterinario | Gestionar cupos diarios y consultar los turnos aprobados de cada fecha. | Cupos | Realizado |
| Veterinario | Gestionar los catálogos de servicios, tratamientos y patologías. | Gestionar catálogos | Realizado |
| Veterinario | Consultar, aprobar, rechazar y cancelar turnos según su estado. | Turnos → Gestionar solicitudes | Realizado |
| Veterinario | Completar la atención y registrar los servicios realizados y las observaciones. | Turnos → Completar turno | Realizado |
| Veterinario | Registrar tratamientos y sus motivos al completar un turno. | Turnos → Completar turno → Gestionar | Realizado |
| Veterinario | Consultar, aplicar y levantar vetos. | Detalle del tutor → Vetos del tutor e historial paginado | Realizado |
| Veterinario | Registrar una reserva presencial para un tutor con veto vigente. | Turnos → Turnos presenciales → Tutor vetado → Mascota, día y servicios; también desde el detalle del tutor | Realizado |
| Administrador | Gestionar veterinarios. | Gestionar veterinarios | Realizado |
| Administrador | Gestionar catálogos. | Gestionar catálogos | Realizado |
| Administrador | Consultar movimientos de auditoría. | Consultar auditoría → Movimientos | Realizado |
| Administrador | Consultar errores de la API. | Consultar auditoría → Errores | Realizado |
| Administrador | Consultar informes por período y generar sus PDF. | Generar informes | Realizado |

## Vetos y reserva presencial

Desde **Veterinario → Listado de tutores → Detalle del tutor → Vetos del tutor** se consulta el estado vigente y el historial de 20 registros por página. Se muestran las fechas (UTC), motivos y el nombre del veterinario que aplicó el veto; los automáticos se identifican como tales. El contrato actual no registra un veterinario específico para el levantamiento: la identidad del actor se conserva en auditoría.

Aplicar y levantar requieren confirmación, con motivo opcional de hasta 500 caracteres. Durante el envío se bloquean las acciones. Después de cada intento se consulta nuevamente el estado; ante un conflicto o respuesta incierta se exige cerrar el aviso y revisar el estado antes de repetir. No se reintentan automáticamente las escrituras.

La consulta `GET /api/tutores/{tutorId}/vetos/vigente` devuelve `{ "veto": null }` o el veto vigente, sin depender de las páginas del historial. Este endpoint y el historial son exclusivos del veterinario. Las respuestas de veto incorporan `veterinarioNombre` cuando corresponde. **La API deberá incorporar estos cambios antes de utilizar esta versión del front con el servidor alojado.** Es necesario aplicar la migración `RegistrarOrigenPresencialTurno` antes de actualizar la API. Agrega `Turnos.EsPresencial` y recupera el origen de las reservas anteriores que tienen auditoría `SolicitarPresencial`; conserva sus estados.

En **Turnos**, debajo de **Gestionar solicitudes**, aparece la tarjeta **Turnos presenciales**. Lista únicamente tutores activos con veto vigente, consultado mediante el endpoint específico para cada tutor y considerando todas las páginas del listado de tutores. Si no hay ninguno, muestra **No hay tutores vetados**. Si una consulta falla, muestra un error y permite reintentar, sin presentar una lista parcial como si estuviera completa. La lista puede actualizarse y el formulario vuelve a comprobar el veto al ingresar. Este acceso reutiliza la API existente, sin nuevos endpoints ni migraciones.

Con veto vigente también aparece **Reserva presencial** en el detalle del tutor. Permite elegir una de sus mascotas, una fecha desde hoy con disponibilidad y entre uno y diez servicios. Reutiliza el selector de servicios y la confirmación de solicitud. Envía `POST /api/turnos/presencial`; queda aprobada directamente, con el veterinario responsable y registros de creación y aprobación en auditoría. El tutor no puede cancelarla desde la app ni llamando directamente a la API, aunque después se levante su veto. El veterinario conserva la cancelación y la finalización de la atención. La API conserva las validaciones de pertenencia, cupos, fechas y vigencia del veto.

El tutor vetado conserva acceso a sus mascotas, estados e historial. Si solicita un turno, la API bloquea la operación y la interfaz indica que debe comunicarse con el establecimiento. La app del tutor no consulta endpoints internos de vetos.

Reglas conservadas: el veto alcanza a todas las mascotas del tutor; tres cancelaciones del tutor generan el veto automático; los rechazos y cancelaciones del veterinario no cuentan. Completar una atención o levantar un veto reinician el conteo; completar no levanta un veto vigente. Se conserva un único veto vigente y la auditoría de operaciones.

Los formularios de alta muestran el mínimo de 12 caracteres para la contraseña, sin informar su máximo como ayuda. Se mantienen `maxlength`, las validaciones de cliente y servidor y los errores por superar 128 caracteres.

### Verificación de esta integración

```powershell
dotnet run --project tests/VerificacionAutenticacion/VerificacionAutenticacion.csproj
dotnet run --project tests/VerificacionModelo/VerificacionModelo.csproj
dotnet run --project tests/VerificacionVetosApp/VerificacionVetosApp.csproj
node tests/VerificacionDialogosApp/verificar-dialogos.cjs
```

Las pruebas de API ejercitan el bloqueo, reserva presencial con aprobación directa y cancelación del tutor prohibida, finalización sin levantar el veto, levantamiento y nueva solicitud del tutor; también el veto automático entre mascotas, reinicios del conteo, permisos, auditoría, conflictos por operaciones repetidas, motivos de 500/501 caracteres y consulta vigente fuera de la primera página. Las pruebas del cliente usan un transporte HTTP simulado con los clientes reales y verifican autenticación, rutas, paginación, errores y límites de contraseña de los modelos de formularios.

Para comprobar concurrencia real en SQL Server, configurar `TURNERO_SQLSERVER_PRUEBAS` con una instancia de pruebas y ejecutar:

```powershell
dotnet run --project tests/VerificacionAutenticacion/VerificacionAutenticacion.csproj -- --sqlserver
```

Este modo crea y elimina una base temporal; incluye altas y levantamientos de veto simultáneos. Se ejecutó este modo contra SQL Server LocalDB: 24 comprobaciones correctas, incluidas las operaciones de veto simultáneas. Queda pendiente repetir el circuito completo en Android contra una API local actualizada. Las comprobaciones de UI en navegador con datos simulados no sustituyen esa prueba integrada en el dispositivo.

Resultado de esta revisión: 387 comprobaciones de API, 158 del modelo y 55 de clientes/formularios correctas; compilación Android sin errores ni advertencias. En navegador móvil se verificaron aplicación, historial, reserva presencial con confirmación y retorno al tutor, levantamiento y disposición horizontal, usando datos simulados.

Para actualizar el servidor con este cambio: generar el script SQL idempotente con `dotnet ef migrations script --idempotent --project turnero_peluqueria --output artifacts/monsterasp-migraciones.sql`, aplicar las migraciones pendientes en la base y luego publicar la API y actualizar la app. Esta implementación no ejecuta cambios sobre MonsterASP ni publica versiones. Las solicitudes normales siguen pendientes hasta la aprobación del veterinario. Las reservas presenciales anteriores conservan su estado: si estaban pendientes, el veterinario debe aprobarlas por el circuito existente.

El script idempotente de esta migración ejecuta el UPDATE mediante EXEC para evitar el error SQL Server 207 (columna EsPresencial todavía inexistente al compilar el lote). Se verifica su ejecución completa desde el esquema anterior y una segunda ejecución sin cambios pendientes. Si se generó un script antes de esta corrección, debe regenerarse antes de ejecutarlo en SSMS.


En la app, el diálogo de vetos controla el cierre por Escape mediante el evento nativo cancel y un atributo data-ocupado. Esto evita emitir atributos Razor no reconocidos por el WebView de Android y mantiene el bloqueo de cierre durante el envío. La prueba de diálogos requiere Node.js y no depende de la API ni de una base de datos.

### Cambio de contraseña y eliminación de fotos

Estas acciones reutilizan los endpoints existentes y no requieren migraciones ni cambios en la API. Cada usuario cambia únicamente su propia contraseña con la actual y una nueva de al menos 12 caracteres, manteniendo el límite de 128 y la confirmación en el cliente. El veterinario define la contraseña inicial del tutor al crearlo; no existe un restablecimiento de contraseñas ajenas. La API invalida los tokens anteriores tras el cambio y la app cierra su sesión local.

Quitar foto requiere rol veterinario y confirmación, pero **se aplica recién al pulsar Guardar**. Hasta entonces muestra un aviso y permite Deshacer; cancelar la edición conserva la foto original. Seleccionar una imagen nueva anula la eliminación pendiente y prepara un reemplazo. El guardado envía primero los datos de la mascota y las patologías y después el cambio de foto; son operaciones separadas. Si falla la eliminación, informa que los datos se guardaron y permite reintentar, sin presentar el conjunto como una transacción única. Si un intento anterior ya quitó la foto pero se perdió la respuesta, solo acepta un 404 como eliminación cumplida después de consultar y confirmar que la mascota sigue existiendo y ya no tiene imagen. No requiere cambios en la API ni migraciones. Queda pendiente verificar ambas pantallas en un dispositivo Android contra la API publicada.
