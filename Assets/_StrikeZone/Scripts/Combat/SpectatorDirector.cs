using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StrikeZone
{
    public sealed class SpectatorDirector
    {
        public enum View { Dual, FreeCamera, Tactical, Automatic }
        public enum Side { Left, Right }
        public View Mode { get; set; }
        public int Target => Dual ? left : focus;
        public int RightTarget => right;
        public bool Hud { get; private set; } = true;
        public bool Free => Mode == View.FreeCamera;
        public bool Dual => Mode == View.Dual;
        public bool LeftFirst { get; private set; } = true;
        public bool RightFirst { get; private set; } = true;
        public bool Tactical => Mode == View.Tactical;
        public float Speed { get; set; } = 6;
        public Bounds Bounds { get; }
        float nextSelection, yaw, pitch, zoom = 1;
        KillEntry lastFollowedKill;
        bool followedKill;
        Vector3 freePosition;
        bool enteredFree;
        float lastMouseX;
        int left = -1, right = -1, focus = -1;

        public int TargetFor(Side side) => side == Side.Left ? Target : right;
        public bool FirstPerson(Side side) => side == Side.Left ? LeftFirst : RightFirst;

        public void TogglePerspective(Side side)
        {
            if (side == Side.Left) LeftFirst = !LeftFirst;
            else RightFirst = !RightFirst;
        }

        public void Cycle(DuelFrame frame, Side side, int direction)
        {
            if (Dual)
            {
                if (side == Side.Left) left = Find(frame,left,direction);
                else right = Find(frame,right,direction);
            }
            else
            {
                focus = Find(frame,focus,direction);
                if (Mode == View.Automatic) nextSelection = Time.unscaledTime + 6;
            }
        }

        static bool CanFollow(DuelFrame frame, int slot) => slot >= 0 && slot < frame.players.Length &&
            TacticalMap.ShowPlayer(frame,slot,-1,true);

        static int Find(DuelFrame frame, int current, int direction, int except = -1)
        {
            int count = frame.players.Length;
            int start = current >= 0 ? current : direction > 0 ? count - 1 : 0;
            for (int step = 1; step <= count; step++)
            {
                int slot = (start + step * direction + count) % count;
                if (slot != except && CanFollow(frame,slot)) return slot;
            }
            return -1;
        }

        public SpectatorDirector(ArenaLayout arena)
        {
            Bounds = TacticalMap.BoundsFor(arena);
            freePosition = Bounds.center + Vector3.up * 4;
        }

        public void Update(DuelFrame frame,Camera camera,bool controls,float delta)
        {
            var keys = controls ? Keyboard.current : null;
            if (keys != null)
            {
                if (keys.f1Key.wasPressedThisFrame) Mode = View.Dual;
                if (keys.f3Key.wasPressedThisFrame) Mode = View.FreeCamera;
                if (keys.f4Key.wasPressedThisFrame) Mode = View.Tactical;
                if (keys.f5Key.wasPressedThisFrame) { Mode = View.Automatic; nextSelection = 0; }
                if (keys.hKey.wasPressedThisFrame) Hud = !Hud;
            }
            if (Dual)
            {
                if (!CanFollow(frame,left)) left = Find(frame,-1,1,CanFollow(frame,right) ? right : -1);
                if (left < 0 && CanFollow(frame,right)) { left = right; right = -1; }
                if (!CanFollow(frame,right)) right = Find(frame,-1,1,left);
            }
            else if (!CanFollow(frame,focus)) focus = Find(frame,-1,1);
            if (keys != null)
            {
                if (keys.leftArrowKey.wasPressedThisFrame) Cycle(frame,Side.Left,-1);
                if (keys.rightArrowKey.wasPressedThisFrame) Cycle(frame,Side.Left,1);
                if (Dual && keys.upArrowKey.wasPressedThisFrame) Cycle(frame,Side.Right,-1);
                if (Dual && keys.downArrowKey.wasPressedThisFrame) Cycle(frame,Side.Right,1);
                if (Dual && keys.digit1Key.wasPressedThisFrame) TogglePerspective(Side.Left);
                if (Dual && keys.digit2Key.wasPressedThisFrame) TogglePerspective(Side.Right);
            }
            if (Target < 0) return;
            if (Mode == View.Automatic && frame.feedCount > 0)
            {
                var latest = frame.feed[frame.feedCount - 1];
                if (frame.elapsed - latest.at < .60f && (!followedKill || latest.at != lastFollowedKill.at ||
                    latest.attacker != lastFollowedKill.attacker || latest.victim != lastFollowedKill.victim) &&
                    CanFollow(frame,latest.victim) && frame.Fighter(latest.victim).health == 0)
                {
                    followedKill = true;
                    lastFollowedKill = latest;
                    focus = latest.victim;
                    nextSelection = Time.unscaledTime + Mathf.Min(2.1f, frame.rules.respawn);
                }
            }
            if (Mode == View.Automatic && Time.unscaledTime >= nextSelection)
            {
                nextSelection = Time.unscaledTime + 6;
                foreach (int slot in frame.Ranked())
                    if (CanFollow(frame,slot)) { focus = slot; break; }
                for (int i = frame.feedCount - 1; i >= 0; i--)
                {
                    var entry = frame.feed[i];
                    if (frame.elapsed - entry.at > 7) break;
                    if (CanFollow(frame,entry.attacker) && frame.Fighter(entry.attacker).health > 0)
                    { focus = entry.attacker; break; }
                }
            }
            if (Tactical && keys != null && Mouse.current != null)
                zoom = Mathf.Clamp(zoom - Mouse.current.scroll.ReadValue().y * .0015f,.65f,2);
            if (!Free) { enteredFree = false; return; }
            if (!enteredFree)
            {
                enteredFree = true;
                freePosition = Bounds.ClosestPoint(camera.transform.position);
                var angles = camera.transform.eulerAngles;
                yaw = angles.y;
                pitch = Mathf.DeltaAngle(0,angles.x);
                lastMouseX = yaw;
            }
            if (keys == null || Mouse.current == null) return;
            var mouse = Mouse.current.delta.ReadValue() * .13f;
            yaw += mouse.x;
            pitch = Mathf.Clamp(pitch - mouse.y,-85,85);
            lastMouseX = Mathf.LerpAngle(lastMouseX,yaw,1 - Mathf.Exp(-delta * 20));
            var flat = Quaternion.Euler(0,yaw,0);
            Vector3 travel = flat * new Vector3(Axis(keys.aKey,keys.dKey),Axis(keys.leftCtrlKey,keys.spaceKey),Axis(keys.sKey,keys.wKey));
            freePosition = Bounds.ClosestPoint(freePosition + travel.normalized * Speed * (keys.leftShiftKey.isPressed ? 2.4f : 1) * delta);
        }

        static int Axis(KeyControl negative,KeyControl positive) => (positive.isPressed ? 1 : 0) - (negative.isPressed ? 1 : 0);

        public void Place(Camera camera,FighterFrame actor,float delta,bool deathView = false,bool snap = false)
        {
            camera.orthographic = Tactical;
            camera.orthographicSize = Mathf.Max(Bounds.extents.x,Bounds.extents.z) / zoom;
            if (Free)
            {
                AimCamera(camera,freePosition,Quaternion.Euler(pitch,lastMouseX,0) * Vector3.forward,delta,false);
            }
            else if (Tactical)
            {
                var position = Bounds.center + Vector3.up * (Bounds.extents.y + 16);
                camera.transform.SetPositionAndRotation(position,Quaternion.Euler(90,0,0));
                return;
            }
            else PlaceThirdPerson(camera,actor,delta,deathView,snap);
        }

        public static void PlaceThirdPerson(Camera camera,FighterFrame actor,float delta,bool deathView,bool snap)
        {
            camera.orthographic = false;
            var point = actor.position + Vector3.up * (actor.health == 0 ? .65f : 1.45f);
            Vector3 offset = Quaternion.Euler(0,actor.yaw,0) * (deathView ? new Vector3(1.35f,.75f,-2.55f) : new Vector3(.54f,.7f,-3.55f));
            float distance = offset.magnitude;
            if (Physics.SphereCast(point,.22f,offset / distance,out var wall,distance,SpawnPlacement.EnvironmentMask,
                QueryTriggerInteraction.Ignore)) offset = offset.normalized * Mathf.Max(.13f,wall.distance - .14f);
            var position = point + offset;
            AimCamera(camera,position,point + Quaternion.Euler(0,actor.yaw,0) * Vector3.forward - position,delta,snap);
        }

        static void AimCamera(Camera camera,Vector3 position,Vector3 look,float delta,bool snap)
        {
            float blend = snap ? 1 : 1 - Mathf.Exp(-delta * 13);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position,position,blend),
                Quaternion.Slerp(camera.transform.rotation,Quaternion.LookRotation(look),blend));
        }

        public static string CombatStats(FighterFrame fighter, WeaponSpec[] weapons)
        {
            string health = fighter.health > 0 ? $"PV {fighter.health}" : $"Reaparece en {Mathf.CeilToInt(fighter.respawn)} s";
            return $"{health}   ·   {weapons[fighter.weapon].title} {fighter.magazine}/{fighter.reserve}   ·   B {fighter.kills} / M {fighter.deaths}";
        }
    }
}
