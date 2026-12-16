# Turnero Peluquería 1.0.3 — Prueba Android

[Descargar APK](./Turnero-Peluqueria-arm64-prueba.apk?raw=true)

Esta rama de distribución contiene la APK **1.0.3 (código 4)**, generada el 16 de diciembre de 2026 desde `main`. Se mantiene el nombre de archivo usado por las versiones anteriores; el archivo actual ya corresponde a la versión nueva.

Incluye los cambios de la app incorporados hasta el commit de origen:

- Cambio de contraseña propia, accesible desde el menú de administrador/veterinario y el candado del inicio del tutor.
- Eliminación de la foto de una mascota recién al Guardar, con confirmación y Deshacer; cancelar la edición conserva la foto.
- Informes detallados de atenciones con turnos, servicios realizados/sin realizar y veterinario que registró la finalización.
- Previsualizar, descargar con selector de destino Android y compartir los PDF generados.
- Pantalla de arranque e ícono con el logo y la paleta de VeteApp.
- Gestión de vetos y reservas presenciales, aprobación directa y bloqueo de cancelación presencial por el tutor.

La app consume la API publicada. Los informes detallados requieren que esa API tenga desplegada la versión correspondiente; publicar esta APK no actualiza el servidor ni la base de datos.

## Instalación

1. Descargar `Turnero-Peluqueria-arm64-prueba.apk` en el teléfono.
2. Si todavía está instalada la 1.0.2 anterior, desinstalarla: esta compilación usa otra firma de desarrollo. Si ya se desinstaló, continuar directamente.
3. Abrir la APK nueva e instalarla. Si Android lo solicita, permitir la instalación desde el navegador o gestor de archivos utilizado.
4. Iniciar sesión con la cuenta habitual. Los datos guardados en la API se conservan.

Requisitos: Android 7.0 (API 24) o superior, procesador ARM64 (`arm64-v8a`) y conexión a `https://trabajo-final-vet-mov.runasp.net/`.

## Verificación

- Versión 1.0.3; código 4; paquete `ar.turneropeluqueria.app`, comprobados en el manifiesto del APK.
- Compilación Debug de prueba con ensamblados y runtime incluidos; no requiere Visual Studio ni depurador en el teléfono.
- Firma APK v2 y v3 verificada; archivo SHA-256 incluido para comprobar la integridad.
- Integridad ZIP y presencia del ensamblado de la app, runtime y recursos web verificadas. El ensamblado incluye los componentes actualizados de contraseña, fotos e informes, y la dirección de la API publicada.
- La compilación terminó sin errores; mantiene la advertencia NU1903 de la dependencia existente `Microsoft.Extensions.Validation` 10.0.0. Esta actualización del APK no cambia dependencias.
- No contiene el archivo privado de firma ni credenciales de usuarios.
- Instalación y ejecución en un teléfono físico todavía no verificadas; versión preliminar.

Código fuente: commit `edd0138afb62a024aacee7ecc7c2c44e7f55ad7d`, rama `main`. La versión y el código se pasan como propiedades de compilación; no se modifica el proyecto de código fuente para generar este paquete de prueba.
