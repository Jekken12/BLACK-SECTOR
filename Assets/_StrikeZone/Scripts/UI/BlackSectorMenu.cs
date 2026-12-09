using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
#if UNITY_EDITOR
        public static Func<Texture2D> EditorWallpaper;
        public static Func<Font> EditorFont;
#endif
        Texture2D wallpaper, selection;
        Font brandFont;
        GUIStyle floating, floatingHot;
        int keyboardSelection, hoverSelection = -1;
        float hoveredSince;
        static readonly string[] MainLabels = {
            "JUGAR ONLINE", "JUGAR EN LAN", "CAMPO DE ENTRENAMIENTO", "MI PERFIL", "ESTADÍSTICAS",
            "CONFIGURACIÓN", "CONTROLES", "CRÉDITOS", "CERRAR SESIÓN", "SALIR"
        };
        public void InitIdentity()
        {
            wallpaper = Resources.Load<Texture2D>("BlackSector/MenuBackground");
            brandFont = Resources.Load<Font>("BlackSector/Barlow-Bold");
#if UNITY_EDITOR
            if (wallpaper == null) wallpaper = EditorWallpaper?.Invoke();
            if (brandFont == null) brandFont = EditorFont?.Invoke();
#endif
        }

        void DrawWallpaper()
        {
            var screen = new Rect(0,0,Screen.width,Screen.height);
            Fill(screen,Ink);
            if (wallpaper == null || game.Page == GamePage.Splash) return;
            float aspect = screen.width / screen.height;
            float imageAspect = (float)wallpaper.width / wallpaper.height;
            var uv = new Rect(0,0,1,1);
            if (aspect < imageAspect)
            {
                uv.width = aspect / imageAspect;
                uv.x = (1 - uv.width) * .80f;
            }
            else
            {
                uv.height = imageAspect / aspect;
                uv.y = (1 - uv.height) * .58f;
            }
            var previous = GUI.color;
            float fade = game.Options.reducedMotion ? 1 : Mathf.SmoothStep(0,1,(Time.unscaledTime - openedAt) / .55f);
            GUI.color = new Color(1,1,1,fade);
            GUI.DrawTextureWithTexCoords(screen,wallpaper,uv);
            GUI.color = previous;
            GUI.DrawTexture(screen,scrim);
        }

        float openedAt;
        void DrawIdentity(bool splash = false)
        {
            float alpha = game.Options.reducedMotion ? 1 : Mathf.SmoothStep(0,1,(Time.unscaledTime - pageChangedAt) / .42f);
            var before = GUI.color;
            GUI.color = new Color(1,1,1,alpha);
            var origin = splash ? new Vector2(330,274) : new Vector2(72,38);
            Fill(new Rect(origin.x,origin.y + 17,4,50),Green);
            GUI.Label(new Rect(origin.x + 15,origin.y,650,73),LegacyData.Product,title);
            GUI.Label(new Rect(origin.x + 19,origin.y + 70,480,30),LegacyData.Subtitle + "  ·  EXHIBITION EDITION",note);
            GUI.color = before;
        }

        void DrawMainMenu()
        {
            var userProfile = game.Profiles.Current;
            if (userProfile == null) { game.Navigate(GamePage.Login); return; }
            GUI.Label(new Rect(936,45,290,32),userProfile.displayName,label);
            GUI.Label(new Rect(936,77,285,27),game.Access.Central ? "SERVIDOR CENTRAL" : "MODO INDEPENDIENTE",note);
            GUI.Label(new Rect(72,663,350,26),"VERSIÓN " + Application.version,note);
            if (confirmExit || confirmLogout)
            {
                GUI.Label(new Rect(72,195,470,48),confirmExit ? "¿Salir del juego?" : "¿Cerrar sesión?",heading);
                if (Floating(new Rect(70,262,392,41),"CONFIRMAR",0))
                {
                    if (confirmExit) Application.Quit();
                    else { game.Access.Logout(); game.Navigate(GamePage.Login); }
                }
                if (Floating(new Rect(70,310,392,41),"CANCELAR",1)) confirmExit = confirmLogout = false;
                return;
            }

            for (int i = 0; i < MainLabels.Length; i++)
                if (Floating(new Rect(72,167 + i * 43,405,40),MainLabels[i],i))
                    OpenMain(i);
            if (game.Access.IsAdmin && Floating(new Rect(72,603,420,40),"CENTRO DE ADMINISTRACIÓN",10))
                OpenAdministration();
            else if (game.CanHostIndependentSpectator && Floating(new Rect(72,603,420,40),"CREAR PARTIDA COMO ESPECTADOR",10))
                game.Navigate(GamePage.SpectatorRoom);
            if (!string.IsNullOrEmpty(game.Message)) GUI.Label(new Rect(72,685,620,35),game.Message,note);
        }

        void OpenMain(int index)
        {
            switch (index)
            {
                case 0: address = ""; game.SelectNetwork(true); break;
                case 1: address = "localhost"; game.SelectNetwork(false); break;
                case 2: game.StartTraining(); break;
                case 3:
                case 4: game.OpenSecondary(GamePage.Profile); break;
                case 5: game.OpenSecondary(GamePage.Settings); break;
                case 6: game.OpenSecondary(GamePage.Controls); break;
                case 7: game.OpenSecondary(GamePage.Credits); break;
                case 8: confirmLogout = true; keyboardSelection = 0; break;
                case 9: confirmExit = true; keyboardSelection = 0; break;
                case 10:
                    if (game.Access.IsAdmin) OpenAdministration();
                    else if (game.CanHostIndependentSpectator) game.Navigate(GamePage.SpectatorRoom);
                    break;
            }
        }

        void MenuKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (game.Page != GamePage.Menu && game.Page != GamePage.Network) return;
            int count = game.Page == GamePage.Menu ? (confirmExit || confirmLogout ? 2 :
                game.Access.IsAdmin || game.CanHostIndependentSpectator ? 11 : 10) : (game.OnlineSelected ? 5 : 4);
            int step = keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                keyboardSelection = (keyboardSelection + count + step) % count;
                Click(.13f);
            }
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                Click(.44f);
                if (game.Page == GamePage.Network) OpenNetwork(keyboardSelection);
                else if (confirmExit || confirmLogout)
                {
                    if (keyboardSelection == 1) confirmExit = confirmLogout = false;
                    else if (confirmExit) Application.Quit();
                    else { game.Access.Logout(); game.Navigate(GamePage.Login); }
                }
                else OpenMain(keyboardSelection);
            }
        }

        bool Floating(Rect rect, string text, int index)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            if (hovered && hoverSelection != index && Event.current.type == EventType.Repaint)
            {
                hoverSelection = keyboardSelection = index;
                hoveredSince = Time.unscaledTime;
                Click(.13f);
            }
            if (Event.current.type == EventType.Repaint && !hovered && hoverSelection == index) hoverSelection = -1;
            bool selected = hovered || keyboardSelection == index;
            float elapsed = Time.unscaledTime - pageChangedAt - index * .029f;
            float fade = game.Options.reducedMotion ? 1 : Mathf.SmoothStep(0,1,elapsed / .21f);
            if (fade <= 0 && Event.current.type == EventType.Repaint) return false;
            var previous = GUI.color;
            GUI.color = new Color(1,1,1,fade);
            if (selected)
            {
                float glow = game.Options.reducedMotion ? .72f : .76f + Mathf.Sin(Time.unscaledTime * 2.3f) * .16f;
                GUI.DrawTexture(rect,selection);
                Fill(new Rect(rect.x,rect.y + 4,2,rect.height - 8),new Color(Green.r,Green.g,Green.b,glow));
            }
            bool pressed = GUI.Button(rect,GUIContent.none,GUIStyle.none);
            float shift = selected ? (game.Options.reducedMotion ? 8 : Mathf.Lerp(2,8,(Time.unscaledTime-hoveredSince)/.18f)) : 0;
            GUI.Label(new Rect(rect.x + 13 + shift,rect.y,rect.width - 22,rect.height),text,selected ? floatingHot : floating);
            GUI.color = previous;
            if (pressed) Click(.44f);
            return pressed;
        }

        void Click(float gain) => uiAudio.PlayOneShot(importedClick != null ? importedClick : click, game.Options.ui * gain);
    }
}
