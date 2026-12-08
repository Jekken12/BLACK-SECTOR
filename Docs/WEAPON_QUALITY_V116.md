# BLACK SECTOR · Final Weapon Quality & Audio Recovery v1.1.6

## Respaldo y alcance

El [respaldo previo](../Backups/Quality116-20261207-222721) contiene 3118 archivos del proyecto, incluidos los ajustes manuales guardados en v1.1.5. Se tomaron como referencia la [recuperación v1.1.3](RECOVERY_PATCH_V113.md), el [pulido v1.1.4](FINAL_VISUAL_POLISH_V114.md), el [rig v1.1.5](GRIP_IK_V115.md), la [integración de modelos](EXTERNAL_ASSET_INTEGRATION.md) y el [inventario de licencias](ASSET_LICENSES.md). Las capturas mencionadas no estaban disponibles en los archivos accesibles de la sesión. Sí se pudo consultar el registro y el resultado de pruebas de la sesión autorizada del usuario.

## Diagnóstico de audio

V1.1.3 es la última versión que el usuario confirmó por escucha. Los WAV, el mixer y el código de selección y reproducción de v1.1.5 coincidían con aquella copia. El informe del editor del usuario registra `Falta audio de Pistola (Fire)` al validar Setup. El diagnóstico anterior validaba los clips externos por ruta, y luego construía un banco con las definiciones serializadas de Boot. Esa segunda etapa podía detener su búsqueda en una referencia nativa ausente al encadenar `??`, porque los UnityEngine.Object deserializados pueden comportarse de forma distinta de un null CLR. La regresión añade una prueba específica con las definiciones reales de Boot y el banco de Resources. No se pudo reproducir la sesión exacta del usuario para aislar el estado de cada referencia en ese momento.

Había también un corte reproducible por inspección de código. Cada disparo del M5K llamaba a `AudioSource.Stop()` antes de enviar el siguiente. Sus tomas de 314–317 ms se solapaban con la cadencia de 80 ms. Eso interrumpía sus colas. Los shooters remotos podían perder el envío si el rig lanzaba una excepción antes de procesar su sonido. La ruta remota ahora envía el evento antes del rig. Se conserva la deduplicación por participante y se libera su último contador al desocupar una plaza. Los adaptadores LAN y Fusion siguen consumiendo y replicando los mismos eventos.

`WeaponAudio/CombatSounds.asset` fija disparos y variantes con referencias serializadas y utiliza comprobaciones de null de Unity y de carga. Las fuentes dedicadas locales reproducen en 2D. Las remotas reproducen en 3D con caída lineal de 2 a 35 m y Doppler 0. Ambas usan salida directa y pitch 1. Se conserva el listener persistente, las preferencias de máster y efectos, la ruta del mixer de música y ambientes y las ganancias de reproducción. La fuente de disparo tiene mayor prioridad que la de manejo, sin detener disparos previos. El orden de envío y el sonido de contacto del cuchillo se basan en los eventos existentes.

## Clips y preescucha

| Arma | Disparo principal y variante | Manejo |
| --- | --- | --- |
| Pistola | 1911 `A_42P` y `A_34P`, The Free Firearm Sound Library | `Reload_Full`, `Weapon_Select`, `gun_pistol_dry_fire_02`. La preescucha permite comparar con `Gun.wav` de v1.1.3 cuando coincide con el respaldo. |
| Rifle de asalto | AR-15 `D_32P` y `D_24P` existentes | `Reload`, `Weapon_Select`, `gun_rifle_dry_fire_03`. |
| Escopeta | Model 12 `K_22P` y `K_17P` existentes | `Tommy_Gun_Reload`, `Weapon_Select`, `gun_shotgun_dry_fire_01`. |
| M5K | `G_31P` y `G_20P` aprobados, mismos SHA-256 | `Tommy_Gun_Reload`, `Weapon_Select` y vaciado de rifle heredado. |
| R700 | `W_29P` y `W_24P` aprobados, mismos SHA-256 | `Reload`, `Weapon_Select` y vaciado de rifle heredado. |
| Cuchillo | Barridos grabados de seax y katana | `Seax Draw Fast` al equipar y `impactPlate_light_002` de Kenney en el contacto confirmado. |

El manejo de desarrollo conserva las referencias de `OperatorVisual`. Si una falta, el banco usa respaldos grabados de Medieval Weapon Textures, derivados de `Crossbow Place Bolt`, `Dagger Draw Fast` y `Crossbow Lever Trigger`. Los cuatro clips añadidos son mono PCM 48 kHz y conservan margen digital. El registro mide picos, duración, inicio y mezcla de 20 disparos en ráfaga con una ráfaga remota simultánea. Para ese caso, los picos estimados fueron −2,57 dBFS para M5K y −3,23 dBFS para rifle. Esta comprobación evalúa señal digital con los valores por defecto. La audición, la virtualización de voces y la mezcla completa requieren Unity. [Mediciones](../Logs/Quality116-AudioCheck.log) · [Licencias](ASSET_LICENSES.md)

**Tools → Strike Zone → Diagnose Weapon Audio** selecciona un arma, muestra sus referencias, prefab, duración, estado de carga, fuente, volumen configurado y estimación efectiva local/remota, mixer, estado del listener y contadores. Durante Play usa el mismo banco de la partida. La comparación con v1.1.3 se habilita si los bytes coinciden con el respaldo local. La preescucha de clips es independiente de la verificación de eventos de combate.

## Presentación en primera persona

Las armas originales sirven de referencia para la relación con la palma, la posición del muzzle y los parámetros URP de sus renderers. Los montajes externos comparten la capa de renderizado y la recepción de sombras de las referencias originales. `Weapon Visual Calibration` informa el tamaño de la caja proyectada con la lente de juego, incluso al inspeccionar de frente o de lado. `Diagnose Weapon Rendering` mide también las armas originales cuando están equipadas en Play.

- **R700 de Stein Games.** La prueba del usuario en v1.1.5 registró la boca del cañón en Z=0,035 m. La malla congelada y los marcadores procedían de ramas importadas con escalas distintas. El montaje ahora distingue culata y cañón por las secciones de la malla, orienta el extremo delgado hacia delante y registra la estación del gatillo al 35 % de la longitud desde la culata. La referencia de boca usa el extremo de la geometría. Se muestra más lateral, con longitud aproximada de 0,973 m a partir de .909 m × 1.07 y la mano izquierda bajo el guardamanos. El ancho estimado en pantalla pasa de 36 % a 58 % con FOV 78 y 16:9 al comparar las configuraciones sobre la misma malla normalizada. Se inspeccionaron el R700 y ambos M700 del archivo alternativo. Contienen el anclaje `ATTACH_SCOPE`, el riel y las miras abiertas. La óptica 3D queda pendiente. El zoom y el visor 2D conservan su ruta.
- **M5K de CuiGames.** La vista muestra más superficie lateral del receptor. Se recolocó la mano izquierda hacia delante y por debajo del guardamanos, con los dedos menos cerrados sobre la vista lateral. La mano derecha vuelve a la sección de empuñadura del modelo. Se mantienen los mapas originales y las curvas mecánicas del FBX/GLB. El ancho estimado pasa de 38 % a 47 % con los mismos parámetros de cámara.
- **Cuchillo de Simon Lübeß, texturas de Yughues.** Se conservó el OBJ con UV, albedo y normal del paquete local. Su hoja y la empuñadura proporcionan una silueta diferenciada. El montaje expone más cara de la hoja y la derecha se coloca de nuevo desde el centro medido de la empuñadura. La izquierda usa su pose libre. No se encontró un clip local de ataque compatible con estos brazos. La nueva curva tiene preparación a 38 ms, pose de acción a 100 ms, continuación a 157 ms y recuperación a 360 ms. Usa los dos sentidos del evento visual existente. El sonido de movimiento se solicita al comenzar la acción y el contacto conserva el evento confirmado de combate.

La comparación de encuadre usa vértices de los FBX disponibles y proyección matemática. Las 5382 muestras de alcance recorren reposo, marcha, carrera, disparo, apuntado, recarga, equipamiento y guardado según el arma. La malla de guantes, las intersecciones, la iluminación y el tiempo percibido se deben revisar con render y audio activos. [Encuadre](../Logs/Quality116-FramingCheck.log) · [Alcance](../Logs/Quality116-GeometryCheck.log)

## Pruebas y aceptación

| Verificación | Estado |
| --- | --- |
| Roslyn | Runtime, editor, Edit Mode, Play Mode y fuentes para Windows compilados. [Registro](../Logs/Quality116-Compile.log) |
| Regresión y archivos | Cotejo con el respaldo de los archivos de audio existentes, escenas, PNG, servidor, red, reglas y UI. Pruebas añadidas para catálogo serializado de Boot, boca del R700, ráfaga local/remota y deduplicación. [Inventario](../Logs/Quality116-Changes.log) |
| Unity Edit Mode y Play Mode | Pendientes. La ejecución por lotes queda bloqueada durante la conexión a LicenseClient-Lenovo. [Edit Mode](../Logs/Quality116-EditMode.log) · [Play Mode](../Logs/Quality116-PlayMode.log) |
| Setup Project y Windows x64 IL2CPP | Pendientes. Setup valida las referencias del banco existente y el build verifica su inventario de clips. La ejecución automatizada no llegó al método. [Registro](../Logs/Quality116-Setup-Windows.log) |
| Audición y revisión visual | Pendientes en la sesión interactiva autorizada. Las mediciones y compilaciones se completaron fuera de esas pruebas. |

### Secuencia en Unity Hub autorizado

1. Abre el proyecto con Unity 6000.6.4f1. En Tools → Strike Zone ejecuta **Setup Project**, **Validate Project**, **Validate Photon** y **Run Tests**. Guarda el resultado y revisa la consola. El test del R700 debe registrar la boca en el extremo de la geometría. El test de audio debe resolver los clips con el catálogo real de Boot.
2. Abre **Weapon Visual Calibration** y elige cada arma. Comienza en Idle con FOV 78, usa las tres vistas y recorre toda la transición de cada animación. Confirma contacto de dedos y armas, muñecas, escala y clipping. Si guardas ajustes, repite Setup y reabre la herramienta para cotejar los valores.
3. Abre Boot, entra a TrainingGround y comprueba los montajes y animaciones con el mismo FOV y las clases vigentes. Ejecuta **Diagnose Weapon Rendering** con cada arma equipada para comparar caja proyectada y renderers activos. Revisa la consola tras ráfagas, impactos, muerte del bot y cambios de arma.
4. Abre **Diagnose Weapon Audio** y escucha cada variante. En Play revisa un solo listener, pausa y mute desactivados y los niveles de máster y efectos. Dispara y recarga las cinco armas de fuego, prueba el vaciado, equipa las seis armas y escucha movimiento y contacto del cuchillo. Confirma que los contadores avanzan una vez por acción y que las ráfagas conservan un final audible. Verifica mira, hitmarker, sangre configurable y Kill Feed durante el mismo ensayo.
5. Con dos clientes del mismo perfil, repite en LAN y Photon desde ambas perspectivas. Comprueba caída con distancia, duplicados, recarga remota y el cambio de observador en escritorio extendido. El protocolo y los IDs existentes se conservan.
6. Ejecuta **Build Development Windows** y abre `Builds/Development/BlackSector-v1.1.6/BlackSector.exe`. Repite los controles de entrenamiento y revisa `Logs/BlackSector-DevelopmentAssets.txt` para el banco, sus clips y los cuatro PNG. Revisa las licencias existentes antes de autorizar una distribución.

## Contingencia de arsenal reducido

La aprobación de esta fase decide si se conserva el equipo completo. Si luego se autoriza el arsenal de dos clases, habrá que actualizar `LoadoutCatalog` y el mapeo de las preferencias guardadas, el selector y sus tarjetas, la entrada de cambio de arma y la validación de ranuras en `DuelState`. También habrá que revisar `DuelSimulation`, los arrays de `WeaponSpec`, el banco de audio, la UI de mira/visor y Kill Feed, las herramientas de calibración y los validadores de Setup y build. Los IDs de las armas originales y las plazas de transporte deben permanecer estables. Cualquier cambio incompatible en formato o reglas requiere versión de red distinta y ensayos de clientes cruzados. Los perfiles y sus assets permanecen disponibles en v1.1.6.

## Archivos modificados

- `Scripts/Combat/{AnimatedRig,ArenaPresentation,CombatWeaponMount,FirstPersonWeaponRig,WeaponAudio,WeaponSoundBank}.cs` en `Assets/_StrikeZone`.
- `Resources/ViewWeapons/FirstPersonWeaponPoses.asset`, `Resources/WeaponAudio/CombatSounds.asset` y sus metadatos nuevos. Cuatro WAV añadidos con sus .meta bajo `Assets/ExternalAssets/FinalPolish/Resources/FinalPolish`.
- `Editor/{ProjectSetup,BlackSectorBuild,WeaponAudioDiagnostics,WeaponVisualCalibration}.cs`, las pruebas `Tests/EditMode/ExternalWeaponTests.cs`, `Tests/PlayMode/CombatTests.cs` y `ProjectSettings/ProjectSettings.asset`.
- `Tools/ExternalIntegration/prepare_quality116.py` y documentación de estado, compilación, pruebas e inventario en `Docs/`.
