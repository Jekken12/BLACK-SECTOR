using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    public sealed partial class DuelSimulation
    {
        sealed class Fighter
        {
            public FighterFrame frame;
            public CharacterController motor;
            public Vector3 velocity;
            public float vertical, nextFire, switchTime, nextDry;
            public int lastJump, lastFire, lastReload, lastInteract;
            public readonly int[] magazines = new int[WeaponSpec.Count], reserves = new int[WeaponSpec.Count];
        }

        const float Standing = SpawnPlacement.Height;
        public const float Crouching = 1.13f;
        readonly ArenaLayout arena;
        readonly WeaponSpec[] weapons;
        readonly DuelFrame match;
        readonly Fighter[] fighters = new Fighter[DuelFrame.MaxPlayers];
        readonly CombatInput[] testInputs = new CombatInput[DuelFrame.MaxPlayers];
        readonly int[] pelletDamage = new int[DuelFrame.MaxPlayers];
        readonly Vector3[] impactPoints = new Vector3[DuelFrame.MaxPlayers], impactNormals = new Vector3[DuelFrame.MaxPlayers];
        readonly bool[] finalists = new bool[DuelFrame.MaxPlayers];
        readonly List<Vector3> spawnMarkers = new();
        readonly float[] pickupTimers = new float[5];
        readonly Vector3[] targetOrigins;
        readonly float[] targetFeedback;
        readonly MaterialPropertyBlock targetTint = new();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public int TargetHitEvent { get; private set; }
        public bool IsReady { get; private set; }

        public DuelSimulation(ArenaLayout arena, WeaponSpec[] weapons, DuelFrame match)
        {
            this.arena = arena;
            this.weapons = weapons;
            this.match = match;
            targetOrigins = new Vector3[arena.targets?.Length ?? 0];
            targetFeedback = new float[targetOrigins.Length];
            for (int i = 0; i < targetOrigins.Length; i++) targetOrigins[i] = arena.targets[i].position;
            int layer = LayerMask.NameToLayer(SpawnPlacement.MotorLayer);
            if (layer < 0 || Physics.GetIgnoreLayerCollision(layer, 0))
            {
                Debug.LogError("Strike Zone: Player debe colisionar con Default.", arena);
                return;
            }
            Physics.SyncTransforms();
            if (arena.spawns != null) spawnMarkers.AddRange(arena.spawns);
            if (!arena.training && spawnMarkers.Count < DuelFrame.MaxPlayers)
                foreach (var point in spawnMarkers.ToArray())
                    foreach (var offset in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                        spawnMarkers.Add(point + offset * 1.8f);
            if (!match.rules.exhibition && match.ConnectedCount == 0)
            {
                match.players[0] = new ParticipantFrame { name = match.host, connected = true };
                if (!arena.training) match.players[1] = new ParticipantFrame { name = match.guest, connected = true };
            }
            for (int i = 0; i < fighters.Length; i++)
            {
                if (!match.players[i].connected || match.players[i].spectator || (arena.training && i != 0)) continue;
                fighters[i] = CreateFighter("Motor " + (i + 1));
                if (!Spawn(i, true))
                {
                    foreach (var fighter in fighters)
                        if (fighter != null) fighter.motor.enabled = false;
                    return;
                }
            }
            IsReady = true;
            Publish();
        }

        Fighter CreateFighter(string title)
        {
            var actor = new GameObject(title);
            actor.SetActive(false);
            actor.transform.SetParent(arena.transform, false);
            actor.layer = LayerMask.NameToLayer(SpawnPlacement.MotorLayer);
            var motor = actor.AddComponent<CharacterController>();
            motor.enabled = false;
            motor.radius = SpawnPlacement.Radius;
            motor.stepOffset = .23f;
            motor.skinWidth = SpawnPlacement.Skin;
            motor.minMoveDistance = 0;
            motor.slopeLimit = 45;
            actor.SetActive(true);
            return new Fighter { motor = motor };
        }

        public void Tick(float delta, CombatInput first, CombatInput second)
        {
            testInputs[0] = first;
            testInputs[1] = second;
            Tick(delta,testInputs);
        }

        public void Tick(float delta, CombatInput[] inputs)
        {
            if (!IsReady) return;
            if (match.phase == MatchPhase.Countdown)
            {
                match.remaining = Mathf.Max(0, match.remaining - delta);
                if (match.remaining <= 0)
                {
                    match.phase = MatchPhase.Playing;
                    match.remaining = arena.training ? 900 : match.rules.duration;
                }
                Publish();
                return;
            }
            if (!match.InCombat) return;
            match.elapsed = Mathf.Min(1099, match.elapsed + delta);
            if (!arena.training)
            {
                match.remaining = Mathf.Max(0, match.remaining - delta);
                if (match.remaining <= 0)
                {
                    if (match.phase == MatchPhase.SuddenDeath) Finish(-1, EndReason.Draw);
                    else
                    {
                        int[] leaders = match.Leaders(true);
                        if (leaders.Length == 0) Finish(-1,EndReason.Draw);
                        else
                        {
                            if (leaders.Length == 1) Finish(leaders[0],EndReason.Time);
                            else if (!match.rules.suddenDeath) Finish(-1,EndReason.Draw);
                            else
                            {
                                foreach (int slot in leaders) finalists[slot] = true;
                                match.phase = MatchPhase.SuddenDeath;
                                match.remaining = 60;
                            }
                        }
                    }
                }
                if (!match.InCombat) return;
            }

            UpdateTargets(delta);
            for (int slot = 0; slot < fighters.Length && IsReady; slot++)
            {
                if (fighters[slot] == null) continue;
                if (!match.players[slot].connected)
                {
                    fighters[slot].motor.enabled = false;
                    continue;
                }
                UpdateMovement(slot, match.players[slot].practiceTarget ? PracticeMovement() : inputs[slot], delta);
            }
            if (!IsReady) return;
            Physics.SyncTransforms();
            for (int slot = 0; slot < fighters.Length && match.InCombat; slot++)
            {
                if (fighters[slot] == null || !match.players[slot].connected) continue;
                if (match.players[slot].practiceTarget) TickPracticeAttack(delta);
                else UpdateCombat(slot, inputs[slot], delta);
            }
            for (int i = 0; i < pickupTimers.Length; i++) pickupTimers[i] = Mathf.Max(0, pickupTimers[i] - delta);
            Publish();
        }

        public void Finish(int winner, EndReason reason)
        {
            match.phase = MatchPhase.Finished;
            match.winner = winner;
            match.reason = reason;
            Publish();
        }

        void Publish()
        {
            for (int slot = 0; slot < fighters.Length; slot++)
                if (fighters[slot] != null && match.players[slot].connected) match.players[slot].fighter = fighters[slot].frame;
            match.pickups = 0;
            for (int i = 0; i < pickupTimers.Length; i++) if (pickupTimers[i] <= 0) match.pickups |= 1 << i;
        }

        bool Place(int slot, bool initial)
        {
            if (match.players[slot].practiceTarget)
            {
                if (!TryPracticeSpawn(out var practiceFeet)) return false;
                PlaceMotor(fighters[slot], practiceFeet);
                return true;
            }
            var player = fighters[slot];
            Vector3 feet = default;
            float best = float.NegativeInfinity;
            for (int i = 0; i < spawnMarkers.Count; i++)
            {
                if (!SpawnPlacement.TryResolve(spawnMarkers[i],out var candidate)) continue;
                float closest = 10000;
                for (int other = 0; other < fighters.Length; other++)
                {
                    var enemy = fighters[other];
                    if (other == slot || enemy == null || enemy.frame.health <= 0 || !match.players[other].connected) continue;
                    float distance = (candidate - enemy.frame.position).sqrMagnitude;
                    if (distance < 1.3f) { closest = -1; break; }
                    bool covered = Physics.Linecast(candidate + Vector3.up * 1.5f,enemy.frame.position + Vector3.up * 1.5f,
                        SpawnPlacement.EnvironmentMask,QueryTriggerInteraction.Ignore);
                    closest = Mathf.Min(closest,distance + (covered ? 140 : 0));
                }
                if (closest < 0) continue;
                float score = initial ? (i == slot ? 1 : 0) : closest;
                if (score <= best) continue;
                best = score;
                feet = candidate;
            }

            if (float.IsNegativeInfinity(best))
            {
                player.motor.enabled = false;
                IsReady = false;
                Debug.LogError($"Strike Zone: {arena.name} no tiene una aparición sobre suelo sólido y con espacio libre para el jugador {slot + 1}.", arena);
                return false;
            }

            PlaceMotor(player, feet);
            return true;
        }

        static void PlaceMotor(Fighter player, Vector3 feet)
        {
            player.motor.enabled = false;
            player.motor.height = Standing;
            player.motor.center = Vector3.up * (Standing / 2);
            player.motor.transform.position = feet;
            player.motor.enabled = true;
            Physics.SyncTransforms();
            player.motor.Move(Vector3.down * (SpawnPlacement.Skin + .04f));
            player.velocity = Vector3.zero;
            player.vertical = 0;
            player.frame.position = player.motor.transform.position;
            player.frame.grounded = player.motor.isGrounded || SpawnPlacement.HasGround(player.frame.position);
            player.frame.speed = 0;
            player.frame.crouch = player.frame.aiming = player.frame.sprint = false;
            player.frame.spawn++;
        }

        bool Spawn(int slot, bool initial)
        {
            if (!Place(slot, initial)) return false;
            var player = fighters[slot];
            Vector3 target = match.players[slot].practiceTarget ? fighters[0].frame.position : arena.spawnLookAt;
            var look = Vector3.ProjectOnPlane(target - player.frame.position, Vector3.up);
            player.frame.yaw = look.sqrMagnitude > .001f ? Mathf.Repeat(Quaternion.LookRotation(look).eulerAngles.y, 360) : 0;
            player.frame.pitch = 0;
            player.frame.health = 100;
            player.frame.speed = 0;
            player.frame.respawn = player.frame.reload = 0;
            player.frame.protection = arena.training ? 0 : 2;
            player.frame.crouch = player.frame.aiming = false;
            EquipLoadout(slot);
            if (!initial) player.switchTime = .22f;
            return true;
        }

        void EquipLoadout(int slot)
        {
            var player = fighters[slot];
            match.players[slot].selectedLoadout = LoadoutCatalog.Normalize(match.players[slot].selectedLoadout);
            player.frame.loadout = match.players[slot].selectedLoadout;
            player.frame.weapon = LoadoutCatalog.Weapon(player.frame.loadout, 0);
            player.frame.reload = 0;
            player.nextFire = player.switchTime = player.nextDry = 0;
            for (int i = 0; i < weapons.Length; i++)
            {
                player.magazines[i] = weapons[i].capacity;
                player.reserves[i] = weapons[i].initialReserve;
            }
            RefreshAmmo(player);
        }

        void UpdateMovement(int slot, CombatInput input, float delta)
        {
            var player = fighters[slot];
            bool jump = input.jump > player.lastJump;
            player.lastJump = Mathf.Max(player.lastJump, input.jump);
            ref var frame = ref player.frame;

            bool changed = LoadoutCatalog.TrySelect(ref match.players[slot], input.loadoutRequest, arena.training || frame.health == 0);
            if (frame.health == 0)
            {
                frame.respawn = Mathf.Max(0, frame.respawn - delta);
                if (frame.respawn <= 0 && !Spawn(slot, false) && match.players[slot].practiceTarget)
                    frame.respawn = .35f;
                return;
            }

            if (changed && arena.training) EquipLoadout(slot);
            frame.yaw = input.yaw;
            frame.pitch = input.pitch;
            frame.protection = Mathf.Max(0, frame.protection - delta);
            bool crouch = input.crouch || (frame.crouch && !SpawnPlacement.HasHeadroom(frame.position, Standing));
            if (frame.crouch != crouch)
            {
                frame.crouch = crouch;
                float height = crouch ? Crouching : Standing;
                player.motor.height = height;
                player.motor.center = Vector3.up * (height / 2);
            }
            frame.aiming = input.aiming;
            frame.sprint = input.sprint && input.vertical > .1f && !frame.aiming && !frame.crouch;
            float speed = frame.crouch ? 2.45f : frame.aiming ? 3.2f : frame.sprint ? 7.15f : 4.7f;
            var axis = Vector3.ClampMagnitude(new Vector3(input.horizontal, 0, input.vertical), 1);
            var direction = Quaternion.Euler(0, frame.yaw, 0) * axis;
            frame.grounded = player.vertical <= 0 && (player.motor.isGrounded || SpawnPlacement.HasGround(frame.position));
            player.velocity = Vector3.MoveTowards(player.velocity, direction * speed, (frame.grounded ? 31 : 9) * delta);
            if (frame.grounded)
            {
                player.vertical = -2;
                if (jump && !frame.crouch) player.vertical = 5.8f;
            }
            player.vertical -= 17 * delta;
            player.motor.Move((player.velocity + Vector3.up * player.vertical) * delta);
            if ((player.motor.collisionFlags & CollisionFlags.Above) != 0 && player.vertical > 0) player.vertical = 0;
            frame.position = player.motor.transform.position;
            frame.grounded = player.motor.isGrounded;
            frame.speed = player.velocity.magnitude;
            if (frame.position.y < arena.recoveryY && !Place(slot, false) && match.players[slot].practiceTarget)
            {
                player.motor.enabled = false;
                frame.health = 0;
                frame.respawn = .35f;
            }
        }

        void UpdateCombat(int slot, CombatInput input, float delta)
        {
            var player = fighters[slot];
            ref var frame = ref player.frame;
            bool shoot = input.fire > player.lastFire;
            bool reload = input.reload > player.lastReload;
            bool interact = input.interact > player.lastInteract;
            player.lastFire = Mathf.Max(player.lastFire, input.fire);
            player.lastReload = Mathf.Max(player.lastReload, input.reload);
            player.lastInteract = Mathf.Max(player.lastInteract, input.interact);
            if (frame.health == 0) return;

            player.switchTime = Mathf.Max(0, player.switchTime - delta);
            player.nextFire = Mathf.Max(0, player.nextFire - delta);
            player.nextDry = Mathf.Max(0, player.nextDry - delta);
            int requestedWeapon = LoadoutCatalog.Weapon(frame.loadout, input.weapon);
            if (input.weapon >= 0 && input.weapon < LoadoutCatalog.Slots && requestedWeapon != frame.weapon && player.switchTime <= 0)
            {
                frame.weapon = requestedWeapon;
                frame.aiming = input.aiming;
                frame.reload = 0;
                player.switchTime = .26f;
                RefreshAmmo(player);
            }
            int index = frame.weapon;
            var spec = weapons[index];
            if (frame.reload > 0)
            {
                frame.reload = Mathf.Max(0, frame.reload - delta);
                if (frame.reload <= 0)
                {
                    int count = Mathf.Min(spec.capacity - player.magazines[index], player.reserves[index]);
                    player.magazines[index] += count;
                    player.reserves[index] -= count;
                }
            }
            if (interact) Collect(player);
            if ((reload || (input.autoReload && player.magazines[index] == 0)) && frame.reload <= 0 &&
                player.switchTime <= 0 && player.reserves[index] > 0 && player.magazines[index] < spec.capacity)
                frame.reload = spec.reload;
            if ((shoot || (spec.automatic && input.trigger)) && player.nextFire <= 0 &&
                player.switchTime <= 0 && frame.reload <= 0 && !frame.sprint)
            {
                if (player.magazines[index] > 0)
                {
                    player.magazines[index]--;
                    frame.shotWeapon = index;
                    frame.shots++;
                    frame.shotEvent++;
                    player.nextFire = spec.cadence;
                    ResolveAttack(slot, spec);
                }
                else if (player.nextDry <= 0)
                {
                    frame.emptyEvent++;
                    player.nextDry = .33f;
                }
            }
            RefreshAmmo(player);
        }

        void ResolveAttack(int slot, WeaponSpec spec)
        {
            ref var frame = ref fighters[slot].frame;
            Vector3 origin = Eye(frame);
            var rotation = Quaternion.Euler(frame.pitch, frame.yaw, 0);
            frame.shotEnd = origin + rotation * Vector3.forward * spec.range;
            frame.surface = ImpactSurface.Air;
            bool hit = false, headshot = false;
            Array.Clear(pelletDamage,0,pelletDamage.Length);
            for (int pellet = 0; pellet < spec.pellets; pellet++)
            {
                float spread = spec.spread * (frame.aiming ? .55f : 1) * (frame.speed > 2 ? 1.45f : 1);
                Vector2 variance = UnityEngine.Random.insideUnitCircle * spread;
                var direction = rotation * Quaternion.Euler(variance.x, variance.y, 0) * Vector3.forward;
                var ray = new Ray(origin, direction);
                bool obstructed = AimVisibility.TryObstruction(ray, spec.range, out var contact);
                float nearest = obstructed ? contact.distance : spec.range;
                int victim = -1;
                Vector3 normal = default;
                HitZone zone = default;
                for (int other = 0; other < fighters.Length; other++)
                {
                    var candidate = fighters[other];
                    if (other == slot || candidate == null || !match.players[other].connected || candidate.frame.health <= 0 ||
                        !CombatHitboxes.TryHit(ray, candidate.frame, match.elapsed, nearest, out float distance, out var hitNormal, out var hitZone)) continue;
                    nearest = distance;
                    victim = other;
                    normal = hitNormal;
                    zone = hitZone;
                }
                if (pellet == 0)
                {
                    frame.shotEnd = ray.GetPoint(nearest);
                    frame.surface = victim >= 0 ? ImpactSurface.Player :
                        obstructed ? ShotEffects.Classify(contact.collider, contact.point) : ImpactSurface.Air;
                }
                if (victim >= 0)
                {
                    if (fighters[victim].frame.protection > 0) continue;
                    int damage = spec.DamageAt(zone, nearest);
                    if (damage == 0) continue;
                    if (pelletDamage[victim] == 0)
                    {
                        impactPoints[victim] = ray.GetPoint(nearest);
                        impactNormals[victim] = normal;
                    }
                    pelletDamage[victim] += damage;
                    headshot |= zone == HitZone.Head;
                    hit = true;
                }
                else if (obstructed && arena.training && arena.targets != null)
                {
                    int target = Array.IndexOf(arena.targets, contact.transform);
                    if (target >= 0)
                    {
                        targetFeedback[target] = .18f;
                        hit = true;
                    }
                }
            }
            if (!hit) return;
            frame.hits++;
            frame.hitEvent++;
            if (headshot) frame.headshotEvent++;
            if (arena.training && !match.players[slot].practiceTarget) TargetHitEvent++;
            bool eliminated = false;
            for (int other = 0; other < fighters.Length; other++)
            {
                if (pelletDamage[other] <= 0) continue;
                var enemy = fighters[other];
                match.AddImpact(other, enemy.frame.spawn, frame.weapon, impactPoints[other], impactNormals[other]);
                enemy.frame.health = Mathf.Max(0,enemy.frame.health - pelletDamage[other]);
                if (enemy.frame.health > 0) continue;
                enemy.frame.deaths++;
                enemy.frame.streak = 0;
                enemy.frame.respawn = match.rules.respawn;
                enemy.frame.reload = enemy.frame.speed = 0;
                enemy.frame.aiming = enemy.frame.sprint = false;
                enemy.motor.enabled = false;
                frame.kills++;
                if (arena.training) continue;
                match.AddKill(slot,other,frame.weapon);
                frame.streak++;
                frame.best = Mathf.Max(frame.best,frame.streak);
                eliminated = true;
            }
            if (!eliminated) return;
            if (match.phase == MatchPhase.SuddenDeath)
            {
                if (finalists[slot]) Finish(slot,EndReason.SuddenDeath);
            }
            else if (frame.kills >= match.rules.limit) Finish(slot,EndReason.KillLimit);
        }

        void Collect(Fighter player)
        {
            int index = NearbySupply(player);
            if (index < 0) return;
            if (SupplyPoints.Health(index))
                player.frame.health = Mathf.Min(100, player.frame.health + (index == 3 ? 25 : 55));
            else
            {
                int ammo = SupplyPoints.AmmoWeapon(index, player.frame.loadout);
                player.reserves[ammo] = Mathf.Min(weapons[ammo].maxReserve, player.reserves[ammo] + weapons[ammo].capacity * 2);
            }
            player.frame.pickupEvent++;
            pickupTimers[index] = 12;
        }

        public int NearbySupply(int slot) => match.InCombat && fighters[slot] is { } player && player.frame.health > 0
            ? NearbySupply(player) : -1;

        int NearbySupply(Fighter player)
        {
            for (int index = 0; index < pickupTimers.Length; index++)
            {
                if (pickupTimers[index] > 0 || !SupplyPoints.WithinReach(player.frame.position, arena.pickupPositions[index], player.motor.gameObject.layer))
                    continue;
                if (SupplyPoints.Health(index))
                {
                    if (player.frame.health < 100) return index;
                }
                else
                {
                    int ammo = SupplyPoints.AmmoWeapon(index, player.frame.loadout);
                    if (player.reserves[ammo] < weapons[ammo].maxReserve) return index;
                }
            }
            return -1;
        }

        void UpdateTargets(float delta)
        {
            for (int i = 0; i < targetOrigins.Length; i++)
            {
                var target = arena.targets[i];
                if (i >= 2)
                {
                    var travel = arena.targetTravel != null ? arena.targetTravel[i] : Vector3.right * 1.4f;
                    target.position = targetOrigins[i] + travel * Mathf.Sin(match.elapsed * (1.2f + i * .18f));
                }
                bool wasHit = targetFeedback[i] > 0;
                targetFeedback[i] = Mathf.Max(0,targetFeedback[i] - delta);
                if (arena.targetIndicators != null && wasHit)
                {
                    targetTint.Clear();
                    if (targetFeedback[i] > 0) targetTint.SetColor(BaseColor, new Color(.4f,1,.7f));
                    arena.targetIndicators[i].SetPropertyBlock(targetTint);
                }
                else if (arena.targetIndicators == null)
                    target.GetComponent<Renderer>().sharedMaterial = targetFeedback[i] > 0 ? arena.teal : arena.orange;
            }
        }

        static void RefreshAmmo(Fighter player)
        {
            player.frame.magazine = player.magazines[player.frame.weapon];
            player.frame.reserve = player.reserves[player.frame.weapon];
        }

        public static Vector3 Eye(FighterFrame fighter) => fighter.position + Vector3.up * (fighter.crouch ? .98f : 1.58f);
    }
}
