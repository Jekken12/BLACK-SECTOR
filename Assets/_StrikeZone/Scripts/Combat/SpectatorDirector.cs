using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StrikeZone
{
    public sealed class SpectatorDirector
    {
        public enum View { FirstPerson, ThirdPerson, FreeCamera, Tactical, Automatic }
        public View Mode { get; set; }
        public int Target { get; set; } = -1;
        public bool Hud { get; private set; } = true;
        public bool Free => Mode == View.FreeCamera;
        public bool First => Mode == View.FirstPerson;
        public bool Tactical => Mode == View.Tactical;
        public float Speed { get; set; } = 6;
        public Bounds Bounds { get; }
        float nextSelection, yaw, pitch, zoom = 1;
        KillEntry lastFollowedKill;
        bool followedKill;
        Vector3 freePosition;
        bool enteredFree;
        float lastMouseX;

        public SpectatorDirector(ArenaLayout arena)
        {
            var bounds = new Bounds(arena.spawnLookAt,Vector3.zero);
            foreach (var spawn in arena.spawns) bounds.Encapsulate(spawn);
            bounds.Expand(new Vector3(12,20,12));
            Bounds = bounds;
            freePosition = bounds.center + Vector3.up * 4;
        }

        public void Update(DuelFrame frame,Camera camera,bool controls,float delta)
        {
            int[] players = Array.FindAll(frame.Ranked(),slot => frame.players[slot].connected && frame.Fighter(slot).spawn > 0);
            if (players.Length == 0) { Target = -1; return; }
            int index = Array.IndexOf(players,Target);
            if (index < 0) { index = 0; Target = players[0]; }
            var keys = controls ? Keyboard.current : null;
            if (keys != null)
            {
                if (keys.f1Key.wasPressedThisFrame) Mode = View.FirstPerson;
                if (keys.f2Key.wasPressedThisFrame) Mode = View.ThirdPerson;
                if (keys.f3Key.wasPressedThisFrame) Mode = View.FreeCamera;
                if (keys.f4Key.wasPressedThisFrame) Mode = View.Tactical;
                if (keys.f5Key.wasPressedThisFrame) { Mode = View.Automatic; nextSelection = 0; }
                if (keys.hKey.wasPressedThisFrame) Hud = !Hud;
                int direction = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
                if (direction != 0)
                {
                    if (Mode == View.Automatic) Mode = View.ThirdPerson;
                    Target = players[(index + direction + players.Length) % players.Length];
                }
            }
            if (Mode == View.Automatic && frame.feedCount > 0)
            {
                var latest = frame.feed[frame.feedCount - 1];
                if (frame.elapsed - latest.at < .60f && (!followedKill || latest.at != lastFollowedKill.at ||
                    latest.attacker != lastFollowedKill.attacker || latest.victim != lastFollowedKill.victim) &&
                    Array.IndexOf(players, latest.victim) >= 0 && frame.Fighter(latest.victim).health == 0)
                {
                    followedKill = true;
                    lastFollowedKill = latest;
                    Target = latest.victim;
                    nextSelection = Time.unscaledTime + Mathf.Min(2.1f, frame.rules.respawn);
                }
            }
            if (Mode == View.Automatic && Time.unscaledTime >= nextSelection)
            {
                nextSelection = Time.unscaledTime + 6;
                Target = players[0];
                for (int i = frame.feedCount - 1; i >= 0; i--)
                {
                    var entry = frame.feed[i];
                    if (frame.elapsed - entry.at > 7) break;
                    if (Array.IndexOf(players,entry.attacker) >= 0 && frame.Fighter(entry.attacker).health > 0)
                    { Target = entry.attacker; break; }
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

        public void Place(Camera camera,FighterFrame actor,float delta,bool deathView = false)
        {
            camera.orthographic = Tactical;
            camera.orthographicSize = Mathf.Max(Bounds.extents.x,Bounds.extents.z) / zoom;
            Vector3 position, look;
            if (Free)
            {
                position = freePosition;
                look = Quaternion.Euler(pitch,lastMouseX,0) * Vector3.forward;
            }
            else if (Tactical)
            {
                position = Bounds.center + Vector3.up * (Bounds.extents.y + 16);
                camera.transform.SetPositionAndRotation(position,Quaternion.Euler(90,0,0));
                return;
            }
            else
            {
                var point = actor.position + Vector3.up * (actor.health == 0 ? .65f : 1.45f);
                Vector3 offset = Quaternion.Euler(0,actor.yaw,0) * (deathView ? new Vector3(1.35f,.75f,-2.55f) : new Vector3(.54f,.7f,-3.55f));
                float distance = offset.magnitude;
                if (Physics.SphereCast(point,.22f,offset / distance,out var wall,distance,SpawnPlacement.EnvironmentMask,
                    QueryTriggerInteraction.Ignore)) offset = offset.normalized * Mathf.Max(.13f,wall.distance - .14f);
                position = point + offset;
                look = point + Quaternion.Euler(0,actor.yaw,0) * Vector3.forward - position;
            }
            float blend = 1 - Mathf.Exp(-delta * 13);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position,position,blend),
                Quaternion.Slerp(camera.transform.rotation,Quaternion.LookRotation(look),blend));
        }
    }
}
