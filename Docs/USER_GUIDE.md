# Guía de BLACK SECTOR

Abre Boot en Unity o ejecuta el jugador Windows cuando esté generado. Puedes omitir la presentación con cualquier tecla. Registra una cuenta local o inicia sesión con tu perfil existente. El menú principal admite ratón y flechas arriba y abajo con Enter.

- **JUGAR ONLINE** permite crear una sala pública o privada, buscar salas y unirte por código. Elige la misma región que el anfitrión.
- **JUGAR EN LAN** permite abrir una sala, descubrirla o conectarte por IPv4.
- **CAMPO DE ENTRENAMIENTO** funciona sin red y mantiene separada su precisión.
- **CONFIGURACIÓN** contiene brillo ambiental, exposición, sombras, Bloom y postprocesamiento. Activa **Reducir animaciones de interfaz** para desactivar los desplazamientos y pulsos del menú.

En la sala, todos pulsan **Listo**. El anfitrión puede empezar con dos participantes aunque queden plazas vacías. Durante el combate, mantén **Tab** para ver el marcador y usa **Esc** para abrir la pausa local. En resultados, todos los participantes que siguen conectados pueden aceptar la revancha. Si cae el anfitrión se pierde la sesión y se vuelve al menú.

Consulta [controles](CONTROLS.md), [LAN](LAN_SETUP.md) y [Photon](PHOTON_SETUP.md).


## Acceso y rondas de exhibición

**Exposición** se conecta a la URL HTTPS del organizador. Puedes crear una cuenta, iniciar sesión con una existente o entrar como invitado. Elige **Independiente** para jugar con cuentas de tu PC y para utilizar Photon desde casa. Si se pierde el servidor central, vuelve al selector de modo y elige explícitamente lo que necesitas.

**Industrial Sector** es el mapa de todas las partidas competitivas. El administrador de exhibición puede cambiar el preset entre rondas. El modo rápido dura tres minutos o termina al llegar a quince eliminaciones. Tab abre el marcador. Las estadísticas de práctica y de invitado se mantienen fuera de los perfiles competitivos persistentes.

## Equipamiento

| Clase | Principal | Secundaria |
| --- | --- | --- |
| ASSAULT | Rifle de asalto | Pistola |
| BREACHER | Escopeta | Pistola |

Entra en **Equipamiento** desde la sala, selecciona una tarjeta y pulsa **Listo**. Durante la espera de reaparición puedes elegir la clase de tu siguiente vida. La preferencia se guarda en este equipo. En entrenamiento abre **Esc → Equipamiento** y vuelve al juego para probar la clase seleccionada.

Usa **1** para el arma principal, **2** para la pistola y la rueda para alternar. Los efectos de sangre se activan desde **Configuración → Jugabilidad** y están desactivados en la configuración inicial.

La mira es verde y cambia a rojo al apuntar directamente a un adversario visible y vulnerable en el alcance del arma. La marca blanca de impacto aparece cuando el anfitrión confirma un acierto.

## Bot de TrainingGround

El bot estático se activa al entrar al campo si encuentra un punto seguro. Los blancos del escenario siguen disponibles. Abre Esc y usa el panel Bot de práctica para elegir Estático o Móvil, desactivarlo, restaurar su salud, reaparecerlo o reiniciar la precisión y los resultados de práctica. Activa Ataques de práctica para comprobar el daño recibido. Los ataques están desactivados al entrar. Usa el indicador de salud del bot para comprobar tus impactos y Configuración → Jugabilidad para habilitar las partículas de sangre.

Las partidas competitivas requieren que todos los equipos tengan la misma variante de v1.2.0. Las compilaciones anteriores usan otro protocolo.
