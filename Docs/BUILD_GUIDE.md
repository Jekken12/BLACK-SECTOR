# Compilación para Windows

## Juego

Usa Unity 6000.6.4f1 desde Unity Hub en la sesión autorizada. El módulo Windows Build Support está instalado en este equipo.

1. Abre este proyecto y espera a que Unity importe los recursos.
2. Usa **Tools → Strike Zone → Build Development Windows** para pruebas internas. El comando ejecuta la preparación de las escenas y recursos, valida Photon y compila Windows x64 con IL2CPP.
3. Abre `Builds/Development/BlackSector-v1.2.3/BlackSector.exe` y usa en ambos equipos una copia de esa misma compilación. Las ediciones anteriores se conservan en sus carpetas. [Exhibition Final 1.2.3](EXHIBITION_V123.md) · [Actualización 1.2.2 y restauración](GAMEPLAY_V122.md)
4. Si abriste Build Profiles, vuelve al comando de Strike Zone. La compilación de Boot necesita el recurso que prepara el comando y que determina el perfil de red.
5. Usa **Build Distribution Windows** cuando se complete la autorización de assets. Ruta esperada `Builds/Windows/BlackSector/BlackSector.exe`. Entrega la carpeta completa con UnityPlayer.dll, BlackSector_Data y los demás archivos.
6. Antes de compartir, prueba la compilación en otro PC y revisa el inventario de dependencias que se guarda en Logs.

La v1.2.0 requiere una sesión autorizada de Unity Hub. El inventario del jugador comprueba los dos PNG del selector y los clips asignados al catálogo de tres armas. Verifica los derechos antes de una exposición pública o distribución. [Validación v1.2.0](STABLE_EXHIBITION_V120.md) · [Diagnóstico de conectividad](CONNECTIVITY_WINDOWS.md)

## Servidor

```powershell
dotnet publish Server/BlackSector.Server/BlackSector.Server.csproj -c Release -r win-x64 --self-contained false -o Builds/Exhibition/Server
```

El servidor publicado requiere ASP.NET Core Runtime 10 x64. Se verificó que la caché local carece de runtimes para publicar autocontenido. Con los paquetes oficiales disponibles, repite con `--self-contained true`. No copies certificados privados, bases de datos, respaldos ni configuraciones locales a los ZIP. BlackSector_Server.zip contiene los binarios de la publicación y guías de preparación. El paquete de juego y el combinado quedan pendientes. Cuando el build de distribución autorizado produzca `Builds/Exhibition/BlackSector_Game.zip`, ejecuta `python Tools/Exhibition/package.py --combine` para preparar el ZIP de exposición.
