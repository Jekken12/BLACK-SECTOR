# BLACK SECTOR v1.2.0 · Stable Exhibition Edition

## Arsenal y conservación

La [copia previa de v1.1.6](../Backups/Stable120-20261207-235110) contiene 3133 archivos. El M5K, el R700, el cuchillo y sus clases GHOST y REAPER salieron del catálogo, del selector, del entrenamiento y del feed. La [carpeta de archivo](../Backups/RetiredWeapons120-20261207-235110) guarda 175 archivos con sus modelos, configuraciones, sonidos, PNG, prefabs, scripts, herramientas y metadatos. Antes del traslado se revisaron 91 GUID exclusivos y sus referencias. Los seis clips compartidos de impactos y casquillos se conservaron en `Resources/Combat` con sus GUID y el aviso de Kenney.

ASSAULT equipa rifle de asalto y pistola. BREACHER equipa escopeta y pistola. Las dos tarjetas usan `M4.png` y `escopeta.png`. El fondo, alfa y selección verde se conservan. La tecla 1 selecciona el arma principal, la 2 la pistola y la rueda alterna. Las preferencias de clases retiradas se migran a ASSAULT. Se conservan la selección previa, durante la reaparición y en la pausa de práctica.

Los prefabs exportados `FirstPersonArms` y `Opponent` ya coincidían con el respaldo previo a v1.1.0. Se reutilizan sus tres montajes y controladores originales. La simulación conserva los parámetros de las tres armas, impactos, hitmarker, color dinámico de mira, sangre configurable y el bot. Se retiraron el visor telescópico y la ruta de combate y animación exclusivas de las armas archivadas. Setup Project crea y valida el catálogo de tres armas. Boot y su prefab conservan sus GUID y enlazan las tres definiciones originales.

## Recuperación del audio

Se siguieron las referencias `FireSound` de los prefabs de Simple FPS hasta sus `AudioSource.resource` y se cotejaron con `OperatorVisual.shots` en los respaldos Exhibition y FinalCombat previos a v1.1.0. Coinciden los clips, sus GUID, sus WAV y metadatos. Los disparos son del paquete **Animated Hands with Weapons Pack**. **Pro Sound Collection** aporta los sonidos de cargador vacío. [Referencias y hashes](../Logs/Stable120-HistoricalAudio.log)

| Arma | Ruta del disparo relativa a `Assets/3rdParty/Hands_Weapons_Animations_Pack_Update/` | GUID |
| --- | --- | --- |
| Pistola | `Effects/Gun/VFX/Sounds/Gun.wav` | `ada807241eefef54681c5e9f2e838300` |
| Rifle de asalto | `Effects/Automatic_rifle/VFX/Sounds/MachineGun2.wav` | `8f04b3ff514c3254898fc3754113a032` |
| Escopeta | `Effects/Shotgun/VFX/Sounds/Shotgun.wav` | `91a5e612c16fffc4a890c03753f68e2f` |

Las recargas son `Sounds/8Pistol/Reload_Full.wav`, `Sounds/1Assault_Rifle_Set/Reload.wav` y `Sounds/12Tommy_Gun/Tommy_Gun_Reload.wav` del mismo paquete. El equipamiento usa `Sounds/14Weapon_Select/Weapon_Select.flac`. Los vaciados son `gun_pistol_dry_fire_02.wav`, `gun_rifle_dry_fire_03.wav` y `gun_shotgun_dry_fire_01.wav` en `Assets/3rdParty/Gamemaster Audio - Pro Sound Collection v1.3/Weapons/`.

El banco de v1.1.6 priorizaba tomas de 1911, AR-15 y Model 12 y alternaba disparos. Su salida era directa. El juego anterior usaba las referencias de `OperatorVisual` y el grupo Effects. Esas diferencias quedaron comprobadas en el código y los assets. La configuración guardada tiene el audio habilitado, el grupo Effects sin mute y el snapshot sin atenuación asignada. V1.2.0 vuelve al catálogo original y a `PlayOneShot` con pitch 1, sin variar la toma, con ganancia histórica de disparo 0,55 local y 0,72 remota antes del control de efectos. La fuente local es 2D y la remota 3D, con caída lineal de 2 a 35 m. Se mantiene el listener persistente, el control maestro, las fuentes dedicadas y la deduplicación por secuencia. La recuperación se limita a los eventos de audio de la arquitectura actual.

**Tools → Strike Zone → Diagnose Weapon Audio** muestra las tres armas y permite escuchar el clip asignado y el original de referencia. Durante la partida usa su propio banco y presenta rutas, duración, fuente, pitch, grupo, listener, ganancia antes del mixer y contadores. Las pruebas de código y hashes acreditan integridad y asignación. La audición en Windows sigue pendiente.

## Multijugador y licencias

Los IDs de arma siguen siendo 0 pistola, 1 rifle, 2 escopeta. ASSAULT y BREACHER mantienen los IDs de clase 0 y 1. La revisión de compatibilidad es **21** para geometría básica, **22** para interna detallada y **23** para distribución. LAN y Photon conservan sus transportes y plazas. Todos los participantes deben usar v1.2.0 del mismo perfil de geometría. El arnés de loopback rechazó el protocolo 18 y verificó asignación y capacidad, incluidas las salas con anfitrión espectador.

Photon reserva los recursos de `Assets/3rdParty` del ejemplo al desarrollo interno. La casa abierta universitaria y la distribución requieren cobertura de los titulares. Esto incluye los brazos, armas y clips de Animated Hands with Weapons Pack, los vaciados e impactos de Gamemaster Audio, las animaciones de MoCap Online, Factory y contenedores, y los efectos de terceros empleados. Para compartir el proyecto fuente hay que confirmar además el derecho de entregar los archivos editables. La compilación de distribución mantiene su flujo de arte autorizado. Si faltan derechos, corresponde sustituir esos recursos por equivalentes licenciados. Los dos PNG del menú y el wallpaper tienen su revisión de procedencia aparte. [Documentación oficial de Simple FPS](https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/overview#third_party_assets) · [Inventario local](ASSET_LICENSES.md)

## Pruebas y compilación

- **Fuera de Unity.** Compilaron runtime, editor, las dos suites y las fuentes para Windows. El arnés con el código actual superó **27 casos**, incluidos UDP local, descubrimiento, plazas, validación de entradas, versiones y persistencia de perfiles sintéticos. El arnés no ejecuta Unity ni Photon Cloud. [Compilación](../Logs/Stable120-Compile.log) · [Arnés](../Logs/Stable120-Harness.log)
- **Referencias.** Se contrastaron el archivo de armas, el catálogo de Boot, los dos PNG activos, la identidad de los clips, los seis impactos compartidos y las escenas y sistemas protegidos. Se añadieron pruebas de preferencias, GUID del disparo de cada prefab, transiciones de armas, reaparición y reproducción solicitada por disparos del combate de práctica. [Auditoría](../Logs/Stable120-Audit.log)
- **Unity y Windows.** La conexión con `LicenseClient-Lenovo` se rechazó antes de ejecutar Edit Mode. Quedaron pendientes Play Mode, Setup Project, la verificación audiovisual con clientes y la compilación IL2CPP. [Registro de Unity](../Logs/Stable120-EditMode.log)

### Validación desde Unity Hub autorizado

1. Abre el proyecto con Unity 6000.6.4f1. Ejecuta **Tools → Strike Zone → Setup Project**, **Validate Project** y **Run Tests**. Comprueba las tres referencias de Boot y las dos tarjetas. Cierra y reabre para verificar la selección migrada y la ausencia de las armas archivadas.
2. Desde Boot entra al campo de entrenamiento. Equipa ASSAULT y BREACHER, usa 1, 2 y la rueda, y dispara, recarga y agota el cargador con cada arma. Compara con **Diagnose Weapon Audio** y observa los contadores en Play. Comprueba los brazos, muerte y reaparición, el bot estático y móvil con ataques habilitados, objetivos, mira verde y roja, hitmarker, sangre configurable y consola.
3. Con dos equipos del mismo perfil, crea una sala LAN y una Photon. Comprueba disparos remotos, cambio de clase durante la reaparición, marcador, Kill Feed y Nueva ronda. Revisa aparte inicio de sesión, administración, la plaza del espectador y salida 2 con escritorio extendido y un listener.
4. Para pruebas internas ejecuta **Build Development Windows**. La ruta prevista es `Builds/Development/BlackSector-v1.2.0/BlackSector.exe`. Comprueba el inventario de audio y PNG y prueba el jugador antes de cualquier exposición autorizada.

## Archivos

Se ajustaron `AnimatedRig`, `ArenaPresentation`, `DuelSimulation`, `ShotEffects`, `WeaponSpec`, `WeaponAudio`, `OperatorVisual`, catálogo, controles, preferencias, protocolo, tarjetas, HUD, feed y proyección del texto de munición. Setup, la herramienta de audio y la auditoría Windows usan el catálogo activo. También cambiaron las listas serializadas de Boot, las pruebas y estas guías. [Inventario de archivos modificados y archivados](../Logs/Stable120-Changes.log).
