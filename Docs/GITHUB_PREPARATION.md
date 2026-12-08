# Preparación para el repositorio privado

El archivo .gitignore conserva el código propio, las escenas de Strike Zone, los manifiestos de paquetes y sus metadatos. Excluye el SDK y los originales del ejemplo que se reinstalan, el App ID local, el wallpaper suministrado, el arte derivado de uso interno, las importaciones externas sin revisión y los archivos de compilación. También excluye SQLite, respaldos, certificados, configuraciones locales y secretos. Todavía queda por inicializar el repositorio raíz una vez aprobado su contenido.

## Reconstrucción por otro colaborador

1. Instala Unity 6000.6.4f1 con soporte Windows IL2CPP. Obtén la misma revisión del ejemplo Simple FPS y el SDK Fusion 2 desde su origen y conserva los .meta del paquete. Importa sus directorios base excluidos en una copia de trabajo. Conserva los archivos de Packages, ProjectSettings y Assets/_StrikeZone del repositorio si la importación ofrece sobrescribir ajustes compartidos. [Descargas de Simple FPS](https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/download)
2. Configura el App ID Fusion local con una cuenta autorizada. Obtén del propietario el wallpaper asignado al build interno y colócalo en Assets/_StrikeZone/Art/UI/MenuBackground.png con el .meta autorizado. Setup Project prepara el arte local derivado cuando tiene las dependencias.
3. En cada copia local, conserva el árbol comercial y de licencias fuera de Git. Ejecuta python Tools/ExternalIntegration/prepare.py D:/BLACK_SECTOR_ASSETS con las bibliotecas locales y abre Unity. Ejecuta Setup Project para preparar los seis prefabs. Confirma qué usuarios y qué usos cubre cada licencia. Los paquetes con límites sobre archivos fuente se instalan localmente, también cuando el repositorio es privado. [Guía de importación](FINAL_POLISH_ASSETS.md)
4. Revisa los archivos propuestos para el primer commit. Confirma que quedan fuera el App ID, SQLite, credenciales, licencias privadas, originales de paquetes y exportaciones temporales. Conserva los .meta de los archivos admitidos.
5. Para Releases, genera el jugador autorizado con la herramienta de distribución y revisa el inventario de licencias. El juego, el servidor y las guías se pueden publicar como adjuntos separados tras aprobarlos. Cada equipo configura su base y sus certificados localmente.

## Tamaño y Git LFS

El WAV de menú, de 5.12 MB, es el mayor asset propio medido en el inventario actual. Los paquetes opcionales de 113–115 MB se descargan fuera de Git y se importan de forma selectiva. Revisa FBX, BLEND, PSD y texturas de alta resolución autorizados al incorporarlos. Si el equipo decide versionar uno de gran tamaño, configura Git LFS para su ruta antes de añadirlo. GitHub advierte a partir de 50 MiB y bloquea archivos de más de 100 MiB en Git normal. [Límites de GitHub](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files)

Photon requiere autorización adicional para publicar los modelos, animaciones, efectos y sonidos de terceros de Simple FPS. Revisa las licencias individuales y la cobertura de los colaboradores. [Terceros en Simple FPS](https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/overview) · [Términos de Unity Asset Store](https://unity.com/legal/as-terms)

## Reconstruir la integración local

Tools/ExternalIntegration/prepare.py usa Python con NumPy, Pillow y SciPy, además de tar.exe de Windows. Necesita Modelos y Sonidos con los mismos ZIP, 7Z y nombres del directorio suministrado. Lee los originales y escribe únicamente la selección preparada en Assets/ExternalAssets/FinalPolish. Conserva los prefabs editados al lanzar otra vez el script. Desde Unity puedes ejecutar Prepare External Weapons para incorporar la geometría de importación a un prefab de montaje nuevo.

El árbol generado mide aproximadamente 27,9 MB. Ni el FBX original del M5K ni sus texturas adaptadas o datos de movimiento deben entrar en Git. La exclusión existente cubre el árbol completo. Si se decide compartir un subconjunto CC0, hay que moverlo a una ubicación revisada y mantener sus avisos. [Inventario y licencias concretas](EXTERNAL_ASSET_INTEGRATION.md)

## Actualización v1.1.2

El mismo comando de importación instala los disparos de rifle y escopeta y las tres señales del cuchillo. Al repetirlo, los prefabs editados se conservan. Las tres mezclas de cuchillo de v1.1.1 solamente se actualizan automáticamente si su hash coincide con el de la instalación anterior. Unity calibra los seis montajes con **Setup Project**. El M5K y sus derivados permanecen excluidos junto con todo el árbol externo. [Licencias](ASSET_LICENSES.md) · [Correcciones y pruebas](CRITICAL_FIX_V112.md)
