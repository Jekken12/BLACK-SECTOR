# BLACK SECTOR — Final Combat Update 1.1.0

El respaldo previo se encuentra en `Backups/FinalCombat-20261206-224621`. Las comparaciones SHA-256 de Industrial Sector, Factory, TrainingGround, wallpaper, configuración de Photon y fuentes del servidor coincidieron con el respaldo.

## Combate e interfaz

- ASSAULT, BREACHER, GHOST y REAPER equipan una principal, la pistola y el cuchillo. El anfitrión valida la clase en la sala y durante la espera de reaparición. El siguiente respawn aplica la elección. El campo de entrenamiento permite probar las cuatro clases desde la pausa.
- El subfusil y el francotirador tienen munición, recarga, retroceso y sonidos propios. El francotirador usa una mira telescópica con una transición de campo de visión. El cuchillo tiene alcance corto, tiempo de recuperación y una animación de ataque visible en primera y tercera persona. Sus impactos y eliminaciones pasan por la misma simulación autoritativa.
- El operador conserva su controlador humanoide y sus variantes de caída. La presentación desactiva el arma visible, busca espacio alrededor del cuerpo, lo retira antes del respawn y restablece la pose. El motor autoritativo queda deshabilitado al morir. En modo automático el espectador puede seguir la caída de la víctima.
- La mira verde `#85FF42` cambia a rojo `#FF4141` ante un adversario vivo y vulnerable al que alcanza el rayo de cámara. Las obstrucciones del nivel bloquean la detección. El hitmarker blanco necesita un acierto confirmado por el anfitrión.
- Los eventos numerados de impacto alimentan partículas acotadas, sonidos espaciales y una reacción de torso. El indicador de daño está en el HUD local. La sangre está desactivada de inicio y se controla por equipo. Los efectos contra superficies conservan su ruta original.
- El kill feed muestra hasta cuatro filas con columnas independientes, iconos de arma, fuentes de 13 a 17 unidades y truncamiento por caracteres completos. La misma distribución se aplica al HUD competitivo, al HUD del espectador y a la salida de proyección.
- Industrial Sector conserva el ID 0. Los dos escenarios descartados, su generador y sus ambientes están archivados con sus metadatos originales. Setup Project usa Boot, Industrial Sector y TrainingGround.
- La pista original de 40 segundos acompaña la presentación, el inicio de sesión, los menús y la sala. El audio de combate mantiene el ambiente industrial. La medición PCM y la causa de la atenuación anterior están en [Audio](AUDIO_DESIGN.md).

La red pasa a 12, 13 y 14 para las variantes base, detallada de desarrollo y distribución, respectivamente. Estas variantes conservan su aislamiento. Actualiza a la misma variante de 1.1.0 en todos los clientes de una partida. Las versiones 9, 10 y 11 de Exhibition Edition son incompatibles.

## Recursos y archivos principales

| Área | Archivos |
| --- | --- |
| Catálogo y estado | `LoadoutCatalog.cs`, `WeaponSpec.cs`, `DuelState.cs`, `DuelSimulation.cs`, `GameOptions.cs`, `ControlBindings.cs`, `MapCatalog.cs`, `StrikeZoneGame.cs` |
| Presentación | `AimVisibility.cs`, `AnimatedRig.cs`, `ArenaPresentation.cs`, `CombatWeaponArt.cs`, `OperatorVisual.cs`, `ShotEffects.cs`, `SpectatorDirector.cs` |
| Interfaz | `LoadoutScreen.cs`, `WeaponPreview.cs`, `KillFeedLayout.cs`, `StrikeZoneHud.cs`, `StrikeZoneInterface.cs`, `StrikeZoneMenus.cs`, `MultiplayerScreens.cs`, `BlackSectorMenu.cs`, `BroadcastDisplay.cs` |
| Transporte | `MatchTransport.cs`, `LanSession.cs`, `FusionSession.cs`, `FusionInputSampler.cs` |
| Unity y empaquetado | Boot escena y prefab, EditorBuildSettings, PlayerSettings, `ProjectSetup.cs`, `BlackSectorBuild.cs`, `InternalArtBake.cs`, `InternalArtPreview.cs` |
| Assets y pruebas | `Resources/Combat`, `Resources/Exhibition/FinalCombatMenu.wav`, tres nuevos WeaponSpec, `CoreTests.cs` y `CombatTests.cs` |

Los modelos, texturas, iconos derivados de los modelos, sonidos de armas y música nuevos se crearon para el proyecto. La animación de armas reutiliza el rig existente con poses y ajustes procedurales. La muerte usa los clips del controlador actual y carece de ragdoll. El arte nuevo funciona con las referencias incluidas. La licencia y la importación opcional de los sets de catálogo están documentadas en [Licencias](ASSET_LICENSES.md).

## Verificación

- **Estática**. Referencias de Boot, escenas habilitadas, archivo de los mapas retirados, mallas OBJ, UV, preservación por SHA-256 y cálculo de las cajas del feed a 1280×720, 1920×1080, 2560×1440, 3840×2160 y 3440×1440.
- **Automatizada fuera de Unity**. 26 casos de perfiles, protocolo, selección de clase, historial de impactos, alias y LAN loopback. El arnés usa UDP real y sustituye las funciones de Unity necesarias para la serialización. 14 comprobaciones de almacenamiento y sesiones aprobaron en el ejecutable de pruebas WinSQLite con un archivo temporal.
- **Unity pendiente**. Play Mode del combate y del banco de pruebas, contactos físicos y respawn en Industrial Sector, trayectoria de caída junto a paredes y rampas, alineación de manos y arma, sangre y audio en ejecución, alcance de la mira, lector del HUD en esas resoluciones y partidas LAN/Photon entre equipos. También quedan pendientes la API HTTPS en vivo, la nueva ronda con clientes y la proyección con escritorio extendido y un solo AudioListener.

## Compilación Windows

El proyecto fija Windows x64 e IL2CPP para la compilación de desarrollo. La ruta prevista es `Builds/Development/BlackSector-FinalCombat/BlackSector.exe`. Unity 6000.6.4f1 en modo batch rechazó el canal `LicenseClient-Lenovo` antes de ejecutar la herramienta. Esta fase no produjo un ejecutable nuevo. La secuencia desde Unity Hub autorizado está en [Compilación](BUILD_GUIDE.md). La distribución requiere la revisión de licencias del arte heredado.
