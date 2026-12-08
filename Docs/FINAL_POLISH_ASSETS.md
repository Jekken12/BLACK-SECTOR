# Modelos, animaciones y sonido de Final Polish

La importación vigente usa los archivos locales entregados por el usuario. Las rutas y el inventario actualizado están en [Integración local](EXTERNAL_ASSET_INTEGRATION.md). El resto de esta guía corresponde a la búsqueda previa.

La sesión de trabajo no pudo obtener los archivos binarios externos. Los endpoints HTTPS de GitHub raw, itch.io y OpenGameArt rechazaron la conexión directa. Las páginas de autor y los términos están verificados. La presentación existente sirve para probar el bot y los ajustes en el build de desarrollo mientras se completa la importación.

## Ruta principal para conservar el estilo de las manos

**Animated Hands with Weapons Pack** de **Maksim Bugrimov** es de pago. Desde Package Manager, My Assets, importa solo los sets **Tommy-gun**, **Sniper Rifle** o **Sniper Rifle 02** y **Knife**, junto con Mesh, texturas PBR, materiales, sonidos y clips exigidos por sus prefabs. La ficha publica la EULA estándar y Unity 6000.1.11 como versión original del paquete. Usa una cuenta con licencia válida y revisa el alcance para el equipo. Mantén los originales en Assets/Hands_Weapons_Animations_Pack_Update y las adaptaciones en la carpeta local indicada abajo. [Ficha oficial de Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/animated-hands-with-weapons-pack-132915)

Para un subfusil de silueta táctica moderna, usa el M5K de la alternativa gratuita. El set Tommy-gun es la opción animada del paquete para una integración con el mismo estilo de brazos.

## Alternativas y muestras de audio

| Recurso | Autor y acceso | Archivos útiles y condiciones |
| --- | --- | --- |
| [M5K SMG](https://cuigames.itch.io/m5k-smg) | CuiGames, descarga gratuita con aportación opcional | M5K_SMG.zip, importa M5K_SMG.fbx, sus PNG de textures y LICENSE.txt como referencia. La versión GLB ofrece animaciones de arma. El autor permite incorporar el recurso a un juego compilado y prohíbe redistribuir los archivos fuente. |
| [Free Sniper Rifle M700 CC0](https://stein-indie.itch.io/m700) | Stein Games, descarga gratuita con aportación opcional | M700 Sniper Rifle Model - FBX.zip, importa el FBX, la mira y mapas del mismo set. CC0 permite fuente y compilado. Revisa el límite de texturas del proyecto antes de usar el archivo completo. |
| [Combat Knife](https://opengameart.org/content/combat-knife-0) | Aharabada, gratuito | Knife.zip con malla, color y normales de 4096 px. CC0. Conserva la atribución de procedencia de las texturas a Yughues. La ficha describe la creación en Cinema 4D. Si no se incluye un formato Unity, exporta una copia FBX u OBJ desde una herramienta compatible. |
| [The Free Firearm Sound Library](https://opengameart.org/node/21826) | Ben Jaszczak, Brian Nelson, Kevin Heras y Matthew Nanney, gratuito | Prepared SFX Library.7z y avisos. Escoge un disparo individual limpio y una variante de rifle de precisión, con recarga y final de cargador si están presentes. CC0. |
| [Silenced Submachine gun](https://freesound.org/people/Kodack/sounds/257364/) | Kodack, gratuito con acceso de Freesound | WAV 257364, publicado bajo CC0. La descarga exige iniciar sesión en Freesound. Usa un golpe individual para que el ritmo automático del juego gobierne la cadencia. |
| [Medieval Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) | Ben Jaszczak y Brian Nelson, gratuito | medieval_sfx_textures_1_of_2.7z y medieval_sfx_textures_2_of_2.7z. Importa Dagger Swing y Dagger Draw Fast para la hoja y el equipamiento. CC0. |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) | Kenney, gratuito | Archivo Impact Sounds y licencia. Usa un impacto breve de baja intensidad para el operador si reemplazas el clip interno. CC0. |

## Montaje local en Unity

1. Importa únicamente las mallas y mapas a Assets/ExternalAssets/FinalPolish/Source. Crea materiales URP/Lit. Usa sRGB para albedo y lineal para metálico y roughness. Registra las normales como Normal Map y convierte roughness a smoothness al asignarla al material. Para la exhibición, prueba 2K en modelos de primera persona y 1K–2K en tercera. Comparte texturas entre prefabs cuando empleen el mismo material.
2. En Assets/ExternalAssets/FinalPolish/Resources/FinalPolish crea Smg-View.prefab, Smg-World.prefab, Sniper-View.prefab, Sniper-World.prefab, Knife-View.prefab y Knife-World.prefab. El pivote de la raíz es el agarre y el eje +Z apunta hacia delante en el montaje del arma. Ajusta posición y escala en los hijos. Los .World contienen el arma sin brazos, en la pose que usa el operador. Sus mallas alimentan los iconos y vistas previas.
3. Si hay animaciones, añade CombatWeaponMount a la raíz. Asigna el Animator, muzzle y supportHand cuando existan. Activa includesFirstPersonArms únicamente si ese prefab incluye un rig FPS completo. En ese caso queda bajo el nodo de vista y se ocultan los brazos heredados. Para el modelo de arma con manos heredadas, déjalo desactivado. Las colisiones de los prefabs de presentación se deshabilitan en ejecución.
4. Conecta los clips a un Animator Controller sin root motion. Los triggers disponibles son Equip, Fire, Reload y Holster. Aim, Sprint y Alternate son booleanos y Move es un flotante de 0 a 1. Usa un estado base de reposo/marcha/carrera y transiciones cortas. Para el cuchillo asigna Get, Idle, Walk, Run, Attack, Attack2 y Hide del juego de animaciones. Coloca el contacto visual cerca de 0.10 s desde Fire. El anfitrión resuelve el contacto real después de esa espera. Las transiciones importadas aún requieren prueba visual.
5. Coloca los WAV en la misma carpeta Resources. Los nombres de arma son Pistol, Rifle, Shotgun, Smg, Sniper y Knife. Sufijos disponibles: -Fire, -FireAlt, -Reload, -Equip y -Empty. Usa Operator-Impact para reemplazar el impacto interno. Convierte a mono los disparos y los efectos que deben espacializarse. Selecciona un solo disparo por clip, con margen de pico en la preescucha. Conserva los originales fuera de Git cuando su licencia lo exija.
6. Ejecuta Validate Project. Identifica los modelos que siguen utilizando la presentación 1.1.0. Abre TrainingGround, activa el bot y prueba ambos kits principales, las tres ranuras de cada clase y la vista remota antes de empaquetar.

Los autores conservan las restricciones de sus recursos. La carpeta local FinalPolish permanece excluida de Git por defecto. Se puede aprobar una ruta separada para archivos CC0 concretos y sus avisos si el equipo decide compartirlos. El paquete de Unity y el SMG de CuiGames requieren distribución conforme a sus términos. [Términos de Unity Asset Store](https://unity.com/legal/as-terms) · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)
