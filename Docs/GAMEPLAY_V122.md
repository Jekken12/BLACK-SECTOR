# BLACK SECTOR 1.2.2

## Protección y línea base

La rama de trabajo es `feature/nuevas-mejoras`. La documentación previa estaba confirmada en `4122af1`. `main`, `backup-multiplayer-stable` y `v1.2.1-stable` apuntaban a `bed010a`.

El respaldo `Backups/Gameplay122-20261208-202018` conserva scripts, pruebas, recursos de configuración, documentación, la compilación interna anterior y `BlackSector-MultiplayerFix.zip`. Se compararon por SHA-256 el ejecutable, `GameAssembly.dll` y el índice de recursos. Los tres coincidieron con los archivos del ZIP. El manifiesto del respaldo contiene también el hash del ZIP.

Unity 6000.6.4f1 ejecutó 35 pruebas de Edit Mode y 18 de Play Mode en la rama inicial. Pasaron las 35 de Edit Mode y 14 de Play Mode. Los cuatro fallos previos fueron `BootAndTrainingKeepOneActiveListener`, `OriginalModelsRemainInViewWhenEquippingAndAiming`, `PracticeBotUsesDamageOcclusionAndRespawnWithoutJoiningTheRanking` y `TrainingRetainsAmmoAcrossSwitchAndReloads`. Los XML y registros están en `Logs/V122/Baseline-*`.

## Volver a la edición estable

Ejecuta el jugador preservado en `Builds/Development/BlackSector-v1.2.0/BlackSector.exe` o extrae una copia del ZIP del respaldo. Usa la misma edición en todos los equipos de la sala. Para abrir el código estable sin mover la rama en desarrollo, crea un directorio de trabajo separado con:

```powershell
git worktree add --detach ..\BLACK-SECTOR-stable v1.2.1-stable
```
