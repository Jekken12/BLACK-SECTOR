using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace BlackSector.Server;

internal static class LocalCommands
{
    public static string DefaultDatabase => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BlackSector","Exhibition","BlackSector.db");

    public static bool IsPrivate(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        var bytes = address.GetAddressBytes();
        return bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
            bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 169 && bytes[1] == 254);
    }

    public static bool TryRun(string[] args,out int result)
    {
        result = 0;
        switch (args[0])
        {
            case "certificate": Certificate(Value(args,"--out") ?? "tls",Value(args,"--host") ?? "localhost"); return true;
            case "admin-create": result = CreateAdmin(args); return true;
            case "admin-promote": result = Promote(args); return true;
            case "migrate": result = Migrate(args); return true;
            case "database-path": Console.WriteLine(Db(args)); return true;
            default: return false;
        }
    }

    static string Db(string[] args) => Path.GetFullPath(Value(args,"--db") ?? DefaultDatabase);
    static string? Value(string[] args,string name)
    {
        int index = Array.IndexOf(args,name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    static int CreateAdmin(string[] args)
    {
        var user = Passwords.Username(Value(args,"--user"));
        var alias = Passwords.Alias(Value(args,"--alias"));
        if (user == null || alias == null) throw new InvalidOperationException("Usa admin-create --user USUARIO --alias ALIAS [--db RUTA].");
        Console.Write("Contraseña de administrador: ");
        string password = Secret();
        Console.Write("Repite la contraseña: ");
        if (!Passwords.Valid(password) || password != Secret())
            throw new InvalidOperationException("La contraseña debe coincidir y tener de 10 a 128 caracteres.");
        var inserted = new Users(Db(args)).Register(user,alias,password,"ADMIN");
        Console.WriteLine(inserted == null ? "Conflicto: el usuario ya existe." : "Administrador creado.");
        return inserted == null ? 2 : 0;
    }

    static int Promote(string[] args)
    {
        var username = Passwords.Username(Value(args,"--user"));
        if (username == null) throw new InvalidOperationException("Usa admin-promote --user USUARIO [--db RUTA].");
        Console.Write($"Escribe el usuario {username} para confirmar su promoción: ");
        if (Console.ReadLine() != username) return 2;
        bool ok = new Users(Db(args)).Promote(username);
        Console.WriteLine(ok ? "Rol actualizado. Vuelve a iniciar sesión." : "Usuario inexistente.");
        return ok ? 0 : 2;
    }

    static int Migrate(string[] args)
    {
        string source = Value(args,"--source") ?? throw new InvalidOperationException("Usa migrate --source profiles-v1.json [--db RUTA].");
        string path = Db(args);
        if (!File.Exists(source) || new FileInfo(source).Length > 24 * 1024 * 1024)
            throw new InvalidOperationException("No se encontró un archivo de perfiles válido o supera el límite de importación.");
        byte[] original = File.ReadAllBytes(source);
        using var json = JsonDocument.Parse(original);
        var root = json.RootElement;
        if (!root.TryGetProperty("version",out var version) || version.GetInt32() != 1 ||
            !root.TryGetProperty("accounts",out var accounts) || accounts.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Formato de perfiles no compatible. Los datos originales se conservaron.");
        var entries = new List<Credentials>();
        int skipped = 0;
        foreach (var item in accounts.EnumerateArray())
        {
            var entry = Parse(item);
            if (entry == null) skipped++;
            else entries.Add(entry);
        }
        string folder = Path.Combine(Path.GetDirectoryName(path)!,"MigrationBackups",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder,"profiles-v1.json"),original);
        var (inserted,conflicts) = new Users(path).Import(entries,Path.Combine(folder,"BlackSector-before.db"));
        Console.WriteLine($"Importadas: {inserted}. Coincidencias omitidas: {conflicts}. Incompatibles: {skipped}.");
        return 0;
    }

    static Credentials? Parse(JsonElement item)
    {
        try
        {
            var profile = item.GetProperty("profile");
            var username = Passwords.Username(profile.GetProperty("username").GetString());
            var alias = Passwords.Alias(profile.GetProperty("displayName").GetString());
            string? hash = item.GetProperty("hash").GetString(), salt = item.GetProperty("salt").GetString();
            int rounds = item.GetProperty("rounds").GetInt32();
            if (username == null || alias == null || rounds != Passwords.Iterations || hash == null || salt == null ||
                Convert.FromBase64String(hash).Length != 32 || Convert.FromBase64String(salt).Length != 32 ||
                !DateTimeOffset.TryParse(profile.GetProperty("created").GetString(),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var created))
                return null;
            string? access = profile.TryGetProperty("lastAccess",out var value) &&
                DateTimeOffset.TryParse(value.GetString(),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var last) ? last.ToString("O") : null;
            return new Credentials(new PublicUser(0,username,alias,"PLAYER",created.ToString("O"),access),hash,salt,rounds);
        }
        catch (Exception error) when (error is KeyNotFoundException || error is InvalidOperationException || error is FormatException) { return null; }
    }

    static void Certificate(string destination,string host)
    {
        if (!IPAddress.TryParse(host,out var ip) && Uri.CheckHostName(host) != UriHostNameType.Dns)
            throw new InvalidOperationException("Usa certificate --host IP_O_DNS --out CARPETA.");
        Directory.CreateDirectory(destination);
        string pfx = Path.Combine(destination,"BlackSector-server.pfx");
        string ca = Path.Combine(destination,"BlackSector-CA.cer");
        if (File.Exists(pfx) || File.Exists(ca))
            throw new InvalidOperationException("La carpeta contiene un certificado anterior. Elige una carpeta nueva.");
        Console.Write("Contraseña nueva para el PFX: ");
        string password = Secret();
        if (!Passwords.Valid(password)) throw new InvalidOperationException("Usa una contraseña de al menos 10 caracteres.");

        using var rootKey = RSA.Create(3072);
        var rootRequest = new CertificateRequest("CN=BLACK SECTOR Exhibition CA",rootKey,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true,false,0,true));
        rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign,true));
        rootRequest.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(rootRequest.PublicKey,false));
        var now = DateTimeOffset.UtcNow;
        using var root = rootRequest.CreateSelfSigned(now.AddMinutes(-5),now.AddDays(180));

        using var leafKey = RSA.Create(3072);
        var leafRequest = new CertificateRequest("CN=BLACK SECTOR Exhibition",leafKey,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        leafRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        leafRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,true));
        leafRequest.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new("1.3.6.1.5.5.7.3.1") },false));
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName("localhost");
        san.AddIpAddress(IPAddress.Loopback);
        if (ip != null && !IPAddress.IsLoopback(ip)) san.AddIpAddress(ip);
        else if (ip == null && !host.Equals("localhost",StringComparison.OrdinalIgnoreCase)) san.AddDnsName(host);
        leafRequest.CertificateExtensions.Add(san.Build());
        using var leaf = leafRequest.Create(root,now.AddMinutes(-2),now.AddDays(179),RandomNumberGenerator.GetBytes(16));
        using var privateLeaf = leaf.CopyWithPrivateKey(leafKey);
        File.WriteAllBytes(pfx,privateLeaf.Export(X509ContentType.Pkcs12,password));
        File.WriteAllBytes(ca,root.Export(X509ContentType.Cert));
        Console.WriteLine("Certificado y CA pública creados. Instala únicamente BlackSector-CA.cer en los equipos cliente.");
        Console.WriteLine("SHA-256 de CA: " + Convert.ToHexString(SHA256.HashData(root.RawData)));
    }

    static string Secret()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var text = new StringBuilder();
        ConsoleKeyInfo key;
        do
        {
            key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Backspace) { if (text.Length > 0) text.Length--; }
            else if (!char.IsControl(key.KeyChar) && text.Length < 129) text.Append(key.KeyChar);
        }
        while (key.Key != ConsoleKey.Enter);
        Console.WriteLine();
        return text.ToString();
    }
}
