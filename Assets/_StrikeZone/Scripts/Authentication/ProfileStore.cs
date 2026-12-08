using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEngine;

namespace StrikeZone
{
    [Serializable]
    public sealed class PlayerProfile
    {
        public string id, username, displayName, created, lastAccess;
        public int played, won, lost, abandoned, kills, deaths, shots, hits, bestStreak;
        public int playedLan, playedOnline;
        public float seconds;
        public List<string> recorded = new();
        public float Accuracy => shots == 0 ? 0 : (float)hits / shots;
        public float Ratio => kills / (float)Math.Max(1, deaths);
    }

    public sealed class ProfileStore
    {
        [Serializable]
        sealed class Account
        {
            public PlayerProfile profile;
            public string salt, hash;
            public int rounds;
        }

        [Serializable]
        sealed class Database
        {
            public int version = 1;
            public List<Account> accounts = new();
        }

        const int Rounds = 600000;
        static readonly Regex Username = new(@"\A[a-zA-Z0-9_.-]{3,24}\z");
        static readonly Regex Display = new(@"\A[\p{L}\p{Nd} _.-]{3,24}\z");
        readonly string directory;
        readonly string file;
        public string Notice { get; private set; }
        public PlayerProfile Current { get; private set; }
        public bool IsGuest { get; private set; }
        string centralFile;

        public ProfileStore(string directory)
        {
            this.directory = directory;
            file = Path.Combine(directory, "profiles-v1.json");
        }

        public static bool ValidDisplay(string name) => !string.IsNullOrWhiteSpace(name) && name == name.Trim() && Display.IsMatch(name);

        public string Register(string display, string user, string password, string confirm)
        {
            user = user?.Trim().ToLowerInvariant();
            display = display?.Trim();
            if (!ValidDisplay(display)) return "El nombre visible debe tener entre 3 y 24 caracteres válidos.";
            if (user == null || !Username.IsMatch(user)) return "Usa entre 3 y 24 caracteres para el usuario (letras, números, punto, guion o subrayado).";
            if (password == null || password.Length < 10 || password.Length > 128) return "La contraseña debe tener entre 10 y 128 caracteres.";
            if (password != confirm) return "Las contraseñas no coinciden.";
            return Transaction(database =>
            {
                if (database.accounts.Exists(account => account.profile.username == user))
                    return "Ese usuario ya existe en este equipo.";
                var salt = new byte[32];
                using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
                database.accounts.Add(new Account
                {
                    profile = new PlayerProfile { id = Guid.NewGuid().ToString("N"), username = user, displayName = display, created = DateTime.UtcNow.ToString("O") },
                    rounds = Rounds, salt = Convert.ToBase64String(salt), hash = Convert.ToBase64String(Derive(password, salt, Rounds))
                });
                Save(database);
                return null;
            });
        }

        public string Login(string user, string password)
        {
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password) || password.Length > 128)
                return "Introduce el usuario y la contraseña.";
            user = user.Trim().ToLowerInvariant();
            return Transaction(database =>
            {
                var account = database.accounts.Find(entry => entry.profile.username == user);
                if (account == null) return "Usuario o contraseña incorrectos.";
                var derived = Derive(password, Convert.FromBase64String(account.salt), account.rounds);
                if (!CryptographicOperations.FixedTimeEquals(derived, Convert.FromBase64String(account.hash)))
                    return "Usuario o contraseña incorrectos.";
                account.profile.lastAccess = DateTime.UtcNow.ToString("O");
                Save(database);
                centralFile = null;
                IsGuest = false;
                Current = account.profile;
                return null;
            });
        }

        public void Logout()
        {
            Current = null;
            centralFile = null;
            IsGuest = false;
        }

        public void EnterGuest(string alias)
        {
            Logout();
            IsGuest = true;
            Current = new PlayerProfile { displayName = alias, username = "Invitado" };
        }

        public void EnterCentral(string server,ExhibitionIdentity identity)
        {
            Logout();
            byte[] fingerprint;
            using (var sha = SHA256.Create())
                fingerprint = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(server + "|" + identity.id + "|" + identity.usuario));
            var key = BitConverter.ToString(fingerprint).Replace("-","").ToLowerInvariant();
            centralFile = Path.Combine(directory,"ExhibitionStats",key + ".json");
            try
            {
                var path = File.Exists(centralFile) ? centralFile : centralFile + ".bak";
                if (File.Exists(path)) Current = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            { Notice = "Se conservó el archivo previo de estadísticas centrales."; }
            Current ??= new PlayerProfile();
            Current.recorded ??= new List<string>();
            Current.id = key;
            Current.username = identity.usuario;
            Current.displayName = identity.alias;
            Current.created = identity.fechaRegistro;
            Current.lastAccess = identity.ultimoAcceso;
        }

        public string Record(string matchId, bool won, bool lost, bool abandoned, FighterFrame fighter, float seconds, bool online = false)
        {
            if (Current == null || string.IsNullOrEmpty(matchId)) return "No hay un perfil activo.";
            if (IsGuest) return null;
            if (centralFile != null) return RecordCentral(matchId,won,lost,abandoned,fighter,seconds,online);
            return Transaction(database =>
            {
                var profile = database.accounts.Find(account => account.profile.id == Current.id)?.profile;
                if (profile == null) return "El perfil ya no está disponible.";
                if (!profile.recorded.Contains(matchId))
                {
                    ApplyResult(profile,matchId,won,lost,abandoned,fighter,seconds,online);
                    Save(database);
                }
                Current = profile;
                return null;
            });
        }

        string RecordCentral(string matchId,bool won,bool lost,bool abandoned,FighterFrame fighter,float seconds,bool online)
        {
            string temporary = centralFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(centralFile));
                using var guard = new FileStream(centralFile + ".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                var latest = File.Exists(centralFile) ? JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(centralFile)) : Current;
                if (latest?.recorded == null) return "El historial central local requiere revisión.";
                latest.id = Current.id;
                latest.username = Current.username;
                latest.displayName = Current.displayName;
                latest.created = Current.created;
                latest.lastAccess = Current.lastAccess;
                if (!latest.recorded.Contains(matchId))
                {
                    ApplyResult(latest,matchId,won,lost,abandoned,fighter,seconds,online);
                    File.WriteAllText(temporary,JsonUtility.ToJson(latest));
                    if (File.Exists(centralFile)) File.Replace(temporary,centralFile,centralFile + ".bak");
                    else File.Move(temporary,centralFile);
                }
                Current = latest;
                return null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            { return "No se pudo actualizar el historial central local."; }
            finally { try { if (File.Exists(temporary)) File.Delete(temporary); } catch (IOException) { } }
        }

        static void ApplyResult(PlayerProfile profile,string matchId,bool won,bool lost,bool abandoned,FighterFrame fighter,float seconds,bool online)
        {
            profile.recorded.Add(matchId);
            profile.played++;
            if (online) profile.playedOnline++;
            else profile.playedLan++;
            if (won) profile.won++;
            if (lost) profile.lost++;
            if (abandoned) profile.abandoned++;
            profile.kills += fighter.kills;
            profile.deaths += fighter.deaths;
            profile.shots += fighter.shots;
            profile.hits += fighter.hits;
            profile.bestStreak = Math.Max(profile.bestStreak,fighter.best);
            profile.seconds += seconds;
        }

        string Transaction(Func<Database, string> action)
        {
            Notice = null;
            try
            {
                Directory.CreateDirectory(directory);
                using var guard = new FileStream(Path.Combine(directory, "profiles.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                var database = Read(file);
                if (database == null)
                {
                    var backup = Read(file + ".bak");
                    if (File.Exists(file))
                    {
                        File.Move(file, file + ".damaged-" + Guid.NewGuid().ToString("N"));
                        Notice = "Se conservó una copia del archivo dañado.";
                    }
                    if (backup != null)
                    {
                        Notice = "Se recuperaron los perfiles desde el respaldo.";
                        Save(backup);
                    }
                    database = backup ?? new Database();
                }
                return action(database);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is CryptographicException)
            {
                Debug.LogWarning($"Almacenamiento de perfiles: {error.GetType().Name}");
                return "No se pudieron guardar o leer los perfiles. Inténtalo de nuevo.";
            }
        }

        static Database Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var database = JsonUtility.FromJson<Database>(File.ReadAllText(path));
                if (database?.version != 1 || database.accounts == null) return null;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var ids = new HashSet<string>();
                foreach (var account in database.accounts)
                {
                    var profile = account?.profile;
                    if (profile?.username == null || !Username.IsMatch(profile.username) || !ValidDisplay(profile.displayName) ||
                        !Guid.TryParseExact(profile.id, "N", out _) || !names.Add(profile.username) || !ids.Add(profile.id) ||
                        profile.recorded == null || !DateTime.TryParse(profile.created, out _) || profile.played < 0 ||
                        profile.won < 0 || profile.lost < 0 || profile.abandoned < 0 || profile.kills < 0 || profile.deaths < 0 ||
                        profile.shots < 0 || profile.hits < 0 || profile.hits > profile.shots || profile.bestStreak < 0 ||
                        float.IsNaN(profile.seconds) || float.IsInfinity(profile.seconds) || profile.seconds < 0 ||
                        account.rounds != Rounds || account.salt == null || account.hash == null ||
                        Convert.FromBase64String(account.salt).Length != 32 || Convert.FromBase64String(account.hash).Length != 32)
                        return null;
                }
                return database;
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException) { return null; }
        }

        void Save(Database database)
        {
            string pending = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(pending, FileMode.CreateNew))
                {
                    using var writer = new StreamWriter(stream);
                    writer.Write(JsonUtility.ToJson(database));
                    writer.Flush();
                    stream.Flush(true);
                }
                if (File.Exists(file)) File.Replace(pending, file, file + ".bak");
                else File.Move(pending, file);
            }
            finally
            {
                if (File.Exists(pending)) File.Delete(pending);
            }
        }

        static byte[] Derive(string password, byte[] salt, int rounds)
        {
            using var derivation = new Rfc2898DeriveBytes(password, salt, rounds, HashAlgorithmName.SHA256);
            return derivation.GetBytes(32);
        }
    }
}
