"""Exercise the published server over HTTPS using isolated synthetic accounts."""
import base64
import concurrent.futures
import hashlib
import json
import os
from pathlib import Path
import secrets
import socket
import sqlite3
import ssl
import subprocess
import time
from urllib import error, request

ROOT = Path(__file__).resolve().parents[2]
EXE = ROOT / "Builds/Exhibition/Server/BlackSector.Server.exe"
DATA = ROOT / "Logs/Exhibition/Integration" / secrets.token_hex(5)
DB = DATA / "BlackSector.db"
TLS = DATA / "tls"
DATA.mkdir(parents=True)
cert_password = secrets.token_hex(18)
admin_password = secrets.token_hex(18)
password = secrets.token_hex(18)

def cli(*args, stdin=None):
    result = subprocess.run([str(EXE), *map(str,args)],input=stdin,capture_output=True,text=True,timeout=25)
    assert result.returncode == 0,(args[0],result.returncode,result.stderr)
    return result.stdout

cli("certificate","--out",TLS,"--host","127.0.0.1",stdin=cert_password + "\n")
cli("admin-create","--db",DB,"--user","operator","--alias","Operador de prueba",stdin=(admin_password + "\n") * 2)
salt = secrets.token_bytes(32)
legacy = {"version":1,"accounts":[{"profile":{"username":"Legacy_User","displayName":"Legado Uno",
   "created":"2026-01-01T10:00:00Z"},"rounds":600000,"salt":base64.b64encode(salt).decode(),
   "hash":base64.b64encode(hashlib.pbkdf2_hmac("sha256",password.encode(),salt,600000,32)).decode()}]}
source = DATA / "profiles-v1.json"
source.write_text(json.dumps(legacy),encoding="utf-8")
assert "Importadas: 1" in cli("migrate","--db",DB,"--source",source)
assert "Coincidencias omitidas: 1" in cli("migrate","--db",DB,"--source",source)
assert json.loads(source.read_text(encoding="utf-8")) == legacy
assert len(list((DATA/"MigrationBackups").glob("*/BlackSector-before.db"))) == 2
print("OK administración local y migración idempotente con respaldos",flush=True)

with socket.socket() as sock:
    sock.bind(("127.0.0.1",0))
    PORT = sock.getsockname()[1]
URL = f"https://127.0.0.1:{PORT}"
trusted = ssl.create_default_context(cadata=ssl.DER_cert_to_PEM_cert((TLS/"BlackSector-CA.cer").read_bytes()))
environment = os.environ.copy()
environment["BLACKSECTOR_CERT_PASSWORD"] = cert_password
counter = 0
def call(path, data=None, token=None, context=trusted):
    headers = {}
    if token: headers["Authorization"] = "Bearer " + token
    if data is not None: headers["Content-Type"] = "application/json"
    item = request.Request(URL + path,data=None if data is None else json.dumps(data).encode(),headers=headers)
    try:
        with request.urlopen(item,context=context,timeout=8) as response:
            raw = response.read()
            return response.status,json.loads(raw) if raw else None
    except error.HTTPError as exc:
        raw = exc.read()
        return exc.code,json.loads(raw) if raw and "json" in exc.headers.get("Content-Type","") else None

def start():
    global counter
    counter += 1
    with (DATA/f"server-{counter}.log").open("w") as log:
        launch = subprocess.Popen([str(EXE),"--BlackSector:Port",str(PORT),"--BlackSector:Database",str(DB),
            "--BlackSector:Certificate",str(TLS/"BlackSector-server.pfx"),"--BlackSector:SessionMinutes","1"],
            env=environment,stdout=log,stderr=subprocess.STDOUT)
    for _ in range(60):
        if launch.poll() is not None: raise RuntimeError("El proceso HTTPS terminó durante el arranque.")
        try:
            if call("/api/health")[0] == 200: return launch
        except error.URLError: pass
        time.sleep(.12)
    launch.terminate()
    raise RuntimeError("No responde HTTPS.")

def stop(process):
    process.terminate()
    process.wait(timeout=12)

process = start()
try:
    try:
        call("/api/health",context=ssl.create_default_context())
        raise AssertionError("La CA aislada no debía estar en la confianza del sistema.")
    except error.URLError as exc:
        assert isinstance(exc.reason,ssl.SSLCertVerificationError)
    assert call("/api/admin/users")[0] == 401
    status, admin = call("/api/auth/login",{"usuario":"OPERATOR","password":admin_password})
    assert status == 200 and admin["identidad"]["rol"] == "ADMIN"
    admin_token = admin["token"]
    assert call("/api/auth/login",{"usuario":"legacy_user","password":password})[0] == 200
    assert call("/api/auth/login",{"usuario":"legacy_user","password":"not-correct-1234"})[0] == 401
    status, player = call("/api/auth/register",{"usuario":"  ViSiTa  ","alias":"Visitante Uno","password":password,"rol":"ADMIN"})
    assert status == 201 and player["identidad"]["rol"] == "PLAYER"
    assert call("/api/auth/me",token=player["token"])[0] == 200
    assert call("/api/admin/status",token=player["token"])[0] == 403
    assert call("/api/auth/register",{"usuario":"visita","alias":"Otro nombre","password":password})[0] == 409
    status, guest = call("/api/auth/guest",{"alias":"Invitado Uno"})
    assert status == 200 and guest["identidad"]["invitado"] and guest["identidad"]["id"] == 0
    assert call("/api/admin/users",token=guest["token"])[0] == 403
    assert call("/api/admin/status",token=admin_token)[1]["invitados"] == 1
    assert call("/api/auth/logout",{},guest["token"])[0] == 204
    assert call("/api/auth/me",token=guest["token"])[0] == 401
    with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:
        codes = list(pool.map(lambda i: call("/api/auth/register",{"usuario":f"simultaneo{i}",
                    "alias":f"Puesto {i}","password":password})[0],range(6)))
    assert codes == [201]*6,codes
    status, listing = call("/api/admin/users?limit=100",token=admin_token)
    assert status == 200 and listing["total"] == 9
    assert set(listing["usuarios"][0]) == {"id","usuario","alias","rol","fechaRegistro","ultimoAcceso"}
    with sqlite3.connect(DB.as_uri()+"?mode=ro",uri=True) as db:
        assert db.execute("PRAGMA journal_mode").fetchone()[0] == "wal"
        assert db.execute("SELECT count(*) FROM VistaUsuariosExposicion").fetchone()[0] == 9
        assert db.execute("SELECT UltimoAcceso FROM Usuarios WHERE Usuario='legacy_user'").fetchone()[0]
        hashes = db.execute("SELECT PasswordHash,Salt,Iteraciones FROM Usuarios").fetchall()
        assert all(len(h)==44 and len(s)==44 and i==600000 for h,s,i in hashes)
        assert len({s for _,s,_ in hashes}) == len(hashes)
    assert any(call("/api/auth/guest",{"alias":"."})[0] == 429 for _ in range(35))
    print("OK HTTPS y validación de confianza, registro y login, rol, invitado, consultas, concurrencia y límite",flush=True)
finally:
    stop(process)

process = start()
try:
    assert call("/api/auth/me",token=admin_token)[0] == 401
    assert call("/api/auth/login",{"usuario":"VISITA","password":password})[0] == 200
    assert call("/api/auth/login",{"usuario":"legacy_user","password":password})[0] == 200
    print("OK reinicio, persistencia y revocación de sesiones de proceso anterior",flush=True)
finally:
    stop(process)

print("Integración HTTPS + SQLite superada. Datos exclusivamente sintéticos fuera de los paquetes.",flush=True)

