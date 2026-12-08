# Esquema de cuentas

`Usuarios` contiene Id, Usuario único, Alias, PasswordHash, Salt, Iteraciones, Algoritmo, Rol, FechaRegistro y UltimoAcceso. Usuario se normaliza a minúsculas ASCII antes de la consulta. Rol admite ADMIN y PLAYER. Las fechas se guardan en UTC ISO 8601.

| Dato | Representación |
| --- | --- |
| Algoritmo | PBKDF2-HMAC-SHA256 sobre contraseña UTF-8 |
| Iteraciones nuevas | 600 000 |
| Sal | 32 bytes aleatorios por cuenta y Base64 |
| Resultado | 32 bytes y Base64 |
| Comparación | Longitud fija y comparación en tiempo constante |
| Sesión | 32 bytes aleatorios en hexadecimal. El servidor guarda SHA-256 del token en memoria |
| Invitado | Identidad PLAYER temporal en memoria |
| Exposición | VistaUsuariosExposicion con Id, Usuario, Alias, Rol, FechaRegistro y UltimoAcceso |

SQLite utiliza el componente WinSQLite de Windows, consultas parametrizadas, WAL y busy timeout de cinco segundos. La base guarda cuentas. Las estadísticas y los resultados de partida se conservan en Unity. 

```mermaid
erDiagram
    USUARIOS {
        integer Id PK
        string Usuario UK
        string Alias
        string PasswordHash
        string Salt
        integer Iteraciones
        string Algoritmo
        string Rol
        string FechaRegistro
        string UltimoAcceso
    }
    USUARIOS ||--|| VISTA_USUARIOS_EXPOSICION : proyecta
```
