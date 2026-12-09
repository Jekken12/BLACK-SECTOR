using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
        GamePage joinReturnPage = GamePage.Network;

        void OpenJoin()
        {
            joinReturnPage = game.Page;
            game.Navigate(GamePage.Join);
        }

        void BackFromCreate() => game.Navigate(game.HostMode != SpectatorHostMode.None ? game.SpectatorPanel : GamePage.Network);

        void DrawCreate()
        {
            Header(game.HostMode switch
            {
                SpectatorHostMode.Exhibition => "Crear sala de exhibición",
                SpectatorHostMode.Independent => "Crear sala como espectador",
                _ => "Crear partida"
            },game.Profiles.Current.displayName);
            Detail(MapCatalog.For(0).Name.ToUpperInvariant());
            room = Field("Nombre de la sala", room, 24);
            if (!game.OnlineSelected) port = Field("Puerto UDP", port, 5);
            Row(() =>
            {
                GUILayout.BeginVertical(); minutes = Field("Duración (minutos)", minutes, 2); GUILayout.EndVertical();
                GUILayout.BeginVertical(); limit = Field("Límite de eliminaciones", limit, 2); GUILayout.EndVertical();
                GUILayout.BeginVertical(); respawn = Field("Reaparición (segundos)", respawn, 2); GUILayout.EndVertical();
            });
            Row(() =>
            {
                if (Button("Rápida")) ApplyPreset(0);
                if (Button("Normal")) ApplyPreset(1);
                if (Button("Extendida")) ApplyPreset(2);
            });
            if (Button("Capacidad de sala · " + capacity)) capacity = capacity == 8 ? 2 : capacity + 1;
            sudden = GUILayout.Toggle(sudden, "Muerte súbita en empate", toggle);
            if (game.OnlineSelected) privateRoom = GUILayout.Toggle(privateRoom,"Sala privada · código requerido",toggle);
            if (game.OnlineSelected && game.HostMode == SpectatorHostMode.Independent &&
                Button("Región · " + (string.IsNullOrEmpty(game.Region) ? "AUTOMÁTICA" : game.Region.ToUpperInvariant())))
                game.ChangeRegion();
            if (Button("Abrir sala", true))
            {
                if (!int.TryParse(port, out int number) || !int.TryParse(minutes, out int duration) ||
                    !int.TryParse(limit, out int score) || !int.TryParse(respawn, out int delay))
                    game.Message = "Introduce números válidos para la duración, el límite, la reaparición y el puerto.";
                else game.Host(new MatchRules
                {
                    room = room.Trim(), duration = duration * 60, limit = score, respawn = delay, suddenDeath = sudden,
                    capacity = capacity, privateRoom = game.OnlineSelected && privateRoom
                }, number);
            }
            if (Button("Volver")) BackFromCreate();
        }

        void DrawSearch()
        {
            Header("Buscar partidas", game.OnlineSelected ? "Salas públicas de Photon" : "Salas detectadas en la red local mediante UDP.");
            searchScroll = GUILayout.BeginScrollView(searchScroll, GUILayout.Height(295));
            if (game.Lan.Rooms.Count == 0) Detail(game.Lan.Error ?? "Buscando salas…");
            MatchRoom selected = null;
            foreach (var offer in game.Lan.Rooms)
            {
                Row(() =>
                {
                    GUILayout.BeginVertical(GUILayout.Width(381));
                    GUILayout.Label(offer.Name + "   " + offer.Occupancy + "/" + offer.Capacity, label);
                    Detail(game.OnlineSelected ? $"{offer.Host} · {offer.Status}" : $"{offer.Host} · {offer.Address}:{offer.Port} · {offer.Latency:0} ms");
                    GUILayout.EndVertical();
                    bool available = offer.Occupancy < offer.Capacity && offer.Status == "Sala de espera";
                    if (Button(available ? "Unirse" : "No disponible", false, available)) selected = offer;
                });
                GUILayout.Space(8);
            }
            GUILayout.EndScrollView();
            if (selected != null)
            {
                address = selected.Address.ToString();
                if (!game.OnlineSelected) port = selected.Port.ToString();
                OpenJoin();
                game.Join(address, selected.Port);
            }
            Row(() =>
            {
                if (Button("Actualizar")) game.Search();
                if (Button(game.OnlineSelected ? "Usar código" : "Conexión manual", true)) OpenJoin();
                if (Button("Volver")) game.Navigate(GamePage.Network);
            });
        }

        void DrawJoin()
        {
            Header(game.OnlineSelected ? "Unirse por código" : "Conexión manual", game.OnlineSelected ? "Usa la misma región que el anfitrión." : "Usa la IPv4 del anfitrión o localhost.");
            address = Field(game.OnlineSelected ? "Código de Photon" : "Dirección IPv4", address, game.OnlineSelected ? 10 : 32);
            if (!game.OnlineSelected) port = Field("Puerto UDP", port, 5);
            if (Button("Conectar", true, !game.Lan.Active))
            {
                if (!int.TryParse(port, out int number)) game.Message = "Introduce un puerto válido.";
                else game.Join(address, number);
            }
            if (Button(game.Lan.Active ? "Cancelar conexión" : "Volver")) game.CancelJoin(joinReturnPage);
        }

        void DrawLobby()
        {
            var match = game.Frame;
            if (match == null) { Header("Sala de espera", "Recibiendo configuración…"); return; }
            string endpoint = game.OnlineSelected ? game.Lan.Endpoint : game.HostAddress;
            Header(match.rules.room,$"{(game.OnlineSelected ? "ONLINE" : "LAN")}   ·   {match.ConnectedCount}/{match.rules.capacity}   ·   {MapCatalog.For(match.rules.mapId).Name}");
            Detail((game.OnlineSelected ? "Código  " : "IPv4  ") + endpoint + (game.OnlineSelected ? "" : "   /   UDP " + game.HostPort));
            Detail($"{match.rules.duration / 60} min  ·  {match.rules.limit} eliminaciones  ·  Reaparición {match.rules.respawn} s");
            if (!game.Lan.Connected) Detail("Conectando…");
            if (game.Spectating)
            {
                Row(() =>
                {
                    if (Button("Rápida")) game.AdminPreset(0);
                    if (Button("Normal")) game.AdminPreset(1);
                    if (Button("Extendida")) game.AdminPreset(2);
                });
            }
            DrawRoster(match);
            if (!game.Spectating && Button("Equipamiento · " + LoadoutCatalog.For(game.PreferredLoadout).Name))
                game.OpenSecondary(GamePage.Loadout);
            Row(() =>
            {
                if (!game.Spectating && Button(game.Ready ? "Cancelar listo" : "Listo", true)) game.ToggleReady();
                if (game.Lan.Host && Button("Iniciar partida", false, game.CanStart)) game.StartMatch();
            });
            Row(() =>
            {
                if (Button(game.OnlineSelected ? "Copiar código" : "Copiar IP")) GUIUtility.systemCopyBuffer = endpoint?.Split('·')[0].Trim() ?? "";
                if (game.CanManageSpectatorRoom && Button(game.HostMode == SpectatorHostMode.Exhibition ? "Administración" : "Controles de espectador"))
                {
                    if (game.HostMode == SpectatorHostMode.Exhibition) OpenAdministration();
                    else game.Navigate(game.SpectatorPanel);
                }
                if (confirmLeave)
                {
                    if (Button("Confirmar abandono")) game.Leave(false);
                    if (Button("Cancelar")) confirmLeave = false;
                }
                else if (Button("Abandonar sala")) confirmLeave = true;
            });
        }

        void DrawProfile()
        {
            var p = game.Profiles.Current;
            Header(p.displayName,game.Access.Guest ? "Invitado · estadísticas temporales" :
                (game.Access.Central ? "Cuenta central · estadísticas de este equipo  /  " : "Perfil local  /  ") + p.username);
            Detail("Creación   " + LocalDate(p.created) + "    ·    Último acceso   " + LocalDate(p.lastAccess));
            GUILayout.Space(20);
            Detail($"Partidas  {p.played}      Victorias  {p.won}      Derrotas  {p.lost}      Abandonos  {p.abandoned}");
            Detail($"Eliminaciones  {p.kills}      Muertes  {p.deaths}      K/D  {p.Ratio:0.00}      Racha  {p.bestStreak}");
            Detail($"Disparos  {p.shots}      Impactos  {p.hits}      Precisión  {p.Accuracy:P0}");
            Detail("Tiempo de combate  " + Clock(p.seconds));
            Detail($"Partidas desde BLACK SECTOR   LAN {p.playedLan}  ·  ONLINE {p.playedOnline}");
            GUILayout.Space(20);
            if (Button("Volver")) game.CloseSecondary();
        }

        void DrawSettings()
        {
            Header("Configuración", "Audio, video y control de cámara.");
            var opt = game.Options;
            settingsScroll = GUILayout.BeginScrollView(settingsScroll, GUILayout.Height(344));
            GUILayout.Label("Audio", label);
            opt.master = Slider("General", opt.master, 0, 1);
            opt.music = Slider("Música", opt.music, 0, 1);
            opt.trainingMusic = GUILayout.Toggle(opt.trainingMusic,"Música opcional en entrenamiento",toggle);
            opt.effects = Slider("Efectos", opt.effects, 0, 1);
            opt.ui = Slider("Interfaz", opt.ui, 0, 1);
            opt.ambience = Slider("Ambiente", opt.ambience, 0, 1);
            GUILayout.Space(12);
            GUILayout.Label("Video", label);
            var size = GameOptions.Sizes[opt.resolution];
            if (Button($"Resolución  ·  {size.x} × {size.y}")) opt.resolution = (opt.resolution + 1) % GameOptions.Sizes.Length;
            if (Button("Calidad  ·  " + QualitySettings.names[opt.quality])) opt.quality = (opt.quality + 1) % QualitySettings.names.Length;
            if (Button("Límite FPS  ·  " + (GameOptions.Caps[opt.cap] == 0 ? "Ilimitado" : GameOptions.Caps[opt.cap].ToString())))
                opt.cap = (opt.cap + 1) % GameOptions.Caps.Length;
            opt.fullscreen = GUILayout.Toggle(opt.fullscreen, "Pantalla completa", toggle);
            opt.vsync = GUILayout.Toggle(opt.vsync, "Sincronización vertical", toggle);
            opt.shadows = GUILayout.Toggle(opt.shadows, "Sombras", toggle);
            if (Button("Calidad de sombras · " + ShadowLabels[opt.shadowQuality])) opt.shadowQuality = (opt.shadowQuality + 1) % ShadowLabels.Length;
            opt.brightness = Slider("Brillo ambiental",opt.brightness,-.10f,.30f);
            opt.exposure = Slider("Exposición",opt.exposure,-.75f,1);
            opt.bloom = GUILayout.Toggle(opt.bloom,"Bloom",toggle);
            opt.postProcessing = GUILayout.Toggle(opt.postProcessing,"Postprocesamiento",toggle);
            opt.reducedMotion = GUILayout.Toggle(opt.reducedMotion,"Reducir animaciones de interfaz",toggle);
            GUILayout.Space(12);
            GUILayout.Label("Jugabilidad", label);
            opt.sensitivity = Slider("Sensibilidad", opt.sensitivity, .03f, .45f);
            opt.fov = Slider("Campo de visión", opt.fov, 55, 100);
            opt.sway = Slider("Movimiento del arma", opt.sway, 0, 1);
            opt.crosshair = Slider("Tamaño de la mira", opt.crosshair, .5f, 2);
            opt.invert = GUILayout.Toggle(opt.invert, "Invertir eje vertical", toggle);
            opt.bob = GUILayout.Toggle(opt.bob, "Oscilación al caminar", toggle);
            opt.autoReload = GUILayout.Toggle(opt.autoReload, "Recarga automática", toggle);
            opt.blood = GUILayout.Toggle(opt.blood, "Mostrar partículas de sangre", toggle);
            GUILayout.EndScrollView();
            Row(() =>
            {
                if (Button("Guardar y volver", true)) { opt.Save(); game.CloseSecondary(); }
                if (Button("Restaurar")) opt.Reset();
                if (Button("Cancelar")) { opt.Load(); game.CloseSecondary(); }
            });
        }

        static readonly string[] ShadowLabels = { "Baja", "Media", "Alta" };
        static readonly string[] ControlNames = { "Avanzar", "Retroceder", "Ir a la izquierda", "Ir a la derecha",
            "Correr", "Agacharse", "Saltar", "Recargar", "Recoger", "Principal", "Pistola", "Marcador", "Pausa" };
        int bindingIndex = -1;

        void DrawControls()
        {
            Header("Controles", "Elige una asignación y pulsa la tecla que quieres usar.");
            Detail("Ratón · Cámara   /   Clic izquierdo · Disparar   /   Clic derecho · Apuntar   /   Rueda · Alternar principal y pistola");
            GUILayout.Space(9);
            for (int first = 0; first < ControlBindings.Count; first += 2)
            {
                GUILayout.BeginHorizontal();
                int end = Mathf.Min(first + 2, ControlBindings.Count);
                for (int index = first; index < end; index++) DrawBinding(index);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8);
            Row(() =>
            {
                if (Button("Restaurar controles")) { game.Options.Controls.Reset(); bindingIndex = -1; game.Message = null; }
                if (Button("Volver", true)) { bindingIndex = -1; game.CloseSecondary(); }
            });
        }

        void DrawBinding(int index)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(278));
            GUILayout.Label(ControlNames[index], note, GUILayout.Width(109));
            var key = game.Options.Controls[(DuelControl)index];
            string name = Keyboard.current != null ? Keyboard.current[key].displayName : key.ToString();
            if (Button(bindingIndex == index ? "Pulsa una tecla…" : name, bindingIndex == index))
                bindingIndex = bindingIndex == index ? -1 : index;
            GUILayout.EndHorizontal();
        }

        void UpdateBindingCapture()
        {
            var keyboard = Keyboard.current;
            if (game.Page != GamePage.Controls) { bindingIndex = -1; return; }
            if (bindingIndex < 0 || keyboard == null) return;
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                string error = game.Options.Controls.Set((DuelControl)bindingIndex, key.keyCode);
                game.Message = error ?? "Control actualizado.";
                if (error == null) bindingIndex = -1;
                return;
            }
        }

        void DrawCredits()
        {
            Header("Créditos", "BLACK SECTOR");
            Detail("Arena, operadores, armas visuales e identidad creados para este proyecto.");
            Detail("Efectos sonoros y música sintetizados en el juego.");
            Detail("Motor Unity · Universal Render Pipeline · Input System.");
            GUILayout.Space(20);
            if (Button("Volver")) game.CloseSecondary();
        }

        void DrawResults()
        {
            var match = game.Frame;
            if (match == null) return;
            Header(game.Spectating ? "PARTIDA FINALIZADA" : match.winner < 0 ? "EMPATE" : match.winner == game.Slot ? "VICTORIA" : "DERROTA",
                game.OnlineSelected ? "Resultados online" : "Resultados LAN");
            string reason = match.reason switch
            {
                EndReason.KillLimit => "Límite de eliminaciones", EndReason.Time => "Tiempo agotado",
                EndReason.SuddenDeath => "Muerte súbita", EndReason.Departure => "Quedaron menos de dos combatientes",
                EndReason.Administrative => "Ronda finalizada por administración",
                _ => "Empate al finalizar el tiempo"
            };
            string winner = match.winner < 0 ? "Empate" : match.players[match.winner].name;
            Detail($"Ganador   {winner}    ·    {reason}    ·    {Clock(match.elapsed)}");
            GUILayout.Space(13);
            searchScroll = GUILayout.BeginScrollView(searchScroll,GUILayout.Height(260));
            var ranked = match.Ranked();
            Row(() =>
            {
                for (int i = 0; i < Mathf.Min(3,ranked.Length); i++)
                {
                    int slot = ranked[i];
                    var tile = GUILayoutUtility.GetRect(143,68,GUILayout.ExpandWidth(true));
                    bool lead = match.Position(slot,ranked) == 1;
                    Fill(tile,new Color(Ink.r,Ink.g,Ink.b,.59f));
                    Fill(new Rect(tile.x,tile.y,tile.width,lead ? 3 : 1),lead ? Green : Edge);
                    GUI.Label(new Rect(tile.x + 9,tile.y + 5,tile.width - 15,26),lead ? "◆  " + match.Position(slot,ranked) : "POS. " + match.Position(slot,ranked),lead ? floatingHot : note);
                    GUI.Label(new Rect(tile.x + 10,tile.y + 34,tile.width - 15,25),match.players[slot].name,label);
                }
            });
            for (int i = 0; i < ranked.Length; i++)
                ResultRow($"{match.Position(ranked[i],ranked):00}  {match.players[ranked[i]].name}",match.Fighter(ranked[i]));
            GUILayout.EndScrollView();
            GUILayout.Space(13);
            if (game.Lan.Active && match.reason != EndReason.Departure)
                Detail("La revancha empieza cuando los participantes conectados la acepten.");
            Row(() =>
            {
                if (game.Spectating && Button("Nueva ronda",true,!game.Access.Busy)) game.AdminNextRound();
                if (!game.Spectating && Button(game.Rematch ? "Cancelar revancha" : "Revancha", true, game.Lan.Active && match.reason != EndReason.Departure))
                    game.ToggleRematch();
                if (Button("Volver a la sala", false, game.Lan.Active))
                    ReturnToLobby();
            });
            if (Button("Volver al menú")) game.Leave(false);
        }

        void ReturnToLobby()
        {
            if (game.Spectating) game.AdminNextRound();
            else game.RequestLobby();
        }

        void ResultRow(string player, FighterFrame stats)
        {
            GUILayout.Label(player, label);
            Detail($"Eliminaciones  {stats.kills}   ·   Muertes  {stats.deaths}   ·   K/D  {stats.Ratio:0.00}   ·   Racha  {stats.best}");
            Detail($"Disparos  {stats.shots}   ·   Impactos  {stats.hits}   ·   Precisión  {stats.Accuracy:P0}");
        }
    }
}
