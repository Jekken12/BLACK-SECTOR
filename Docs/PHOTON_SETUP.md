# Jugar online con Photon

El App Id Fusion existente vive en `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`. **Validate Photon** comprueba el formato y la configuración del compilador de Fusion sin mostrar ni modificar el identificador. El paquete Simple FPS está importado como 2.1.2. El binario local de Fusion inspeccionado declara 2.1.4.0.

1. En Unity Hub, abre el proyecto con tu cuenta licenciada.
2. Ejecuta **Tools > Strike Zone > Setup Project** y **Validate Photon**. Abre Boot.
3. Inicia sesión con un perfil local y selecciona **JUGAR ONLINE**.
4. Crea una sala de 2 a 8 plazas. El anfitrión ya ocupa una plaza. Para amigos, publica el código de diez caracteres únicamente entre los participantes.
5. Los invitados eligen la misma región, buscan una sala pública o introducen el código. La región automática selecciona la mejor conexión de cada equipo. Elige una región explícita si el código no aparece.
6. Todos marcan **Listo**. El anfitrión inicia al haber dos o más participantes listos.

Las salas privadas se configuran como invisibles en el lobby público. El cliente se conecta a una sala existente. El identificador de versión aísla las geometrías de desarrollo y distribución. Photon solo recibe el nombre visible y los datos de juego. Si cae el anfitrión, la sesión se cierra y los clientes vuelven al menú. La migración de anfitrión está pendiente.

Estas instrucciones documentan el flujo implementado. La conexión real a Photon Cloud, la región y las capacidades de dos a ocho aún deben verificarse en Unity. [Matchmaking de Fusion](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)


## Exhibición y cuentas independientes

El App ID existente se conserva. Se comprobó que Fusion 2.1.4.0 tiene la API de capacidad utilizada. El anfitrión combatiente usa PlayerCount igual al cupo. El anfitrión espectador usa cupo más uno. Las credenciales de la API y sus tokens se mantienen fuera del transporte de Photon.

Para jugar desde dos hogares usa **Independiente**, inicia sesión local o usa un alias invitado. Crea una sala online y comparte el código. En el otro PC selecciona la misma región y versión del juego. El anfitrión de exhibición, en cambio, inicia sesión central con rol ADMIN para crear la sala. Las pruebas Cloud y los nueve participantes reales están pendientes.
