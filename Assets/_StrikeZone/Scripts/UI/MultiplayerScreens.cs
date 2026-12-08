using UnityEngine;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
        static readonly string[] LanChoices = { "CREAR PARTIDA", "BUSCAR PARTIDAS", "CONECTARSE POR IP", "VOLVER" };
        int capacity = 8;
        Vector2 rosterScroll;

        bool privateRoom;

        void DrawNetwork()
        {
            GUI.Label(new Rect(72,155,515,51),game.OnlineSelected ? "JUGAR ONLINE" : "JUGAR EN LAN",heading);
            string region = string.IsNullOrEmpty(game.Region) ? "AUTOMÁTICA" : game.Region.ToUpperInvariant();
            string[] choices = game.OnlineSelected
                ? new[] { "CREAR PARTIDA", "BUSCAR PARTIDAS", "UNIRSE MEDIANTE CÓDIGO", "REGIÓN · " + region, "VOLVER" } : LanChoices;
            for (int i = 0; i < choices.Length; i++)
                if (Floating(new Rect(72,226 + i * 47,490,43),choices[i],i)) OpenNetwork(i);
        }

        void OpenNetwork(int index)
        {
            if (index == 0) game.Navigate(GamePage.Create);
            else if (index == 1) game.Search();
            else if (index == 2) game.Navigate(GamePage.Join);
            else if (index == 3 && game.OnlineSelected) game.ChangeRegion();
            else game.Navigate(GamePage.Menu);
        }

        void DrawLoading()
        {
            DrawIdentity();
            string title = game.Page == GamePage.Menu ? "REGRESANDO AL MENÚ" : game.Training ? "CAMPO DE ENTRENAMIENTO" :
                game.OnlineSelected ? "ENTRADA ONLINE" : game.Page == GamePage.Join ? "CONEXIÓN LAN" : "ARENA INDUSTRIAL";
            GUI.Label(new Rect(72,254,560,54),title,heading);
            GUI.Label(new Rect(72,310,550,38),game.Message ?? "Preparando armas, cámaras e iluminación…",note);
            Fill(new Rect(72,360,380,3),Edge);
            if (game.Loading) Fill(new Rect(72,360,380 * game.LoadProgress,3),Green);
            else
            {
                float position = game.Options.reducedMotion ? 0 : Mathf.PingPong(Time.unscaledTime * 210,305);
                Fill(new Rect(72 + position,360,75,3),Green);
            }
            GUI.Label(new Rect(72,387,560,45),"Pulsa Tab durante la partida para ver la clasificación.",note);
        }

        void DrawRoster(DuelFrame match)
        {
            rosterScroll = GUILayout.BeginScrollView(rosterScroll,GUILayout.Height(166));
            for (int slot = 0; slot < match.rules.ConnectionCapacity; slot++)
            {
                var player = match.players[slot];
                string participant = player.connected ? player.name : "Espacio libre";
                string state = player.connected ? (player.ready ? "LISTO" : "ESPERANDO") : "·";
                string host = slot == 0 ? " · anfitrión" : "";
                if (player.connected && player.latency > 0) state += $"  {player.latency:0} ms";
                if (player.spectator) state = "ESPECTADOR";
                else if (player.connected) state += " · " + LoadoutCatalog.For(player.selectedLoadout).Name;
                string number = player.spectator ? "—" : (slot + (match.rules.exhibition ? 0 : 1)).ToString("00");
                Row(() =>
                {
                    GUILayout.Label($"{number}    {participant}{host}    {state}",player.ready ? floatingHot : note,GUILayout.Width(385));
                    if (game.Spectating && slot > 0 && player.connected && Button("Expulsar",false,!game.Access.Busy)) game.AdminKick(slot);
                });
            }
            GUILayout.EndScrollView();
        }
    }
}
