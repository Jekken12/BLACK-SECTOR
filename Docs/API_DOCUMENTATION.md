# API de cuentas

Base HTTPS privada `https://IP:5050`. Para un endpoint protegido envía `Authorization: Bearer TOKEN`. El token dura 120 minutos de forma predeterminada y se revoca en logout o al reiniciar el servidor.

| Método y ruta | Entrada | Salida |
| --- | --- | --- |
| GET /api/health | — | estado y sqlite |
| POST /api/auth/register | usuario, alias, password | token, expira e identidad PLAYER |
| POST /api/auth/login | usuario, password | token, expira e identidad |
| POST /api/auth/guest | alias | token, expira e identidad temporal |
| GET /api/auth/me | Bearer | identidad |
| POST /api/auth/logout | Bearer | 204, sesión revocada |
| GET /api/admin/status | ADMIN | estado, SQLite, endpoint, ruta local y recuentos |
| GET /api/admin/users | ADMIN, limit y offset opcionales | usuarios y total de cuentas |

400 corresponde a validación, 401 a credenciales o sesión inválidas, 403 a permisos, 409 a usuario duplicado y 429 a límite de intentos. Los resultados públicos contienen solo datos de perfil. La API comprueba el rol efectivo de SQLite al atender rutas administrativas.
