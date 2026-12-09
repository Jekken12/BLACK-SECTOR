# Licencias y procedencia de BLACK SECTOR

| Recurso | Uso | Estado |
| --- | --- | --- |
| `Assets/_StrikeZone/Art/UI/MenuBackground.png` | Wallpaper de desarrollo | Proporcionado por el usuario. El PNG 3840 × 2160 se conservó por hash. Metadatos sin declaración de derechos verificable. |
| `Assets/ExternalAssets/BlackSector/MenuBackground.png` | Fondo alternativo para distribución | Imagen original generada para este proyecto con la herramienta integrada imagegen. Sin cargar el wallpaper del usuario como entrada. 1672 × 941. |
| Factory, contenedores, decoración, materiales y sondas | Desarrollo interno | Escena de Simple FPS. Los autores de los assets figuran en los términos del ejemplo. |
| Operador, brazos, armas y clips de animación | Desarrollo interno | Adventure Character, Animated Hands with Weapons Pack y paquetes de MoCap Online. Permisos independientes pendientes. |
| Botiquín de Exhibition Final | Desarrollo interno | Malla y materiales de Factory Interior usados por el botiquín de Simple FPS. La presentación original de Strike Zone controla el estado del recurso. |
| Sonidos, impactos y efectos | Desarrollo interno | Colección del ejemplo y mezcla de audio del proyecto. Los efectos y sonidos de terceros conservan sus restricciones. |
| Barlow Bold | Tipografía de desarrollo | Fuente de Jeremy Tribby bajo OFL 1.1 según Photon. La herramienta evita copiarla al build de distribución si falta el aviso Barlow-OFL.txt. |

Photon indica que los modelos, animaciones, efectos y sonidos de `Assets/3rdParty` requieren autorización de sus titulares para usos ajenos al desarrollo interno. **Build Distribution Windows** exige un conjunto separado con revalidación y audita su contenido. El App Id Fusion identifica la aplicación online. [Licencia del ejemplo y autores](https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/overview)

### Recursos externos evaluados

- **Concrete 047 A, 1K JPG** de ambientCG para suelos PBR. CC0. [Recurso](https://ambientcg.com/view?id=Concrete047A)
- **Metal Plate 02** de Rob Tuytel para chapa. CC0. [Recurso](https://polyhaven.com/a/metal_plate_02)
- **Impact Sounds** de Kenney para pasos e impactos. CC0. [Recurso](https://kenney.nl/assets/impact-sounds)
- **Universal Animation Library** de Quaternius para retargeting. CC0. [Recurso](https://quaternius.com/packs/universalanimationlibrary.html)
- **Factory ambiance**, archivo Factory.ogg de yd. CC0. [Recurso](https://lpc.opengameart.org/content/factory-ambiance)

Para una licencia individual de la fábrica y de los brazos de esta dirección artística, se localizaron los paquetes del autor en el Asset Store. Comprueba los términos y los materiales que cubre cada compra antes de decidir. [Factory/Warehouse Interior Modular Pack](https://assetstore.unity.com/packages/3d/environments/industrial/factory-warehouse-interior-modular-pack-224512) · [Animated Hands with Weapons Pack](https://assetstore.unity.com/packages/3d/characters/animated-hands-with-weapons-pack-132915)

Estos paquetes son candidatos. La fase no incorporó sus archivos. Sigue pendiente un conjunto visual completo autorizado que mantenga el estilo semirrealista para la fábrica, armas y brazos.

### Prompt del fondo alternativo

> Use case: stylized-concept. Create an original full-bleed 16:9 PC FPS menu wallpaper at widescreen resolution. A gritty industrial warehouse with dark charcoal steel, fog and soft diagonal white shafts of light on the far right. One fictional masked operator in realistic unbranded monochrome protective gear on the right, around 75% of frame, fully readable around key silhouette for widescreen cropping. The left 47% remains very dark with minimal texture and spacious negative space for game typography, while the scene remains continuous edge to edge. Moody monochrome cinematography, strong controlled rim light and subtle film grain. No text, UI, logos, watermarks, orange or green lighting, real uniform insignia, game IP, or heavy effects. Deliver a wallpaper art asset only.

El PNG alternativo es un asset artístico. Las capturas reales del juego quedan pendientes de ejecución en Unity.


## Recursos de Exhibition Edition

Los cuatro WAV de `Assets/_StrikeZone/Resources/Exhibition`, la máscara de partículas calculada y las texturas y mallas nuevas de ExhibitionLevels son originales de esta fase. Su procedencia está en el código del proyecto. No se incorporaron descargas de terceros a los dos mapas nuevos. Ambos siguen utilizando la presentación de operadores y armas del conjunto visual elegido para la compilación.

Se evaluaron **Concrete 034**, de ambientCG, y **Forest Floor**, de eye-candy.xyz vía Poly Haven. Ambos recursos se ofrecen bajo CC0. Los endpoints de descarga no fueron accesibles desde el entorno. Si se decide incorporarlos, los paquetes de 1K incluyen mapas PBR y se pueden organizar en Assets/ExternalAssets. [Concrete 034](https://ambientcg.com/view?id=Concrete034) · [Forest Floor](https://polyhaven.com/a/forest_floor)

La revisión de derechos de Factory, personajes, armas, animaciones, clips y wallpaper original anterior sigue vigente. Para una exhibición ante público revisa la cobertura de las licencias aplicables al evento. Para distribuir copias utiliza el flujo **Build Distribution Windows** y la auditoría de assets. El servidor es un proyecto separado de Unity y el ZIP de servidor no contiene recursos de Photon, arte, DB ni certificados privados.

## Final Combat Update

- Se incorporaron tres modelos OBJ originales de BLACK SECTOR, sus texturas de metal y empuñadura, tres renders PNG de los modelos y cinco WAV originales para disparo, ataque y recarga. Se encuentran en `Assets/_StrikeZone/Resources/Combat`. La música original está en `Assets/_StrikeZone/Resources/Exhibition/FinalCombatMenu.wav`. Estos recursos se produjeron para este proyecto sin reutilizar modelos, texturas ni pistas externas.
- El rifle heredado usa la malla `Hands_Rifle_03_Mesh.FBX` de `Hands_Automatic_rifle03`. Se muestra como **Rifle de asalto**. La pistola, escopeta, Factory, operador, brazos, animaciones retargeteadas y sonido de impacto proceden de la integración interna y mantienen los términos indicados arriba. Las copias de exhibición siguen requiriendo revisar la cobertura de esos recursos.
- Se comprobó el paquete **Animated Hands with Weapons Pack**. Incluye sets de Tommy-gun, Sniper Rifle, Sniper Rifle 02 y Knife con manos y animaciones. Se puede importar desde **Package Manager → My Assets** con una licencia válida y asignar prefabs de modelo con pivote de agarre en los campos `firstPersonModel` y `worldModel` de Smg, Sniper y Knife. Para controladores completos del pack se requiere ajustar el rig y volver a probar las transiciones. Esta fase usa los modelos originales locales. [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/animated-hands-with-weapons-pack-132915)
- También se evaluaron **Ultimate Guns Pack** de Quaternius y **Combat Knife** de Aharabada, ambos publicados como CC0. Los enlaces de descarga devolvieron un fallo de conexión en este entorno. Ninguno se importó. [Quaternius](https://quaternius.com/packs/ultimategun.html) · [Combat Knife](https://opengameart.org/content/combat-knife-0)

## Final Polish 1.1.1

El inventario de candidatos, autores, licencias y rutas de instalación está en [Modelos y sonido de Final Polish](FINAL_POLISH_ASSETS.md). Se conservaron las muestras originales locales de disparo. Se añadieron puntos de integración para los modelos externos y sus sonidos. La versión de desarrollo conserva las mallas anteriores donde no se hayan instalado esos recursos. La política de fuentes y equipos está en [Preparación para GitHub](GITHUB_PREPARATION.md).

## Integración definitiva local v1.1.1

| Recurso | Archivos integrados | Distribución |
| --- | --- | --- |
| M5K SMG de CuiGames, itch.io | FBX, PNG PBR adaptados y traslaciones exportadas de Fire, ADS_Fire y Reload del GLB | CuiGames Free Asset License incluida, permite uso y distribución dentro del juego compilado. Prohíbe compartir material fuente original o modificado. Se conserva el aviso en Notices/M5K-License.txt y la carpeta completa queda excluida de Git. |
| R700 de Stein Games, itch.io | SKM_SniperR700.fbx de la actualización, mapas T_SniperR700 y mapas T_Bullet del paquete FBX alternativo | Ambos archivos incluyen licencia CC0 1.0. Se permite distribuir el juego y los archivos. El aviso se conserva en Notices/R700-License.txt. |
| Combat Knife de Simon Lübeß (Aharabada), OpenGameArt | Knife.obj con pivote adaptado, Knife_Diffuse.png y Knife_Normal.png | El Readme permite proyectos comerciales y no comerciales y solicita crédito con el nombre Simon Lübeß. Texturas de Yughues. La ficha publicada indica CC0. Se conserva el aviso del archivo, se acredita a ambos y los originales permanecen en la instalación local. |
| The Free Firearm Sound Library de Ben Jaszczak, Brian Nelson, Kevin Heras y Matthew Nanney, OpenGameArt | G_31P.wav, G_20P.wav, W_29P.wav y W_24P.wav editados | CC0 1.0 según la publicación de la biblioteca. El archivo preparado aporta el CSV de procedencia de los clips. |
| Medieval Weapon Textures de Ben Jaszczak y Brian Nelson, OpenGameArt | Dagger Swing, Seax Swing y Dagger Draw Fast editados | CC0 1.0 según la publicación de la biblioteca. |
| Impact Sounds de Kenney | impactGeneric_light_003.ogg | CC0 1.0 según License.txt incluido. Se conserva en Notices/Kenney-License.txt. |
| Kodack, Freesound | Se inspeccionó 257364__kodack__silenced-submachine-gun.wav | La ficha indica CC0. El WAV no se incorporó. |

3D assets by CuiGames — https://cuigames.itch.io. Combat Knife by Simon Lübeß, textures by Yughues. El inventario de archivos usados y sus montajes está en [Integración local](EXTERNAL_ASSET_INTEGRATION.md). Los permisos del arte heredado de Simple FPS siguen sujetos a sus titulares.

## Corrección de audio v1.1.2

| Biblioteca | Selección incorporada | Permisos |
| --- | --- | --- |
| The Free Firearm Sound Library de Ben Jaszczak, Brian Nelson, Kevin Heras y Matthew Nanney | D_32P y D_24P (AR-15), K_22P y K_17P (Model 12), recortados y mezclados en cuatro WAV de juego. | CC0 1.0 conforme a la ficha de la biblioteca documentada en la fase anterior. El Prepared Master Sheet del archivo local identifica las tomas. |
| Medieval Weapon Textures de Ben Jaszczak y Brian Nelson | Seax Swing, Katana Swing y Seax Draw Fast, recortados en tres WAV de cuchillo. | CC0 1.0 conforme a la ficha de la biblioteca documentada en la fase anterior. |
| Impact Sounds de Kenney | Audio/impactPlate_light_002.ogg, importado como Knife-Hit.ogg para contacto confirmado. | CC0 1.0 según License.txt incluido. |

Los activos preparados permanecen bajo la exclusión local Assets/ExternalAssets/FinalPolish. Los prefabs y materiales derivados de M5K conservan la restricción de redistribución de CuiGames. [Preparación para GitHub](GITHUB_PREPARATION.md)

## Recuperación de audio v1.1.3

| Biblioteca | Selección incorporada | Permisos |
| --- | --- | --- |
| The Free Firearm Sound Library | Toma 1911 `A_42P.wav` editada como `Pistol-Fallback.wav`. | CC0 1.0 conforme al inventario de la biblioteca local. |
| Impact Sounds de Kenney | `impactMining_001`, `impactMetal_light_002`, `impactSoft_medium_001`, `impactWood_light_001` y `impactPlate_light_000` para superficies y casquillos. | CC0 1.0 según el aviso incluido. |

Los audios heredados continúan sujetos a las condiciones de sus recursos originales. El inventario de compilación y la aprobación del arte para distribución siguen siendo requisitos del flujo de distribución. [Informe de recuperación](RECOVERY_PATCH_V113.md)

## Final Visual Polish v1.1.4

| Archivo en `Assets/_StrikeZone/Art/UI` | Uso | Procedencia y licencia |
| --- | --- | --- |
| `M4.png` | ASSAULT | Recurso proporcionado por el usuario. Pendiente de verificar fuente, titular y permiso de redistribución. |
| `escopeta.png` | BREACHER | Recurso proporcionado por el usuario. Pendiente de verificar fuente, titular y permiso de redistribución. |
| `MP5K.png` | GHOST | Recurso proporcionado por el usuario. Pendiente de verificar fuente, titular y permiso de redistribución. |
| `Sniper R700.png` | REAPER | Recurso proporcionado por el usuario. Pendiente de verificar fuente, titular y permiso de redistribución. |

Verifica los cuatro permisos antes de distribuir el juego. Los modelos M5K, R700 y el cuchillo conservan sus avisos y condiciones de integración local. [Informe v1.1.4](FINAL_VISUAL_POLISH_V114.md)

## Final Weapon Quality & Audio Recovery v1.1.6

- The Free Firearm Sound Library, Ben Jaszczak, Brian Nelson, Kevin Heras y Matthew Nanney. Variante 1911 `A_34P.wav` en `Pistol-FireAlt.wav`. CC0 según la biblioteca documentada.
- Medieval Weapon Textures, Ben Jaszczak y Brian Nelson. `Crossbow Place Bolt`, `Dagger Draw Fast` y `Crossbow Lever Trigger` aportan tres clips de respaldo grabados para manejo. Se mantiene la atribución de la biblioteca CC0.
- Se conservan los avisos de M5K, R700 y Combat Knife, y los permisos pendientes de los cuatro PNG. [Selección y usos](WEAPON_QUALITY_V116.md)

## Stable Exhibition Edition v1.2.0

Los disparos y el manejo del arsenal original dependen de Animated Hands with Weapons Pack y Pro Sound Collection. Los assets de terceros del ejemplo requieren licencia de sus titulares para una casa abierta pública y para distribuir el ejecutable. La entrega de fuentes requiere revisar los derechos sobre los archivos editables. Conserva las licencias de Kenney para los impactos compartidos, los derechos de los dos PNG y del wallpaper, y verifica los modelos, animaciones y Factory antes de exposición o distribución. [Documentación oficial de Photon](https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/overview#third_party_assets) · [Inventario v1.2.0](STABLE_EXHIBITION_V120.md)
