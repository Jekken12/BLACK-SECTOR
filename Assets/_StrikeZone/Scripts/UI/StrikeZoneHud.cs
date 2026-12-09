using UnityEngine;

namespace StrikeZone
{
    public sealed partial class StrikeZoneInterface
    {
        GUIStyle weaponLabel, mapSymbol, mapAlias;

        void DrawArena()
        {
            var frame = game.Frame;
            if (frame == null || game.Presentation?.VisualReady != true || frame.phase == MatchPhase.Loading)
            {
                DrawLoading();
                return;
            }
            if (game.Spectating && game.Observer is { } watcher)
            {
                DrawObserverHud(frame,watcher);
                return;
            }
            var crosshairColor = game.Presentation.TargetVisible ? new Color32(255,65,65,255) : new Color32(133,255,66,255);
            DrawKillFeed(frame);
            int slot = game.Slot;
            var local = frame.Fighter(slot);
            var ranked = frame.Ranked();
            int rank = frame.Position(slot,ranked);
            float time = Time.unscaledTime;
            if (game.Presentation.HurtUntil > time)
            {
                var danger = new Color(.78f,.05f,.025f,.35f);
                Fill(new Rect(0,0,1280,16), danger);
                Fill(new Rect(0,704,1280,16), danger);
                Fill(new Rect(0,16,15,688), danger);
                Fill(new Rect(1265,16,15,688), danger);
            }
            HudPanel(new Rect(400,23,480,69), Orange);
            if (!game.Training && frame.InCombat)
            {
                float total = frame.phase == MatchPhase.SuddenDeath ? 60f : frame.rules.duration;
                Fill(new Rect(401,89,478 * Mathf.Clamp01(frame.remaining / total),2), frame.remaining <= 30 ? Red : Orange);
            }
            GUI.Label(new Rect(400,25,480,32), game.Training ? "ENTRENAMIENTO" : Clock(frame.remaining), centered);
            string players = game.Training ? $"Precisión {local.Accuracy:P0}    ·    Impactos {local.hits}/{local.shots}"
                : $"POSICIÓN {rank}/{ranked.Length}   ·   {local.kills} ELIMINACIONES";
            GUI.Label(new Rect(416,55,452,32), players, note);
            HudPanel(new Rect(36,614,270,74), local.health > 35 ? Green : Red);
            GUI.Label(new Rect(51,620,248,35), "SALUD    " + local.health + " / 100", label);
            Fill(new Rect(51,662,240,7), Edge);
            Fill(new Rect(51,662,240 * local.health / 100f,7), local.health > 35 ? Green : Red);
            var weapon = game.weapons[local.weapon];
            HudPanel(new Rect(974,614,270,74), local.magazine > 0 ? Orange : Red);
            var icon = KillFeedLayout.Icon(weapon);
            if (icon != null) GUI.DrawTexture(new Rect(1164,623,64,49), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(988,619,177,33), weapon.title.ToUpperInvariant(), weaponLabel ??= new GUIStyle(label) { fontSize = 15 });
            GUI.Label(new Rect(988,651,172,30),$"{local.magazine:00}  /  {local.reserve:00}",note);
            if (!game.Training)
                GUI.Label(new Rect(36,575,440,32), (game.OnlineSelected ? "ONLINE" : "LAN") +
                    (!game.Lan.Host ? "  ·  " + Mathf.RoundToInt(game.Lan.PingMs) + " ms" : "  ·  Anfitrión"), note);
            if (!game.Paused && !game.Scoreboard && frame.phase != MatchPhase.Finished)
            {
                if (frame.phase == MatchPhase.Countdown)
                    Notice("Comienza en " + Mathf.CeilToInt(frame.remaining), 294);
                else if (local.health == 0)
                    DrawLoadouts(true);
                else
                {
                    float spread = ((local.aiming ? 2.5f : 5) + local.speed * .66f + (game.Presentation.ShotUntil > time ? 5 : 0)) * game.Options.crosshair;
                    float size = 7 * game.Options.crosshair;
                    Color color = crosshairColor;
                    Fill(new Rect(640 - spread - size,359,size,2), color);
                    Fill(new Rect(640 + spread,359,size,2), color);
                    Fill(new Rect(639,360 - spread - size,2,size), color);
                    Fill(new Rect(639,360 + spread,2,size), color);
                    Fill(new Rect(639,359,2,2), color);
                    bool headshot = game.Presentation.HeadshotUntil > time;
                    if (game.Presentation.HitUntil > time) DrawHitMarker(headshot);
                    if (headshot) Notice("Disparo a la cabeza");
                    else if (local.reload > 0) Notice("Recargando");
                    else if (local.magazine == 0) Notice("Cargador vacío");
                    else if (game.Presentation.KillUntil > time) Notice("Eliminación confirmada");
                    else if (frame.phase == MatchPhase.SuddenDeath) Notice("Muerte súbita");
                    else if (local.protection > 0) Notice("Protección de reaparición");
                    else if (!game.Training && frame.remaining <= 30) Notice("Tiempo restante · " + Clock(frame.remaining));
                    int supply = game.NearbySupply;
                    if (supply >= 0)
                    {
                        string key = game.Options.Controls.DisplayName(DuelControl.Interact);
                        string item = SupplyPoints.Health(supply) ? "botiquín" : "munición · " + game.weapons[SupplyPoints.AmmoWeapon(supply,local.loadout)].title;
                        bool reserveUnknown = !game.Training && !game.Lan.Host && !SupplyPoints.Health(supply) &&
                            local.weapon != SupplyPoints.AmmoWeapon(supply,local.loadout);
                        var prompt = new Rect(431,469,418,42);
                        HudPanel(prompt, SupplyPoints.ColorFor(supply));
                        GUI.Label(new Rect(prompt.x + 13,prompt.y,prompt.width - 26,prompt.height),
                            $"{key} · {(reserveUnknown ? "Intentar recoger" : "Recoger")} {item}",label);
                    }
                }
            }
            if (game.Scoreboard)
            {
                var panel = new Rect(225,153,830,92 + ranked.Length * 32);
                Fill(panel,new Color(Ink.r,Ink.g,Ink.b,.88f));
                Fill(new Rect(225,153,96,2),Green);
                GUI.Label(new Rect(248,161,750,44),"CLASIFICACIÓN",heading);
                GUI.Label(new Rect(248,207,790,24),"POS.   JUGADOR                                      BAJAS       MUERTES        K/D       PUNTOS       MS",note);
                for (int i = 0; i < ranked.Length; i++)
                {
                    int id = ranked[i];
                    var player = frame.players[id];
                    var stats = player.fighter;
                    float y = 236 + i * 32;
                    if (id == slot) Fill(new Rect(241,y,799,30),new Color(Green.r,Green.g,Green.b,.14f));
                    GUI.Label(new Rect(249,y,54,30),frame.Position(id,ranked).ToString("00"),id == slot ? floatingHot : note);
                    Fill(new Rect(308,y + 9,10,10),OperatorPalette.ForSlot(id));
                    GUI.Label(new Rect(324,y,241,30),OperatorPalette.Alias(frame,id),note);
                    GUI.Label(new Rect(568,y,80,30),stats.kills.ToString(),note);
                    GUI.Label(new Rect(656,y,90,30),stats.deaths.ToString(),note);
                    GUI.Label(new Rect(743,y,78,30),stats.Ratio.ToString("0.00"),note);
                    GUI.Label(new Rect(831,y,82,30),stats.kills.ToString(),note);
                    GUI.Label(new Rect(931,y,88,30),player.latency > 0 ? player.latency.ToString("0") : "—",note);
                }
            }
            if (game.Training && !game.Paused && game.PracticeMode != PracticeBotMode.Off)
            {
                var bot = frame.Fighter(DuelSimulation.PracticeSlot);
                string health = bot.health > 0 ? $"{bot.health} PV" : $"reaparece en {Mathf.CeilToInt(bot.respawn)} s";
                GUI.Label(new Rect(36,100,330,25),$"BOT DE PRÁCTICA   ·   {health}",note);
            }
            if (game.Options.minimap && !game.Paused && !game.Scoreboard)
                DrawTacticalMap(frame,new Rect(36,384,224,178),slot,false);
            if (game.Paused) DrawPause();
        }

        void DrawKillFeed(DuelFrame frame)
        {
            feedLeft ??= new GUIStyle(note) { alignment = TextAnchor.MiddleRight, clipping = TextClipping.Clip };
            feedRight ??= new GUIStyle(note) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            int visible = 0;
            for (int i = frame.feedCount - 1; i >= 0 && visible < KillFeedLayout.Rows; i--)
            {
                var entry = frame.feed[i];
                float age = frame.elapsed - entry.at;
                if (age > KillFeedLayout.Lifetime) break;
                float fade = KillFeedLayout.Opacity(age, game.Options.reducedMotion);
                var saved = GUI.color;
                bool personal = !game.Spectating && (game.Slot == entry.attacker || game.Slot == entry.victim);
                float y = 107 + visible++ * 35;
                float x = 854 + (1 - fade) * 13;
                Fill(new Rect(x,y,KillFeedLayout.Width,KillFeedLayout.Height),new Color(Ink.r,Ink.g,Ink.b,.86f * fade));
                Fill(new Rect(x,y,2,KillFeedLayout.Height),new Color(Green.r,Green.g,Green.b,(personal ? .95f : .35f) * fade));
                GUI.color = new Color(1,1,1,fade);
                DrawFeedAlias(new Rect(x + 10,y + 1,KillFeedLayout.NameWidth,29),frame.players[entry.attacker].name,feedLeft,personal);
                var icon = KillFeedLayout.Icon(game.weapons[entry.weapon]);
                if (icon != null) GUI.DrawTexture(new Rect(x + 172,y + 3,45,25),icon,ScaleMode.ScaleToFit,true);
                DrawFeedAlias(new Rect(x + 224,y + 1,KillFeedLayout.NameWidth,29),frame.players[entry.victim].name,feedRight,personal);
                GUI.color = saved;
            }
        }

        static void DrawFeedAlias(Rect rect, string alias, GUIStyle style, bool personal)
        {
            style.fontSize = 17;
            style.normal.textColor = personal ? White : Muted;
            var content = new GUIContent(alias);
            while (style.fontSize > 13 && style.CalcSize(content).x > rect.width - 3) style.fontSize--;
            content.text = KillFeedLayout.FitAlias(alias,rect.width - 3,text => style.CalcSize(new GUIContent(text)).x);
            GUI.Label(rect,content,style);
        }

        void DrawObserverHud(DuelFrame frame,SpectatorDirector observer)
        {
            if (!observer.Hud) return;
            HudPanel(new Rect(30,22,530,84),OperatorPalette.ForSlot(observer.Target));
            GUI.Label(new Rect(47,26,504,32),"EN DIRECTO   ·   " + MapCatalog.For(frame.rules.mapId).Name, label);
            int slot = observer.Target;
            if (slot >= 0 && !observer.Dual)
            {
                var actor = frame.Fighter(slot);
                var order = frame.Ranked();
                var ammunition = $"{actor.magazine}/{actor.reserve}";
                GUI.Label(new Rect(47,62,504,37),$"{Clock(frame.remaining)}  /  {OperatorPalette.Alias(frame,slot)}  ·  POS. {frame.Position(slot,order)}  ·  PV {actor.health}  ·  {ammunition}",note);
            }
            else GUI.Label(new Rect(47,62,504,37),Clock(frame.remaining),note);
            if (observer.Dual)
            {
                Fill(new Rect(639,0,2,720),Ink);
                DrawObserverSideCard(frame,observer,SpectatorDirector.Side.Left,new Rect(30,595,582,66));
                DrawObserverSideCard(frame,observer,SpectatorDirector.Side.Right,new Rect(668,595,582,66));
            }
            if (frame.phase == MatchPhase.Countdown) Notice("Comienza en " + Mathf.CeilToInt(frame.remaining),294);
            string sideKeys = observer.Dual ? "←/→ Izq.   ·   ↑/↓ Der.   ·   1/2 Perspectiva   ·   " : "";
            GUI.Label(new Rect(36,665,1204,34),sideKeys + "F1 Dual   ·   F3 Libre   ·   F4 Cenital   ·   F5 Auto   ·   H HUD   ·   Esc Panel",note);
            DrawKillFeed(frame);
            if (game.Options.minimap)
                DrawTacticalMap(frame,new Rect(890,345,350,240),slot,true);
            if (!game.Scoreboard) return;
            var ranked = frame.Ranked();
            Fill(new Rect(37,132,317,55 + ranked.Length * 29),new Color(Ink.r,Ink.g,Ink.b,.85f));
            GUI.Label(new Rect(49,137,290,26),"POS.   ALIAS   ·   BAJAS/MUERTES",label);
            for (int i = 0; i < ranked.Length; i++)
            {
                int player = ranked[i];
                var f = frame.Fighter(player);
                float y = 173 + i * 29;
                Fill(new Rect(49,y + 7,10,10),OperatorPalette.ForSlot(player));
                GUI.Label(new Rect(65,y,281,25),$"{frame.Position(player,ranked):00}   {OperatorPalette.Alias(frame,player)}    {f.kills}/{f.deaths}",note);
            }
        }

        void DrawObserverSideCard(DuelFrame frame, SpectatorDirector director, SpectatorDirector.Side side, Rect area)
        {
            int slot = director.TargetFor(side);
            var color = OperatorPalette.ForSlot(slot);
            HudPanel(area,color);
            string alias = slot >= 0 ? OperatorPalette.Alias(frame,slot) : "Sin combatiente";
            string perspective = director.FirstPerson(side) ? "Primera persona" : "Tercera persona";
            Fill(new Rect(area.x + 12,area.y + 12,11,11),color);
            GUI.Label(new Rect(area.x + 29,area.y + 3,area.width - 42,32),alias + "   ·   " + perspective,label);
            if (slot >= 0)
                GUI.Label(new Rect(area.x + 12,area.y + 34,area.width - 24,26),SpectatorDirector.CombatStats(frame.Fighter(slot),game.weapons),note);
        }

        void DrawTacticalMap(DuelFrame frame, Rect area, int localSlot, bool spectator)
        {
            var map = game.Presentation.Map;
            var size = map.Fit(new Vector2(area.width - 2,area.height - 23));
            var floor = new Rect(area.x,area.yMax - size.y,size.x,size.y);
            if (spectator) floor.x = area.xMax - size.x;
            HudPanel(new Rect(floor.x - 1,floor.y - 23,floor.width + 2,floor.height + 24),Edge);
            mapSymbol ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            mapAlias ??= new GUIStyle(note) { clipping = TextClipping.Clip, wordWrap = false, fontSize = 13 };
            GUI.Label(new Rect(floor.x + 5,floor.y - 22,floor.width - 10,21),"N   ·   + Salud   ·   M Munición",mapAlias);
            GUI.DrawTexture(floor,map.Floor);
            var tint = GUI.color;
            for (int index = 0; index < map.Supplies.Length; index++)
            {
                if (!SupplyPoints.Available(frame.pickups,index)) continue;
                Vector2 point = Project(map.Supplies[index]);
                GUI.color = SupplyPoints.ColorFor(index);
                GUI.Label(new Rect(point.x - 8,point.y + (SupplyPoints.Health(index) ? -16 : 0),16,16),
                    SupplyPoints.Health(index) ? "+" : "M",mapSymbol);
            }
            for (int slot = 0; slot < frame.players.Length; slot++)
            {
                if (!TacticalMap.ShowPlayer(frame,slot,localSlot,spectator)) continue;
                var fighter = frame.Fighter(slot);
                Vector2 point = Project(fighter.position);
                Color color = spectator ? OperatorPalette.ForSlot(slot) : White;
                GUI.color = color;
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(fighter.yaw,point);
                GUI.Label(new Rect(point.x - 10,point.y - 12,20,22),"▲",mapSymbol);
                GUI.matrix = matrix;
                if (spectator)
                {
                    float x = Mathf.Clamp(point.x + 7,floor.x,Mathf.Max(floor.x,floor.xMax - 152));
                    GUI.Label(new Rect(x,point.y - 9,152,20),OperatorPalette.Alias(frame,slot),mapAlias);
                }
            }
            GUI.color = tint;

            Vector2 Project(Vector3 position)
            {
                var point = map.Project(position);
                return new Vector2(floor.x + point.x * floor.width,floor.yMax - point.y * floor.height);
            }
        }

        void HudPanel(Rect rect, Color accent)
        {
            Fill(new Rect(rect.x - 3,rect.y + 2,rect.width + 6,rect.height + 5),new Color(0,0,0,.24f));
            Fill(rect,Edge);
            GUI.DrawTexture(new Rect(rect.x + 1,rect.y + 1,rect.width - 2,rect.height - 2),panelTexture);
            Fill(new Rect(rect.x,rect.y,Mathf.Min(72,rect.width),2),accent);
        }

        void Notice(string message, float y = 405) => GUI.Label(new Rect(0,y,1280,52), message, centered);
        void DrawPause()
        {
            Fill(new Rect(0,0,1280,720), new Color(0,0,0,.62f));
            Fill(new Rect(442,134,396,440), Card);
            Fill(new Rect(442,134,396,3), Orange);
            GUILayout.BeginArea(new Rect(467,157,346,390));
            Header("Pausa", game.Training ? "Campo de entrenamiento" : "El duelo continúa en la red.");
            if (Button("Continuar", true)) game.TogglePause();
            if (Button("Configuración")) game.OpenSecondary(GamePage.Settings);
            if (Button("Controles")) game.OpenSecondary(GamePage.Controls);
            if (game.Training && Button("Equipamiento")) game.OpenSecondary(GamePage.Loadout);
            if (confirmLeave)
            {
                if (Button("Confirmar abandono", true)) game.Leave(true);
                if (Button("Cancelar")) confirmLeave = false;
            }
            else if (Button(game.Training ? "Salir del entrenamiento" : "Abandonar partida")) confirmLeave = true;
            GUILayout.EndArea();
            if (game.Training) DrawPracticeControls();
        }

        void DrawPracticeControls()
        {
            var panel = new Rect(857,134,365,357);
            Fill(panel, Card);
            Fill(new Rect(panel.x,panel.y,panel.width,3), Orange);
            GUILayout.BeginArea(new Rect(877,151,325,327));
            var mode = game.PracticeMode;
            Header("Bot de práctica", mode == PracticeBotMode.Off ? "Desactivado" :
                mode == PracticeBotMode.Patrol ? "Recorrido corto" : "Objetivo estático");
            Row(() =>
            {
                if (Button("Estático",mode == PracticeBotMode.Stationary)) SelectPracticeMode(PracticeBotMode.Stationary);
                if (Button("Móvil",mode == PracticeBotMode.Patrol)) SelectPracticeMode(PracticeBotMode.Patrol);
            });
            if (Button("Desactivar", false, mode != PracticeBotMode.Off)) SelectPracticeMode(PracticeBotMode.Off);
            bool active = mode != PracticeBotMode.Off;
            bool canEdit = GUI.enabled;
            GUI.enabled = canEdit && active;
            game.SetPracticeAttacks(GUILayout.Toggle(game.PracticeAttacks,"Ataques de práctica",toggle));
            GUI.enabled = canEdit;
            Row(() =>
            {
                if (Button("Restaurar salud",false,active && game.Frame.Fighter(DuelSimulation.PracticeSlot).health > 0))
                    game.RestorePracticeBot(false);
                if (Button("Reaparecer",false,active))
                    game.Message = game.RestorePracticeBot(true) ? null : "Da espacio al punto de reaparición.";
            });
            if (Button("Reiniciar estadísticas")) game.ResetPracticeStats();
            if (!string.IsNullOrEmpty(game.Message)) Detail(game.Message);
            GUILayout.EndArea();
        }

        void SelectPracticeMode(PracticeBotMode mode) =>
            game.Message = game.SetPracticeBot(mode) ? null : "Sin espacio libre para ese modo.";
    }
}
