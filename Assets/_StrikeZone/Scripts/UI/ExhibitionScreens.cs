using System;
using System.IO;
using UnityEngine;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
        ExhibitionStatus adminStatus;
        ExhibitionUsers adminUsers;
        Vector2 userScroll, adminScroll;
        string guestAlias = "";

        void OnSignedIn(string error)
        {
            if (error != null) { game.Message = error; return; }
            if (remember && !game.Access.Guest) PlayerPrefs.SetString("sz.username",user.Trim());
            else PlayerPrefs.DeleteKey("sz.username");
            PlayerPrefs.Save();
            adminStatus = null;
            adminUsers = null;
            game.Navigate(GamePage.Menu);
        }

        void DrawAccessMode()
        {
            bool central = game.Access.Central;
            Row(() =>
            {
                if (Button("Exposición",central,!game.Access.Busy)) game.Access.Configure(true,game.Access.Server);
                if (Button("Independiente",!central,!game.Access.Busy)) game.Access.Configure(false,game.Access.Server);
            });
            if (!central) return;
            var address = Field("Servidor de cuentas · IPv4 HTTPS",game.Access.Server,100);
            if (!game.Access.Busy && address != game.Access.Server) game.Access.Configure(true,address);
        }

        void DrawGuest()
        {
            Header("Jugar como invitado",game.Access.Central ? "Sesión temporal del servidor de exposición" : "Sesión temporal independiente");
            guestAlias = Field("Alias",guestAlias,24);
            if (Button("Entrar",true,!game.Access.Busy)) game.Access.EnterGuest(guestAlias,OnSignedIn);
            if (Button("Volver",false,!game.Access.Busy)) game.Navigate(GamePage.Login);
        }

        void OpenAdministration()
        {
            if (!game.Access.IsAdmin) return;
            game.Access.AdminStatus((status,error) =>
            {
                if (error != null || status == null) { game.Message = error ?? "Respuesta administrativa inválida."; return; }
                adminStatus = status;
                game.Navigate(GamePage.Admin);
            });
        }

        void DrawAdministration()
        {
            Header("Centro de administración","Estado de la exposición");
            if (!game.Access.IsAdmin)
            {
                Detail("La sesión administrativa expiró.");
                if (Button("Volver"))
                {
                    if (game.Spectating) game.Leave(false);
                    else game.Navigate(GamePage.Menu);
                }
                return;
            }
            adminScroll = GUILayout.BeginScrollView(adminScroll,GUILayout.Height(365));
            if (adminStatus != null)
            {
                Detail($"{adminStatus.servidor}    /    SQLite {adminStatus.sqlite}");
                Detail($"Cuentas {adminStatus.registrados}    ·    Sesiones {adminStatus.activos}    ·    Invitados {adminStatus.invitados}");
            }
            var match = game.Frame;
            if (match != null)
                Detail($"{MapCatalog.For(match.rules.mapId).Name}    /    {match.ConnectedCount}/{match.rules.capacity}    /    {Clock(match.remaining)}");
            Row(() =>
            {
                if (Button("Actualizar",false,!game.Access.Busy)) OpenAdministration();
                if (Button("Consultar usuarios",false,!game.Access.Busy))
                    game.Access.AdminUsers((list,error) => { adminUsers = list; game.Message = error; });
            });
            if (adminUsers?.usuarios != null)
            {
                userScroll = GUILayout.BeginScrollView(userScroll,GUILayout.Height(137));
                foreach (var account in adminUsers.usuarios)
                    if (account != null) Detail($"{account.usuario}  ·  {account.alias}  ·  {account.rol}  ·  {LocalDate(account.ultimoAcceso)}");
                GUILayout.EndScrollView();
            }
            if (match == null)
            {
                Row(() =>
                {
                    if (Button("Exhibición LAN",true,!game.Access.Busy)) BeginExhibition(false);
                    if (Button("Exhibición online",false,!game.Access.Busy)) BeginExhibition(true);
                });
            }
            else if (game.Spectating)
            {
                DrawSpectatorControls(match);
            }
            if (adminStatus != null && Button("Ubicación de SQLite",false,!string.IsNullOrEmpty(adminStatus.database)))
            {
                string directory = Path.GetDirectoryName(adminStatus.database);
                if (Directory.Exists(directory)) Application.OpenURL(new Uri(directory).AbsoluteUri);
                else game.Message = "La base está en el equipo que ejecuta el servidor.";
            }
            GUILayout.EndScrollView();
            if (Button("Volver al menú")) { if (match != null) game.Leave(false); else game.Navigate(GamePage.Menu); }
        }

        void DrawIndependentSpectator()
        {
            Header("Anfitrión espectador", "Modo Independiente");
            if (!game.CanHostIndependentSpectator)
            {
                if (Button("Volver")) game.Navigate(GamePage.Menu);
                return;
            }
            if (!game.CanManageSpectatorRoom)
            {
                Row(() =>
                {
                    if (Button("Crear sala LAN", true)) BeginIndependentRoom(false);
                    if (Button("Crear sala Online")) BeginIndependentRoom(true);
                });
                if (Button("Volver")) game.Navigate(GamePage.Menu);
                return;
            }
            var match = game.Frame;
            Detail($"{match.rules.room}    ·    {match.ConnectedCount}/{match.rules.capacity}    ·    {Clock(match.remaining)}");
            DrawSpectatorControls(match);
            if (confirmLeave)
            {
                if (Button("Confirmar cierre de sala")) game.Leave(false);
                if (Button("Cancelar")) confirmLeave = false;
            }
            else if (Button("Cerrar sala")) confirmLeave = true;
        }

        void BeginIndependentRoom(bool online)
        {
            if (!game.CanHostIndependentSpectator) return;
            game.SelectNetwork(online, SpectatorHostMode.Independent);
            if (game.HostMode == SpectatorHostMode.Independent) game.Navigate(GamePage.Create);
        }

        void DrawSpectatorControls(DuelFrame match)
        {
            Row(() =>
            {
                string view = match.phase == MatchPhase.Lobby ? "Sala" : game.Projecting ? "Ver en ventana principal" : "Ver partida";
                if (Button(view, true))
                {
                    if (match.InArena && game.Projecting) game.ToggleProjection();
                    ViewSpectatorMatch();
                }
                if (Button("Nueva ronda", false, match.phase != MatchPhase.Lobby)) game.AdminNextRound();
            });
            Row(() =>
            {
                if (Button(game.Projecting ? "Detener proyección" : "Proyectar", true)) game.ToggleProjection();
                if (Button("Finalizar partida", false, match.InCombat && !game.Access.Busy)) game.AdminFinish();
            });
            if (game.Observer is not { } observer) return;
            Row(() =>
            {
                if (Button("Vista dual",observer.Dual)) observer.Mode = SpectatorDirector.View.Dual;
                if (Button("Cámara libre",observer.Free)) observer.Mode = SpectatorDirector.View.FreeCamera;
                if (Button("Cenital",observer.Tactical)) observer.Mode = SpectatorDirector.View.Tactical;
                if (Button("Automática",observer.Mode == SpectatorDirector.View.Automatic)) observer.Mode = SpectatorDirector.View.Automatic;
            });
            if (!observer.Dual) return;
            Row(() =>
            {
                DrawObserverSide(SpectatorDirector.Side.Left,"Izquierda");
                DrawObserverSide(SpectatorDirector.Side.Right,"Derecha");
            });

            void DrawObserverSide(SpectatorDirector.Side side,string title)
            {
                GUILayout.BeginVertical(GUILayout.Width(266));
                Detail(title);
                int target = observer.TargetFor(side);
                if (Button(target >= 0 ? OperatorPalette.Alias(match,target) + "  ›" : "Elegir combatiente"))
                    observer.Cycle(match,side,1);
                if (Button(observer.FirstPerson(side) ? "Primera persona  ↔" : "Tercera persona  ↔"))
                    observer.TogglePerspective(side);
                GUILayout.EndVertical();
            }
        }

        void ViewSpectatorMatch()
        {
            var match = game.Frame;
            if (match == null) return;
            game.Navigate(match.phase == MatchPhase.Lobby ? GamePage.Lobby : match.phase == MatchPhase.Finished ? GamePage.Results : GamePage.Arena);
        }

        void BeginExhibition(bool online)
        {
            game.Access.AdminStatus((status,error) =>
            {
                if (error != null || status == null) { game.Message = error ?? "No se pudo verificar el rol."; return; }
                adminStatus = status;
                room = "Exhibición BLACK SECTOR";
                ApplyPreset(0);
                game.SelectNetwork(online,SpectatorHostMode.Exhibition);
                game.Navigate(GamePage.Create);
            });
        }

        void ApplyPreset(int preset)
        {
            minutes = new[] { "3", "5", "10" }[preset];
            limit = new[] { "15", "20", "30" }[preset];
            respawn = "3";
            sudden = preset != 0;
        }
    }
}
