# Conectividad del ejecutable de BLACK SECTOR

## Causas verificadas

**Perfiles de compilación.** `Logs/Editor-prev.log` registra que `Builds/Release/BlackSector/BLACK SECTOR.exe` salió del flujo genérico de Unity. El índice de recursos de ese jugador carece de `BlackSector/OperatorVisual` y del marcador de distribución. En Windows, esa combinación selecciona el protocolo 21. El ejecutable interno preparado por Strike Zone incluye el recurso y usa el protocolo 22, igual que Play Mode con la fábrica disponible. La distribución autorizada conserva el protocolo 23. Al mezclar perfiles, LAN omite las respuestas de descubrimiento y rechaza la conexión por IP. Fusion separa los perfiles mediante `AppVersion`. El número visible 1.2.0 puede coincidir entre compilaciones incompatibles.

**Photon Cloud.** `Player.log` del 8 de diciembre registra dos intentos de anfitrión y uno de búsqueda. El ejecutable cargó Fusion 2.1.4, inicializó el runner y llegó al servidor maestro. El servidor devolvió el código 32757 y `MaxCcuReached` con un límite de 20 clientes simultáneos. Una consulta posterior al servidor de nombres con el mismo App ID confirmó que `sa` está habilitada. Una conexión de diagnóstico llegó al servidor maestro en `sa` y cerró sin entrar en una sala. La disponibilidad de plazas depende del cupo del App ID. [Regiones de Fusion](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/regions) · [Límites de Photon](https://doc.photonengine.com/photon/current/pricing)

## Cambios

- `BlackSectorBuild.cs` detiene las compilaciones Windows x64 del juego que incluyen Boot cuando falta el recurso preparado para el perfil de red. Los dos comandos de Strike Zone preparan ese recurso. El Test Runner puede seguir generando jugadores de prueba.
- `StrikeZoneGame.cs` inicia Online en Sudamérica. El selector conserva todas sus opciones.
- `CoreTests.cs` cubre los tres perfiles de red en la prueba de descubrimiento, conexión, capacidad y desconexión en UDP local.
- Se actualizaron `BUILD_GUIDE.md`, `LAN_SETUP.md`, `PHOTON_SETUP.md`, `IMPLEMENTATION_STATUS.md` y `TEST_REPORT.md` en `Docs/`, además de este informe.

Respaldo de los archivos editados y del ejecutable interno anterior en `Backups/Connectivity-20261208-160229`.

## Pruebas y alcance

- Se cotejaron los respaldos de Exhibition y Stable120 y los registros históricos. LAN y Fusion coinciden por SHA-256 con Stable120. El App ID coincide con el respaldo de Exhibition. El perfil detallado de Stable120 usaba 19 al crearse ese respaldo; las pruebas históricas de conectividad documentadas fueron de loopback.
- Se ejecutó el método del menú **Build Development Windows** en Unity 6000.6.4f1. Unity completó Windows x64 con IL2CPP y generó el ejecutable en la ruta indicada abajo. Se verificaron los PE AMD64, los metadatos IL2CPP, las tres escenas, `PhotonAppSettings`, `NetworkProjectConfig`, `BlackSector/OperatorVisual` y las bibliotecas de Fusion y Photon. El C++ generado contiene los paquetes LAN y sus llamadas a JSON, sockets y compresión. El registro está en `Logs/Connectivity-DevelopmentBuild.log` y el inventario, en `Logs/BlackSector-DevelopmentAssets.txt`.
- Se comprobó el arranque de Boot en el ejecutable con la cuenta habitual de Windows y en modo sin gráficos. El registro está en `Logs/Connectivity-PlayerSmoke-Authorized.log`.
- La compilación genérica de Unity se detuvo con el mensaje del perfil de red y sin generar un ejecutable. El registro está en `Logs/Connectivity-Unstaged.log`.
- Unity Edit Mode pasó los 29 casos de `CoreTests` con `JsonUtility` de Unity. El arnés de .NET también pasó 29 casos con sockets UDP reales y su sustituto de `JsonUtility`. Las pruebas cubren descubrimiento, recepción de instantáneas y rechazo entre perfiles y de una versión anterior. Las fuentes del editor, el jugador y las suites compilaron con Roslyn. Los resultados de Unity están en `Logs/Connectivity-EditMode-Authorized.xml`.
- En este equipo se observaron interfaces Wi-Fi y VirtualBox y el perfil activo Público. El firewall estaba activo y la regla local UDP 7777/7778 de alcance Subred local correspondía al perfil Privado. Se revisaron las reglas por ejecutable y se comprobó localmente la recepción UDP por IPv4 directa en 7777 y 7778.
- Falta probar dos ejecutables en computadoras distintas. LAN debe pasar descubrimiento, conexión directa y sincronización. Online debe pasar creación, búsqueda y entrada por código cuando el App ID tenga cupo.

## Prueba en dos computadoras

1. Usa `D:\UnityHub\Proyectos\StrikeZone_LAN\Builds\Development\BlackSector-v1.2.0\BlackSector.exe`. Para recompilarlo, abre el proyecto en Unity Hub con Unity 6000.6.4f1 y ejecuta **Tools > Strike Zone > Build Development Windows**. Copia la carpeta del jugador a ambos PCs, con sus archivos DLL y `BlackSector_Data`. La carpeta de símbolos `BlackSector_BackUpThisFolder_ButDontShipItWithYourGame` es para diagnóstico local. El SHA-256 de `GameAssembly.dll` en la compilación verificada es `b3aa9ee8179328f9cd0d54c96921bad0d1525f3c3520dfad205777213ad7e8b7`.
2. Para LAN, conecta ambos PCs al mismo router y usa perfiles independientes con alias distintos. En el anfitrión, comprueba que el firewall permite al ejecutable UDP entrante 7777 y 7778 en el perfil Privado y desde la subred local. Crea una sala en 7777. En el cliente, usa **Buscar partidas** y entra. Repite por IP directa con la IPv4 del adaptador conectado al router. Marca **Listo** y confirma que ambos ven el inicio de la misma partida. [Reglas del Firewall de Windows](https://learn.microsoft.com/windows/security/operating-system-security/network-security/windows-firewall)
3. Para Online, comprueba primero el cupo del App ID en el panel de Photon. En ambos ejecutables usa Sudamérica. Crea una sala pública, búscala y entra. Después prueba una sala privada por código. Si aparece `MaxCcuReached`, consulta las conexiones simultáneas del App ID.
4. Guarda los resultados de cada PC junto con su `Player.log`, ubicado en `%USERPROFILE%\AppData\LocalLow\StrikeZone\BLACK SECTOR\Player.log`. Extrae solo las líneas del error y omite datos de sesión y perfiles antes de compartirlas.
