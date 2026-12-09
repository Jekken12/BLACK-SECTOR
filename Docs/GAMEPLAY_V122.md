# BLACK SECTOR 1.2.2

## Protección y línea base

La rama de trabajo es `feature/nuevas-mejoras`. La documentación previa estaba confirmada en `4122af1`. `main`, `backup-multiplayer-stable` y `v1.2.1-stable` apuntaban a `bed010a`.

El respaldo `Backups/Gameplay122-20261208-202018` conserva scripts, pruebas, recursos de configuración, documentación, la compilación interna anterior y `BlackSector-MultiplayerFix.zip`. Se compararon por SHA-256 el ejecutable, `GameAssembly.dll` y el índice de recursos. Los tres coincidieron con los archivos del ZIP. El manifiesto del respaldo contiene también el hash del ZIP.

Unity 6000.6.4f1 ejecutó 35 pruebas de Edit Mode y 18 de Play Mode en la rama inicial. Pasaron las 35 de Edit Mode y 14 de Play Mode. Los cuatro fallos previos fueron `BootAndTrainingKeepOneActiveListener`, `OriginalModelsRemainInViewWhenEquippingAndAiming`, `PracticeBotUsesDamageOcclusionAndRespawnWithoutJoiningTheRanking` y `TrainingRetainsAmmoAcrossSwitchAndReloads`. Los XML y registros están en `Logs/V122/Baseline-*`.

## Fase 1 · Escape

ESC usa la navegación de la interfaz. Primero libera un campo de texto, cancela la captura de un control o cierra un cuadro de confirmación, según el contexto. En la arena abre o cierra la pausa. En una sala activa, abandonar requiere confirmación. La pausa deja que la simulación multijugador avance. El control de pausa configurable sigue disponible.

Edit Mode pasó 35 de 35. Play Mode pasó 16 de 19, incluida la nueva prueba de confirmación, volver y pausa con sala UDP abierta. El test de Boot pasó tras preparar el invitado que espera el flujo normal. Los otros tres fallos coincidieron con la línea base. El ejecutor por lotes de Windows no entregó las pulsaciones sintéticas del teclado al Game View. La prueba automatizada ejercita la acción que dispara ESC. Sigue pendiente pulsar la tecla en el jugador gráfico. Registros `Logs/V122/Phase1Verified-EditMode.xml` y `Logs/V122/Phase1Routing-PlayMode.xml`.

## Fase 2 · Daño autorizado por el anfitrión

La versión estable raycasteaba contra la cápsula del motor y deducía la cabeza por altura. Ahora el anfitrión comprueba el primer contacto con el escenario y con los volúmenes de cabeza, torso, brazos y piernas. Los volúmenes siguen los pies, el giro, el agachado, el salto y una aproximación de la postura animada. Cada perdigón aplica como máximo un impacto. Las confirmaciones de cabeza se replican como un contador y se muestran con un marcador rojo.

Cada ficha de arma expone los multiplicadores 2,00 / 1,00 / 0,75 / 0,65 y los parámetros de caída. El daño por proyectil se redondea al entero más próximo.

| Arma | Inicio–fin de caída | Daño de torso en el extremo | Daño cercano cabeza / torso / brazos / piernas |
| --- | --- | --- | --- |
| Pistola | 11–45 m | 14 | 50 / 25 / 19 / 16 |
| Rifle | 25–70 m | 13 | 40 / 20 / 15 / 13 |
| Escopeta | 4–27 m | 3 por perdigón | 24 / 12 / 9 / 8 por perdigón, hasta ocho |

La geometría básica usa protocolo 24, la interna 25 y la distribución 26. Fusion usa la versión de aplicación correspondiente y LAN rechaza la conexión incompatible. La prueba LAN serializó el evento de cabeza con `JsonUtility` de Unity y comprobó su recepción. Edit Mode pasó 35 de 35. Play Mode pasó 29 de 30 con las nuevas comprobaciones de zonas, distancia y perdigones y las regresiones de obstáculos, eliminación y reaparición. La prueba visual de la pistola conservó el fallo previo. Los registros están en `Logs/V122/Phase2-*`.

## Fase 3 · Espectador independiente

1. En la pantalla de acceso, elige **Independiente** y **Jugar como invitado**. Introduce un alias.
2. En el menú principal, elige **Crear partida como espectador** y selecciona **LAN** u **Online**.
3. Configura la sala. Comparte la IPv4 o el código. En Online, los clientes deben usar la misma región.
4. Cuando al menos dos combatientes estén listos, pulsa **Iniciar partida**. En la arena, ESC vuelve a los controles de tu sala. Allí puedes elegir vista, cambiar de jugador, finalizar o iniciar una nueva ronda.
5. Usa **Ver partida** para ver la arena en la ventana principal. Si Windows detecta una segunda pantalla, **Proyectar** activa la salida 2.

El invitado ocupa una plaza de transporte independiente y no interviene en el combate, el podio o la comprobación de listos. La sala de Exposición autenticada conserva su validación en el servidor. El invitado independiente solo puede administrar la sala que aloja.

Se comprobó que no había escucha local en el puerto 5050. La prueba usó una dirección HTTPS sin servicio, dos clientes UDP loopback y el flujo completo del anfitrión. Verificó admisión, inicio, cámara, cambio de combatiente, rechazo del acceso a cuentas y una segunda ronda. Edit Mode pasó 35 de 35. Play Mode pasó 30 de 31 con el fallo visual previo de la pistola. Registros `Logs/V122/Phase3-*`. Falta comprobar dos PCs y la salida 2 con un escritorio extendido.

## Volver a la edición estable

Ejecuta el jugador preservado en `Builds/Development/BlackSector-v1.2.0/BlackSector.exe` o extrae una copia del ZIP del respaldo. Usa la misma edición en todos los equipos de la sala. Para abrir el código estable sin mover la rama en desarrollo, crea un directorio de trabajo separado con:

```powershell
git worktree add --detach ..\BLACK-SECTOR-stable v1.2.1-stable
```
