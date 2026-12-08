# BLACK SECTOR — EXHIBITION EDITION

FPS competitivo todos contra todos para Windows x86-64 sobre el proyecto Unity 6000.6.4f1 y URP existente. La sala admite 2 a 8 combatientes. El modo de exhibición añade un anfitrión espectador. LAN UDP y Photon Fusion comparten las reglas y se ejecutan en sesiones separadas.

El juego tiene un modo **Exposición**, con cuentas centralizadas, y un modo **Independiente**, con cuentas locales o invitados. Ambos mantienen las estadísticas competitivas en el cliente. El entrenamiento funciona sin servidor.

## Preparación

- [Guía de la casa abierta](Docs/EXHIBITION_GUIDE.md) para cuentas, PC principal, clientes y TV.
- [Servidor de cuentas](Docs/DATABASE_SETUP.md) para iniciar ASP.NET Core, crear el administrador y consultar SQLite.
- [LAN](Docs/LAN_SETUP.md), [Photon](Docs/PHOTON_SETUP.md) y [espectador](Docs/SPECTATOR_GUIDE.md).
- [Compilación](Docs/BUILD_GUIDE.md), [licencias](Docs/ASSET_LICENSES.md) y [estado y pruebas](Docs/IMPLEMENTATION_STATUS.md).

La publicación Windows x64 del servidor se encuentra en `Builds/Exhibition/Server`. Requiere ASP.NET Core Runtime 10. El ejecutable de Unity y el paquete de juego figuran como pendientes en el informe de esta fase.

## Estructura

- `Assets/_StrikeZone` contiene el juego, la escena Boot y las herramientas del editor.
- `Server/BlackSector.Server` contiene la API y el acceso a WinSQLite.
- `Server/Tests` contiene pruebas de almacenamiento, sesiones y HTTPS.
- `Tools/Exhibition` contiene el lanzador y la generación reproducible de audio.
- `Docs` contiene la arquitectura, operación y evidencia.
