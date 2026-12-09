# Estado de BLACK SECTOR

## Gameplay & Exhibition 1.2.2

Navegación contextual con ESC, daño por zona y distancia bajo autoridad del anfitrión, sala de espectador para invitados independientes y descarte temprano de estados obsoletos de Fusion. El ejecutable interno Windows x64 IL2CPP está en `Builds/Development/BlackSector-v1.2.2`. La aceptación entre dos equipos físicos y la salida secundaria en escritorio extendido siguen pendientes. [Informe 1.2.2](GAMEPLAY_V122.md)

## Conectividad del ejecutable en Windows

La compilación genérica encontrada en `Builds/Release` omitió el recurso que determina el perfil de red. El flujo de Strike Zone prepara ese recurso. La región inicial Online es Sudamérica y Photon confirmó que está habilitada para el App ID existente. El servidor maestro del registro rechazó conexiones por el límite de 20 CCU. [Diagnóstico y estado de validación](CONNECTIVITY_WINDOWS.md)

## Stable Exhibition Edition 1.2.0

Tres armas originales y dos clases. Sonidos históricos por GUID y protocolo 21/22/23. El arnés externo superó 27 casos. La aceptación en Unity y Windows queda pendiente por licencias. [Informe v1.2.0](STABLE_EXHIBITION_V120.md)

## Final Weapon Quality & Audio Recovery 1.1.6

Registro del R700 sobre la malla, corrección de los montajes y del ataque del cuchillo y banco de audio grabado con preescucha. La revisión visual y auditiva y el jugador Windows siguen pendientes por licencia. [Informe v1.1.6](WEAPON_QUALITY_V116.md)

## Grip & IK Correction 1.1.5

Agarres independientes, resolución de codos y antebrazos, articulaciones de dedos y gizmos de calibración. Compilación estática y SHA-256 de audio verificados. Las pruebas visuales en Unity quedan pendientes por licencia. [Informe v1.1.5](GRIP_IK_V115.md)

## Final Visual Polish 1.1.4

Montajes visuales de M5K y R700, pose y movimientos propios del cuchillo y cuatro tarjetas con los PNG suministrados. Roslyn compiló las fuentes y el cotejo SHA-256 verificó 124 archivos de audio y de importación. La ejecución en Unity y el binario Windows están pendientes tras el bloqueo de licencias. [Informe visual v1.1.4](FINAL_VISUAL_POLISH_V114.md)

## Recovery Patch 1.1.3

Montajes corregidos sobre los rigs existentes, audio de seis armas y diagnóstico en el editor. Las fuentes compilaron y el arnés externo superó 31 casos. La licencia de esta sesión impidió validar el parche en Unity y generar el ejecutable. [Informe de recuperación](RECOVERY_PATCH_V113.md)

## Final Polish Update 1.1.1

El código de práctica, ajuste de combate, audio e importación está en el proyecto. Faltan los assets externos finales y su aceptación en Unity. La compilación por lotes quedó bloqueada por la licencia. [Informe y archivos modificados](FINAL_POLISH_UPDATE.md) · [Pruebas de esta fase](FINAL_POLISH_TEST_REPORT.md)

## Final Combat Update 1.1.0

El [informe de la fase](FINAL_COMBAT_UPDATE.md) registra los cambios, el inventario, las pruebas y la compilación.

## Historial de Exhibition Edition

Respaldo anterior a las modificaciones en `Backups/Exhibition-20261201-214747`. Se compararon por SHA-256 Arena_Industrial, TrainingGround, Factory.prefab, MenuBackground.png y PhotonAppSettings. Las cinco comparaciones coincidieron.

| Criterio | Estado | Evidencia o siguiente ensayo |
| --- | --- | --- |
| Guardar cuentas, credenciales PBKDF2 y vista SQLite | Probado en Windows | Pruebas de almacenamiento y base sintética |
| Crear administrador y migrar cuentas compatibles | Probado con datos sintéticos | CLI, repetición sin duplicados y copias de respaldo |
| API REST HTTPS | Implementada, arranque bloqueado | Importación PFX en la cuenta restringida devuelve 0x80070002 |
| Invitados, sesiones y control del rol | Probado en código de servidor | Invitado separado de SQLite, expiración y revocación. Rutas HTTP pendientes |
| Modos Exposición e Independiente en Unity | Implementados, prueba de ejecución pendiente | Entradas separadas y preservación de cuentas locales |
| LAN 2–8 y plaza de anfitrión espectador | Probado en UDP loopback | Rechazo de un combatiente adicional y capacidad parcial |
| Photon Fusion y nueve conexiones | Implementados, prueba Cloud pendiente | SDK Fusion 2.1.4.0, propiedades y capacidad del transporte |
| Deathmatch, desempate, feed, resultados, presets y Nueva ronda | Implementados | Reglas y feed probados en arnés. Física, resultados y ronda nueva requieren Unity |
| Panel de administración | Implementado | Mostrar usuarios depende del servidor HTTPS operativo |
| Primera, tercera, libre, cenital y modo automático | Implementadas | Validación física de las cámaras sigue pendiente |
| Proyección y HUD en TV | Implementados | Dos displays, pérdida de foco y sonido HDMI requieren ensayo |
| Industrial Sector y entrenamiento | Archivos originales verificados por hash | Prueba visual de esta fase pendiente |
| Underground y Ghost Outpost | Generadores implementados | Abrir Unity y ejecutar Setup Project para materializar las escenas. Ensayar colisión, aparición y calidad visual |
| Selector de mapas | Implementado | IDs sincronizados por UDP. Capturas reales y red Photon pendientes |
| Audio original y efectos de disparo | Integrados en código y assets | Validación audiovisual y mediciones pendientes |
| Build Windows x64 del servidor | Publicado | BlackSector.Server.exe y BlackSector_Server.zip en Builds/Exhibition. Requiere ASP.NET Core Runtime 10 x64. TLS completo pendiente |
| Build Windows x64 de Unity | Bloqueado | Canal LicenseClient-Lenovo rechazado en batch. Ejecutar con sesión autorizada de Unity Hub |
| Paquete de juego y paquete combinado | Pendientes | Exigen build verificado y permisos sobre dependencias de Simple FPS |
| Evidencia visual | Pendiente | Sin capturas conceptuales presentadas como evidencia |

## Archivos principales de esta fase

- Código añadido en `Server/BlackSector.Server` y `Server/Tests`. Lanzador, audio reproducible y empaquetado en `Tools/Exhibition`.
- Código Unity añadido en `ExhibitionAuth.cs`, `ExhibitionContracts.cs`, `ExhibitionScreens.cs`, `BroadcastDisplay.cs`, `SpectatorDirector.cs`, `MapCatalog.cs`, `ExhibitionLevels.cs` y `ShotEffects.cs`.
- Se ampliaron `ProfileStore.cs`, `StrikeZoneGame.cs`, `DuelState.cs`, `DuelSimulation.cs`, `ArenaLayout.cs`, `ArenaPresentation.cs`, `GameOptions.cs`, los adaptadores LAN/Fusion, menús, HUD y herramientas de editor.
- `Assets/_StrikeZone/Resources/Exhibition` contiene el shader original y los cuatro WAV. `CoreTests.cs` y `CombatTests.cs` incluyen regresiones para las capacidades, perfiles, mapas y espectador.
- `Builds/Exhibition/Server` contiene los binarios de Windows y el lanzador. `Builds/Exhibition/BlackSector_Server.zip` contiene la publicación y guías de instalación.

El servidor usa TCP 5050, la partida UDP 7777 y el descubrimiento UDP 7778. La red de combate usa las versiones 9, 10 y 11 según la geometría y los paquetes de arte. No se midieron FPS en esta fase.
