# BLACK SECTOR · Final Visual Polish v1.1.4

## Presentación en primera persona

Se revisaron el prefab de brazos, las tres armas originales, `WeaponHandle`, los pivotes de primera persona, las posiciones de hombros, muñecas y dedos, y los controladores de pistola, rifle y escopeta. Los tres controladores tienen desactivado el pase de IK. El ajuste nuevo se ejecuta tras la evaluación del Animator y resuelve los huesos de brazo, antebrazo y muñeca sobre el rig original. Las poses se aplican a M5K, R700 y cuchillo de primera persona. El rifle de asalto, la pistola y la escopeta siguen usando sus controladores y montajes originales.

| Arma | Montaje visual |
| --- | --- |
| M5K de CuiGames | Se conservan malla, materiales y animación mecánica importada. La empuñadura y el guardamanos se usan para colocar las muñecas. La pose de cámara lleva el cuerpo a la derecha y dirige el cañón hacia el centro. La izquierda sigue el guardamanos y se desplaza durante la recarga. |
| R700 de Stein Games | Tiene su propio encuadre y dos agarres separados, con el fusil más adelantado y la izquierda bajo el guardamanos. Se mantienen el zoom 2.65× y la máscara 2D existentes. Los recursos externos tienen un anclaje de mira y carecen de la pieza óptica autorizada. La óptica 3D queda pendiente. |
| Cuchillo | El montaje orienta la hoja hacia delante y coloca el tramo corto de la empuñadura en la mano derecha, con el índice cerrado. La izquierda queda vacía y separada. Usa entrada, respiración, balanceo al moverse, carrera, dos direcciones de corte, recuperación y guardado al cambiar de arma. |

Los perfiles están en `Resources/ViewWeapons/FirstPersonWeaponPoses.asset`. Las posiciones y Euler se expresan en espacio local de cámara (metros y grados). La escala se aplica sobre las longitudes normalizadas de 0,626 m, 0,909 m y 0,340 m, respectivamente.

| Perfil | Posición de reposo XYZ | Euler de reposo XYZ | Muñeca derecha XYZ | Muñeca izquierda XYZ |
| --- | --- | --- | --- | --- |
| M5K | (0.226, −0.191, 0.508) | (−4, −14, −6) | (0.052, −0.025, −0.145) | (0.018, 0.014, 0.090) |
| R700 | (0.236, −0.189, 0.565) | (−3, −13, −4) | (0.043, −0.024, −0.166) | (0.012, −0.017, 0.140) |
| Cuchillo | (0.247, −0.139, 0.438) | (−27, −40, 9) | (0.059, −0.095, 0.018) | (−0.245, −0.230, 0.442) |

Las muñecas de los fusiles se miden desde su montaje. Para el cuchillo, la derecha se mide desde el centro de la empuñadura y la izquierda desde la cámara. Los tres perfiles parten de escala visual 1. El M5K apunta desde (0.027, −0.116, 0.532) y el R700 desde (0.027, −0.109, 0.598). El cuchillo usa su pose de reposo para esa entrada. La proyección toma en cuenta el campo de visión y la relación de aspecto de la cámara. Las curvas visuales leen los eventos existentes de equipamiento, recarga y ataque.

## Equipamiento

| Clase | PNG proporcionado | Resolución sin reescalado al importar |
| --- | --- | --- |
| ASSAULT | `M4.png` | 501 × 202 |
| BREACHER | `escopeta.png` | 850 × 250 |
| GHOST | `MP5K.png` | 2100 × 976 |
| REAPER | `Sniper R700.png` | 2560 × 711 |

`Resources/Loadouts/CardArt.asset` referencia directamente los cuatro Texture2D originales en `Assets/_StrikeZone/Art/UI`. IMGUI dibuja con alfa, sin tinte, con filtrado bilineal y con la relación de aspecto de cada recorte UV. El recorte conserva toda la zona con alfa distinto de cero y añade hasta dos píxeles de margen. Las tarjetas mantienen la selección verde, las cuatro clases y el texto de equipamiento, también durante la reaparición. Las referencias serializadas de Resources permiten empaquetar los PNG como dependencias directas y la auditoría del build comprueba sus rutas.

Los cuatro PNG y `MenuBackground.png` coinciden por SHA-256 con el respaldo. Los únicos cambios de importación son los .meta de los cuatro PNG nuevos. Se mantuvieron sus GUID. La procedencia y los derechos de redistribución de cada imagen están pendientes de verificar. [Inventario de licencias](ASSET_LICENSES.md)

## Calibración y Setup Project

En Unity Hub autorizado, abre **Tools → Strike Zone → Weapon Visual Calibration**. Selecciona un arma y revisa el encuadre con el control de FOV y la vista URP. La línea de tiempo permite congelar o reproducir reposo, equipamiento, marcha, carrera, ataque, recarga, apuntado o guardado. El ajuste general de hombros se expresa como altura y profundidad. El ajuste adicional del hombro izquierdo usa los tres ejes de la cámara. Pulsa **Guardar ajustes** para grabar el perfil que usa el juego.

Setup Project conserva los dos catálogos serializados y valida que se puedan cargar. Conserva los prefabs externos instalados y los brazos ya exportados. Tras guardar una calibración, conviene repetir Setup Project, cerrar y reabrir Unity y cotejar el valor guardado. La prueba en el editor sigue pendiente por el bloqueo de esta sesión.

## Respaldo e integridad

Respaldo previo a las modificaciones en [Backups/Visual114-20261207-091448](../Backups/Visual114-20261207-091448). Se copiaron 3098 archivos del proyecto. Las cachés, los builds, los logs y anteriores respaldos quedaron fuera de la copia.

Se verificaron **124 coincidencias SHA-256**, correspondientes a 61 archivos de audio, un mixer y 62 archivos de importación. El cotejo también confirmó los prefabs y escenas protegidos, los scripts de audio, las definiciones de armas y las fuentes de simulación, red, perfil y servidor. [SHA-256 inicial](../Backups/Visual114-20261207-091448/Audio-SHA256-before.txt) · [SHA-256 final](../Logs/Visual114-Audio-SHA256-after.txt) · [Inventario de cambios](../Logs/Visual114-Changes.log)

## Pruebas

| Comprobación | Resultado |
| --- | --- |
| Compilación estática de C# con Roslyn y referencias del proyecto | Correcta en runtime, editor, las dos suites de pruebas y fuentes con las opciones de jugador Windows. [Registro](../Logs/Visual114-Compile.log) |
| Cotejo de archivos y dependencias de los PNG | Correcto para hashes, referencias, dimensiones, alfa, encuadre UV y selección de las rutas originales. Se inspeccionó una composición de las cuatro imágenes fuera de Unity. [Composición de comprobación](../Logs/Visual114-PngCropCheck.png) |
| Alcance geométrico de ambas muñecas | 216 muestras calculadas por perfil con FOV de 55, 78 y 100 grados y tres relaciones de aspecto. Las distancias máximas fueron 0,549 m (M5K), 0,558 m (R700) y 0,555 m (cuchillo) frente a una cadena de 0,591 m. La comprobación es matemática. [Registro](../Logs/Visual114-RigReach.log) |
| Edit Mode | Pendiente. La prueba con gráficos salió antes de inicializar el proyecto. En modo sin gráficos el canal LicenseClient-Lenovo rechazó la conexión y agotó el plazo. Se añadieron casos para las cuatro referencias PNG, encuadre de reposo, posiciones de muñecas, cuchillo y recuperación. [Registro con gráficos](../Logs/Visual114-EditMode.log) · [Registro sin gráficos](../Logs/Visual114-HeadlessTests.log) |
| Play Mode y aceptación visual | Pendientes. LicenseClient-Lenovo agotó el plazo antes de entrar en Play Mode. La aceptación requiere ver agarres, hoja, clipping y movimientos durante el juego, además de abrir el menú y cambiar de clase. [Registro de Play Mode](../Logs/Visual114-PlayMode.log) |
| Setup Project, reapertura y jugador Windows x64 IL2CPP | Pendientes. El intento combinado quedó en la inicialización de LicenseClient-Lenovo. El ejecutable 1.1.4 y su inventario de empaquetado aún requieren un editor con licencia activa. [Registro de Setup y build](../Logs/Visual114-Setup-Windows.log) |

## Archivos de la actualización

- Rig y datos de poses en `Scripts/Combat/{AnimatedRig,ArenaPresentation,FirstPersonWeaponRig,FirstPersonWeaponPoses}.cs` y `Resources/ViewWeapons/`.
- Interfaz y referencias PNG en `Scripts/UI/{LoadoutScreen,StrikeZoneInterface,LoadoutCardArt}.cs`, `Resources/Loadouts/` y los cuatro `.png.meta` de `Art/UI/`.
- Calibración, comprobaciones de importación y empaquetado en `Editor/{WeaponVisualCalibration,LoadoutCardAssets,ProjectSetup,BlackSectorBuild}.cs`.
- Casos de regresión en `Tests/EditMode/ExternalWeaponTests.cs` y versión del jugador en `ProjectSettings/ProjectSettings.asset`.
- Este informe, `IMPLEMENTATION_STATUS.md`, `BUILD_GUIDE.md`, `TEST_REPORT.md` y `ASSET_LICENSES.md`. Las rutas de scripts, assets y pruebas son relativas a `Assets/_StrikeZone`.
