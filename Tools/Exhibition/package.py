"""Package only whitelisted server files and the audited game archive, when available."""
import argparse
from pathlib import Path, PurePosixPath
import zipfile

root = Path(__file__).resolve().parents[2]
output = root / "Builds/Exhibition"
server = output / "Server"
paths = ["BlackSector.Server.exe", "BlackSector.Server.dll", "BlackSector.Server.deps.json",
         "BlackSector.Server.runtimeconfig.json", "BlackSector.Server.staticwebassets.endpoints.json",
         "appsettings.json"]
server_docs = ["DATABASE_SETUP.md", "DATABASE_SCHEMA.md", "API_DOCUMENTATION.md", "ADMIN_GUIDE.md"]
args = argparse.ArgumentParser()
args.add_argument("--combine", action="store_true")
options = args.parse_args()

def create(name, populate):
    destination = output / f"{name}.zip"
    pending = destination.with_suffix(".tmp")
    try:
        with zipfile.ZipFile(pending,"w",zipfile.ZIP_DEFLATED,compresslevel=7) as archive:
            populate(archive)
        with zipfile.ZipFile(pending) as archive:
            if archive.testzip():
                raise ValueError("Fallo de comprobación CRC.")
        pending.replace(destination)
    finally:
        pending.unlink(missing_ok=True)

def server_files(archive):
    for name in paths:
        archive.write(server / name, name)
    archive.write(root / "Tools/Exhibition/Server.ps1","Server.ps1")
    for name in server_docs:
        archive.write(root / "Docs" / name, name)

create("BlackSector_Server",server_files)

if options.combine:
    game = output / "BlackSector_Game.zip"
    if not game.is_file():
        raise SystemExit("Falta BlackSector_Game.zip de Build Distribution Windows.")
    def combined(archive):
        for path, folder in ((game,"Game"),(output / "BlackSector_Server.zip","Server")):
            with zipfile.ZipFile(path) as source:
                for entry in source.infolist():
                    name = PurePosixPath(entry.filename)
                    if name.is_absolute() or any(part in ("..","") for part in name.parts):
                        raise ValueError("Ruta fuera de paquete.")
                    if any(part.lower().endswith((".db",".db-wal",".db-shm",".pfx",".pem",".key")) for part in name.parts):
                        raise ValueError("El paquete contiene archivos privados.")
                    if not entry.is_dir():
                        archive.writestr(folder + "/" + name.as_posix(),source.read(entry))
        for name in ("EXHIBITION_GUIDE.md","LAN_SETUP.md","PHOTON_SETUP.md","SPECTATOR_GUIDE.md","ASSET_LICENSES.md"):
            archive.write(root / "Docs" / name,"Documentation/" + name)
    create("BlackSector_Exhibition",combined)

