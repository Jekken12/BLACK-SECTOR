# BLACK SECTOR 1.2.3 · Exhibition Final

## Protección y línea base

El árbol estaba limpio en `5cbb09d`. Las ramas `feature/chaos-edition` y `feature/nuevas-mejoras` apuntaban al mismo commit. El trabajo pasó a `feature/nuevas-mejoras`. El respaldo `Backups/Exhibition123-20261208-234844` conserva Assets con sus GUID, los recursos internos locales, las configuraciones, el código, los documentos y el jugador v1.2.2 completo. `SHA256.txt` registra los hashes del ejecutable, el binario IL2CPP, el archivo de recursos y los ZIP conservados en su ubicación original.

Unity 6000.6.4f1 ejecutó 36 de 36 pruebas de Edit Mode y 30 de 31 de Play Mode. `OriginalModelsRemainInViewWhenEquippingAndAiming` falló en la comprobación de visibilidad al equipar la pistola, antes de apuntar. Los XML y registros están en `Logs/V123/Baseline-*`.

## Fase 1 · Controles

`DrawControls` recorría 13 asignaciones por parejas y pedía el índice 13 en la última fila. El registro de v1.2.2 muestra `IndexOutOfRangeException` en `DrawBinding` y `DrawControls`. El extracto está en `Logs/V123/Baseline-ControlsException.txt`. Cada fila utiliza los índices disponibles, incluida la asignación de Pausa. La configuración conserva las teclas predeterminadas, la validación de conflictos y el guardado de preferencias.

Edit Mode pasó 37 de 37, incluida la prueba de reasignación, conflicto, guardado y restauración. Play Mode pasó 30 de 31 y comprobó la ida y el regreso desde el menú principal y desde una pausa con la sala LAN abierta. El fallo de la pistola coincide con la línea base. Registros `Logs/V123/Phase1Verified-*`.

## Fase 2 · Identidad de los combatientes

El prefab interno `Opponent` y Adventure Character traen un conjunto de texturas para la ropa. Cada plaza aplica su color mediante `MaterialPropertyBlock` a los renderers del operador instanciado. La chaqueta usa una base neutra para que los colores se distingan bajo la iluminación industrial y conserva las texturas de superficie. El marcador y el espectador muestran el color junto con el alias y el número de plaza. La plaza 8 reutiliza el color de la plaza 0 porque solo se asigna a un combatiente en salas donde la plaza 0 aloja al espectador.

Edit Mode pasó 38 de 38. La nueva prueba verifica ocho colores distintos con y sin espectador, y el aislamiento entre renderers que comparten material. Play Mode pasó 30 de 31, con el fallo previo de la pistola. Registros `Logs/V123/Phase2Verified-*`.

## Fase 3 · Suministros

El botiquín interno reutiliza la malla y los materiales del modelo de Simple FPS. Las cajas de munición muestran cartuchos y el cliente dibuja ambos recursos según la máscara de disponibilidad existente. El aviso muestra la tecla de interacción configurada y comprueba distancia y obstáculos. Un cliente remoto solo recibe la reserva del arma equipada. Si el suministro corresponde al arma guardada, muestra «Intentar recoger» y el anfitrión valida la reserva exacta. Se conservan los 12 segundos, los valores de recuperación, el sonido y el protocolo.

Edit Mode pasó 38 de 38, con comprobaciones de disponibilidad y evento de recogida por UDP loopback y por recepción de instantáneas de Fusion. Play Mode pasó 32 de 33 e incluyó entrenamiento, obstáculo, dos solicitudes simultáneas y reaparición del suministro. El fallo de la pistola coincide con la línea base. Registros `Logs/V123/Phase3-*`.

## Fase 4 · Minimapa

El plano se genera una vez a partir de los límites y superficies transitables de la arena cargada. Industrial Sector y TrainingGround usan el mismo cálculo con sus posiciones reales. El HUD del combatiente muestra su posición, orientación y los recursos disponibles. El espectador y la proyección muestran los alias y colores de los combatientes. La opción «Mostrar minimapa» queda guardada en las preferencias.

Edit Mode pasó 38 de 38. Play Mode pasó 33 de 34 y verificó coordenadas, disponibilidad de datos de suministros y visibilidad restringida de combatientes. El fallo de la pistola coincide con la línea base. Registros `Logs/V123/Phase4-*`.

## Fase 5 · Vista dual

El anfitrión espectador comienza con los dos primeros combatientes por orden de plaza, ambos en primera persona. Cada mitad mantiene su propia selección y perspectiva durante la ronda. La reaparición actualiza la posición y el arma de la cámara correspondiente. Si un combatiente sale, la mitad busca otra plaza disponible. Una selección explícita permite apuntar ambas cámaras al mismo combatiente.

Los dos viewports comparten escena, avatares, simulación y efectos. Cada primera persona excluye del render su propio avatar y los brazos de la otra cámara. La vista derecha conserva sus datos y animaciones de arma. El AudioListener sigue la vista izquierda. El HUD de cada mitad muestra alias, plaza, perspectiva, salud, arma, munición, bajas y muertes. La proyección envía las dos mitades y sus rótulos a la salida 2. «Ver en ventana principal» devuelve allí el vídeo y libera la salida de proyección.

| Control | Acción |
| --- | --- |
| F1 | Vista dual |
| ← / → | Combatiente de la izquierda |
| ↑ / ↓ | Combatiente de la derecha |
| 1 / 2 | Alternar primera y tercera persona a izquierda o derecha |
| F3 / F4 / F5 | Cámara libre, cenital y automática |
| H | Mostrar u ocultar el HUD del espectador |
| Esc | Abrir el panel de la sala desde la arena |

En el panel de ambos modos de espectador también se puede cambiar el combatiente y la perspectiva de cada mitad. Si la proyección está activa, el panel sigue disponible en la ventana principal.

Edit Mode pasó 38 de 38 y Play Mode 34 de 35. La prueba de cámaras verificó las armas independientes, las máscaras, la salida de pantalla, un disparo por fuente, la muerte, la reaparición y la salida de un combatiente. Dos clientes UDP loopback comprobaron el invitado sin servidor de cuentas, el único AudioListener activo y una nueva ronda con Vista dual. El fallo de visibilidad al equipar la pistola coincide con la línea base. Registros `Logs/V123/Phase5VerifiedFinal-*`.

## Commits locales

| Fase | Commit |
| --- | --- |
| Controles | `fcbe58d` |
| Diferenciación de jugadores | `72aab06` |
| Suministros | `8dcb5ec` |
| Minimapa | `545a1c7` |
| Vista dual | `f3e8ba6` |

## Servidor de cuentas

Pasaron las 14 comprobaciones de almacenamiento y sesiones con WinSQLite. La integración HTTPS también pasó el registro, login, roles, invitados, concurrencia, límite, reinicio y revocación. Python 3.13 rechazó al principio el certificado de prueba por falta de identificador de autoridad. El segundo pase usó la CA de prueba de confianza con el modo de compatibilidad de OpenSSL. Registros `Logs/V123/StorageTests.log`, `ExhibitionApiDiagnostic.log` y `ExhibitionApiCompat.log`.

## Compilación interna para Windows

`Builds/Development/BlackSector-v1.2.3/BlackSector.exe` se generó en Unity 6000.6.4f1 con el método del menú **Tools → Strike Zone → Build Development Windows**. Ambos binarios tienen encabezados PE x64 y el jugador contiene los metadatos IL2CPP. El arranque inicializó Direct3D 11 y Boot. Los registros son `Logs/V123/V123-WindowsBuild.log` y `Logs/V123/V123-WindowsPlayer.log`.

El inventario incluye Boot, Arena_Industrial, TrainingGround, el wallpaper, el botiquín, el operador, los brazos y las armas originales. Los metadatos compilados contienen la paleta, los suministros, el minimapa y el director del espectador. El perfil de red interno sigue en protocolo 25 y Photon en Sudamérica. Las escenas, Factory, el wallpaper y la configuración local de Photon coinciden por hash con el respaldo. Los archivos de compilaciones anteriores, incluidos los ZIP y RAR protegidos, conservaron sus hashes.

El SHA-256 de `GameAssembly.dll` es `1809E350C453CCC2DB283525EB52570A6CDC5ECEEC2709E0C83D72BBC3EB6866`. El inventario y las sumas del jugador están en `Logs/V123/V123-DevelopmentAssets.txt` y `Logs/V123/V123-PlayerSHA256.csv`. La compilación usa recursos autorizados para desarrollo interno bajo los términos del ejemplo. Para exposición pública y distribución se requieren las licencias aplicables. [Licencias e inventario](ASSET_LICENSES.md)

## Photon Sudamérica

La prueba de dos peers en el mismo Editor creó la sala pública, la encontró por búsqueda y estableció la conexión directa. El cliente agotó el tiempo de espera antes de recibir la primera instantánea. El SDK señaló que el modo de múltiples peers del Editor requiere una escena en los argumentos de inicio. Registros `Logs/V123/CloudSA-PlayMode.log` y `CloudSA-PlayMode.xml`.

En tres procesos separados, la primera carga de Industrial Sector en frío produjo una pausa de unos 10,8 s en el despacho de red del anfitrión. Ambas conexiones directas agotaron su tiempo de espera. El reintento con la presentación preparada en el Editor pasó **3 de 3** pruebas. Un cliente encontró la sala pública y el otro entró por código. Ambos recibieron el estado de combate con los cinco suministros disponibles. El anfitrión invitado mostró dos combatientes distintos, dos viewports y un AudioListener activo. Registros `Logs/V123/CloudProcesses/Run-20261209-003755` y `Logs/V123/CloudProcesses/Run-20261209-004207`.

## Aceptación física pendiente

- Con un escritorio extendido y HDMI, comprobar la salida 2, ambas perspectivas, la legibilidad en televisión y el retorno a la ventana principal. En esta sesión Windows detectó una pantalla.
- En el jugador gráfico, comprobar los controles con teclado y ratón en las cuatro resoluciones y confirmar la apariencia al equipar la pistola.
- Repetir LAN y Online con copias del ejecutable en PCs separados, incluida la primera carga de la arena. Comprobar la vista administrativa con la cuenta real de exposición.
