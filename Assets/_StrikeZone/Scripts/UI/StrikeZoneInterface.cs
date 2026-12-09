using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface : MonoBehaviour
    {
        static readonly Color Ink = new(.031f,.031f,.031f);
        static readonly Color Card = new(.098f,.106f,.114f);
        static readonly Color Edge = new(.224f,.239f,.251f);
        static readonly Color White = new(.898f,.898f,.898f);
        static readonly Color Muted = new(.68f,.68f,.68f);
        static readonly Color Orange = new(.522f,1f,.259f);
        static readonly Color Green = new(.471f,.875f,.220f);
        static readonly Color Red = new(1f,.33f,.32f);
        StrikeZoneGame game;
        GUIStyle title, heading, label, note, button, primary, field, toggle, centered;
        readonly System.Collections.Generic.List<Texture2D> textures = new();
        AudioSource uiAudio, menuAudio;
        AudioClip click, theme, victory, defeat, importedClick = null;
        Texture2D scrim, panelTexture;
        float pageChangedAt;
        bool menuStarted;
#if UNITY_EDITOR
        public static Func<OperatorVisual> InternalAudio;
#endif
        string user, password = "", display = "", confirmation = "";
        string room = "Arena industrial", address = "localhost", port = "7777", minutes = "5", limit = "10", respawn = "3";
        bool reveal, remember, sudden = true, confirmExit, confirmLogout, confirmLeave, resultSoundPlayed;
        Vector2 settingsScroll, searchScroll;
        GamePage lastPage;
        bool textFieldFocused, clearTextFocus;
        const string TextFieldPrefix = "StrikeZone.Text.";

        void Awake()
        {
            game = GetComponent<StrikeZoneGame>();
            loadoutArt = Resources.Load<LoadoutCardArt>(LoadoutCardArt.ResourcePath);
            user = PlayerPrefs.GetString("sz.username", "");
            remember = user.Length > 0;
            uiAudio = gameObject.AddComponent<AudioSource>();
            menuAudio = gameObject.AddComponent<AudioSource>();
            menuAudio.loop = true;
            menuAudio.volume = 0;
            CreateAudio();
            InitIdentity();
            pageChangedAt = openedAt = Time.unscaledTime;
            var audio = Resources.Load<OperatorVisual>("BlackSector/OperatorVisual");
#if UNITY_EDITOR
            if (audio == null) audio = InternalAudio?.Invoke();
#endif
            menuAudio.spatialBlend = 0;
            if (audio != null)
            {
                importedClick = audio.menuClick;
                uiAudio.outputAudioMixerGroup = audio.interfaceGroup;
            }
        }

        void Update()
        {
            if (game.Options == null) return;
            UpdatePageState();
            var keyboard = Keyboard.current;
            bool back = keyboard?.escapeKey.wasPressedThisFrame == true ||
                (game.Page == GamePage.Arena || game.Spectating && game.Page == game.SpectatorPanel) &&
                game.Options.Controls.Pressed(keyboard, DuelControl.Pause);
            if (back) NavigateBack();
            else
            {
                UpdateBindingCapture();
                MenuKeys();
            }
            bool menu = game.Training && game.Options.trainingMusic ||
                game.Frame?.InArena != true && game.Page != GamePage.Arena && game.Page != GamePage.Results;
            if (menu && !menuAudio.isPlaying)
            {
                if (menuStarted) menuAudio.UnPause();
                else { menuAudio.Play(); menuStarted = true; }
            }
            menuAudio.volume = Mathf.MoveTowards(menuAudio.volume,menu ? game.Options.music : 0,Time.unscaledDeltaTime * .45f);
            if (!menu && menuAudio.isPlaying && menuAudio.volume <= 0) menuAudio.Pause();
            if (game.Page != GamePage.Results) resultSoundPlayed = false;
            else if (!resultSoundPlayed && game.Frame != null)
            {
                resultSoundPlayed = true;
                uiAudio.PlayOneShot(game.Frame.winner == game.Slot ? victory : defeat, game.Options.ui * .5f);
            }
        }

        void OnGUI()
        {
            if (game.Profiles == null || Screen.width <= 0 || Screen.height <= 0) return;
            Styles();
            UpdatePageState();
            if (clearTextFocus)
            {
                GUIUtility.keyboardControl = 0;
                clearTextFocus = false;
            }
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var previous = GUI.matrix;
            if (game.Page != GamePage.Arena || game.Presentation?.VisualReady != true) DrawWallpaper();
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) * .5f,
                (Screen.height - 720 * scale) * .5f,0), Quaternion.identity, Vector3.one * scale);
            if (game.Page == GamePage.Arena) DrawArena();
            else if (game.Page == GamePage.Loadout) DrawLoadouts(false);
            else if (game.Loading || game.Page == GamePage.Join && game.Lan.Active && !game.Lan.Connected) DrawLoading();
            else
            {
                DrawIdentity(game.Page == GamePage.Splash);
                if (game.Page == GamePage.Menu) DrawMainMenu();
                else if (game.Page == GamePage.Network) DrawNetwork();
                else if (game.Page != GamePage.Splash)
                {
                    float slide = 7 * Mathf.Clamp01(1 - (Time.unscaledTime - pageChangedAt) / .18f);
                    if (game.Options.reducedMotion) slide = 0;
                    GUILayout.BeginArea(new Rect(72,155 + slide,568,517));
                    switch (game.Page)
                    {
                        case GamePage.Login: DrawLogin(); break;
                        case GamePage.Register: DrawRegister(); break;
                        case GamePage.Guest: DrawGuest(); break;
                        case GamePage.Admin: DrawAdministration(); break;
                        case GamePage.SpectatorRoom: DrawIndependentSpectator(); break;
                        case GamePage.Create: DrawCreate(); break;
                        case GamePage.Search: DrawSearch(); break;
                        case GamePage.Join: DrawJoin(); break;
                        case GamePage.Lobby: DrawLobby(); break;
                        case GamePage.Profile: DrawProfile(); break;
                        case GamePage.Settings: DrawSettings(); break;
                        case GamePage.Controls: DrawControls(); break;
                        case GamePage.Credits: DrawCredits(); break;
                        case GamePage.Results: DrawResults(); break;
                    }
                    GUILayout.FlexibleSpace();
                    if (!string.IsNullOrEmpty(game.Message)) Detail(game.Message);
                    GUILayout.EndArea();
                }
                else GUI.Label(new Rect(355,395,480,55), "Iniciando…", note);
            }
            GUI.matrix = previous;
            textFieldFocused = GUI.GetNameOfFocusedControl()?.StartsWith(TextFieldPrefix, StringComparison.Ordinal) == true;
        }

        void UpdatePageState()
        {
            if (lastPage == game.Page) return;
            clearTextFocus = true;
            textFieldFocused = false;
            password = confirmation = "";
            reveal = false;
            confirmExit = confirmLogout = confirmLeave = false;
            lastPage = game.Page;
            pageChangedAt = Time.unscaledTime;
            keyboardSelection = 0;
            hoverSelection = -1;
        }

        void NavigateBack()
        {
            if (bindingIndex >= 0 && game.Page == GamePage.Controls) { bindingIndex = -1; return; }
            if (lastPage == game.Page && textFieldFocused) { clearTextFocus = true; return; }
            if (lastPage == game.Page && (confirmExit || confirmLogout || confirmLeave))
            {
                confirmExit = confirmLogout = confirmLeave = false;
                return;
            }
            switch (game.Page)
            {
                case GamePage.Menu: OpenMain(9); break;
                case GamePage.Login: confirmExit = true; break;
                case GamePage.Register:
                case GamePage.Guest:
                    if (!game.Access.Busy) game.Navigate(GamePage.Login);
                    break;
                case GamePage.Network: game.Navigate(GamePage.Menu); break;
                case GamePage.Create: BackFromCreate(); break;
                case GamePage.Search: game.Navigate(GamePage.Network); break;
                case GamePage.Join: game.CancelJoin(joinReturnPage); break;
                case GamePage.Profile:
                case GamePage.Settings:
                case GamePage.Controls:
                case GamePage.Credits:
                case GamePage.Loadout: game.CloseSecondary(); break;
                case GamePage.Lobby:
                    if (game.Spectating) game.Navigate(game.SpectatorPanel);
                    else confirmLeave = true;
                    break;
                case GamePage.Arena:
                    if (game.Spectating) game.Navigate(game.SpectatorPanel);
                    else game.TogglePause();
                    break;
                case GamePage.Admin:
                case GamePage.SpectatorRoom:
                    if (!game.Spectating) game.Navigate(GamePage.Menu);
                    else if (game.CanManageSpectatorRoom && !game.Projecting) ViewSpectatorMatch();
                    break;
                case GamePage.Results:
                    if (game.Lan.Active) ReturnToLobby();
                    else game.Leave(false);
                    break;
            }
        }

        void DrawLogin()
        {
            Header("Iniciar sesión", "EXHIBITION EDITION");
            DrawAccessMode();
            user = Field("Nombre de usuario", user, 24);
            password = Secret("Contraseña", password);
            reveal = GUILayout.Toggle(reveal, "Mostrar contraseña", toggle);
            remember = GUILayout.Toggle(remember, "Recordar el nombre de usuario", toggle);
            if (Button("Iniciar sesión",true,!game.Access.Busy))
            {
                game.Access.Login(user,password,OnSignedIn);
                password = "";
            }
            Row(() =>
            {
                if (Button("Crear cuenta",false,!game.Access.Busy)) game.Navigate(GamePage.Register);
                if (Button("Jugar como invitado",false,!game.Access.Busy)) game.Navigate(GamePage.Guest);
                if (Button(confirmExit ? "Confirmar salida" : "Salir"))
                {
                    if (confirmExit) Application.Quit();
                    else confirmExit = true;
                }
            });
        }

        void DrawRegister()
        {
            Header("Crear cuenta", "El adversario verá tu nombre visible durante el duelo.");
            display = Field("Nombre visible", display, 24);
            user = Field("Nombre de usuario", user, 24);
            password = Secret("Contraseña · mínimo 10 caracteres", password);
            confirmation = Secret("Confirmar contraseña", confirmation);
            reveal = GUILayout.Toggle(reveal, "Mostrar contraseñas", toggle);
            if (Button("Registrarse y entrar",true,!game.Access.Busy))
            {
                game.Access.Register(display,user,password,confirmation,OnSignedIn);
                password = confirmation = "";
            }
            if (Button("Volver",false,!game.Access.Busy)) { password = confirmation = ""; game.Navigate(GamePage.Login); }
        }

        void Header(string main, string sub)
        {
            GUILayout.Label(main, heading);
            GUILayout.Label(sub, note);
            GUILayout.Space(14);
        }

        void Detail(string value) => GUILayout.Label(value, note);
        string Field(string prompt, string value, int length)
        {
            Detail(prompt);
            GUI.SetNextControlName(TextFieldPrefix + prompt);
            return GUILayout.TextField(value ?? "", length, field, GUILayout.Height(32));
        }

        string Secret(string prompt, string value)
        {
            Detail(prompt);
            GUI.SetNextControlName(TextFieldPrefix + prompt);
            return reveal ? GUILayout.TextField(value, 128, field, GUILayout.Height(32)) :
                GUILayout.PasswordField(value, '•', 128, field, GUILayout.Height(32));
        }

        float Slider(string prompt, float value, float minimum, float maximum)
        {
            Detail(prompt + "    " + value.ToString("0.00"));
            return GUILayout.HorizontalSlider(value, minimum, maximum, GUILayout.Height(15));
        }

        static void Row(Action action)
        {
            GUILayout.BeginHorizontal();
            action();
            GUILayout.EndHorizontal();
        }

        bool Button(string text, bool accent = false, bool enabled = true)
        {
            var old = GUI.enabled;
            GUI.enabled = old && enabled;
            var color = GUI.color;
            if (!GUI.enabled) GUI.color = new Color(.55f,.55f,.55f,.72f);
            bool pressed = GUILayout.Button(text, accent ? primary : button, GUILayout.ExpandWidth(true), GUILayout.Height(39));
            GUI.enabled = old;
            GUI.color = color;
            if (pressed) uiAudio.PlayOneShot(importedClick != null ? importedClick : click, game.Options.ui * .44f);
            return pressed;
        }

        static string Clock(float seconds) { int n = Mathf.CeilToInt(seconds); return $"{n / 60:00}:{n % 60:00}"; }
        static string LocalDate(string value) => DateTime.TryParse(value, out var date) ? date.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : "—";
        static string Combine(string first, string second) => string.IsNullOrEmpty(second) ? first : first + " " + second;

        void Styles()
        {
            if (button != null) return;
            BuildBackplates();
            title = Text(63, FontStyle.Bold, White);
            if (brandFont != null) title.font = brandFont;
            floating = Text(24,FontStyle.Bold,White);
            floatingHot = Text(24,FontStyle.Bold,Orange);
            if (brandFont != null) floating.font = floatingHot.font = brandFont;
            heading = Text(32, FontStyle.Bold, White);
            label = Text(18, FontStyle.Bold, White);
            note = Text(16, FontStyle.Normal, Muted);
            note.wordWrap = true;
            centered = Text(24, FontStyle.Bold, White);
            centered.alignment = TextAnchor.MiddleCenter;
            button = ButtonStyle(Color.clear, new Color(.471f,.875f,.22f,.15f), new Color(.471f,.875f,.22f,.24f), White);
            primary = ButtonStyle(Color.clear, new Color(.471f,.875f,.22f,.15f), new Color(.471f,.875f,.22f,.24f), Orange);
            field = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 17, padding = new RectOffset(9,9,6,5), margin = new RectOffset(0,0,0,6)
            };
            var background = Pixel(new Color(.031f,.031f,.031f,.79f));
            foreach (var state in new[] { field.normal, field.hover, field.active, field.focused })
            {
                state.background = background;
                state.textColor = White;
            }
            field.focused.background = Pixel(new Color(.16f,.22f,.12f,.89f));
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 16 };
            toggle.normal.textColor = toggle.onNormal.textColor = White;
        }

        void BuildBackplates()
        {
            selection = Backplate(128,2,(u,_) => new Color(Green.r,Green.g,Green.b,.20f * (1 - u) * (1 - u)));
            scrim = Backplate(160,90,(u,v) => new Color(.012f,.022f,.032f,
                Mathf.Clamp01(.43f * (1-u) * (1-u) + Mathf.Abs(v - .52f) * .12f)));
            panelTexture = Backplate(2,128,(_,v) => Color.Lerp(new Color(.045f,.059f,.071f),new Color(.117f,.146f,.165f),v));
        }

        Texture2D Backplate(int width, int height, Func<float,float,Color> color)
        {
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false);
            var data = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) data[y * width + x] = color(x / (float)(width - 1),y / (float)(height - 1));
            texture.SetPixels(data);
            texture.Apply(false,true);
            textures.Add(texture);
            return texture;
        }

        static GUIStyle Text(int size, FontStyle weight, Color color)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, richText = false };
            style.normal.textColor = color;
            return style;
        }

        GUIStyle ButtonStyle(Color normal, Color hover, Color pressed, Color text)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16, fontStyle = FontStyle.Bold, border = new RectOffset(), richText = false,
                margin = new RectOffset(0,6,4,4)
            };
            style.normal.background = Pixel(normal);
            style.focused.background = style.hover.background = Pixel(hover);
            style.active.background = Pixel(pressed);
            style.normal.textColor = style.hover.textColor = style.focused.textColor = style.active.textColor = text;
            return style;
        }

        Texture2D Pixel(Color color)
        {
            var image = new Texture2D(1,1);
            image.SetPixel(0,0,color);
            image.Apply();
            textures.Add(image);
            return image;
        }

        static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void CreateAudio()
        {
            const int rate = 22050;
            var data = new float[1800];
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Sin(i * .19f) * Mathf.Exp(-i / 290f) * Mathf.Min(1,i / 35f);
            click = AudioClip.Create("Interfaz", data.Length, 1, rate, false);
            click.SetData(data, 0);
            data = new float[rate * 8];
            float[] notes = { 55, 65.406f, 73.416f, 82.407f };
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float frequency = notes[(int)(t / 2) % 4];
                data[i] = Mathf.Sin((t % 2) * Mathf.PI / 2) *
                    (.22f * Mathf.Sin(t * 2 * Mathf.PI * frequency) + .08f * Mathf.Sin(t * 3 * Mathf.PI * frequency));
            }
            theme = AudioClip.Create("Vigilancia", data.Length, 1, rate, false);
            theme.SetData(data, 0);
            menuAudio.clip = Resources.Load<AudioClip>("Exhibition/FinalCombatMenu") ?? theme;
            victory = ResultSound("Victoria", new[] { 392f, 493.88f, 587.33f });
            defeat = ResultSound("Fin del duelo", new[] { 369.99f, 311.13f, 246.94f });
        }

        static AudioClip ResultSound(string name, float[] notes)
        {
            const int rate = 22050;
            const int beat = rate / 5;
            var data = new float[beat * notes.Length];
            for (int i = 0; i < data.Length; i++)
            {
                float phase = (i % beat) / (float)beat;
                data[i] = Mathf.Sin(i * 2 * Mathf.PI * notes[i / beat] / rate) * Mathf.Sin(phase * Mathf.PI) * .32f;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (hitMark != null) Destroy(hitMark);
            foreach (var texture in textures) Destroy(texture);
            if (click != null) Destroy(click);
            if (theme != null) Destroy(theme);
            if (victory != null) Destroy(victory);
            if (defeat != null) Destroy(defeat);
        }
    }
}
