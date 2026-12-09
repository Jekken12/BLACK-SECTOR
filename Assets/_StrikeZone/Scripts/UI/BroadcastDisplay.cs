using UnityEngine;
using UnityEngine.UI;

namespace StrikeZone
{
    public sealed class BroadcastDisplay : MonoBehaviour
    {
        StrikeZoneGame game;
        Canvas canvas;
        Text header, status, identity, winner;
        readonly Text[] standings = new Text[DuelFrame.MaxPlayers];
        readonly TextGenerator feedNames = new();
        readonly FeedRow[] feed = new FeedRow[KillFeedLayout.Rows];

        sealed class FeedRow
        {
            public RawImage Background, Icon;
            public Text Attacker, Victim;
        }
        RawImage backing, tactical;
        readonly Text[] markers = new Text[DuelFrame.MaxPlayers];
        float refreshAt;

        public static void Attach(StrikeZoneGame game)
        {
            var root = new GameObject("BLACK SECTOR · Transmisión",typeof(RectTransform));
            root.transform.SetParent(game.transform,false);
            root.AddComponent<BroadcastDisplay>().Initialize(game);
        }

        void Initialize(StrikeZoneGame owner)
        {
            game = owner;
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.targetDisplay = 1;
            canvas.sortingOrder = 120;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            backing = Panel("Fondo",new(0,0),new(1,1),new(.032f,.043f,.044f,1));
            header = Caption("BLACK SECTOR    /    EN DIRECTO",new(25,34),new(720,32),new(0,1),24,new(.52f,1,.26f));
            status = Caption("",new(25,75),new(900,95),new(0,1),19,Color.white);
            identity = Caption("",new(25,108),new(900,32),new(0,1),19,Color.white);
            winner = Caption("",new(25,-228),new(650,25),new(0,0),19,Color.white);
            for (int i = 0; i < standings.Length; i++)
                standings[i] = Caption("",new(25,0),new(620,24),new(0,0),19,Color.white);
            tactical = Panel("Vista táctica",new(.27f,.18f),new(.73f,.81f),new(.037f,.055f,.053f,.92f));
            tactical.enabled = false;
            for (int i = 0; i < feed.Length; i++)
            {
                var row = new FeedRow();
                row.Background = Panel("Eliminación",new(1,1),new(1,1),new(.039f,.049f,.050f,.86f));
                var rect = row.Background.rectTransform;
                rect.pivot = new Vector2(1,1);
                rect.sizeDelta = new Vector2(KillFeedLayout.Width,KillFeedLayout.Height);
                row.Attacker = FeedName(rect, 10, TextAnchor.MiddleRight);
                row.Victim = FeedName(rect, 224, TextAnchor.MiddleLeft);
                row.Icon = Panel("Arma",Vector2.zero,Vector2.one,Color.white);
                row.Icon.transform.SetParent(rect,false);
                row.Icon.rectTransform.anchorMin = row.Icon.rectTransform.anchorMax = new Vector2(0,1);
                row.Icon.rectTransform.pivot = new Vector2(0,1);
                row.Icon.rectTransform.anchoredPosition = new Vector2(172,-3);
                row.Icon.rectTransform.sizeDelta = new Vector2(45,25);
                feed[i] = row;
            }
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i] = Caption("",Vector2.zero,new(154,26),new(.5f,.5f),16,Color.white);
                markers[i].transform.SetParent(tactical.transform,false);
                markers[i].supportRichText = false;
                markers[i].enabled = false;
            }
        }

        void LateUpdate()
        {
            canvas.enabled = game.Projecting && game.Spectating;
            if (!canvas.enabled || Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .12f;
            var frame = game.Frame;
            var observer = game.Observer;
            if (frame == null) return;
            bool summary = frame.phase == MatchPhase.Lobby || frame.phase == MatchPhase.Finished && !game.HoldingFinalElimination;
            bool show = summary || observer?.Hud != false;
            header.enabled = status.enabled = show;
            identity.enabled = winner.enabled = false;
            foreach (var row in standings) row.enabled = false;
            DrawFeed(frame, show && !summary);
            backing.enabled = summary || game.Presentation?.VisualReady != true;
            tactical.enabled = show && !summary && observer?.Tactical == true;
            for (int i = 0; i < markers.Length; i++)
            {
                var player = frame.players[i];
                var marker = markers[i];
                marker.enabled = tactical.enabled && player.connected && !player.spectator && player.fighter.spawn > 0;
                if (!marker.enabled) continue;
                var bounds = observer.Bounds;
                var at = player.fighter.position;
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(
                    Mathf.InverseLerp(bounds.min.x,bounds.max.x,at.x),Mathf.InverseLerp(bounds.min.z,bounds.max.z,at.z));
                marker.rectTransform.pivot = new Vector2(.02f,.5f);
                marker.rectTransform.anchoredPosition = Vector2.zero;
                marker.text = "◆  " + OperatorPalette.Alias(frame,i);
                marker.color = OperatorPalette.ForSlot(i);
            }
            if (!show) return;
            int[] order = frame.Ranked();
            int target = observer?.Target ?? -1;
            status.text = MapCatalog.For(frame.rules.mapId).Name.ToUpperInvariant() + "    /    " +
                (frame.phase == MatchPhase.Lobby ? $"SALA DE ESPERA  {frame.ConnectedCount}/{frame.rules.capacity}" :
                frame.phase == MatchPhase.Finished ? "PARTIDA FINALIZADA" :
                frame.phase == MatchPhase.Countdown ? $"COMIENZA EN {Mathf.CeilToInt(frame.remaining)}" :
                $"{(int)frame.remaining / 60:00}:{(int)frame.remaining % 60:00}");
            if (target >= 0 && !summary)
            {
                var fighter = frame.Fighter(target);
                var ammo = $"   {fighter.magazine}/{fighter.reserve}";
                identity.enabled = true;
                identity.color = OperatorPalette.ForSlot(target);
                identity.text = $"{OperatorPalette.Alias(frame,target)}   ·   POS. {frame.Position(target,order)}    ·    PV {fighter.health}    ·    {game.weapons[fighter.weapon].title}{ammo}";
            }
            if (frame.phase == MatchPhase.Finished)
            {
                winner.enabled = true;
                winner.text = frame.winner >= 0 ? $"VICTORIA · {OperatorPalette.Alias(frame,frame.winner)}" : "EMPATE · POSICIONES COMPARTIDAS";
            }
            int count = summary || game.Scoreboard ? order.Length : Mathf.Min(3,order.Length);
            for (int i = 0; i < count; i++)
            {
                int slot = order[i];
                var fighter = frame.Fighter(slot);
                var row = standings[i];
                row.enabled = true;
                row.rectTransform.anchoredPosition = new Vector2(25, 23 + (count - 1 - i) * 24);
                row.color = OperatorPalette.ForSlot(slot);
                row.text = $"{frame.Position(slot,order):00}    {OperatorPalette.Alias(frame,slot)}    {fighter.kills} / {fighter.deaths}";
            }
        }

        void DrawFeed(DuelFrame frame, bool show)
        {
            for (int i = 0; i < feed.Length; i++)
            {
                var row = feed[i];
                int index = frame.feedCount - 1 - i;
                var item = index >= 0 ? frame.feed[index] : default;
                float age = frame.elapsed - item.at;
                bool visible = show && index >= 0 && age <= KillFeedLayout.Lifetime;
                row.Background.gameObject.SetActive(visible);
                if (!visible) continue;
                float opacity = KillFeedLayout.Opacity(age,game.Options.reducedMotion);
                row.Background.rectTransform.anchoredPosition = new Vector2(-24 + (1 - opacity) * 13,-34 - i * 35);
                row.Background.color = new Color(.039f,.049f,.050f,.86f * opacity);
                row.Icon.texture = KillFeedLayout.Icon(game.weapons[item.weapon]);
                row.Icon.enabled = row.Icon.texture != null;
                if (row.Icon.enabled)
                {
                    float height = Mathf.Min(25,45f * row.Icon.texture.height / row.Icon.texture.width);
                    row.Icon.rectTransform.sizeDelta = new Vector2(Mathf.Min(45,height * row.Icon.texture.width / row.Icon.texture.height),height);
                    row.Icon.rectTransform.anchoredPosition = new Vector2(194.5f - row.Icon.rectTransform.sizeDelta.x / 2,-(31 - height) / 2);
                }
                row.Icon.color = new Color(1,1,1,opacity);
                FitName(row.Attacker, frame.players[item.attacker].name);
                FitName(row.Victim, frame.players[item.victim].name);

                void FitName(Text name, string alias)
                {
                    name.fontSize = 17;
                    var settings = name.GetGenerationSettings(Vector2.zero);
                    settings.scaleFactor = 1;
                    float Measure(string value) => feedNames.GetPreferredWidth(value, settings);
                    while (settings.fontSize > 13 && Measure(alias) > KillFeedLayout.NameWidth - 3) settings.fontSize--;
                    name.fontSize = settings.fontSize;
                    name.text = KillFeedLayout.FitAlias(alias, KillFeedLayout.NameWidth - 3, Measure);
                    name.color = new Color(1,1,1,opacity);
                }
            }
        }

        Text FeedName(RectTransform parent, float x, TextAnchor alignment)
        {
            var label = Caption("",Vector2.zero,new(KillFeedLayout.NameWidth,29),new(0,1),17,Color.white);
            label.transform.SetParent(parent,false);
            label.rectTransform.anchoredPosition = new Vector2(x,-1);
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        RawImage Panel(string name,Vector2 min,Vector2 max,Color color)
        {
            var item = new GameObject(name,typeof(RectTransform));
            item.transform.SetParent(transform,false);
            var image = item.AddComponent<RawImage>();
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = min;
            image.rectTransform.anchorMax = max;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            return image;
        }

        Text Caption(string label,Vector2 offset,Vector2 dimensions,Vector2 anchor,int size,Color color,bool bottom = false)
        {
            var item = new GameObject("Rótulo",typeof(RectTransform));
            item.transform.SetParent(transform,false);
            var output = item.AddComponent<Text>();
            var rect = output.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(offset.x,-offset.y);
            rect.sizeDelta = dimensions;
            output.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            output.fontSize = size;
            output.fontStyle = FontStyle.Bold;
            output.alignment = bottom ? TextAnchor.LowerLeft : anchor.x > .5f ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            output.supportRichText = false;
            output.raycastTarget = false;
            output.color = color;
            output.text = label;
            var shadow = item.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2,-2);
            shadow.effectColor = new Color(0,0,0,.95f);
            return output;
        }
    }
}
