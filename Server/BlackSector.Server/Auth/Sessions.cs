using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace BlackSector.Server;

internal record Identity(long Id,string Usuario,string Alias,string Rol,string FechaRegistro,string? UltimoAcceso,bool Invitado);
internal record SessionResponse(string Token,string Expira,Identity Identidad);
internal record ActiveSession(Identity Identity,DateTimeOffset Expires);

internal sealed class Sessions(TimeProvider time,TimeSpan life)
{
    readonly ConcurrentDictionary<string,ActiveSession> active = new(StringComparer.Ordinal);

    public SessionResponse Issue(Identity identity)
    {
        var now = time.GetUtcNow();
        RemoveExpired(now);
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        DateTimeOffset expires = now + life;
        active.TryAdd(Key(token),new ActiveSession(identity,expires));
        return new SessionResponse(token,expires.ToString("O"),identity);
    }

    public static Identity From(PublicUser user) => new(user.Id,user.Usuario,user.Alias,user.Rol,user.FechaRegistro,user.UltimoAcceso,false);
    public static Identity Guest(string alias) => new(0,"",alias,"PLAYER",DateTime.UtcNow.ToString("O"),null,true);

    public ActiveSession? Current(HttpRequest request)
    {
        string? token = Token(request);
        if (token == null || !active.TryGetValue(Key(token),out var item)) return null;
        if (item.Expires > time.GetUtcNow()) return item;
        Revoke(request);
        return null;
    }

    public void Revoke(HttpRequest request)
    {
        string? token = Token(request);
        if (token != null) active.TryRemove(Key(token),out _);
    }

    public (int Registered,int Guests) Count()
    {
        RemoveExpired(time.GetUtcNow());
        var values = active.Values;
        return (values.Where(item => !item.Identity.Invitado).Select(item => item.Identity.Id).Distinct().Count(),
            values.Count(item => item.Identity.Invitado));
    }

    void RemoveExpired(DateTimeOffset now)
    {
        foreach (var pair in active)
            if (pair.Value.Expires <= now) active.TryRemove(pair.Key,out _);
    }

    static string? Token(HttpRequest request)
    {
        string header = request.Headers.Authorization.ToString();
        return header.Length == 71 && header.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase) ? header[7..] : null;
    }

    static string Key(string token) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token)));
}
