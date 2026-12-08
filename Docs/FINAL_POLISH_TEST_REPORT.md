# Pruebas de Final Polish 1.1.1

Los resultados posteriores de los recursos importados están en [Integración local](EXTERNAL_ASSET_INTEGRATION.md).

## Ejecutadas

| Comprobación | Resultado |
| --- | --- |
| C# con referencias de Unity | Runtime de editor, runtime Windows, herramientas y assemblies Edit Mode/Play Mode compilados por Roslyn. Registro en Logs/FinalPolish-UnitySourceCheck.log. |
| Perfiles, LAN, catálogos y separación de práctica | 27 casos correctos en el arnés externo, incluido UDP loopback, capacidad competitiva, plaza del espectador y rechazo de versiones. El arnés usa System.Text.Json y adaptadores para la API de Unity. Registro en Logs/FinalPolish-StandaloneTests.log. |
| Autenticación, usuarios y sesiones | 14 comprobaciones correctas en el ensamblado WinSQLite sobre una base sintética, con registro concurrente, autenticación, rol, invitado, expiración y revocación. Registro en Logs/FinalPolish-Storage.log. |
| Inventario estático | Las escenas Boot, Industrial Sector y TrainingGround, la Factory, el wallpaper, el WAV de menú y PhotonAppSettings coincidieron byte a byte con el respaldo. Se conservaron las referencias GUID originales de tiros, recargas y clips vacíos. |
| Exclusiones para GitHub | Git confirmó 13 exclusiones representativas y 7 rutas de código/arte admitidas en un repositorio temporal. El proyecto raíz se mantuvo sin repositorio nuevo. |
| Unity y build | La sesión por lotes se detuvo en la inicialización de licencia, con rechazos al canal LicenseClient-Lenovo. Setup Project, Validate Project, Validate Photon, Run Tests y Build Development Windows requieren la sesión autorizada. Registro en Logs/FinalPolish-Unity-IL2CPP.log. |

## Pruebas de Unity preparadas

Los tests Play Mode nuevos cubren activación del bot, aislamiento competitivo, daño, oclusión, movimiento, reaparición, reinicio de estadísticas, ataques opcionales y rechazo de aparición en una arena competitiva. El test del cuchillo comprueba que la salud permanece intacta al comenzar la animación y cambia al vencer la espera de contacto.

## Aceptación manual pendiente

| Área | Prueba pendiente | Dependencia |
| --- | --- | --- |
| Francotirador | Malla final, manos, clipping, equipamiento, recarga y salida de la mira al cambiar, morir y reaparecer | Importar y arrancar Unity |
| Subfusil | Malla final, texturas, manos, reposo, desplazamiento, recarga, retroceso e icono | Importar y arrancar Unity |
| Cuchillo | Hoja y manos visibles, equipamiento, marcha/carrera, dos cortes, recuperación, guardado y tiempo de contacto | Importar, calibrar clips y arrancar Unity |
| Cuatro kits | Tres ranuras por clase, vista previa del modelo real y cambios en primera y tercera persona | Unity e importación final |
| Audio original | Tiros de pistola/rifle/escopeta, mezcla y mandos de volumen | Unity con altavoces y auriculares |
| Audio adicional | Identidad del SMG y francotirador, corte de cuchillo, impacto y recarga | Importar clips y escuchar en Unity |
| Audio remoto | Atenuación, un disparo por evento y relación de niveles local/espacial | Dos clientes en Unity o build |
| Bot | Aparición, patrulla, alcance, oclusión, mira verde/roja, vida, hitmarker y estadísticas | Play Mode de TrainingGround |
| Eliminaciones | Sangre con la opción activada, reacción, caída, respawn, corte a corta distancia y ataques opcionales | Play Mode de TrainingGround |
| Cuenta y SQLite | Registro e inicio de sesión por HTTPS, acceso Exposición e Independiente y ausencia de registros del bot en la BD activa | Unity y servicio de prueba |
| LAN y Photon | Clase y arma remota, cuchillo, sesión, versión y reconexión entre equipos | Clientes de la misma variante 1.1.1 |
| Partida de exhibición | Industrial Sector, clasificación, Kill Feed, podio, administración, nueva ronda, espectador y pantalla externa | Dos equipos y escritorio extendido |
| Rendimiento | Materiales, draw calls, memoria de texturas, audio y FPS bajo carga | Importación y Profiler en Windows |

Las capturas comparativas y la escucha en motor permanecen pendientes.
