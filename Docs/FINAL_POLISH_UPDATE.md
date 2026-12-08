# BLACK SECTOR — Final Polish Update 1.1.1

Este documento describe la fase previa a la [integración local de los paquetes descargados](EXTERNAL_ASSET_INTEGRATION.md).

Se creó el respaldo Backups/FinalPolish-20261206-232933 antes de editar. Boot, Industrial Sector, TrainingGround, Factory, el wallpaper, la pista de menú y PhotonAppSettings conservan sus bytes. Las fuentes y la configuración revisada del servidor coinciden con el respaldo.

## Cambios del juego

- **TrainingGround** conserva sus blancos y dispone de un operador de práctica estático o móvil. El recorrido corto se comprueba mediante suelo, altura libre y barrido de cápsula. El operador reutiliza el motor del jugador, el raycast de combate, la salud, los impactos, el rig, la caída y la reaparición. El panel en la pausa controla el modo, la salud, la reaparición, los ataques opcionales y el reinicio de estadísticas. La opción de ataques empieza desactivada. Su plaza local se excluye del conteo y de la clasificación. La práctica conserva sus resultados por separado y el juego evita actualizar el transporte durante esa sesión.
- **Cuchillo.** El montaje visible se desplazó delante de los guantes y se moderaron los giros de cámara. La pose base, la oscilación al caminar, la extracción, dos direcciones de corte y la recuperación se ajustaron usando el rig existente. El corte se anuncia al iniciar la animación y el anfitrión resuelve el contacto 0.10 s después. Cambiar de arma o morir cancela un corte pendiente. El montaje externo admite clips propios.
- **Francotirador y subfusil.** GHOST, REAPER, el balance de las armas y la mira telescópica conservan sus reglas. Se bajó ligeramente el francotirador existente y se prepararon prefabs distintos para vista y mundo, brazos propios opcionales, marcadores de apoyo y salida de efectos. Los iconos y vistas previas pueden generarse del prefab importado.
- **Audio.** Se confirmó que Gun.wav, MachineGun2.wav y Shotgun.wav siguen referenciados a pistola, rifle y escopeta. El Tommy_Gun_Reload.wav original queda también disponible para la recarga del subfusil. El cuerpo conserva el impacto de la biblioteca interna. Se desconectaron y archivaron las muestras sintéticas de disparo y recarga de las tres armas nuevas. Sin una muestra externa, el subfusil y el francotirador reutilizan el disparo de rifle con tonos distintos. El cuchillo usa el sonido de equipamiento de la biblioteca interna hasta que se instale una muestra de corte. Los clips originales se conservan. Una fuente de disparo dedicada por vista/actor limita el solapamiento y el evento confirmado se consume una sola vez por plaza. Los tiros locales son 2D y los remotos conservan atenuación por distancia con Doppler desactivado.

## Modelos, sonido externo y licencias

Cero modelos o clips externos descargados e importados en esta sesión. Las descargas directas fallaron por acceso de red y el paquete comercial requiere adquisición mediante My Assets. El proyecto conserva los modelos v1.1.0 para el desarrollo donde falte un reemplazo. Quedan pendientes las mallas finales y los clips FPS de los tres sets y sus capturas de comparación.

La guía contiene los autores, paquetes, enlaces oficiales, condiciones de fuente frente a compilado, rutas y nombres de prefab. Incluye el paquete de Maksim Bugrimov, el M5K de CuiGames, el francotirador CC0 de Stein Games, el cuchillo CC0 de Aharabada y bibliotecas de sonido de fuentes primarias. [Importación y licencias](FINAL_POLISH_ASSETS.md)

## Archivos modificados

| Área | Archivos principales |
| --- | --- |
| Práctica y autoridad | PracticeBot.cs, DuelSimulation.cs, DuelState.cs, StrikeZoneGame.cs, StrikeZoneHud.cs |
| Modelos y animación | CombatWeaponMount.cs, CombatWeaponArt.cs, AnimatedRig.cs, WeaponPreview.cs, KillFeedLayout.cs, LoadoutScreen.cs, StrikeZoneInterface.cs |
| Audio | ArenaPresentation.cs, OperatorVisual.cs, OperatorVisual.asset, InternalArtBake.cs |
| Red y compilación | MatchTransport.cs, PlayerSettings, ProjectSetup.cs, BlackSectorBuild.cs |
| Regresiones y publicación | CombatTests.cs, CoreTests.cs, .gitignore y guías de Docs |

El protocolo sube a 15, 16 y 17 para las variantes base, detallada y distribución. La separación mantiene una resolución de cuchillo consistente dentro de cada partida. Los clientes 1.1.0 y 1.1.1 se rechazan entre sí.

## Compilación, pruebas y GitHub

Se compilaron las fuentes C# del runtime de editor, Windows, herramientas del editor y ambos assemblies de pruebas con Roslyn. Pasaron 27 casos del arnés externo y 14 comprobaciones WinSQLite. La comprobación de Git se hizo en un repositorio temporal separado. [Pruebas de la versión](FINAL_POLISH_TEST_REPORT.md)

El build Windows x64 IL2CPP no produjo ejecutable. Unity batch perdió el canal LicenseClient-Lenovo antes de ejecutar las herramientas del proyecto. El build de desarrollo queda configurado para Builds/Development/BlackSector-FinalPolish/BlackSector.exe desde Unity Hub autorizado. [Guía de compilación](BUILD_GUIDE.md)

El .gitignore está preparado, con exclusiones para originales de terceros, credenciales, datos locales y arte sin revisión. No se creó un repositorio raíz ni se hizo push. Los colaboradores deberán reinstalar las dependencias excluidas y revisar la licencia de cada recurso antes de compartirlo. [Preparación para GitHub](GITHUB_PREPARATION.md)
