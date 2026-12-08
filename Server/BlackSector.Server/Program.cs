using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using BlackSector.Server;
using Microsoft.AspNetCore.RateLimiting;

try
{
    if (args.Length > 0 && LocalCommands.TryRun(args,out int result)) return result;
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
    var config = builder.Configuration.GetSection("BlackSector");
    string database = config["Database"] ?? LocalCommands.DefaultDatabase;
    string bind = config["Listen"] ?? "127.0.0.1";
    if (!IPAddress.TryParse(bind,out var address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
        !LocalCommands.IsPrivate(address))
        throw new InvalidOperationException("Configura una IPv4 privada concreta o 127.0.0.1.");
    int port = config.GetValue("Port",5050);
    if (port < 1024 || port > 65535 || port is 7777 or 7778)
        throw new InvalidOperationException("Puerto HTTPS fuera de rango o reservado por el juego.");

    string? certificatePath = config["Certificate"];
    if (string.IsNullOrWhiteSpace(certificatePath))
        throw new InvalidOperationException("Especifica BlackSector:Certificate con un archivo PFX para HTTPS.");
    using var certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath,Environment.GetEnvironmentVariable("BLACKSECTOR_CERT_PASSWORD"),X509KeyStorageFlags.UserKeySet);
    if (!certificate.HasPrivateKey || certificate.NotAfter < DateTime.Now || certificate.NotBefore > DateTime.Now)
        throw new InvalidOperationException("El certificado HTTPS debe estar vigente y contener la clave del servidor.");

    var users = new Users(database);
    var sessions = new Sessions(TimeProvider.System,TimeSpan.FromMinutes(Math.Clamp(config.GetValue("SessionMinutes",120),1,480)));
    builder.WebHost.ConfigureKestrel(server =>
    {
        server.AddServerHeader = false;
        server.Limits.MaxRequestBodySize = 8192;
        server.Listen(address,port,listener => listener.UseHttps(certificate));
    });
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 32, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
            }));
    });

    var app = builder.Build();
    app.Use(async (context,next) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        if (context.Connection.RemoteIpAddress is not { } remote ||
            !LocalCommands.IsPrivate(remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote))
        { context.Response.StatusCode = 403; return; }
        try { await next(); }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            app.Logger.LogError("Solicitud fallida ({Type})",exception.GetType().Name);
            context.Response.StatusCode = 503;
            await context.Response.WriteAsJsonAsync(new ApiError("Servicio temporalmente no disponible."));
        }
    });
    app.UseRateLimiter();

    app.MapGet("/api/health",() => { users.Count(); return Results.Ok(new { estado = "ok", sqlite = "ok" }); });
    var auth = app.MapGroup("/api/auth");
    auth.MapPost("/register",IResult (UserRequest request) =>
    {
        string? username = Passwords.Username(request.Usuario), alias = Passwords.Alias(request.Alias);
        if (username == null || alias == null || !Passwords.Valid(request.Password))
            return Results.BadRequest(new ApiError("Usa usuario y alias válidos (3 a 24 caracteres) y contraseña de 10 a 128 caracteres."));
        var user = users.Register(username,alias,request.Password!,"PLAYER");
        return user == null ? Results.Conflict(new ApiError("Ese usuario ya existe.")) :
            Results.Json(sessions.Issue(Sessions.From(user)),statusCode: 201);
    }).RequireRateLimiting("auth");

    auth.MapPost("/login",IResult (UserRequest request) =>
    {
        string? username = Passwords.Username(request.Usuario);
        if (username == null || !Passwords.Valid(request.Password)) return InvalidCredentials();
        var user = users.Authenticate(username,request.Password!);
        return user == null ? InvalidCredentials() : Results.Ok(sessions.Issue(Sessions.From(user)));
    }).RequireRateLimiting("auth");

    auth.MapPost("/guest",IResult (GuestRequest request) => Passwords.Alias(request.Alias) is { } alias
        ? Results.Ok(sessions.Issue(Sessions.Guest(alias)))
        : Results.BadRequest(new ApiError("El alias debe tener de 3 a 24 caracteres válidos."))).RequireRateLimiting("auth");

    auth.MapPost("/logout",(HttpRequest request) => { sessions.Revoke(request); return Results.NoContent(); });
    auth.MapGet("/me",IResult (HttpRequest request) =>
    {
        var identity = sessions.Current(request)?.Identity;
        if (identity == null) return Results.Unauthorized();
        if (identity.Invitado) return Results.Ok(identity);
        var account = users.Get(identity.Id);
        return account == null ? Results.Unauthorized() : Results.Ok(Sessions.From(account));
    });

    app.MapGet("/api/admin/users",IResult (HttpRequest request,int? limit,int? offset) => Admin(request,() =>
        Results.Ok(new { usuarios = users.List(Math.Clamp(limit ?? 40,1,100),Math.Clamp(offset ?? 0,0,100000)), total = users.Count() })));
    app.MapGet("/api/admin/status",IResult (HttpRequest request) => Admin(request,() =>
    {
        var count = sessions.Count();
        return Results.Ok(new { estado = "ok", sqlite = "ok", servidor = $"https://{bind}:{port}", database = users.Path,
            registrados = users.Count(), activos = count.Registered, invitados = count.Guests });
    }));

    Console.WriteLine($"BLACK SECTOR HTTPS https://{bind}:{port}");
    Console.WriteLine($"SQLite: {users.Path}");
    await app.RunAsync();
    return 0;

    IResult Admin(HttpRequest request,Func<IResult> run)
    {
        var identity = sessions.Current(request)?.Identity;
        if (identity == null) return Results.Unauthorized();
        return !identity.Invitado && users.Get(identity.Id)?.Rol == "ADMIN"
            ? run() : Results.Json(new ApiError("Acceso reservado al administrador."),statusCode: 403);
    }

    static IResult InvalidCredentials() =>
        Results.Json(new ApiError("Usuario o contraseña incorrectos."),statusCode: 401);
}
catch (InvalidOperationException error) { Console.Error.WriteLine(error.Message); return 1; }
catch (Exception error) { if (Environment.GetEnvironmentVariable("BLACKSECTOR_DIAGNOSTICS") == "1") Console.Error.WriteLine(error.StackTrace); Console.Error.WriteLine("BLACK SECTOR: " + error.GetType().Name + $" (0x{error.HResult:X8}). Revisa la configuración, el certificado y los permisos de la base."); return 1; }

internal record UserRequest(string? Usuario,string? Alias,string? Password);
internal record GuestRequest(string? Alias);
internal record ApiError(string Error);
