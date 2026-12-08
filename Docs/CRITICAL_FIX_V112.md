# BLACK SECTOR — Critical Bug Fix v1.1.2

## Consola y escucha

Se creó el respaldo `Backups/CriticalFix-20261207-005406` antes de editar. Se revisaron los registros de `%LOCALAPPDATA%/Unity/Editor`, el Player.log más reciente y la copia de la sesión relevante en `Logs/Editor.log`.

Las 47 excepciones siguen la misma traza. La primera está en la línea 2503 del registro. `Renderer.GetSharedMaterial` llamó al control nativo de Unity después de que `ShotEffects.Classify(Collider)` (línea 321 anterior) consultó `collider.GetComponent<Renderer>()?.sharedMaterial`. Un componente ausente puede conservar una referencia administrada y compararse igual a null por la semántica de Unity. El operador `?.` no hizo esa comparación y alcanzó el getter nativo. La llamada procedía de `DuelSimulation.ResolveAttack` (línea 421 anterior).

| Colisión | Excepciones |
| --- | ---: |
| Walls_Merged | 17 |
| Shipping Container Red (5) | 15 |
| Propane Tank (1) | 4 |
| Propane Tank | 3 |
| Fluid Container Medium (15) | 3 |
| Shipping Container Green (5) | 2 |
| Fire_Alarm_01_Prefab_01 | 2 |
| Door_Large_01_Prefab_02 | 1 |

`ShotEffects.Classify(Collider, Vector3)` resuelve el material físico o busca un renderer válido del collider, un hijo que comparte la malla o está cerca del contacto, o un padre cuyo renderer contiene el contacto. Si la búsqueda no encuentra una superficie identificable, usa el efecto genérico de concreto. Se conserva el efecto propio del personaje y no se modificaron los colliders del mapa.

El aviso de falta de AudioListener aparece en la línea 2498 al cargar TrainingGround. El menú había desactivado su cámara y la escucha de la cámara de juego se activaba en el primer frame de la presentación. Un listener persistente sigue ahora la cámara de menú, jugador o espectador según la fase. La salida de proyección usa la escucha principal. Los archivos de las tres escenas coinciden byte a byte con el respaldo.

## Montajes y vistas previas

La ruta de equipamiento y las referencias de Resources estaban presentes. Se identificó que el montaje de v1.1.1 reemplazaba la transformación nativa de la raíz importada. Ahora se conserva esa transformación dentro de un padre de montaje y se calcula la escala usando los bounds de las mallas reales. Setup Project guarda la corrección por revisión y el juego la aplica al cargar un prefab de v1.1.1 que aún no haya pasado por Setup.

| Prefabs | Corrección |
| --- | --- |
| Smg-View, Smg-World | El M5K de CuiGames tiene un pivote interno con escala 100. La pose separada conserva la compensación del FBX y calibra desde 0,68 m. Se toma el montaje del rifle original y se conservan los movimientos de cerrojo, manija y cargador. |
| Sniper-View, Sniper-World | El R700 de Stein Games usa una jerarquía de pieles con rotación y escala importada. La calibración desde 1,057 m usa las mallas evaluadas. Se conserva el ajuste de primera persona, la transición de FOV y la máscara del visor. |
| Knife-View, Knife-World | El OBJ tiene una hoja fina sobre el eje Z y el montaje anterior heredaba el nodo del rifle. Ahora usa la referencia de la pistola, inclina la hoja 50° sobre su eje en primera persona y reduce los desplazamientos de equipamiento, arco y guardado. El momento de contacto autoritativo se conserva. |

Estos defectos se identificaron en código y prefabs. La contribución de cada uno al síntoma visual aún requiere observar la partida. La cámara incluye la capa FirstPersonView, las mallas con piel pueden actualizar cuando vuelven al encuadre y la oclusión dinámica se deshabilita para las armas de primera persona. Se conservan los GUID de los seis prefabs y sus referencias de material y textura.

Las tarjetas usan las mallas del juego con una proyección ortográfica explícita, encuadre a partir de bounds en el espacio de cámara, mayor iluminación y un fondo transparente de 512 × 224. Se conserva la distribución de las tarjetas.

Los tres ZIP del francotirador contienen SKM_SniperR700, SKM_M700_01 o SKM_M700_02. El FBX del R700 original y de la actualización coincide con SKM_M700_01. SKM_M700_02 es otra variante de la malla. No se encontró visor 3D en los paquetes ni en los recursos del proyecto. Falta un visor 3D de riel con licencia para el juego, malla FBX u OBJ y materiales propios. El R700 conserva el anclaje OpticRail y el visor en pantalla.

## Sonido y daño

| Uso | Grabaciones |
| --- | --- |
| Rifle de asalto | D_32P y D_24P del set AR-15 de Prepared SFX Library. Las colas de disparos consecutivos pueden decaer en la misma fuente. |
| Escopeta | K_22P y K_17P del set Model 12 de Prepared SFX Library. |
| Cuchillo | Seax Swing y Katana Swing para el ataque, Seax Draw Fast para equipar y el clip de Kenney impactPlate_light_002.ogg como Knife-Hit para contacto confirmado. |

Los siete WAV editados están en mono PCM a 48 kHz, con recorte y fundidos. Sus picos medidos están entre −8,60 y −3,90 dBFS. Una estimación de diez disparos alternados del rifle a la cadencia y ganancia del juego alcanzó −8,64 dBFS antes del bus, los sonidos simultáneos de otros jugadores y la mezcla final. Los cuatro WAV aprobados de M5K y R700 y sus metadatos coinciden con el respaldo. Se conserva la música del menú. Falta escuchar los cambios en Unity. [Licencias](ASSET_LICENSES.md)

El anfitrión calcula el daño del R700 sobre un contacto válido con la cápsula compartida por bot y jugadores. Usa la altura de pie o agachado y el desplazamiento lateral respecto al objetivo. `Sniper.asset` configura 100 en cabeza, 80 en torso, 50 en brazos y 50 en piernas. El visor conserva la dispersión al apuntar. Un contacto válido en la cabeza elimina con 100 de salud cuando la protección temporal ya terminó. La secuencia de impacto incluye el arma validada para reproducir el sonido correcto una sola vez. El registro de la sesión anterior carece de la coordenada del disparo al bot. El fallo puntual necesita reproducción en Play Mode.

Los protocolos de v1.1.2 son 18, 19 y 20 según perfil de geometría base, detallado o distribución. v1.1.1 usaba 15, 16 y 17. Las partidas LAN y Photon requieren la misma versión y perfil de cliente. El App ID, la API y el formato de datos conservan sus configuraciones.

## Archivos modificados

- Impactos y reglas en ShotEffects.cs, DuelSimulation.cs, WeaponSpec.cs, Sniper.asset y DuelState.cs.
- Escucha y montajes en StrikeZoneGame.cs, ArenaLayout.cs, ArenaPresentation.cs, CombatWeaponMount.cs, CombatWeaponArt.cs y AnimatedRig.cs.
- Vista previa en WeaponPreview.cs y WeaponCard.shader. Preparación y diagnóstico en ExternalWeaponAssets.cs.
- Seis prefabs, siete WAV y un OGG en Resources/FinalPolish, con sus metadatos correspondientes. La instalación reproducible usa Tools/ExternalIntegration/prepare.py.
- Pruebas en CoreTests.cs, ExternalWeaponTests.cs y CombatTests.cs. Versión en MatchTransport.cs, ProjectSettings.asset, ProjectSetup.cs y BlackSectorBuild.cs.

## Pruebas

| Prueba requerida | Resultado |
| --- | --- |
| 1. Impactar colliders sin Renderer | Play Mode preparado con 48 disparos a un proxy, primero sin visual y luego con un renderer hijo. Falta ejecutar y confirmar cero excepciones. |
| 2. Equipar M5K | Pruebas de carga, URP, bounds y encuadre preparadas. Falta ejecutar y observar manos, disparo, recarga, movimiento y apuntado. |
| 3. Equipar R700 y usar visor | Pruebas de carga, URP, bounds, encuadre y FOV preparadas. Falta ejecutar y observar cambio de arma y reaparición. |
| 4. Atacar con el cuchillo | Prueba de encuadre a lo largo del arco preparada. Falta ejecutar y revisar hoja, agarre y recuperación. |
| 5. Abrir selector | Prueba con GPU preparada para revisar píxeles de las cuatro tarjetas, iluminación y transparencia. Falta ejecutar y observar la interfaz. |
| 6. Escuchar rifle, escopeta y cuchillo | Formato, duración, picos y conservación de clips aprobados comprobados fuera de Unity. Prueba de importación preparada. Falta escuchar local y remotamente. |
| 7. Eliminar al bot con un tiro en la cabeza | El cálculo puro devuelve 100. Falta ejecutar el caso Play Mode con raycast autoritativo. |
| 8. Otras zonas del bot | El cálculo puro devuelve 80/50/50. Falta ejecutar las pruebas de impacto por zona del bot. |
| 9. Muerte y reaparición del bot | Pruebas Play Mode preparadas para restauración a 100 y separación de registros. Falta ejecutar y observar reacción, opciones de sangre y muerte. |
| 10. Cambiar de arma repetidamente | Play Mode preparado para verificar un solo modelo activo y restablecimiento del visor. Falta ejecutar y observar la presentación. |
| 11. Repetir Setup Project | Edit Mode preparado para verificar que preparar dos veces conserva el montaje. Falta ejecutar el menú Setup Project en Unity. |
| 12. LAN, Photon, administración, espectador y proyección | Pruebas de bucle UDP sobre plazas y versiones pasaron en el arnés. Falta la partida real con varios clientes, Photon y escritorio extendido. |

**Preparación local.** El importador se ejecutó sobre los paquetes suministrados y verificó 61 archivos preparados. Las carpetas Maps, Materials, Models y Notices coinciden con el respaldo. [Registro del importador](../Logs/CriticalFix-Prepare.log) · [Inventario de cambios](../Logs/CriticalFix-Files.txt)

**Fuentes.** Roslyn compiló el runtime de Editor y Windows, las herramientas y ambos ensamblados de pruebas. [Registro](../Logs/CriticalFix-SourceCheck.log)

**Automatización fuera de Unity.** Pasaron 31 comprobaciones de reglas, perfiles, UDP local y daño por zona con adaptadores, y 14 comprobaciones SQLite con datos sintéticos. [Reglas](../Logs/CriticalFix-StandaloneTests.log) · [SQLite](../Logs/CriticalFix-Storage.log)

**Unity y compilación.** La inicialización por lotes llegó a la importación, pero perdió repetidamente la conexión con LicenseClient-Lenovo. Edit Mode, Play Mode, las verificaciones visuales y sonoras y el ejecutable Windows x64 IL2CPP siguen pendientes. El proceso por lotes se detuvo después de repetidos timeouts y se retiró el bloqueo temporal que había dejado esa ejecución. [Registro de Unity](../Logs/CriticalFix-UnityProbe.log) · [Intento de compilación](../Logs/CriticalFix-Unity-IL2CPP.log)

**GitHub.** El .gitignore existente conserva el árbol externo, incluido el M5K y sus derivados, fuera de Git. La exclusión de SQLite y PFX se verificó en el repositorio local de auditoría. El repositorio raíz sigue sin inicializar y no hubo publicación. [Preparación para GitHub](GITHUB_PREPARATION.md)

## Verificación desde Unity Hub

Abre Boot con Unity 6000.6.4f1. Ejecuta **Tools → Strike Zone → Setup Project**, **Validate Project**, **Validate Photon** y **Run Tests**. Abre TrainingGround, equipa M5K, R700 y cuchillo por separado y ejecuta **Tools → Strike Zone → Diagnose Weapon Rendering** con cada arma activa. Emite una captura del recurso, la instancia, el número de renderers, bounds, escala, posición, capas, materiales, estado activo, cámara y frustum. Si ves un arma invisible, ejecuta el diagnóstico en ese momento.

Repite impactos en las ocho superficies del registro, el suelo y el bot. Comprueba la consola y la escucha al cambiar entre menú, entrenamiento, industrial y proyección. Verifica modos estático y móvil, ataques opcionales, mira roja visible, obstrucción, Hitmarker, sangre configurada, muerte y reaparición. Ejecuta **Build Development Windows** y prueba una partida con clientes de la misma compilación. [Guía de compilación](BUILD_GUIDE.md)
