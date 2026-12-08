using System;
using System.Collections;
using System.Net;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace StrikeZone
{
    public sealed class ExhibitionAuth
    {
        [Serializable] sealed class Request { public string usuario, alias, password; }
        [Serializable] sealed class Response { public string token = null, expira = null; public ExhibitionIdentity identidad = null; }
        [Serializable] sealed class ApiError { public string error = null; }

        readonly MonoBehaviour owner;
        readonly ProfileStore profiles;
        string sessionToken;
        DateTimeOffset expiry;
        public bool Central { get; private set; }
        public bool Busy { get; private set; }
        public string Server { get; private set; }
        public ExhibitionIdentity Identity { get; private set; }
        public bool IsAdmin => Central && Identity?.rol == "ADMIN" && expiry > DateTimeOffset.UtcNow;
        public bool Guest => profiles.IsGuest;

        public ExhibitionAuth(MonoBehaviour owner,ProfileStore profiles)
        {
            this.owner = owner;
            this.profiles = profiles;
            Central = PlayerPrefs.GetInt("sz.centralMode",0) == 1;
            Server = PlayerPrefs.GetString("sz.apiAddress","https://127.0.0.1:5050");
        }

        public void Configure(bool central,string address)
        {
            if (Busy || profiles.Current != null) return;
            Central = central;
            Server = address?.Trim() ?? "";
            PlayerPrefs.SetInt("sz.centralMode",central ? 1 : 0);
            PlayerPrefs.SetString("sz.apiAddress",Server);
            PlayerPrefs.Save();
        }

        public void Login(string username,string pass,Action<string> done)
        {
            if (!Central) { done(profiles.Login(username,pass)); return; }
            Authenticate("/api/auth/login",new Request { usuario = username, password = pass },done);
        }

        public void Register(string alias,string username,string pass,string confirm,Action<string> done)
        {
            if (pass != confirm) { done("Las contraseñas no coinciden."); return; }
            if (!Central)
            {
                string error = profiles.Register(alias,username,pass,confirm);
                done(error ?? profiles.Login(username,pass));
                return;
            }
            Authenticate("/api/auth/register",new Request { alias = alias, usuario = username, password = pass },done);
        }

        public void EnterGuest(string alias,Action<string> done)
        {
            alias = alias?.Trim();
            if (!ProfileStore.ValidDisplay(alias)) { done("Introduce un alias válido de 3 a 24 caracteres."); return; }
            if (!Central) { profiles.EnterGuest(alias); done(null); return; }
            Authenticate("/api/auth/guest",new Request { alias = alias },done);
        }

        public void Logout()
        {
            string session = sessionToken;
            sessionToken = null;
            Identity = null;
            expiry = default;
            profiles.Logout();
            if (session != null && TryEndpoint(Server,out var endpoint))
                owner.StartCoroutine(Send(endpoint,"/api/auth/logout","POST","{}",session,(_,_) => {},false));
        }

        public void AdminStatus(Action<ExhibitionStatus,string> done) => AdminGet("/api/admin/status",done);
        public void AdminUsers(Action<ExhibitionUsers,string> done) => AdminGet("/api/admin/users?limit=40",done);

        void AdminGet<T>(string path,Action<T,string> done) where T : class
        {
            if (!IsAdmin) { done(null,"La sesión administrativa expiró o carece de permisos."); return; }
            if (Busy) { done(null,"Espera la solicitud en curso."); return; }
            if (!TryEndpoint(Server,out var endpoint)) { done(null,"Configura la IPv4 HTTPS del servidor."); return; }
            owner.StartCoroutine(Send(endpoint,path,"GET",null,sessionToken,(json,error) => done(Parse<T>(json),error)));
        }

        void Authenticate(string path,Request payload,Action<string> done)
        {
            if (Busy) return;
            if (!TryEndpoint(Server,out var endpoint)) { done("Introduce una dirección HTTPS con IPv4 privada y puerto."); return; }
            owner.StartCoroutine(Send(endpoint,path,"POST",JsonUtility.ToJson(payload),null,(json,error) =>
            {
                if (error != null) { done(error); return; }
                var data = Parse<Response>(json);
                if (data?.identidad == null || !ProfileStore.ValidDisplay(data.identidad.alias) || data.token?.Length != 64 ||
                    !DateTimeOffset.TryParse(data.expira,out var expires) || expires <= DateTimeOffset.UtcNow)
                { done("Respuesta inesperada del servidor."); return; }
                sessionToken = data.token;
                expiry = expires;
                Identity = data.identidad;
                if (Identity.invitado) profiles.EnterGuest(Identity.alias);
                else profiles.EnterCentral(endpoint.GetLeftPart(UriPartial.Authority),Identity);
                done(null);
            }));
        }

        IEnumerator Send(Uri endpoint,string path,string method,string payload,string token,Action<string,string> done,bool track = true)
        {
            if (track) Busy = true;
            using var request = new UnityWebRequest(new Uri(endpoint,path).AbsoluteUri,method);
            request.timeout = 6;
            request.redirectLimit = 0;
            request.downloadHandler = new DownloadHandlerBuffer();
            if (payload != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                request.SetRequestHeader("Content-Type","application/json");
            }
            if (token != null) request.SetRequestHeader("Authorization","Bearer " + token);
            yield return request.SendWebRequest();
            if (track) Busy = false;
            var text = request.downloadHandler.text;
            if (request.result == UnityWebRequest.Result.Success) done(text,null);
            else if (request.responseCode == 429) done(null,"Demasiados intentos. Espera un minuto.");
            else done(null,Parse<ApiError>(text)?.error ?? "Servidor no disponible o certificado sin confianza. Puedes reintentar o elegir Independiente.");
        }

        static T Parse<T>(string value) where T : class
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            try { return JsonUtility.FromJson<T>(value); }
            catch (ArgumentException) { return null; }
        }

        public static bool TryEndpoint(string value,out Uri endpoint)
        {
            if (!Uri.TryCreate(value,UriKind.Absolute,out endpoint) || endpoint.Scheme != "https" ||
                endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.AbsolutePath != "/" || endpoint.Fragment.Length != 0)
                return false;
            if (endpoint.IsLoopback) return true;
            if (!IPAddress.TryParse(endpoint.Host,out var address)) return false;
            var bytes = address.GetAddressBytes();
            return bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31 ||
                bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 169 && bytes[1] == 254);
        }
    }
}
