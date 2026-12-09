# BLACK SECTOR 1.2.3 · Exhibition Final

## Protección y línea base

El árbol estaba limpio en `5cbb09d`. Las ramas `feature/chaos-edition` y `feature/nuevas-mejoras` apuntaban al mismo commit. El trabajo pasó a `feature/nuevas-mejoras`. El respaldo `Backups/Exhibition123-20261208-234844` conserva Assets con sus GUID, los recursos internos locales, las configuraciones, el código, los documentos y el jugador v1.2.2 completo. `SHA256.txt` registra los hashes del ejecutable, el binario IL2CPP, el archivo de recursos y los ZIP conservados en su ubicación original.

Unity 6000.6.4f1 ejecutó 36 de 36 pruebas de Edit Mode y 30 de 31 de Play Mode. `OriginalModelsRemainInViewWhenEquippingAndAiming` falló en la comprobación de la pistola, igual que en v1.2.2. Los XML y registros están en `Logs/V123/Baseline-*`.

## Fase 1 · Controles

`DrawControls` recorría 13 asignaciones por parejas y pedía el índice 13 en la última fila. El registro de v1.2.2 muestra `IndexOutOfRangeException` en `DrawBinding` y `DrawControls`. El extracto está en `Logs/V123/Baseline-ControlsException.txt`. Cada fila utiliza los índices disponibles, incluida la asignación de Pausa. La configuración conserva las teclas predeterminadas, la validación de conflictos y el guardado de preferencias.

Edit Mode pasó 37 de 37, incluida la prueba de reasignación, conflicto, guardado y restauración. Play Mode pasó 30 de 31 y comprobó la ida y el regreso desde el menú principal y desde una pausa con la sala LAN abierta. El fallo de la pistola coincide con la línea base. Registros `Logs/V123/Phase1Verified-*`.
