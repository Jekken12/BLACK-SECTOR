# Ensayo para la casa abierta

1. Levanta el servidor de cuentas con [HTTPS y SQLite](DATABASE_SETUP.md). Confirma /api/health en la PC principal y en un cliente.
2. Configura Windows en modo Extender y deja DB Browser visible solo en la pantalla administrativa.
3. Abre el juego en el PC principal y en dos PC de combate. Selecciona Exposición en cada uno e introduce la misma URL HTTPS.
4. Entra como administrador y crea una Exhibición LAN rápida. Registra un usuario y un invitado desde los otros equipos. Comprueba la cuenta registrada también desde otro cliente.
5. Une a los dos jugadores por UDP. Enciende la proyección y arranca una ronda. Cambia de cámara, abre DB Browser en la pantalla principal y confirma que el juego continúa.
6. Finaliza, comprueba el podio y prepara Nueva ronda. Cambia el preset y verifica una nueva ronda en Industrial Sector sin reiniciar la API. Ensaya sesión parcialmente llena, expulsión, pérdida del anfitrión y ocho combatientes más espectador.
7. Ensaya el modo Independiente con la API apagada. Prueba Photon separadamente, con el mismo código, región y versión de compilación.

Consulta el [estado de implementación](IMPLEMENTATION_STATUS.md) antes de la demostración. Para cuentas en directo usa VistaUsuariosExposicion. Reserva Industrial Sector como primer mapa del ensayo.
