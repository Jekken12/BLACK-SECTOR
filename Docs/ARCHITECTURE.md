# Arquitectura de BLACK SECTOR

```mermaid
flowchart LR
  UI[Interfaz BLACK SECTOR] --> Game[StrikeZoneGame]
  Game --> State[DuelFrame]
  Game --> Sim[DuelSimulation en el anfitrión]
  Game --> Transport[IMatchTransport]
  Transport --> LAN[UDP LAN]
  Transport --> Online[Photon Fusion]
  State --> FPS[ArenaPresentation]
  Game --> Local[ProfileStore]
```

**Boot** contiene la interfaz persistente. **Arena_Industrial** y **TrainingGround** cargan de forma asíncrona. El prefab detallado se toma de la integración interna en Unity o de los recursos preparados por la herramienta de build. Industrial Sector y entrenamiento comparten la base detallada. Industrial Sector conserva el ID competitivo 0. La clase, el arma y los impactos confirmados se comparten en la instantánea autoritativa de LAN y Fusion. Los blancos y la precisión de entrenamiento son locales.

Cada partida mantiene hasta ocho plazas de combate. La plaza 0 corresponde al anfitrión combatiente o al anfitrión espectador. Cada otro participante recibe una plaza propia que identifica sus entradas, estado, puntuación y avatar. Se libera una plaza en la sala tras una desconexión. Durante la partida se conserva su fila para resultados y se desactiva su motor. Los contadores de tiro, recarga, salto e interacción permiten consumir eventos una sola vez. El anfitrión controla salud, munición, posiciones, regla de armas, reapariciones y resultados.

UDP mantiene descubrimiento broadcast, conexión directa y sesiones sin accesos externos. Las instantáneas JSON se comprimen y se descartan por secuencia. Los estados críticos se repiten. El anfitrión espera confirmación de carga y de recepción de resultados para las transiciones correspondientes.

Photon usa `NetworkRunner`, `GameMode.Host`, `GameMode.Client`, `NetworkSceneManagerDefault` y un `INetworkInput` que recopila un `SimulationBehaviour`. Las instantáneas autorizadas se envían por el canal de datos fiable del SDK. La carga local de escenas depende de la fase de la instantánea. El ID del mapa se sincroniza en MatchRules. El controlador, los rigs y el combate son los mismos de LAN. Esta implementación no usa un prefab NetworkObject de jugador con RPC propios ni predicción de la posición del CharacterController. Se mantiene la interpolación visual de avatares. [Manual de Photon](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)

La cuenta se almacena como PBKDF2 con salt individual. BLACK SECTOR sigue usando el archivo de perfiles anterior si existe, para conservar una única copia operativa de cuentas y estadísticas. En Windows la inicialización intenta recuperar las preferencias `sz.*` de la clave anterior sin sobrescribir valores nuevos. Se agregaron contadores LAN y ONLINE para partidas registradas desde esta versión.

En Deathmatch gana quien llega al límite o lidera por bajas y muertes cuando vence el tiempo. Si hay empate y la muerte súbita está activa, los líderes empatados son finalistas durante 60 segundos. Gana el primer finalista que elimina a un rival. Si ninguno lo consigue, hay empate. El marcador ordena por bajas, muertes y plaza. El combate continúa con dos o más participantes después de una desconexión. Sin anfitrión termina la sesión.


## Ampliación de Exhibition Edition

```mermaid
flowchart LR
    UI[Interfaz Unity] --> Access[ExhibitionAuth]
    Access -->|Modo Independiente| Local[ProfileStore JSON]
    Access -->|HTTPS TCP 5050| API[ASP.NET Core]
    API --> DB[(SQLite Usuarios)]
    API --> Session[Sesión y rol en memoria]
    UI --> Game[StrikeZoneGame]
    Game --> Catalog[MapCatalog]
    Game --> Sim[DuelSimulation del anfitrión]
    Sim --> Frame[DuelFrame]
    Frame --> Transport[IMatchTransport]
    Transport --> LAN[UDP LAN]
    Transport --> Photon[Photon Fusion 2]
    Frame --> Observer[SpectatorDirector]
    Observer --> TV[Canvas pantalla 2]
```

La API mantiene cuentas y sesiones. Los clientes de combate intercambian alias, entradas y estado de partida. Unity guarda estadísticas por instalación y modo de identidad. El anfitrión simula la partida con DuelSimulation. En modalidad de exhibición, el slot 0 es espectador y el cupo de transporte admite hasta nueve. Las cámaras privilegiadas se crean únicamente para ese anfitrión. La autenticación central gestiona acceso al panel y los transportes reciben alias, de modo que una sala independiente puede operar con la API apagada.

El host selecciona un ID de mapa. El catálogo resuelve el ID a una escena local en cada PC. Carga y cuenta regresiva requieren confirmación de los clientes. Nueva ronda vuelve al lobby de la sesión después de entregar el resultado final. Menos de dos combatientes termina o cancela una ronda según su fase. Los empates se resuelven por eliminaciones y muertes y comparten posición si ambos valores coinciden.
