using BlackSector.Server;

string root = args.Length == 1 ? Path.GetFullPath(args[0]) : Path.Combine(Path.GetTempPath(),"BlackSector-StorageTests");
string fixture = Path.Combine(root,Guid.NewGuid().ToString("N"));
string dbPath = Path.Combine(fixture,"BlackSector.db");
var store = new Users(dbPath);
Require(File.Exists(dbPath) && store.Count() == 0,"Creación SQLite");
Require(Passwords.Username("  Cadet.01  ") == "cadet.01" && Passwords.Username("a;b") == null,"Normalización");

string pass = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
var members = await Task.WhenAll(Enumerable.Range(0,5).Select(_ => Task.Run(() => store.Register("cadet.01","Cadete",pass,"PLAYER"))));
Require(members.Count(user => user != null) == 1 && store.Count() == 1,"Registro concurrente sin duplicados");
var original = members.Single(user => user != null)!;
Require(store.Authenticate("cadet.01","Wrong synthetic password") == null,"Contraseña incorrecta");
Require(store.Authenticate("cadet.01",pass) is { Rol: "PLAYER" } authenticated && authenticated.UltimoAcceso != null,"Autenticación y acceso");
var another = store.Register("cadet.02","Otro Cadete",pass,"PLAYER")!;
using (var sqlite = new WinSqlite(dbPath))
{
    using var rows = sqlite.Prepare("SELECT Salt,PasswordHash,Iteraciones FROM Usuarios ORDER BY Id");
    Require(rows.Read(),"Primera fila");
    string salt = rows.Text(0)!, hash = rows.Text(1)!;
    Require(hash != pass && hash.Length == 44 && rows.Long(2) == Passwords.Iterations,"Formato PBKDF2");
    Require(rows.Read() && rows.Text(0) != salt && rows.Text(1) != hash,"Salt y hash distintos para igual contraseña");
    using var schema = sqlite.Prepare("SELECT group_concat(name) FROM pragma_table_info('VistaUsuariosExposicion')");
    Require(schema.Read() && schema.Text(0) == "Id,Usuario,Alias,Rol,FechaRegistro,UltimoAcceso","Vista de exposición");
}
Require(new Users(dbPath).Get(original.Id)?.Usuario == "cadet.01","Persistencia al reabrir SQLite");
Require(store.Promote("cadet.02") && store.Get(another.Id)?.Rol == "ADMIN","Promoción administrativa local");

var clock = new TestClock();
var sessions = new Sessions(clock,TimeSpan.FromMinutes(1));
var guest = sessions.Issue(Sessions.Guest("Invitado"));
var context = new DefaultHttpContext();
context.Request.Headers.Authorization = "Bearer " + guest.Token;
Require(guest.Token.Length == 64 && sessions.Count() == (0,1) &&
    sessions.Current(context.Request)?.Identity is { Invitado: true, Rol: "PLAYER" } && store.Count() == 2,"Invitado temporal y separado");
clock.Advance(TimeSpan.FromMinutes(1));
Require(sessions.Current(context.Request) == null && sessions.Count() == (0,0),"Expiración");
var session = sessions.Issue(Sessions.From(original));
context.Request.Headers.Authorization = "Bearer " + session.Token;
sessions.Revoke(context.Request);
Require(sessions.Current(context.Request) == null,"Revocación");
Console.WriteLine("Todas las verificaciones de almacenamiento y sesiones pasaron.");

static void Require(bool condition,string requirement)
{
    if (!condition) throw new InvalidOperationException(requirement);
    Console.WriteLine("OK " + requirement);
}

sealed class TestClock : TimeProvider
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan duration) => now += duration;
}
