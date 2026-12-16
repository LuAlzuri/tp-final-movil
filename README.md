# Turnero Peluquería 1.0.3 — Prueba Android

[Descargar APK](./Turnero-Peluqueria-arm64-prueba.apk?raw=true)

Esta rama de distribución contiene la APK 1.0.3 (código 4). Se mantiene el nombre de archivo usado por las versiones anteriores.

Se compiló desde el `main` actual e incluye, además de lo de la 1.0.2, el cambio de contraseña, la eliminación de la foto de la mascota al guardar, la previsualización, descarga y detalle de turnos en los informes PDF, y la nueva pantalla de arranque e ícono de VeteApp.

## Instalación

1. Descargar `Turnero-Peluqueria-arm64-prueba.apk` en el teléfono.
2. Desinstalar la APK de prueba anterior: utiliza otra firma de desarrollo y Android no permite actualizar sobre una firma distinta.
3. Abrir la APK nueva e instalarla. Si Android lo solicita, permitir la instalación desde el navegador o gestor de archivos utilizado.
4. Iniciar sesión nuevamente. Los datos de la API se conservan; se elimina el estado local de la instalación anterior.

Requisitos: Android 7.0 (API 24) o superior, procesador ARM64 (`arm64-v8a`) y conexión a `https://trabajo-final-vet-mov.runasp.net/`.

## Verificación

- Versión 1.0.3; código 4; paquete `ar.turneropeluqueria.app`.
- Compilación Debug de prueba con ensamblados y runtime incluidos; no requiere Visual Studio ni depurador en el teléfono.
- Firma APK v2 y v3 verificada con `apksigner`; archivo SHA-256 incluido para comprobar la integridad.
- Compilada en GitHub Actions (Ubuntu, .NET 10, workload `maui-android`).
- No contiene el archivo privado de firma ni credenciales de usuarios.
- Instalación y ejecución en un teléfono físico todavía no verificadas; versión preliminar.

Código fuente: commit `edd0138afb62a024aacee7ecc7c2c44e7f55ad7d`, rama `main`.
