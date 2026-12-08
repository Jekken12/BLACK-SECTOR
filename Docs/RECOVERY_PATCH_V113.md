# BLACK SECTOR 1.1.3 · Informe de recuperación

## Respaldo y regresiones

El respaldo previo es `Backups/Recovery113-20261207-073653`. Incluye las fuentes, los assets de Unity, la configuración y la documentación de v1.1.2. Los directorios de caché, builds, logs, SQLite y material privado quedaron fuera de la copia de trabajo.

| Versión o punto de respaldo | Presentación y audio observados |
| --- | --- |
| v1.0.0 · `Exhibition-20261201-214747` y `FinalCombat-20261206-224621` | El operador exportado de Simple FPS llevaba las tres armas originales sobre `WeaponHandle`. El audio local usaba `PlayOneShot` en la fuente de cámara. |
| v1.1.0 · `FinalPolish-20261206-232933` | Se añadieron tres armas y recursos de `Combat`. Se mantuvieron los clips de `OperatorVisual` para el equipo original. |
| v1.1.1 · `ExternalIntegration-20261207-001324` | El disparo pasó a una fuente dedicada y alternancia. La snapshot precede a la instalación externa efectiva, así que las mallas y los WAV instalados se verificaron en `CriticalFix-20261207-005406`. |
| v1.1.1 con assets externos · `CriticalFix-20261207-005406` | Los seis montajes estaban presentes. El montaje sobrescribía la transformación nativa importada. Los cuatro disparos aprobados están en este respaldo. |
| v1.1.2 · `Recovery113-20261207-073653` | Se guardó una revisión de geometría con el padre `ImportedGeometry` y se añadió el listener persistente. El log de Play Mode muestra que el R700 siguió en miniatura. Se mantuvieron el grupo Effects heredado y dos mecanismos distintos de inicio del disparo. |

## Presentación de armas

Se inspeccionaron `FirstPersonArms.prefab`, `Opponent.prefab` y los pivotes de pistola, rifle y escopeta. La ruta normal toma una copia del montaje funcional de rifle para M5K y R700, y de pistola para el cuchillo. Mantiene el pivote, la jerarquía del rig, los brazos y los controladores. Se suprime el renderizado de las mallas originales en las copias y se usa la geometría externa como único modelo del arma. La capa `FirstPersonView` se aplica al rig local. Los operadores remotos conservan su ruta de tercera persona. El montaje usa una única geometría calibrada por instancia y retira la revisión anterior de esa instancia. Setup Project valida con la misma rutina y conserva los prefabs guardados.

| Arma | Causa y evidencia | Corrección |
| --- | --- | --- |
| M5K | En v1.1.2 la malla ya tenía longitud válida en el prefab. El montaje externo usaba una orientación fija y un origen del importador sin anclarlo al gatillo de la copia del rifle. El registro real se obtuvo con el R700 equipado. Muestra el M5K inactivo y una parte del cañón fuera del frustum en esa pose, por lo que no prueba el estado del M5K equipado. | El modelo conserva el FBX, mapas PBR y curvas mecánicas de CuiGames. La dirección se obtiene del cañón y `PIV_Trigger`, el gatillo queda anclado al montaje funcional y la boca se deriva de los bounds finales. Los cartuchos de demostración quedan desactivados. |
| R700 | Confirmado con el rifle equipado, ambos renderers estaban activos en la capa 8 y fuera del frustum. El wrapper guardado aplicaba aproximadamente 0,01 a un FBX cuya jerarquía tiene huesos y renderers con escala 100. La pasada anterior de medición de skin produjo una longitud de unos 2 cm frente a los 0,909 m de primera persona. El marcador `FX_FIRE` apuntaba al extremo −Z respecto al montaje anterior. | Se captura la pose de reposo de los dos renderers de skin con el montaje a escala unitaria y se usa la misma malla resultante para medir y renderizar. Se calibra a 0,909 m en primera persona y 1,015 m en tercera persona. Se ancla en `TRIGGER` y se orienta mediante `FX_FIRE`. El visor 2D y el zoom conservan el comportamiento a aumento completo. Las zonas de daño de v1.1.2 se comprobaron en el arnés. |
| Cuchillo | El diagnóstico de v1.1.2 mostró una geometría de 0,34 m centrada en Z ≈ −0,10 m antes de la mano. El montaje conservaba la dirección importada hacia atrás. El corte acumulaba rotación de cámara, arma, brazo y muñeca. El log muestra el cuchillo inactivo con el R700 equipado. La desaparición durante el ataque queda pendiente de reproducir con el cuchillo seleccionado. | Se orienta la hoja hacia delante sobre el montaje original de pistola y se reduce el giro local. El corte conserva el tiempo de contacto de la simulación y usa un arco corto en la mano y la muñeca. Se conservan la malla OBJ, UV y los mapas de Yughues. |

Los originales utilizados están bajo `D:/BLACK_SECTOR_ASSETS/Modelos`: `M5K_SMG.zip`, `Sniper_R700_Free_CC0 update.zip`, `M700 Sniper Rifle Model - FBX.zip` para los mapas de munición y `Knife.zip`. Los FBX, OBJ, mapas, materiales, cuatro disparos aprobados y prefabs originales coinciden con el respaldo. Se conservó la restricción de CuiGames sobre la redistribución de fuentes. [Inventario de licencias](ASSET_LICENSES.md)

## Recuperación de audio

El registro anterior documenta dos intervalos sin AudioListener y 47 `MissingComponentException` del clasificador de impacto. Al alcanzar un proxy de colisión, la excepción salía de `ResolveAttack` antes de que ese Update llegara a la presentación. El log más reciente pertenece a v1.1.2 y ya muestra la sesión y el diagnóstico de las armas. No contiene esas excepciones, un aviso de listener ni errores de carga de clips. Los WAV originales estaban presentes y la configuración del proyecto tiene audio habilitado. El mixer heredado tenía el grupo Effects sin mute y su snapshot no guardaba atenuación. La sesión no permitió verificar el mute de Game View, los niveles activos del usuario ni el dispositivo de salida. La causa del silencio total reportado en v1.1.2 sigue sin confirmar. La evidencia no atribuye el silencio al listener persistente.

Las fuentes de disparo y manejo ahora distinguen entre el sonido local 2D y el remoto espacial. Reproducen con `PlayOneShot` y salida directa, con los controles existentes de maestro y efectos. Se emite la solicitud de disparo antes de producir los VFX. El equipamiento inicial, los cambios de arma, la recarga y el disparo en vacío usan los eventos de presentación. Se conserva un listener persistente que sigue la cámara principal, incluida la de espectador. El mixer heredado sigue en menú, ambiente y sonidos auxiliares. La detección de impactos usa un Renderer válido cuando existe y clasifica los proxies sin malla por su nombre. No se suprimieron mensajes de consola.

| Arma | Disparo o movimiento | Recarga | Equipamiento | Vacío o contacto |
| --- | --- | --- | --- | --- |
| Pistola | `Gun.wav` heredado. Respaldo grabado `Pistol-Fallback.wav` de la toma 1911 `A_42P.wav` | `Reload_Full.wav` | `Weapon_Select.flac` | `gun_pistol_dry_fire_02.wav` |
| Rifle de asalto | `Rifle-Fire/FireAlt`, tomas AR-15 `D_32P/D_24P`. Respaldo del set original `MachineGun2.wav` si faltara el recurso | `Reload.wav` | `Weapon_Select.flac` | `gun_rifle_dry_fire_03.wav` |
| Escopeta | `Shotgun-Fire/FireAlt`, tomas Model 12 `K_22P/K_17P`. Respaldo del set original `Shotgun.wav` | `Tommy_Gun_Reload.wav`, referencia heredada del prefab de escopeta | `Weapon_Select.flac` | `gun_shotgun_dry_fire_01.wav` |
| M5K | `Smg-Fire/FireAlt`, tomas `G_31P/G_20P`. Idénticas al respaldo por SHA-256 | `Tommy_Gun_Reload.wav` heredado | `Weapon_Select.flac` | `gun_rifle_dry_fire_03.wav` como variante compartida |
| R700 | `Sniper-Fire/FireAlt`, tomas `W_29P/W_24P`. Idénticas al respaldo por SHA-256 | `Reload.wav` del rifle como variante compartida | `Weapon_Select.flac` | `gun_rifle_dry_fire_03.wav` como variante compartida |
| Cuchillo | `Knife-Fire/FireAlt`, Seax Swing y Katana Swing | No aplica | `Knife-Equip`, Seax Draw Fast | `Knife-Hit`, Kenney, emitido por un contacto de combate confirmado |

Las tomas de armas provienen de `Prepared SFX Library.7z` y los efectos de cuchillo de `medieval_sfx_textures_1_of_2.7z`, `medieval_sfx_textures_2_of_2.7z` y `kenney_impact-sounds.zip`. Se usan también los clips originales del catálogo interno. El concreto y los personajes usan el impacto real de Simple FPS si está en el catálogo, con `Surface-Concrete` y `Operator-Impact` como respaldo. Metal, tierra, madera y casquillos usan tomas de Kenney del mismo archivo. Una variante de disparo opcional ausente o con carga fallida usa el disparo principal. En las armas de fuego, el contacto de personaje se resuelve globalmente en vez de almacenarse por arma. Las únicas acciones sin clip son las que no aplican, recarga y vacío para cuchillo, y contacto exclusivo del cuchillo para armas de fuego. Build y Validate Project comprueban las referencias requeridas.

## Diagnósticos y consola

- **Diagnose Weapon Rendering.** El log previo aporta instancias reales de v1.1.2. M5K tenía 16 renderers por vista y longitud local cercana a 0,626 m, R700 tenía dos renderers por vista con el tamaño incorrecto, y cuchillo tenía un renderer con longitud 0,34 m. En esa captura solo R700 estaba activo en primera persona. La herramienta actual informa geometría activa, capa, máscara, shader, mapa base, escala acumulada, centro proyectado y cuántos renderers entran en el frustum. La medición de v1.1.3 dentro del motor está pendiente.
- **Diagnose Weapon Audio.** El inventario externo resolvió las referencias originales del catálogo, leyó los WAV, comprobó los OGG y verificó los cuatro hashes aprobados. El panel de v1.1.3 informa ruta, duración, carga, volumen, mute, pausa, distancia, mixer, listener y contadores de eventos solicitados y enviados, con preescucha de los clips en el editor. La reproducción audible y el diagnóstico de la instancia en el motor están pendientes.
- **Editor y ejecutable.** El log de `%LOCALAPPDATA%/Unity/Editor/Editor.log` redirigía a `Logs/Editor.log`. Se cotejó con `Logs/Editor-prev.log` y los `Player.log` y `Player-prev.log` disponibles. El fallo de Renderer y el hueco de listener son de la ejecución anterior. La regresión de Renderer se cubre con 48 disparos contra geometría con y sin Renderer. Los logs del ejecutable son de compilaciones anteriores a v1.1.2 y no prueban el estado de esta versión. El cierre del editor registró avisos de hilos de Mono, sin una pila del juego que los vincule al combate.

## Pruebas y compilación

| Comprobación | Resultado |
| --- | --- |
| Compilación Roslyn con las referencias del proyecto Unity | Runtime, editor, Edit Mode, Play Mode y fuentes de Windows compiladas. [Registro](../Logs/Recovery113-Compile.log) |
| Arnés externo de perfiles, LAN, plazas, variantes, reglas y daño | 31 correctas, 0 fallidas. Ejecuta código de perfiles y UDP fuera de Unity y no prueba física, renderizado ni audio. |
| Inventario y respaldo | 12 WAV legibles, 7 OGG con cabecera válida, los cuatro disparos aprobados idénticos y las tres escenas, Factory, operadores, música, ambiente y wallpaper iguales al respaldo. [Inventario](../Logs/Recovery113-Inventory.log) |
| Unity Edit Mode | LicenseClient-Lenovo devolvió 404 al resolver permisos y Unity salió con código 198. No se generó XML de pruebas. [Registro](../Logs/Recovery113-Edit.log) |
| Unity Play Mode | El mismo bloqueo impidió ejecutar la prueba de frustum local/remoto, los eventos de audio y el listener entre Boot y TrainingGround. [Registro](../Logs/Recovery113-Play.log) |
| Build interna Windows x64 IL2CPP | Unity terminó con código 198 antes de entrar al método de compilación. El ejecutable de v1.1.3 no se generó. [Registro](../Logs/Recovery113-Windows-IL2CPP.log) |

En Unity Hub autorizado quedan por ejecutar **Setup Project**, **Validate Project**, **Validate Photon** y **Run Tests**. Entrar a TrainingGround desde Boot, equipar las seis armas y registrar ambos diagnósticos durante reposo, desplazamiento, disparo, recarga, cambio y contacto confirmado. Probar encuadre remoto, salida de audio en Windows, ejecución de la build e inspeccionar su inventario. La proyección requiere comprobar el escritorio extendido con un listener y salida 2. Las versiones de transporte siguen en 18, 19 y 20 según el perfil, ya que no cambian mapas, formato de red ni daño. La distribución sigue su flujo de permisos independiente.

## Archivos modificados

- Presentación y efectos en `Assets/_StrikeZone/Scripts/Combat/{AnimatedRig,ArenaPresentation,CombatWeaponMount,ShotEffects,WeaponAudio}.cs`. La vista de tarjetas está en `Scripts/UI/WeaponPreview.cs` y la lectura de volumen en `Scripts/Core/GameOptions.cs`.
- Herramientas y compilación en `Assets/_StrikeZone/Editor/{ExternalWeaponAssets,WeaponAudioDiagnostics,ProjectSetup,BlackSectorBuild}.cs` y `ProjectSettings/ProjectSettings.asset`.
- Pruebas en `Assets/_StrikeZone/Tests/EditMode/ExternalWeaponTests.cs` y `Tests/PlayMode/CombatTests.cs`.
- Seis clips nuevos con sus .meta bajo `Assets/ExternalAssets/FinalPolish/Resources/FinalPolish`. Incluyen `Pistol-Fallback.wav` y los cinco `Surface-*.ogg`. `Tools/ExternalIntegration/prepare.py` conserva los pasos reproducibles.
- Este informe, `BUILD_GUIDE.md`, `ASSET_LICENSES.md`, `TEST_REPORT.md` y `IMPLEMENTATION_STATUS.md`.
