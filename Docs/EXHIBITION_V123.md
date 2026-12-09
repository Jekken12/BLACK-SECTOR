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

El anfitrión espectador comienza con los dos primeros combatientes por orden de plaza. Cada mitad mantiene su propia selección y perspectiva durante la ronda. La reaparición actualiza la posición y el arma de la cámara correspondiente. Si un combatiente sale, la mitad busca otra plaza disponible. Una selección explícita permite apuntar ambas cámaras al mismo combatiente.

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
