# Jugar en LAN

Conecta los equipos al mismo router. Una red privada local sirve aunque el router carezca de acceso a Internet. Copia la misma carpeta generada con **Tools > Strike Zone > Build Development Windows** a los dos equipos. El Play Mode y la compilación interna con fábrica comparten el protocolo 22. Una compilación de geometría básica usa 21 y la distribución autorizada usa 23. [Diagnóstico de conectividad](CONNECTIVITY_WINDOWS.md)

1. En **JUGAR EN LAN**, crea una sala con capacidad de 2 a 8 y conserva **UDP 7777** o elige un puerto.
2. En el otro equipo, usa **BUSCAR PARTIDAS**. El descubrimiento utiliza **UDP 7778**.
3. Para conectar directamente, escribe la IPv4 del anfitrión y el puerto. Usa `ipconfig` y elige la IPv4 del Wi-Fi o Ethernet conectado al mismo router. Para dos procesos en el mismo equipo, usa `localhost`.
4. Marca **Listo** en todos los equipos. El anfitrión pulsa **Iniciar partida** con al menos dos participantes.
5. En una red de confianza con perfil Privado, permite en el anfitrión UDP entrante 7777 y 7778 para la ruta exacta del ejecutable, con alcance Subred local. Si cambiaste el puerto de juego, usa ese puerto junto con 7778. Mantén el firewall activo.

Si el broadcast se bloquea en una red de invitados, prueba la IP directa. Si tampoco funciona, revisa el aislamiento de clientes y los puertos. El arnés verificó las capacidades de 2 a 8 en sockets reales de localhost. Falta la prueba con dos equipos, juego renderizado y router sin Internet.


## Exhibición

La sala normal tiene hasta ocho conexiones de combate. La sala de exhibición conserva ese límite de combatientes y suma la conexión del administrador espectador. Prepara **TCP 5050** solo para la API central HTTPS, **UDP 7777** para el juego y **UDP 7778** para descubrimiento. Permite los puertos en el perfil Privado y limita su alcance a la subred local.

En el PC principal inicia sesión en Exposición como administrador y crea **Exhibición LAN**. En los clientes elige LAN y busca la sala o escribe la IPv4 privada y el puerto. Se necesitan al menos dos combatientes listos. Para probar el modo sin internet, desconecta la salida a internet manteniendo el router y sus clientes conectados. Las pruebas de esta fase se limitaron a UDP loopback.
