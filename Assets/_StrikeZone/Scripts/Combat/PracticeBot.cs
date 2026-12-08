using UnityEngine;

namespace StrikeZone
{
    public enum PracticeBotMode { Off, Stationary, Patrol }

    public sealed partial class DuelSimulation
    {
        public const int PracticeSlot = DuelFrame.MaxPlayers - 1;
        public PracticeBotMode PracticeMode { get; private set; }
        public bool PracticeAttacks { get; private set; }
        float nextPracticeShot;
        int practiceFire;

        public void SetPracticeAttacks(bool enabled)
        {
            bool active = enabled && PracticeMode != PracticeBotMode.Off && arena.training;
            if (active && !PracticeAttacks) nextPracticeShot = 1.45f;
            PracticeAttacks = active;
        }
        Vector3 practiceCenter, patrolLeft, patrolRight;
        bool patrolAvailable, towardRight;

        public bool SetPracticeBot(PracticeBotMode mode)
        {
            if (!arena.training || !IsReady || mode < PracticeBotMode.Off || mode > PracticeBotMode.Patrol) return false;
            ref var participant = ref match.players[PracticeSlot];
            if (mode == PracticeBotMode.Off)
            {
                if (fighters[PracticeSlot] is { } existing) existing.motor.enabled = false;
                participant = default;
                PracticeMode = mode;
                PracticeAttacks = false;
                return true;
            }

            if (!participant.connected)
            {
                Physics.SyncTransforms();
                if (!FindPracticePosition()) return false;
                fighters[PracticeSlot] ??= CreateFighter("Motor de práctica");
                participant = new ParticipantFrame { name = "Bot de práctica", connected = true, practiceTarget = true };
                if (!Spawn(PracticeSlot, true))
                {
                    participant = default;
                    return false;
                }
            }
            if (mode == PracticeBotMode.Patrol && !patrolAvailable)
            {
                PracticeMode = PracticeBotMode.Stationary;
                Publish();
                return false;
            }
            PracticeMode = mode;
            Publish();
            return true;
        }

        public bool RestorePracticeBot(bool respawn)
        {
            if (PracticeMode == PracticeBotMode.Off) return false;
            var bot = fighters[PracticeSlot];
            if (respawn)
            {
                if (!Spawn(PracticeSlot, false)) return false;
            }
            else
            {
                if (bot.frame.health == 0) return false;
                bot.frame.health = 100;
            }
            Publish();
            return true;
        }

        public void ResetPracticeStats()
        {
            if (!arena.training || !IsReady) return;
            ref var player = ref fighters[0].frame;
            player.shots = player.hits = player.kills = player.deaths = player.streak = player.best = 0;
            TargetHitEvent = 0;
            if (fighters[PracticeSlot] is { } bot) bot.frame.deaths = 0;
            Publish();
        }

        bool FindPracticePosition()
        {
            Vector3 start = spawnMarkers[0];
            Vector3 forward = Vector3.ProjectOnPlane(arena.spawnLookAt - start, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            patrolAvailable = false;
            bool foundStationary = false;
            foreach (float distance in PracticeDistances)
            foreach (float lateral in PracticeOffsets)
            {
                if (!SpawnPlacement.TryResolve(start + forward * distance + side * lateral, out var center)) continue;
                if (Physics.Linecast(start + Vector3.up * 1.3f, center + Vector3.up * 1.3f,
                    SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore)) continue;
                if (!foundStationary) practiceCenter = center;
                foundStationary = true;
                if (!TryPatrolEnd(center, side, out var right) || !TryPatrolEnd(center, -side, out var left)) continue;
                practiceCenter = center;
                patrolLeft = left;
                patrolRight = right;
                patrolAvailable = true;
                return true;
            }
            return foundStationary;
        }

        static readonly float[] PracticeDistances = { 3.6f, 2.8f, 4.5f, 5.8f };
        static readonly float[] PracticeOffsets = { 0, -1.2f, 1.2f, -2.0f, 2.0f };

        static bool TryPatrolEnd(Vector3 center, Vector3 direction, out Vector3 end)
        {
            end = center;
            const float distance = 1.05f;
            float radius = SpawnPlacement.Radius + .03f;
            if (Physics.CapsuleCast(center + Vector3.up * radius, center + Vector3.up * (Standing - radius),
                radius, direction, distance, SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore)) return false;
            for (int i = 1; i <= 4; i++)
            {
                if (!SpawnPlacement.TryResolve(center + direction * (distance * i / 4), out end) ||
                    Mathf.Abs(center.y - end.y) > .13f) return false;
            }
            return true;
        }

        bool TryPracticeSpawn(out Vector3 feet)
        {
            Vector3 local = fighters[0].frame.position;
            if (Free(practiceCenter, local, out feet)) return true;
            return patrolAvailable && (Free(patrolLeft, local, out feet) || Free(patrolRight, local, out feet));

            static bool Free(Vector3 marker, Vector3 occupied, out Vector3 point) =>
                SpawnPlacement.TryResolve(marker, out point) && (point - occupied).sqrMagnitude > 1.3f;
        }

        void TickPracticeAttack(float delta)
        {
            if (!PracticeAttacks) return;
            ref var bot = ref fighters[PracticeSlot].frame;
            var player = fighters[0].frame;
            if (bot.health == 0 || player.health == 0 || bot.speed > 2.1f)
            {
                nextPracticeShot = 1f;
                return;
            }
            nextPracticeShot -= delta;
            var target = player.position + Vector3.up * (player.crouch ? .70f : 1.23f);
            Vector3 from = Eye(bot);
            if (nextPracticeShot <= 0 && (target - from).sqrMagnitude <= 100 &&
                !Physics.Linecast(from, target, SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore))
            {
                nextPracticeShot = 1.65f;
                practiceFire++;
            }
            UpdateCombat(PracticeSlot, new CombatInput { fire = practiceFire, autoReload = true }, delta);
        }

        CombatInput PracticeMovement()
        {
            var frame = fighters[PracticeSlot].frame;
            Vector3 look = Vector3.ProjectOnPlane(fighters[0].frame.position - frame.position, Vector3.up);
            float yaw = look.sqrMagnitude > .01f ? Mathf.Repeat(Quaternion.LookRotation(look).eulerAngles.y, 360) : frame.yaw;
            var player = fighters[0].frame;
            float torso = player.crouch ? .70f : 1.23f;
            float pitch = Mathf.Clamp(Mathf.Atan2(Eye(frame).y - player.position.y - torso, look.magnitude)
                * Mathf.Rad2Deg, -70, 70);
            if (PracticeMode != PracticeBotMode.Patrol || frame.health == 0) return new CombatInput { yaw = yaw, pitch = pitch };
            Vector3 destination = towardRight ? patrolRight : patrolLeft;
            Vector3 travel = Vector3.ProjectOnPlane(destination - frame.position, Vector3.up);
            if (travel.sqrMagnitude < .09f)
            {
                towardRight = !towardRight;
                destination = towardRight ? patrolRight : patrolLeft;
                travel = Vector3.ProjectOnPlane(destination - frame.position, Vector3.up);
            }
            var motion = Quaternion.Euler(0, -yaw, 0) * Vector3.ClampMagnitude(travel * 1.2f, .37f);
            return new CombatInput { yaw = yaw, pitch = pitch, horizontal = motion.x, vertical = motion.z };
        }
    }
}
