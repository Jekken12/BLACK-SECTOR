using UnityEngine;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
        LoadoutCardArt loadoutArt;
        Texture2D hitMark;
        GUIStyle cardTitle, cardText, feedLeft, feedRight;

        void DrawLoadouts(bool respawning)
        {
            float y = respawning ? 383 : 164;
            float height = respawning ? 205 : 296;
            int selected = game.PreferredLoadout;
            cardTitle ??= new GUIStyle(label) { fontSize = 23, alignment = TextAnchor.MiddleLeft };
            cardText ??= new GUIStyle(note) { fontSize = 15, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            const float cardWidth = 407, gap = 20;
            float startX = (1280 - (LoadoutCatalog.Count * cardWidth + (LoadoutCatalog.Count - 1) * gap)) / 2;
            var back = new Rect(startX - 19, y - 8, 1280 - 2 * (startX - 19), height + (respawning ? 71 : 134));
            Fill(back, new Color(0.035f,0.041f,0.043f,.95f));
            Fill(new Rect(back.x, back.y, 82, 2), Orange);
            GUI.Label(new Rect(startX,y,540,44), "SELECCIONAR EQUIPAMIENTO", respawning ? label : heading);
            if (respawning || game.ReturnPage != GamePage.Arena)
            {
                int approved = game.Frame.players[game.Slot].selectedLoadout;
                string status = respawning ? $"Reaparición en {Mathf.CeilToInt(game.Frame.Fighter(game.Slot).respawn)} s" : "Sala de espera";
                if (approved != selected) status += " · Confirmando selección";
                GUI.Label(new Rect(763,y,300,38),status,cardText);
            }
            for (int i = 0; i < LoadoutCatalog.Count; i++)
            {
                var loadout = LoadoutCatalog.For(i);
                float offset = !respawning && !game.Options.reducedMotion ? (1 - Mathf.Clamp01((Time.unscaledTime - pageChangedAt) * 6)) * (9 + 3 * i) : 0;
                var card = new Rect(startX + (cardWidth + gap) * i, y + 54 + offset, cardWidth, height);
                bool active = i == selected;
                bool hovered = card.Contains(Event.current.mousePosition);
                Fill(card, active ? new Color(.095f,.15f,.085f) : hovered ? new Color(.14f,.15f,.155f) : Card);
                float edge = active ? 3 : 1;
                Fill(new Rect(card.x,card.y,card.width,edge), active ? Green : Edge);
                float imageHeight = respawning ? 89 : 169;
                Fill(new Rect(card.x + 8, card.y + 8, card.width - 16, imageHeight + 4), new Color(.20f, .21f, .22f));
                if (loadoutArt?.images != null && i < loadoutArt.images.Length && Event.current.type == EventType.Repaint)
                    loadoutArt.images[i].Draw(new Rect(card.x + 12, card.y + 10, card.width - 24, imageHeight));
                float titleY = card.y + imageHeight + 14;
                GUI.Label(new Rect(card.x + 13,titleY,card.width - 26,27),loadout.Name,cardTitle);
                GUI.Label(new Rect(card.x + 14,titleY + 29,card.width - 28,22),game.weapons[loadout.Primary].title,cardText);
                GUI.Label(new Rect(card.x + 14,titleY + 51,card.width - 28,22),"Pistola",cardText);
                GUI.Label(new Rect(card.x + 14,titleY + 75,card.width - 28,22),loadout.Description,cardText);
                if (active) Fill(new Rect(card.xMax - 20,card.y + 13,7,7), Green);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) game.SelectLoadout(i);
            }
            if (!respawning && GUI.Button(new Rect(startX,y + height + 73,220,44),"Volver",primary)) game.CloseSecondary();
        }

        void DrawHitMarker(bool headshot)
        {
            if (hitMark == null)
            {
                const int size = 29;
                hitMark = new Texture2D(size,size,TextureFormat.RGBA32,false) { filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - 14), dy = Mathf.Abs(y - 14);
                    if (dx >= 5 && dx <= 12 && Mathf.Abs(dx - dy) <= 1)
                        pixels[y * size + x] = new Color32(255,255,255,255);
                }
                hitMark.SetPixels32(pixels);
                hitMark.Apply(false,true);
            }
            var color = GUI.color;
            if (headshot) GUI.color = Red;
            GUI.DrawTexture(new Rect(625.5f,345.5f,29,29),hitMark);
            GUI.color = color;
        }
    }
}
