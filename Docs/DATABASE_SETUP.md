# Servidor de cuentas y DB Browser

Requisitos del servidor publicado. Windows x64 y [ASP.NET Core Runtime 10 x64](https://dotnet.microsoft.com/download/dotnet/10.0). Los clientes del juego no necesitan .NET para usar la API. Ejecuta el servidor con tu sesión de Windows abierta. Reserva su IPv4 en el router para conservar la misma dirección durante la exposición.

Desde la carpeta que contiene BlackSector.Server.exe, sustituye la IP de ejemplo por la que muestra ipconfig en el PC principal.

```powershell
$serverAddress = '192.168.1.50'
$certificateDir = Join-Path $env:LOCALAPPDATA 'BlackSector\Exhibition\TLS'
.\BlackSector.Server.exe certificate --host $serverAddress --out $certificateDir
.\BlackSector.Server.exe admin-create --user operador --alias "Operador"
.\Server.ps1 -Address $serverAddress -Certificate (Join-Path $certificateDir 'BlackSector-server.pfx')
```

Establece una contraseña al crear el PFX. El comando de administrador pide su propia contraseña dos veces sin mostrarla en la terminal. Server.ps1 solicita la del PFX para iniciar la API. Si la directiva de PowerShell exige firmas, usa este bloque en la consola sin modificar la directiva.

```powershell
$secret = Read-Host 'Contraseña del PFX' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $env:BLACKSECTOR_CERT_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    .\BlackSector.Server.exe --BlackSector:Listen $serverAddress --BlackSector:Certificate (Join-Path $certificateDir 'BlackSector-server.pfx')
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    $secret.Dispose()
    Remove-Item Env:BLACKSECTOR_CERT_PASSWORD -ErrorAction SilentlyContinue
}
```

La escucha se configura en una IPv4 privada o en 127.0.0.1. HTTPS usa TCP 5050 por defecto. Permite ese puerto solo en el perfil Privado del administrador y limita el alcance a la subred de la exposición. El juego LAN utiliza UDP 7777 y UDP 7778 para descubrimiento. En cada PC, incluido el principal, compara el SHA-256 publicado por la herramienta con Get-FileHash del **BlackSector-CA.cer** recibido de forma directa. Abre el .cer, elige **Instalar certificado**, **Usuario actual**, **Entidades de certificación raíz de confianza**. Distribuye solo el certificado público. Retira esa CA de confianza al terminar el evento. La URL usada en el juego debe coincidir con la IP del certificado.

Para comprobar el servicio desde otra consola o PC que confíe en la CA.

```powershell
Invoke-RestMethod "https://${serverAddress}:5050/api/health"
.\BlackSector.Server.exe database-path
```

Estado esperado, ambos campos devuelven ok. Detén el servidor con Ctrl+C. Evita propagar por mensajería la clave PFX, los tokens o la base real. Si la IP cambia, crea la pareja de certificados en otra carpeta y actualiza la confianza de los clientes.

## Ubicación y consulta

La ruta predeterminada es `%LOCALAPPDATA%\BlackSector\Exhibition\BlackSector.db`. El comando database-path la muestra. Si cambias la ubicación con `--BlackSector:Database RUTA`, pasa el mismo archivo con `--db RUTA` a los comandos locales.

1. Instala [DB Browser for SQLite para Windows x64](https://sqlitebrowser.org/dl/).
2. Selecciona **Abrir base de datos de solo lectura** y abre la ruta anterior en el PC principal.
3. En **Examinar datos**, selecciona **VistaUsuariosExposicion**. Para actualizar, vuelve a seleccionar la vista o ejecuta de nuevo la consulta.
4. Mantén **Usuarios** para inspección local privada. La vista segura es la que debe mostrarse a visitantes.

```sql
SELECT Id, Usuario, Alias, Rol, FechaRegistro, UltimoAcceso
FROM VistaUsuariosExposicion
ORDER BY FechaRegistro DESC;
```

WAL permite que DB Browser lea mientras la API escribe. Conserva `BlackSector.db-wal` y `BlackSector.db-shm` junto al archivo mientras esté abierto. Para respaldar una base activa usa VACUUM INTO con un archivo nuevo, o detén el servicio antes de copiarla.

## Migración explícita

Cierra el juego antes de copiar o migrar perfiles. Busca profiles-v1.json debajo de `%USERPROFILE%\AppData\LocalLow\StrikeZone`, en BLACK SECTOR o en la carpeta de nombre legado que devuelva el código de LegacyData. Ejecuta:

```powershell
.\BlackSector.Server.exe migrate --source 'RUTA-ABSOLUTA\profiles-v1.json'
.\BlackSector.Server.exe admin-promote --user operador
```

Usa admin-promote solo para elevar una cuenta existente desde el propio PC administrador. El comando confirma la operación localmente. La migración conserva el original y guarda copias privadas en MigrationBackups al lado de la base. Los nombres que ya existen quedan sin cambios. Las cuentas de otro equipo requieren que su propietario copie explícitamente su JSON al PC administrador por un medio privado. La migración incluye cuentas compatibles, mientras las estadísticas y preferencias siguen locales.
