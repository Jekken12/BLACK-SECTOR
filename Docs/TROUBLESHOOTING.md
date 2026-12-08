# Solución de problemas

## Unity se queda en la inicialización

La automatización de esta sesión registró `Connection to channel LicenseClient-Lenovo refused` y reintentos. Abre Unity Hub con la cuenta local que tiene acceso a su licencia y abre el proyecto con 6000.6.4f1. Comprueba que el editor termine de importar antes de iniciar otro proceso de Unity sobre este proyecto.

## La aplicación no encuentra la escena inicial

Abre `Assets/_StrikeZone/Scenes/Boot.unity` para Play Mode. En **Tools > Strike Zone > Setup Project** se guardan los prefabs de arena y se configuran las escenas del jugador. La herramienta de validación comprueba el orden de escenas y las referencias iniciales.

## La sala no aparece

Prueba la conexión manual con la IPv4 del anfitrión. Revisa UDP 7778 para detección y el puerto de juego en redes privadas. Evita las redes Wi-Fi que aíslan a los clientes. Consulta la [guía LAN](LAN_SETUP.md).

## El perfil no se puede leer

Cierra otras instancias si están escribiendo perfiles. El archivo de datos usa la carpeta persistente de Unity, normalmente `%USERPROFILE%\AppData\LocalLow\StrikeZone\STRIKE ZONE_ LAN ARENA` con el nombre de producto normalizado por el sistema. Conserva el archivo principal, el respaldo y los archivos marcados como dañados si necesitas recuperar datos. El juego intenta usar el respaldo válido al detectar corrupción.

## No hay ejecutable

Comprueba `Logs/StrikeZone-SetupBuild.log` y aplica los pasos de [compilación](BUILD_GUIDE.md). La ruta de salida esperada es `Builds/Windows/StrikeZoneLAN/StrikeZoneLAN.exe`.
