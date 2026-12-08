# BLACK SECTOR v1.1.1 — Integración local de assets externos

Se hizo un respaldo en Backups/ExternalIntegration-20261207-001324. Se verificó el SHA-256 de los diez archivos fuente antes y después. Se mantuvieron las escenas, el bot, la autoridad de combate, el protocolo de red, el App ID, la música de menú y la configuración del proyecto. Los tres modelos procedurales de v1.1.0 y sus texturas quedan disponibles en el respaldo. El juego carga las presentaciones externas por Resources/FinalPolish.

## Inventario y selección

| Archivo encontrado | Extracción y decisión |
| --- | --- |
| M5K_SMG.zip | Se revisaron README, licencia, FBX, GLB y PNG. Se usa M5K_SMG.fbx. Del GLB se prepararon las translaciones de cerrojo y manija para Fire y ADS_Fire, y las de cerrojo, manija y cargador para Reload. El ritmo usa el disparo y el tiempo de recarga de v1.1.1. Se conservan los brazos existentes. |
| Sniper_R700_Free_CC0 update.zip | Se usa Assets/SKM_SniperR700.fbx con T_SniperR700_C, N, M, AO y R. Se eligió la actualización por los mapas separados y la facilidad de importación. Se excluyó el proyecto Unreal. |
| Sniper_R700_Free_CC0.zip | El FBX es idéntico byte a byte al de la actualización. Se revisó su versión con menos mapas separados y se dejó fuera del juego. |
| M700 Sniper Rifle Model - FBX.zip | SKM_M700_01.fbx es idéntico al FBX elegido. Se inspeccionó SKM_M700_02.fbx. Se utilizaron únicamente los mapas T_Bullet_C, N, M, AO y R como material de las piezas ya incluidas en el mismo rifle. |
| Knife.zip | Se revisaron FBX, OBJ, vistas del autor y Readme. Se usa Knife.obj, con la geometría, UV y normales existentes, alineada al agarre en metros del juego. Se usan Knife_Diffuse.png y Knife_Normal.png. Se conserva la animación del operador y el ajuste de extracción, reposo, marcha, corte y recuperación de v1.1.1. |
| Prepared SFX Library.7z | Se inspeccionó el listado y Prepared Master Sheet.csv. Se extrajeron candidatos de disparo individual y ráfaga. Se integraron G_31P.wav y G_20P.wav del set Carl Gustav M45, y W_29P.wav y W_24P.wav del set Tikka. |
| 257364__kodack__silenced-submachine-gun.wav | Se analizó el WAV. El M5K suministrado lleva el cañón a la vista sin silenciador, por eso se eligieron disparos de otra biblioteca. |
| medieval_sfx_textures_1_of_2.7z | Se inspeccionaron los clips y se extrajeron candidatos. Los efectos de armas largas y hojas mayores de este volumen quedaron fuera de la selección. |
| medieval_sfx_textures_2_of_2.7z | Dagger Swing y Seax Swing aportan el corte y una variante. Dagger Draw Fast aporta la extracción. |
| kenney_impact-sounds.zip | Se compararon las cinco variantes de impacto ligero y se usa impactGeneric_light_003.ogg. Es el impacto compartido de contactos válidos, incluido el cuchillo. |

El R700 incluye riel y anclaje de óptica. Los paquetes suministrados carecen de un visor 3D. El montaje tiene un punto OpticRail para instalarlo y conserva la ampliación, la máscara telescópica y la transición del juego.

## Prefabs, materiales y mezcla

Se guardaron **Smg-View, Smg-World, Sniper-View, Sniper-World, Knife-View y Knife-World** con CombatWeaponMount. Cada par comparte una sola malla fuente y ajusta su escala y sus referencias de mano y VFX por vista. Setup Project puede guardar la geometría como hijos visibles en el prefab. El runtime también la carga a partir de la fuente importada. Las vistas del selector y el feed se renderizan desde el prefab de mundo.

Los nueve materiales usan URP Lit. Las texturas se limitaron a 2048 px por lado y se usan mipmaps. Se conservaron albedo y normales. Para el M5K y R700, los mapas comparten metálico en R, oclusión en G y smoothness en A. El cuchillo conserva albedo y normal con los parámetros de metal y rugosidad del material. Se integraron 56 archivos activos de datos, aproximadamente 27,9 MB antes de importar en Unity.

Se prepararon siete WAV mono PCM a 48 kHz, con recorte de silencios y fundidos cortos. Los picos medidos están entre −8 y −3 dBFS. Se conserva la fuente dedicada y la ganancia de v1.1.1. Se mantuvieron los sonidos originales de pistola, rifle y escopeta, las recargas existentes y la música de menú. El impacto comparte la ruta confirmada de eventos, sin una segunda emisión por arma.

## Archivos modificados

- CombatWeaponArt.cs, CombatWeaponMount.cs y AnimatedRig.cs para montaje y animación.
- WeaponPreview.cs y KillFeedLayout.cs para el render de iconos.
- ProjectSetup.cs y ExternalWeaponAssets.cs para importación, preparación y validación.
- ExternalWeaponTests.cs para pruebas de los pares, geometría y materiales.
- Tools/ExternalIntegration/prepare.py y Resources/FinalPolish para importación reproducible.
- Guías de licencias, GitHub, pruebas y compilación. El .gitignore permanece idéntico.

## Pruebas y compilación

- **Estáticas:** coincidencia de los diez archivos originales, seis prefabs con referencias, mallas compartidas, nueve materiales URP, mapas presentes, tres secuencias mecánicas de M5K, picos de los WAV y exclusión de los recursos externos mediante Git. Registro en Logs/ExternalIntegration-StaticChecks.log.
- **Automatizadas fuera de Unity:** compilación Roslyn del runtime editor/Windows, herramientas y assemblies de pruebas. Pasaron 27 casos del arnés de reglas y UDP local con adaptadores fuera de Unity y 14 comprobaciones WinSQLite sobre un archivo sintético. Registros en Logs/ExternalIntegration-StandaloneTests.log y Logs/ExternalIntegration-Storage.log. Los tests de geometría y URP quedan en Edit Mode.
- **Pendientes en Unity:** carga observable de FBX y OBJ, materiales en URP, ajuste con las manos, animaciones, cambios de arma, miras, escucha y espacialización, bot y perfil de rendimiento. Las pruebas reales en LAN/Photon y con proyección requieren clientes. No se capturaron imágenes de la ejecución de Unity.
- **Build:** Unity vuelve a rechazar LicenseClient-Lenovo. El build Windows x64 IL2CPP no generó un ejecutable nuevo. Setup Project, Validate Project, Validate Photon, Run Tests y Build Development Windows siguen disponibles desde la sesión autorizada. [Guía de compilación](BUILD_GUIDE.md)

No se inicializó el repositorio raíz ni se hizo push. La carpeta de recursos externos, incluido el M5K y sus derivados, permanece excluida. [Licencias](ASSET_LICENSES.md) · [Preparación para GitHub](GITHUB_PREPARATION.md)
