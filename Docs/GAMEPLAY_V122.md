# BLACK SECTOR 1.2.2

## Protección y línea base

La rama de trabajo es `feature/nuevas-mejoras`. La documentación previa estaba confirmada en `4122af1`. `main`, `backup-multiplayer-stable` y `v1.2.1-stable` apuntaban a `bed010a`.

El respaldo `Backups/Gameplay122-20261208-202018` conserva scripts, pruebas, recursos de configuración, documentación, la compilación interna anterior y `BlackSector-MultiplayerFix.zip`. Se compararon por SHA-256 el ejecutable, `GameAssembly.dll` y el índice de recursos. Los tres coincidieron con los archivos del ZIP. El manifiesto del respaldo contiene también el hash del ZIP.

Unity 6000.6.4f1 ejecutó 35 pruebas de Edit Mode y 18 de Play Mode en la rama inicial. Pasaron las 35 de Edit Mode y 14 de Play Mode. Los cuatro fallos previos fueron `BootAndTrainingKeepOneActiveListener`, `OriginalModelsRemainInViewWhenEquippingAndAiming`, `PracticeBotUsesDamageOcclusionAndRespawnWithoutJoiningTheRanking` y `TrainingRetainsAmmoAcrossSwitchAndReloads`. Los XML y registros están en `Logs/V122/Baseline-*`.

## Fase 1 · Escape

ESC usa la navegación de la interfaz. Primero libera un campo de texto, cancela la captura de un control o cierra un cuadro de confirmación, según el contexto. En la arena abre o cierra la pausa. En una sala activa, abandonar requiere confirmación. La pausa deja que la simulación multijugador avance. El control de pausa configurable sigue disponible.

Edit Mode pasó 35 de 35. Play Mode pasó 16 de 19, incluida la nueva prueba de confirmación, volver y pausa con sala UDP abierta. El test de Boot pasó tras preparar el invitado que espera el flujo normal. Los otros tres fallos coincidieron con la línea base. El ejecutor por lotes de Windows no entregó las pulsaciones sintéticas del teclado al Game View. La prueba automatizada ejercita la acción que dispara ESC. Sigue pendiente pulsar la tecla en el jugador gráfico. Registros `Logs/V122/Phase1Verified-EditMode.xml` y `Logs/V122/Phase1Routing-PlayMode.xml`.

## Fase 2 · Daño autorizado por el anfitrión

La versión estable raycasteaba contra la cápsula del motor y deducía la cabeza por altura. Ahora el anfitrión comprueba el primer contacto con el escenario y con los volúmenes de cabeza, torso, brazos y piernas. Los volúmenes siguen los pies, el giro, el agachado, el salto y una aproximación de la postura animada. Cada perdigón aplica como máximo un impacto. Las confirmaciones de cabeza se replican como un contador y se muestran con un marcador rojo.

Cada ficha de arma expone los multiplicadores 2,00 / 1,00 / 0,75 / 0,65 y los parámetros de caída. El daño por proyectil se redondea al entero más próximo.

| Arma | Inicio–fin de caída | Daño de torso en el extremo | Daño cercano cabeza / torso / brazos / piernas |
| --- | --- | --- | --- |
| Pistola | 11–45 m | 14 | 50 / 25 / 19 / 16 |
| Rifle | 25–70 m | 13 | 40 / 20 / 15 / 13 |
| Escopeta | 4–27 m | 3 por perdigón | 24 / 12 / 9 / 8 por perdigón, hasta ocho |

La geometría básica usa protocolo 24, la interna 25 y la distribución 26. Fusion usa la versión de aplicación correspondiente y LAN rechaza la conexión incompatible. La prueba LAN serializó el evento de cabeza con `JsonUtility` de Unity y comprobó su recepción. Edit Mode pasó 35 de 35. Play Mode pasó 29 de 30 con las nuevas comprobaciones de zonas, distancia y perdigones y las regresiones de obstáculos, eliminación y reaparición. La prueba visual de la pistola conservó el fallo previo. Los registros están en `Logs/V122/Phase2-*`.

## Fase 3 · Espectador independiente

1. En la pantalla de acceso, elige **Independiente** y **Jugar como invitado**. Introduce un alias.
2. En el menú principal, elige **Crear partida como espectador** y selecciona **LAN** u **Online**.
3. Configura la sala. Comparte la IPv4 o el código. En Online, los clientes deben usar la misma región.
4. Cuando al menos dos combatientes estén listos, pulsa **Iniciar partida**. En la arena, ESC vuelve a los controles de tu sala. Allí puedes elegir vista, cambiar de jugador, finalizar o iniciar una nueva ronda.
5. Usa **Ver partida** para ver la arena en la ventana principal. Si Windows detecta una segunda pantalla, **Proyectar** activa la salida 2.

El invitado ocupa una plaza de transporte independiente y no interviene en el combate, el podio o la comprobación de listos. La sala de Exposición autenticada conserva su validación en el servidor. El invitado independiente solo puede administrar la sala que aloja.

Se comprobó que no había escucha local en el puerto 5050. La prueba usó una dirección HTTPS sin servicio, dos clientes UDP loopback y el flujo completo del anfitrión. Verificó admisión, inicio, cámara, cambio de combatiente, rechazo del acceso a cuentas y una segunda ronda. Edit Mode pasó 35 de 35. Play Mode pasó 30 de 31 con el fallo visual previo de la pistola. Registros `Logs/V122/Phase3-*`. Falta comprobar dos PCs y la salida 2 con un escritorio extendido.

## Fase 4 · Diagnóstico Online

La sesión estable guardada en `Player.log` registró en el cliente un RTT de juego de 33 ms, un RTT de Photon Cloud de 215 ms, una pausa máxima de recepción de juego de 267 ms y 393.303 bytes de tráfico de juego en la ventana de diez segundos. El intervalo máximo identifica períodos sin recibir datos. El registro carece de marcas por instantánea para medir su antigüedad o separar retransmisiones de retrasos en el procesamiento.

La implementación envía un estado fiable comprimido cada 83,3 ms como máximo nominal, unas 12 veces por segundo. Fusion transporta y rearma esos estados por separado. La cámara local aplica de inmediato la rotación de entrada y suaviza la posición recibida. Los personajes remotos se acercan a la última posición con suavizado exponencial. Cada etapa puede añadir retraso de presentación. [Transferencia fiable de Fusion](https://doc.photonengine.com/fusion/v2/manual/data-transfer/data-streaming)

La prueba de códec con Unity y un estado sintético de ocho combatientes más el espectador produjo 1.699 bytes comprimidos. Procesar 1.024 recepciones deliberadamente obsoletas en el editor pasó de **287,502 ms a 0,107 ms**. La medición caracteriza el coste de descartar esos estados en el receptor. Registros `Logs/V122/Phase4BeforeCodecRun-EditMode.log` y `Logs/V122/Phase4Final-EditMode.log`.

En la prueba con dos peers del mismo proceso de Unity, Photon en `sa` creó la sala pública, la devolvió en la búsqueda y registró una conexión directa. El anfitrión avanzó la secuencia de envío y el arnés agotó el tiempo de espera para asignar la plaza y recibir la primera instantánea. Quedan por medir en dos ejecutables el RTT posterior, la frecuencia efectiva, el jitter, la antigüedad de estados, los FPS de cada PC y el retraso entre entrada y respuesta. Registro `Logs/V122/Phase4CloudMeasured-PlayMode.log`.

El cliente compara la clave de Fusion con la versión, la plaza y la secuencia aceptada antes de descomprimir. Después comprueba que el estado coincide con esa clave. Se verificó que los eventos críticos de las instantáneas válidas llegan intactos. El HUD muestra el RTT de juego de Fusion convertido de segundos a milisegundos.

El alcance de la optimización se limitó al coste de procesar instantáneas obsoletas. Ajustar la interpolación requiere medir el retraso de presentación en dos PCs. La predicción con reconciliación necesita un estado de movimiento reproducible y confirmación de entradas. La replicación nativa requiere trasladar parte del estado a objetos de red. La compensación de latencia requiere registrar poses autoritativas y limitar cuánto puede retroceder un disparo. [Simulación de Fusion](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/network-simulation-loop) · [Compensación de latencia](https://doc.photonengine.com/fusion/v2/manual/advanced/lag-compensation)

## Compilación y aceptación

`Builds/Development/BlackSector-v1.2.2/BlackSector.exe` se generó con **Tools → Strike Zone → Build Development Windows**, invocando el mismo método desde Unity 6000.6.4f1. Se verificaron Windows x64, IL2CPP, las tres escenas, los recursos de Photon y el perfil interno con protocolo 25. El SHA-256 de `GameAssembly.dll` es `3c7d4a49c54cca9deb16809e46fe66d409ae3a6e029d1db2aa3d55e970bfbbf0`. Registro `Logs/V122/V122-WindowsBuild.log`.

El jugador arrancó y creó su dispositivo gráfico en Windows. La prueba automatizada de pulsaciones se detuvo porque la ventana quedó sin foco. La comprobación manual de ESC en el ejecutable sigue pendiente. Registro `Logs/V122/WindowsPlayer-ESC.log`.

La regresión final pasó **36 de 36** pruebas en Edit Mode y **30 de 31** en Play Mode. El fallo se reproduce en la línea base y corresponde a la comprobación de visibilidad de la pistola al apuntar. Registros `Logs/V122/Phase4Final-EditMode.xml` y `Logs/V122/Phase4Final-PlayMode.xml`.

Para la aceptación, copia la carpeta completa de la misma compilación a dos PCs. Prueba LAN por descubrimiento y conexión directa, y Online en Sudamérica mediante búsqueda pública y código privado. En ambos transportes, inicia una ronda con el anfitrión espectador y dos combatientes, verifica la sincronización de las confirmaciones de cabeza y comienza una segunda ronda. En Windows con escritorio extendido, comprueba la salida 2 y el regreso a la ventana principal. Para comparar latencia, registra en ambos equipos FPS y tiempos de entrada, envío, recepción y presentación durante recorridos equivalentes.

## Archivos modificados por fase

Las rutas de código y recursos de Unity son relativas a `Assets/_StrikeZone/`. Los scripts nuevos incluyen su archivo `.meta`.

| Fase | Archivos |
| --- | --- |
| ESC | `Scripts/Core/StrikeZoneGame.cs`, `Scripts/UI/ExhibitionScreens.cs`, `Scripts/UI/MultiplayerScreens.cs`, `Scripts/UI/StrikeZoneInterface.cs`, `Scripts/UI/StrikeZoneMenus.cs`, `Tests/PlayMode/CombatTests.cs`, `Tests/PlayMode/NavigationTests.cs` |
| Daño y protocolo | `Editor/ProjectSetup.cs`, `ProjectSettings/ProjectSettings.asset` en la raíz, `ScriptableObjects/Pistol.asset`, `ScriptableObjects/Rifle.asset`, `ScriptableObjects/Shotgun.asset`, `Scripts/Combat/AimVisibility.cs`, `Scripts/Combat/ArenaPresentation.cs`, `Scripts/Combat/CombatHitboxes.cs`, `Scripts/Combat/DuelSimulation.cs`, `Scripts/Combat/WeaponSpec.cs`, `Scripts/Core/DuelState.cs`, `Scripts/Networking/MatchTransport.cs`, `Scripts/Networking/FusionSession.cs`, `Scripts/UI/LoadoutScreen.cs`, `Scripts/UI/StrikeZoneHud.cs`, `Tests/EditMode/CoreTests.cs`, `Tests/PlayMode/CombatTests.cs` |
| Espectador | `Scripts/Core/StrikeZoneGame.cs`, `Scripts/UI/BlackSectorMenu.cs`, `Scripts/UI/ExhibitionScreens.cs`, `Scripts/UI/StrikeZoneInterface.cs`, `Scripts/UI/StrikeZoneMenus.cs`, `Tests/PlayMode/SpectatorRoomTests.cs` |
| Instantáneas | `Scripts/Networking/FusionSession.cs`, `Tests/EditMode/FusionSnapshotTests.cs`, `Tests/EditMode/StrikeZone.EditModeTests.asmdef` |
| Documentación | `Docs/GAMEPLAY_V122.md`, `Docs/BUILD_GUIDE.md`, `Docs/IMPLEMENTATION_STATUS.md`, `Docs/TEST_REPORT.md` |

## Volver a la edición estable

Ejecuta el jugador preservado en `Builds/Development/BlackSector-v1.2.0/BlackSector.exe` o extrae una copia del ZIP del respaldo. Se volvieron a cotejar los hashes del reproductor estable y su ZIP después de compilar 1.2.2. Usa la misma edición en todos los equipos de la sala. El siguiente comando abre el código del tag estable en un directorio de trabajo separado.

```powershell
git worktree add --detach ..\BLACK-SECTOR-stable v1.2.1-stable
```
