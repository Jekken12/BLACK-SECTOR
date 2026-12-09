# Historial de pruebas

## Gameplay & Exhibition 1.2.2

Edit Mode pasó 36 de 36 y Play Mode pasó 30 de 31. El fallo de visibilidad de la pistola se reproduce en la línea base. La integración LAN con dos clientes locales comprobó el espectador independiente sin servidor de cuentas y el comienzo de otra ronda. La medición de instantáneas obsoletas pasó de 287,502 ms a 0,107 ms para 1.024 recepciones sintéticas. Se compiló y auditó el jugador interno Windows x64 IL2CPP. [Resultados por fase y aceptación pendiente](GAMEPLAY_V122.md)

## Conectividad del ejecutable en Windows

Unity Edit Mode y el arnés UDP local superaron 29 casos cada uno. Unity generó y arrancó el jugador interno Windows x64 IL2CPP. El flujo genérico rechazó la compilación sin el recurso de perfil de red. Se confirmó `sa` con el servidor de nombres y se llegó al servidor maestro de esa región. [Alcance, resultados y pruebas pendientes](CONNECTIVITY_WINDOWS.md)

## Stable Exhibition Edition 1.2.0

27 casos del arnés externo correctos, compilación de fuentes y cotejo de referencias completados. Las pruebas audiovisuales y el jugador Windows quedan pendientes. [Resultados y validación](STABLE_EXHIBITION_V120.md)

## Final Weapon Quality & Audio Recovery 1.1.6

Cotejo del registro anterior de Setup, verificación de referencia de los clips, señal, proyección geométrica y compilación estática completados. Unity en batch queda pendiente por LicenseClient-Lenovo. [Resultados e instrucciones](WEAPON_QUALITY_V116.md)

## Grip & IK Correction 1.1.5

Se verificaron las fuentes C#, el alcance geométrico, la orientación de las muñecas y el SHA-256 de los recursos de audio. La aprobación de clipping, manos y transiciones requiere ejecutar las pruebas visuales en Unity. [Informe v1.1.5](GRIP_IK_V115.md)

## Final Visual Polish 1.1.4

Compilación estática, cotejo SHA-256 y comprobaciones de los PNG completadas. Unity Edit Mode, Play Mode, Setup Project y el inventario del ejecutable siguen pendientes a causa del bloqueo de licencias. [Resultados y registros v1.1.4](FINAL_VISUAL_POLISH_V114.md)

La fase de recuperación se registra en [Correcciones y pruebas de v1.1.3](RECOVERY_PATCH_V113.md). El informe de la fase anterior queda en [Pruebas de Final Polish 1.1.1](FINAL_POLISH_TEST_REPORT.md).

# Pruebas de Final Combat Update

| Nivel | Resultado | Registro |
| --- | --- | --- |
| Análisis estático y compilación de fuentes C# | Runtime de editor, runtime Windows, herramientas del editor y assemblies Edit Mode y Play Mode compilados por Roslyn con referencias de Unity | `Logs/FinalCombat-UnitySourceCheck.log` |
| Inventario, hashes, mallas y rectángulos de feed | Comprobaciones correctas a 720p, 1080p, 1440p, 2160p y 3440×1440. La comprobación de rectángulos es matemática. | `Logs/FinalCombat-StaticChecks.log` |
| Arnés externo | 26 casos correctos, cero fallos. Incluye UDP loopback, sala de exhibición, rechazo de versiones incompatibles, perfiles y las reglas nuevas de catálogo y alias. Serializa con System.Text.Json en el arnés. | `Logs/FinalCombat-StandaloneTests.log` |
| WinSQLite y sesiones | 14 comprobaciones correctas con el ensamblado de pruebas existente y una base temporal | `Logs/FinalCombat-ServerStorage.log` |
| Herramientas de Unity y compilación IL2CPP | Bloqueadas en la inicialización de licencia. No hay resultado de Setup Project, Validate Project, Validate Photon, Test Runner ni del Player Windows para esta fase. | `Logs/FinalCombat-WindowsIL2CPP-Headless.log` |

Las pruebas Play Mode añadidas cubren la colocación sin motor para el espectador, blancos ocluidos y caídos, munición, cooldown del cuchillo, clase al respawn y equipamientos de entrenamiento. Queda pendiente ejecutarlas en Unity. La [lista de aceptación de la fase](FINAL_COMBAT_UPDATE.md#verificación) distingue la verificación gráfica, la red Photon real y el trabajo de exhibición.

# Historial de pruebas de Exhibition Edition

## Ejecutadas

| Verificación | Resultado | Evidencia |
| --- | --- | --- |
| Integración de almacenamiento y sesiones con .NET 10 y WinSQLite | 14 comprobaciones correctas | `Logs/Exhibition/StorageTests.log` |
| CLI del servidor publicado | Creación de ADMIN, certificado, migración sintética y segunda importación idempotente correctas | `Logs/Exhibition/ApiIntegration.log` |
| Certificado X.509 generado por la CLI | Cadena, uso TLS de servidor y SAN IPv4 verificados con OpenSSL | `Logs/Exhibition/CertificateCheck.log` |
| Integración HTTP sobre HTTPS | Bloqueada en arranque | ImportPfx 0x80070002 en la sesión restringida. Rutas, certificados en cliente y registro remoto quedan por comprobar |
| UDP loopback con el código de producción | 23 casos correctos, cero fallos | `Logs/Exhibition/LanTests.log` |
| Compilación estática de Unity con Roslyn | Runtime, configuración Windows, Editor y fuentes de pruebas compiladas | `Logs/Exhibition/UnitySourceCheck.log` |
| Unity batch | Se inició el Editor. La licencia rechazó repetidamente el canal y no se inició una sesión válida para probar el juego | `Logs/Exhibition/UnityBatch.log` |
| Integridad de recursos protegidos | Cinco coincidencias SHA-256 | Comparación directa con respaldo de esta fase |
| Publicación del servidor | Windows x64 dependiente del runtime | `Builds/Exhibition/Server`, `Logs/Exhibition/ServerPublish.log` |
| Publicación autocontenida | No disponible con los paquetes locales | `Logs/Exhibition/SelfContained.log` |

El arnés UDP ejecutó puertos reales en 127.0.0.1 y sustituyó JsonUtility por System.Text.Json. Cubrió salas de capacidad de 2 a 8, 2 y 8 combatientes más espectador, rechazo por capacidad, versión, descubrimiento, prueba de desconexión y conservación del identificador de mapa. También ejecutó reglas de clasificación compartida, feed limitado, persistencia de perfiles y separación de estadísticas central e invitada. Ningún resultado de localhost certifica el combate entre computadoras.

Las 19 pruebas anteriores de entrenamiento fueron confirmadas por el usuario para su versión anterior. En la versión actual quedan pendientes de repetir con **Tools → Strike Zone → Run Tests** desde Unity Hub.

## Pendientes

- HTTPS en sesión Windows normal, registro remoto y uso de DB Browser durante las escrituras.
- Unity Play Mode, física, colisiones, animaciones, shaders, audio y carga de los tres mapas.
- LAN real entre PCs sin internet y captura de Photon Cloud en región común.
- Nueve instancias con combate real y rondas consecutivas con cambios de mapa.
- Cuatro perspectivas de espectador, seguimiento, TV/HDMI y continuidad sin foco.
- Build y ejecución del juego Windows, capturas y mediciones de FPS.

La prueba de almacenamiento usa datos sintéticos en `Logs/Exhibition/Storage`. No se probaron credenciales reales.
