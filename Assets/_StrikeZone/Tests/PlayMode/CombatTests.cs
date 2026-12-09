using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StrikeZone.Tests
{
    public sealed class CombatTests
    {
        GameObject root;
        Material material;
        WeaponSpec[] weapons;

        DuelSimulation Setup(bool training, out DuelFrame state, bool floor = true, int population = 2)
        {
            root = new GameObject("Arena de prueba");
            var arena = root.AddComponent<ArenaLayout>();
            arena.training = training;
            float height = floor ? .03f : 204f;
            arena.spawns = new[] { new Vector3(0,height,-3), new Vector3(0,height,3) };
            state = new DuelFrame { host = "Lince uno", guest = "Lince dos", rules = new MatchRules(), phase = MatchPhase.Countdown, remaining = .016f };
            if (population == 8)
            {
                arena.spawns = new Vector3[population];
                for (int slot = 0; slot < population; slot++)
                {
                    arena.spawns[slot] = new Vector3(Mathf.Cos(slot * Mathf.PI / 4) * 8,.05f,Mathf.Sin(slot * Mathf.PI / 4) * 8);
                    state.players[slot] = new ParticipantFrame { name = "Operador " + slot, connected = true };
                }
            }
            weapons = Enumerable.Range(0,WeaponSpec.Count).Select(WeaponSpec.Create).ToArray();
            material = ArenaLayout.MaterialFor(Color.gray);
            if (floor) ArenaLayout.Shape(root.transform, "Suelo", PrimitiveType.Cube, new Vector3(0,-.2f,0),
                new Vector3(30,.4f,30), material);
            Physics.SyncTransforms();
            return new DuelSimulation(arena, weapons, state);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (root != null) Object.Destroy(root);
            if (material != null) Object.Destroy(material);
            if (weapons != null) foreach (var weapon in weapons) Object.Destroy(weapon);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EightPlayersSpawnOnSeparateSolidGround()
        {
            var combat = Setup(false,out var state,true,8);
            Assert.That(combat.IsReady,Is.True);
            for (int slot = 0; slot < 8; slot++)
            {
                Assert.That(state.Fighter(slot).grounded,Is.True);
                for (int other = 0; other < slot; other++)
                    Assert.That((state.Fighter(slot).position - state.Fighter(other).position).sqrMagnitude,Is.GreaterThan(1.3f));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator TacticalMapUsesArenaCoordinatesAndRestrictsCombatantMarkers()
        {
            Setup(false, out var state);
            var arena = root.GetComponent<ArenaLayout>();
            using var map = new TacticalMap(arena);
            Assert.That(map.Floor.width, Is.GreaterThan(0));
            Assert.That(map.Floor.height, Is.GreaterThan(0));
            Assert.That(map.Project(map.Bounds.min), Is.EqualTo(Vector2.zero));
            Assert.That(map.Project(map.Bounds.max), Is.EqualTo(Vector2.one));
            Assert.That(map.Project(state.first.position).y, Is.LessThan(map.Project(state.second.position).y));
            Assert.That(map.Supplies, Is.SameAs(arena.pickupPositions));
            Assert.That(TacticalMap.ShowPlayer(state,0,0,false), Is.True);
            Assert.That(TacticalMap.ShowPlayer(state,1,0,false), Is.False);
            Assert.That(TacticalMap.ShowPlayer(state,1,-1,true), Is.True);
            state.players[1].practiceTarget = true;
            Assert.That(TacticalMap.ShowPlayer(state,1,-1,true), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator IndustrialSessionSeatsEightCombatantsAndNoSpectatorMotor()
        {
            root = new GameObject(MapCatalog.For(0).Name);
            var arena = root.AddComponent<ArenaLayout>();
            arena.spawns = Enumerable.Range(0,8).Select(i =>
                new Vector3(Mathf.Cos(i * Mathf.PI / 4) * 8,.05f,Mathf.Sin(i * Mathf.PI / 4) * 8)).ToArray();
            material = ArenaLayout.MaterialFor(Color.gray);
            ArenaLayout.Shape(root.transform,"Suelo",PrimitiveType.Cube,new Vector3(0,-.2f,0),new Vector3(30,.4f,30),material);
            weapons = Enumerable.Range(0,WeaponSpec.Count).Select(WeaponSpec.Create).ToArray();
            var state = new DuelFrame { host = "Operador", rules = new MatchRules { exhibition = true } };
            state.players[0] = new ParticipantFrame { connected = true, spectator = true, name = state.host };
            for (int i = 1; i <= 8; i++)
                state.players[i] = new ParticipantFrame { connected = true, name = "Combatiente " + i };
            var combat = new DuelSimulation(arena,weapons,state);
            Assert.That(combat.IsReady,Is.True);
            Assert.That(root.GetComponentsInChildren<CharacterController>().Length,Is.EqualTo(8));
            Assert.That(state.Fighter(0).spawn,Is.Zero);
            Assert.That(state.ConnectedCount,Is.EqualTo(8));
            for (int a = 1; a <= 8; a++)
                for (int b = 1; b < a; b++)
                    Assert.That((state.Fighter(a).position - state.Fighter(b).position).sqrMagnitude,Is.GreaterThan(1.3f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerLayerKeepsFighterOnDefaultFloorAndLandsAfterJump()
        {
            var combat = Setup(true, out var state);
            Assert.That(combat.IsReady, Is.True);
            var input = new CombatInput { yaw = 0 };
            for (int i = 0; i < 90; i++) combat.Tick(1f / 60, input, default);
            Assert.That(state.first.grounded, Is.True);
            Assert.That(state.first.position.y, Is.InRange(-.08f,.15f));
            input.jump = 1;
            for (int i = 0; i < 12; i++) combat.Tick(1f / 60, input, default);
            Assert.That(state.first.position.y, Is.GreaterThan(.45f));
            for (int i = 0; i < 90; i++) combat.Tick(1f / 60, input, default);
            Assert.That(state.first.grounded, Is.True);
            Assert.That(state.first.position.y, Is.InRange(-.08f,.15f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneWithoutFloorDoesNotStartTheMotorOrAdvanceTheMatch()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("aparición sobre suelo sólido"));
            var combat = Setup(true, out var state, false);
            Assert.That(combat.IsReady, Is.False);
            Assert.That(root.GetComponentInChildren<CharacterController>().enabled, Is.False);
            combat.Tick(.3f, default, default);
            Assert.That(state.phase, Is.EqualTo(MatchPhase.Countdown));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TrainingRetainsAmmoAcrossSwitchAndReloads()
        {
            var combat = Setup(true, out var state);
            var input = new CombatInput { yaw = 0, weapon = 1 };
            combat.Tick(.02f, input, default);
            combat.Tick(.3f, input, default);
            Assert.That(state.phase, Is.EqualTo(MatchPhase.Playing));
            combat.Tick(.27f, input, default);
            input.fire = 1;
            combat.Tick(.02f, input, default);
            Assert.That(state.first.magazine, Is.EqualTo(11));
            input.weapon = 0;
            combat.Tick(.3f, input, default);
            Assert.That(state.first.magazine, Is.EqualTo(30));
            input.weapon = 1;
            combat.Tick(.3f, input, default);
            Assert.That(state.first.magazine, Is.EqualTo(11));
            input.reload = 1;
            combat.Tick(.3f, input, default);
            Assert.That(state.first.reload, Is.GreaterThan(0));
            for (int i = 0; i < 90; i++) combat.Tick(.02f, input, default);
            Assert.That(state.first.magazine, Is.EqualTo(12));
            Assert.That(state.first.reserve, Is.EqualTo(47));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SupplyRequiresReachAndCannotBeCollectedTwiceBeforeRespawn()
        {
            var combat = Setup(false, out var state);
            var arena = root.GetComponent<ArenaLayout>();
            var firstMotor = root.transform.Find("Motor 1");
            var secondMotor = root.transform.Find("Motor 2");
            firstMotor.position = new Vector3(-1,.06f,0);
            secondMotor.position = new Vector3(1,.06f,0);
            arena.pickupPositions = Enumerable.Repeat(new Vector3(14,.4f,14),5).ToArray();
            arena.pickupPositions[1] = new Vector3(0,.4f,0);
            var wall = ArenaLayout.Shape(root.transform,"Obstáculo",PrimitiveType.Cube,new(-.5f,.5f,0),new(.12f,1,.36f),material);
            Physics.SyncTransforms();
            combat.Tick(.02f, default, default);
            combat.Tick(.02f, default, default);
            Assert.That(combat.NearbySupply(0), Is.EqualTo(-1));
            Assert.That(combat.NearbySupply(1), Is.EqualTo(1));
            Assert.That(SupplyPoints.NearbyForClient(arena,state,0,weapons), Is.EqualTo(-1));
            Assert.That(SupplyPoints.NearbyForClient(arena,state,1,weapons), Is.EqualTo(1));

            wall.SetActive(false);
            Physics.SyncTransforms();
            var interact = new CombatInput { interact = 1 };
            combat.Tick(.02f, interact, interact);
            Assert.That(state.first.pickupEvent, Is.EqualTo(1));
            Assert.That(state.second.pickupEvent, Is.Zero);
            Assert.That(state.first.reserve, Is.EqualTo(weapons[WeaponSpec.Rifle].initialReserve + weapons[WeaponSpec.Rifle].capacity * 2));
            Assert.That(SupplyPoints.Available(state.pickups,1), Is.False);
            for (int i = 0; i < 119; i++) combat.Tick(.1f, interact, interact);
            Assert.That(SupplyPoints.Available(state.pickups,1), Is.False);
            combat.Tick(.12f, interact, interact);
            Assert.That(SupplyPoints.Available(state.pickups,1), Is.True);
            Assert.That(state.first.pickupEvent, Is.EqualTo(1));
            Assert.That(state.second.pickupEvent, Is.Zero);
            combat.Tick(.02f, interact, new CombatInput { interact = 2 });
            Assert.That(state.second.pickupEvent, Is.EqualTo(1));
            Assert.That(SupplyPoints.Available(state.pickups,1), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TrainingSupplyUsesConfiguredActionAndPistolReserve()
        {
            var combat = Setup(true, out var state);
            var arena = root.GetComponent<ArenaLayout>();
            arena.pickupPositions = Enumerable.Repeat(new Vector3(13,.4f,13),5).ToArray();
            arena.pickupPositions[0] = state.first.position + new Vector3(.65f,.4f,0);
            combat.Tick(.02f, default, default);
            Assert.That(combat.NearbySupply(0), Is.EqualTo(0));
            combat.Tick(.02f, new CombatInput { interact = 1 }, default);
            Assert.That(state.first.pickupEvent, Is.EqualTo(1));
            combat.Tick(.3f, new CombatInput { weapon = 1, interact = 1 }, default);
            Assert.That(state.first.weapon, Is.EqualTo(WeaponSpec.Pistol));
            Assert.That(state.first.reserve, Is.EqualTo(weapons[WeaponSpec.Pistol].initialReserve + weapons[WeaponSpec.Pistol].capacity * 2));
            Assert.That(combat.NearbySupply(0), Is.EqualTo(-1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator HostValidatesHitsEliminatesAndStopsExactlyAtLimit()
        {
            var combat = Setup(false, out var state);
            var first = new CombatInput { yaw = 0 };
            var second = new CombatInput { yaw = 180 };
            state.rules.limit = 1;
            combat.Tick(.02f, first, second);
            weapons[WeaponSpec.Rifle].spread = 0;
            first.fire = 1;
            combat.Tick(.02f, first, second);
            Assert.That(state.second.health, Is.EqualTo(100));
            Assert.That(state.impactSequence, Is.Zero);
            for (int frame = 0; frame < 120; frame++) combat.Tick(.02f, first, second);
            for (int shot = 2; shot <= 7 && state.InCombat; shot++)
            {
                first.fire = shot;
                combat.Tick(.29f, first, second);
            }
            Assert.That(state.first.kills, Is.EqualTo(1));
            Assert.That(state.second.health, Is.Zero);
            Assert.That(state.impactSequence, Is.EqualTo(state.first.hits));
            Assert.That(state.feed[0].weapon, Is.EqualTo(WeaponSpec.Rifle));
            Assert.That(state.reason, Is.EqualTo(EndReason.KillLimit));
            Assert.That(state.winner, Is.Zero);
            int shots = state.first.shots;
            first.fire++;
            combat.Tick(.3f, first, second);
            Assert.That(state.first.shots, Is.EqualTo(shots));
            yield return null;
        }

        [TestCase(0f, 1.64f, false, 40, 1)]
        [TestCase(0f, 1.20f, false, 20, 0)]
        [TestCase(.32f, 1.33f, false, 15, 0)]
        [TestCase(.15f, .47f, false, 13, 0)]
        [TestCase(0f, .47f, false, 0, 0)]
        [TestCase(0f, 1.64f, true, 0, 0)]
        [TestCase(0f, 1.11f, true, 40, 1)]
        public void HostResolvesOneZoneForEachProjectile(float x, float height, bool crouch, int damage, int headshots)
        {
            var combat = Setup(false, out var state);
            weapons[WeaponSpec.Rifle].spread = 0;
            var opponent = new CombatInput { yaw = 180, crouch = crouch };
            for (int i = 0; i < 115; i++) combat.Tick(.02f, default, opponent);
            var input = AimAt(state.first, state.second.position + new Vector3(x, height, 0));
            input.fire = 1;
            combat.Tick(.02f, input, opponent);
            Assert.That(state.second.health, Is.EqualTo(100 - damage));
            Assert.That(state.first.headshotEvent, Is.EqualTo(headshots));
            Assert.That(state.impactSequence, Is.EqualTo(damage == 0 ? 0 : 1));
        }

        [TestCase(WeaponSpec.Pistol, 11, 45, 25, 14)]
        [TestCase(WeaponSpec.Rifle, 25, 70, 20, 13)]
        [TestCase(WeaponSpec.Shotgun, 4, 27, 12, 3)]
        public void EachWeaponHasItsOwnDamageCurve(int weapon, float start, float end, int near, int far)
        {
            var spec = WeaponSpec.Create(weapon);
            try
            {
                Assert.That(spec.DamageAt(HitZone.Torso, start), Is.EqualTo(near));
                Assert.That(spec.DamageAt(HitZone.Torso, end), Is.EqualTo(far));
                Assert.That(spec.DamageAt(HitZone.Torso, end + 10), Is.EqualTo(far));
            }
            finally { Object.Destroy(spec); }
        }

        [Test]
        public void ShotgunCountsEightPelletsButOneImpact()
        {
            var combat = Setup(true, out var state);
            const int bot = DuelSimulation.PracticeSlot;
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            weapons[WeaponSpec.Shotgun].spread = 0;
            var input = AimAt(state.first, state.Fighter(bot).position + Vector3.up * 1.2f);
            input.loadoutRequest = 2;
            combat.Tick(.02f, input, default);
            combat.Tick(.02f, input, default);
            input.fire = 1;
            combat.Tick(.02f, input, default);
            Assert.That(state.first.weapon, Is.EqualTo(WeaponSpec.Shotgun));
            Assert.That(state.Fighter(bot).health, Is.EqualTo(4));
            Assert.That(state.impactSequence, Is.EqualTo(1));
            Assert.That(state.first.hits, Is.EqualTo(1));
        }

        static CombatInput AimAt(FighterFrame shooter, Vector3 target)
        {
            var direction = (target - DuelSimulation.Eye(shooter)).normalized;
            return new CombatInput
            {
                yaw = Mathf.Repeat(Quaternion.LookRotation(direction).eulerAngles.y, 360),
                pitch = -Mathf.Asin(direction.y) * Mathf.Rad2Deg
            };
        }

        [UnityTest]
        public IEnumerator TrainingEquipsBothPrimariesAndOneSharedSecondary()
        {
            var combat = Setup(true, out var state);
            var input = new CombatInput();
            combat.Tick(.02f,input,default);
            for (int selection = 0; selection < LoadoutCatalog.Count; selection++)
            {
                input.loadoutRequest = selection + 1;
                input.weapon = 0;
                input.aiming = true;
                combat.Tick(.3f,input,default);
                int primary = LoadoutCatalog.Weapon(selection, 0);
                Assert.That(state.first.weapon,Is.EqualTo(primary));
                Assert.That(state.first.magazine,Is.EqualTo(weapons[primary].capacity));
                Assert.That(state.first.aiming,Is.True);
                input.weapon = 1;
                combat.Tick(.3f,input,default);
                Assert.That(state.first.weapon,Is.EqualTo(WeaponSpec.Pistol));
                input.weapon = 2;
                input.loadoutRequest = 4;
                combat.Tick(.3f,input,default);
                Assert.That(state.first.weapon,Is.EqualTo(WeaponSpec.Pistol));
                Assert.That(state.first.loadout,Is.EqualTo(selection));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator LivingPlayersKeepTheirClassAndRespawnWithTheSelectedPrimary()
        {
            var combat = Setup(false, out var state);
            state.rules.respawn = 1;
            var first = new CombatInput { yaw = 0 };
            var second = new CombatInput { yaw = 180, loadoutRequest = 2 };
            combat.Tick(.02f, first, second);
            for (int i = 0; i < 115; i++) combat.Tick(.02f, first, second);
            Assert.That(state.second.loadout, Is.Zero);
            weapons[WeaponSpec.Rifle].spread = 0;
            for (int shot = 0; shot < 10 && state.second.health > 0; shot++)
            {
                first.fire++;
                combat.Tick(.25f, first, second);
            }
            Assert.That(state.second.health, Is.Zero);
            Assert.That(state.feed[0].weapon, Is.EqualTo(WeaponSpec.Rifle));
            combat.Tick(.20f, first, second);
            Assert.That(state.players[1].selectedLoadout, Is.EqualTo(1));
            for (int tick = 0; tick < 50 && state.second.health == 0; tick++)
                combat.Tick(.02f, first, second);
            Assert.That(state.second.health, Is.EqualTo(100));
            Assert.That(state.second.weapon, Is.EqualTo(WeaponSpec.Shotgun));
            Assert.That(state.second.magazine, Is.EqualTo(weapons[WeaponSpec.Shotgun].capacity));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PracticeBotUsesDamageOcclusionAndRespawnWithoutJoiningTheRanking()
        {
            var combat = Setup(true, out var state);
            const int botSlot = DuelSimulation.PracticeSlot;
            state.rules.respawn = 1;
            weapons[WeaponSpec.Rifle].spread = 0;
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            var initial = state.Fighter(botSlot);
            Assert.That(initial.health, Is.EqualTo(100));
            Assert.That(state.players[botSlot].practiceTarget, Is.True);
            Assert.That(state.ConnectedCount, Is.EqualTo(1));
            Assert.That(state.Ranked(), Is.EqualTo(new[] { 0 }));

            var input = AimAtBot();
            combat.Tick(.02f, input, default);
            input.fire = 1;
            combat.Tick(.02f, input, default);
            Assert.That(state.Fighter(botSlot).health, Is.EqualTo(80));
            Assert.That(state.first.hitEvent, Is.EqualTo(1));
            Assert.That(state.impacts[0].victim, Is.EqualTo(botSlot));
            var wall = ArenaLayout.Shape(root.transform, "Separación",
                PrimitiveType.Cube, (state.first.position + initial.position) * .5f + Vector3.up,
                new Vector3(2,2,.14f), material);
            Physics.SyncTransforms();
            input.fire++;
            combat.Tick(.14f, input, default);
            Assert.That(state.Fighter(botSlot).health, Is.EqualTo(80));
            Assert.That(state.first.hitEvent, Is.EqualTo(1));
            wall.SetActive(false);
            Assert.That(combat.RestorePracticeBot(false), Is.True);

            Assert.That(combat.SetPracticeBot(PracticeBotMode.Patrol), Is.True);
            for (int i = 0; i < 30; i++) combat.Tick(1f/60, input, default);
            Assert.That(Vector3.Distance(initial.position, state.Fighter(botSlot).position), Is.GreaterThan(.18f));
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            Assert.That(combat.RestorePracticeBot(true), Is.True);
            int previousSpawn = state.Fighter(botSlot).spawn;
            combat.Tick(.27f, AimAtBot(), default);
            for (int i = 0; i < 5; i++)
            {
                int nextFire = input.fire + 1;
                input = AimAtBot();
                input.fire = nextFire;
                combat.Tick(.14f, input, default);
            }
            Assert.That(state.Fighter(botSlot).health, Is.Zero);
            Assert.That(state.feedCount, Is.Zero);
            Assert.That(state.InCombat, Is.True);
            for (int i = 0; i < 70; i++) combat.Tick(1f/60, input, default);
            Assert.That(state.Fighter(botSlot).health, Is.EqualTo(100));
            Assert.That(state.Fighter(botSlot).spawn, Is.GreaterThan(previousSpawn));
            combat.ResetPracticeStats();
            Assert.That(state.first.shots + state.first.hits + state.first.kills, Is.Zero);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Off), Is.True);
            Assert.That(state.players[botSlot].connected, Is.False);
            yield return null;

            CombatInput AimAtBot()
            {
                var direction = (state.Fighter(botSlot).position + Vector3.up * 1.22f - DuelSimulation.Eye(state.first)).normalized;
                return new CombatInput
                {
                    yaw = Mathf.Repeat(Quaternion.LookRotation(direction).eulerAngles.y,360),
                    pitch = -Mathf.Asin(direction.y) * Mathf.Rad2Deg
                };
            }
        }

        [UnityTest]
        public IEnumerator RepeatedShotsSupportColliderOnlySurfacesAndNearbyVisualChildren()
        {
            var combat = Setup(true, out var state);
            weapons[WeaponSpec.Rifle].spread = 0;
            var proxy = new GameObject("Walls_Merged");
            proxy.transform.SetParent(root.transform, false);
            proxy.transform.position = state.first.position + new Vector3(0, 1.4f, 2.5f);
            var volume = proxy.AddComponent<BoxCollider>();
            volume.size = new Vector3(4, 3, .25f);
            Physics.SyncTransforms();
            var input = new CombatInput { yaw = 0 };
            combat.Tick(.02f, input, default);
            for (int shot = 1; shot <= 48; shot++)
            {
                if (shot == 25)
                {
                    material.name = "metal de prueba";
                    ArenaLayout.Shape(proxy.transform, "Geometría visual",
                        PrimitiveType.Cube, Vector3.zero, new Vector3(4, 3, .25f), material, false);
                    Physics.SyncTransforms();
                }
                if (state.first.magazine == 1)
                {
                    input.reload++;
                    combat.Tick(.12f, input, default);
                    for (int tick = 0; tick < 95; tick++) combat.Tick(.02f, input, default);
                }
                input.fire++;
                combat.Tick(.14f, input, default);
                Assert.That(state.first.shots, Is.EqualTo(shot));
                Assert.That(state.first.surface, Is.EqualTo(shot < 25 ? ImpactSurface.Concrete : ImpactSurface.Metal));
            }
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator DualCamerasKeepSeparateWeaponsAndAvatarsThroughRespawn()
        {
            Setup(false,out var state);
            var arena = root.GetComponent<ArenaLayout>();
            var left = new GameObject("Cámara izquierda").AddComponent<Camera>();
            left.transform.SetParent(root.transform,false);
            arena.playerCamera = left;
            arena.pickupModels = new Transform[0];
            if (Object.FindAnyObjectByType<AudioListener>() == null) root.AddComponent<AudioListener>();
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<OperatorVisual>("Assets/_StrikeZone/Editor/InternalArt/OperatorVisual.asset");
            Assert.That(art, Is.Not.Null);
            using var presentation = new ArenaPresentation(arena,weapons,0,art);
            var director = new SpectatorDirector(arena);
            var options = new GameOptions { effects = 0, ui = 0, ambience = 0, postProcessing = false };
            state.phase = MatchPhase.Playing;
            state.players[0].fighter.weapon = WeaponSpec.Rifle;
            state.players[1].fighter.weapon = WeaponSpec.Shotgun;
            Draw();
            var right = root.GetComponentsInChildren<Camera>().Single(camera => camera != left);
            var leftRig = left.GetComponentInChildren<AnimatedRig>(true);
            var rightRig = right.GetComponentInChildren<AnimatedRig>(true);
            Assert.That(leftRig.carried[WeaponSpec.Rifle].activeInHierarchy, Is.True);
            Assert.That(rightRig.carried[WeaponSpec.Shotgun].activeInHierarchy, Is.True);
            Assert.That(leftRig.carried[WeaponSpec.Shotgun].activeInHierarchy, Is.False);
            Assert.That(rightRig.carried[WeaponSpec.Rifle].activeInHierarchy, Is.False);
            Assert.That(VisibleLayer(left,rightRig.gameObject.layer), Is.False);
            Assert.That(VisibleLayer(right,leftRig.gameObject.layer), Is.False);
            int leftAvatar = LayerMask.NameToLayer("SpectatorAvatarLeft"), rightAvatar = LayerMask.NameToLayer("SpectatorAvatarRight");
            Assert.That(leftAvatar, Is.GreaterThanOrEqualTo(0));
            Assert.That(rightAvatar, Is.GreaterThanOrEqualTo(0));
            Assert.That(VisibleLayer(left,leftAvatar) || VisibleLayer(right,rightAvatar), Is.False);
            Assert.That(VisibleLayer(left,rightAvatar) && VisibleLayer(right,leftAvatar), Is.True);
            Assert.That(right.GetComponentsInChildren<AudioListener>(true), Is.Empty);
            Assert.That(right.GetComponentsInChildren<AudioSource>(true), Is.Empty);
            state.players[0].fighter.shotWeapon = WeaponSpec.Rifle;
            state.players[1].fighter.shotWeapon = WeaponSpec.Shotgun;
            state.players[0].fighter.shotEvent++;
            state.players[1].fighter.shotEvent++;
            Draw();
            Draw();
            Assert.That(presentation.WeaponAudio.Requests(WeaponSpec.Rifle,WeaponSound.Fire,false), Is.EqualTo(1));
            Assert.That(presentation.WeaponAudio.Requests(WeaponSpec.Rifle,WeaponSound.Fire,true), Is.Zero);
            Assert.That(presentation.WeaponAudio.Requests(WeaponSpec.Shotgun,WeaponSound.Fire,true), Is.EqualTo(1));
            Assert.That(presentation.WeaponAudio.Requests(WeaponSpec.Shotgun,WeaponSound.Fire,false), Is.Zero);
            left.targetDisplay = 1;
            Draw();
            Assert.That(right.targetDisplay, Is.EqualTo(1));
            left.targetDisplay = 0;
            state.players[1].fighter.health = 0;
            state.players[1].fighter.respawn = 3;
            Draw();
            Assert.That(director.RightTarget, Is.EqualTo(1));
            Assert.That(rightRig.gameObject.activeInHierarchy, Is.False);
            state.players[1].fighter.health = 100;
            state.players[1].fighter.spawn++;
            state.players[1].fighter.position += Vector3.right * 6;
            Draw();
            Assert.That(rightRig.carried[WeaponSpec.Shotgun].activeInHierarchy, Is.True);
            Assert.That(right.transform.position.x, Is.EqualTo(state.second.position.x).Within(.01f));
            state.players[1].connected = false;
            Draw();
            Assert.That(director.RightTarget, Is.EqualTo(-1));
            Assert.That(right.cullingMask, Is.Zero);
            yield return null;

            void Draw()
            {
                director.Update(state,left,false,.1f);
                var fighter = state.Fighter(director.Target);
                presentation.Render(state,director.Target,fighter.yaw,fighter.pitch,options,.1f,director);
            }

            static bool VisibleLayer(Camera camera,int layer) => (camera.cullingMask & (1 << layer)) != 0;
        }

        [UnityTest]
        public IEnumerator OriginalModelsRemainInViewWhenEquippingAndAiming()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requiere un dispositivo gráfico para activar los brazos y la cámara URP.");
            var combat = Setup(true, out var state);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            var arena = root.GetComponent<ArenaLayout>();
            var camera = new GameObject("Cámara de regresión").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.nearClipPlane = .042f;
            arena.playerCamera = camera;
            arena.pickupModels = new Transform[0];
            if (Object.FindAnyObjectByType<AudioListener>() == null) root.AddComponent<AudioListener>();
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<OperatorVisual>(
                "Assets/_StrikeZone/Editor/InternalArt/OperatorVisual.asset");
            Assert.That(art, Is.Not.Null);
            using var presentation = new ArenaPresentation(arena, weapons, 0, art);
            var rig = camera.GetComponentInChildren<AnimatedRig>(true);
            Assert.That(rig, Is.Not.Null);
            var options = new GameOptions { effects = 0, ui = 0, ambience = 0, fov = 78 };
            state.phase = MatchPhase.Playing;
            const int bot = DuelSimulation.PracticeSlot;
            state.players[bot].fighter.position = state.first.position + new Vector3(.1f, 0, 4);
            state.players[bot].fighter.yaw = 185;
            foreach (int id in new[] { WeaponSpec.Rifle, WeaponSpec.Pistol, WeaponSpec.Shotgun, WeaponSpec.Rifle })
            {
                state.players[0].fighter.weapon = state.players[bot].fighter.weapon = id;
                state.players[0].fighter.aiming = false;
                state.players[0].fighter.reload = 0;
                state.players[0].fighter.speed = 0;
                for (int tick = 0; tick < 3; tick++)
                {
                    presentation.Render(state, 0, 0, 0, options, .10f);
                    yield return null;
                }
                Assert.That(rig.carried.Count(weapon => weapon.activeSelf), Is.EqualTo(1));
                Assert.That(rig.carried[id].activeInHierarchy, Is.True);
                Assert.That(Visible(rig, id), Is.True, weapons[id].title);
                state.players[0].fighter.aiming = true;
                for (int tick = 0; tick < 4; tick++)
                {
                    presentation.Render(state, 0, 0, 0, options, .10f);
                    yield return null;
                }
                Assert.That(camera.fieldOfView, Is.LessThan(options.fov));
                Assert.That(Visible(rig, id), Is.True, weapons[id].title);
            }

            bool Visible(AnimatedRig operatorRig, int id)
            {
                var frustum = GeometryUtility.CalculateFrustumPlanes(camera);
                var geometry = operatorRig.carried[id].transform;
                var projected = geometry.GetComponentsInChildren<Renderer>().Where(renderer =>
                    renderer.enabled && renderer.gameObject.activeInHierarchy && !renderer.forceRenderingOff &&
                    (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0 &&
                    GeometryUtility.TestPlanesAABB(frustum, renderer.bounds)).ToArray();
                return projected.Any(renderer =>
                {
                    var center = camera.WorldToViewportPoint(renderer.bounds.center);
                    return center.z > camera.nearClipPlane && center.x > 0 && center.x < 1 && center.y > 0 && center.y < 1;
                });
            }
        }

        [UnityTest]
        public IEnumerator WeaponEventsReachTheLocalAndRemoteSources()
        {
            var combat = Setup(true, out var state);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            var arena = root.GetComponent<ArenaLayout>();
            var camera = new GameObject("Cámara para audio").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            arena.playerCamera = camera;
            arena.pickupModels = new Transform[0];
            if (Object.FindAnyObjectByType<AudioListener>() == null) root.AddComponent<AudioListener>();
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<OperatorVisual>(
                "Assets/_StrikeZone/Editor/InternalArt/OperatorVisual.asset");
            using var presentation = new ArenaPresentation(arena, weapons, 0, art);
            var options = new GameOptions { effects = .85f, ui = 0, ambience = 0 };
            state.phase = MatchPhase.Playing;
            const int bot = DuelSimulation.PracticeSlot;
            presentation.Render(state, 0, 0, 0, options, .1f);
            for (int id = 0; id < WeaponSpec.Count; id++)
            {
                state.players[0].fighter.weapon = state.players[bot].fighter.weapon = id;
                state.players[0].fighter.reload = state.players[bot].fighter.reload = 0;
                presentation.Render(state, 0, 0, 0, options, .1f);
                var audio = presentation.WeaponAudio;
                Assert.That(audio.Submitted(id, WeaponSound.Equip, false), Is.Positive, weapons[id].title);
                if (id != WeaponSpec.Pistol)
                    Assert.That(audio.Submitted(id, WeaponSound.Equip, true), Is.Positive, weapons[id].title);
                state.players[0].fighter.shotWeapon = state.players[bot].fighter.shotWeapon = id;
                state.players[0].fighter.shotEvent++;
                state.players[bot].fighter.shotEvent++;
                state.players[0].fighter.emptyEvent++;
                state.players[bot].fighter.emptyEvent++;
                state.players[0].fighter.reload = state.players[bot].fighter.reload = weapons[id].reload;
                presentation.Render(state, 0, 0, 0, options, .1f);
                presentation.Render(state, 0, 0, 0, options, .1f); // A duplicate snapshot cannot replay the requests.
                Assert.That(audio.Requests(id, WeaponSound.Fire, false), Is.EqualTo(1));
                Assert.That(audio.Submitted(id, WeaponSound.Fire, false), Is.EqualTo(1));
                Assert.That(audio.Submitted(id, WeaponSound.Fire, true), Is.EqualTo(1));
                Assert.That(audio.Clip(id, WeaponSound.Fire), Is.SameAs(art.shots[id]));
                Assert.That(audio.Submitted(id, WeaponSound.Reload, false), Is.EqualTo(1));
                Assert.That(audio.Submitted(id, WeaponSound.Reload, true), Is.EqualTo(1));
                Assert.That(audio.Submitted(id, WeaponSound.Empty, false), Is.EqualTo(1));
                Assert.That(audio.Submitted(id, WeaponSound.Empty, true), Is.EqualTo(1));
                yield return null;
            }
            Assert.That(presentation.LocalWeaponAttack.spatialBlend, Is.Zero);
            Assert.That(presentation.LocalWeaponAttack.pitch, Is.EqualTo(1));
            Assert.That(presentation.LocalWeaponAttack.outputAudioMixerGroup, Is.SameAs(art.effects));
            Assert.That(presentation.RemoteWeaponSource(true).spatialBlend, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AuthoritativeTrainingShotsSubmitTheThreeOriginalClips()
        {
            var combat = Setup(true, out var state);
            var arena = root.GetComponent<ArenaLayout>();
            var camera = new GameObject("C?mara de audio").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            arena.playerCamera = camera;
            arena.pickupModels = new Transform[0];
            if (Object.FindAnyObjectByType<AudioListener>() == null) root.AddComponent<AudioListener>();
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<OperatorVisual>(
                "Assets/_StrikeZone/Editor/InternalArt/OperatorVisual.asset");
            using var presentation = new ArenaPresentation(arena, weapons, 0, art);
            var options = new GameOptions { effects = .85f, ui = 0, ambience = 0 };
            var input = new CombatInput { yaw = 0 };
            combat.Tick(.02f, input, default);
            presentation.Render(state, 0, 0, 0, options, .02f);

            foreach (var choice in new[] { (1, 0, WeaponSpec.Rifle), (1, 1, WeaponSpec.Pistol), (2, 0, WeaponSpec.Shotgun) })
            {
                input.loadoutRequest = choice.Item1;
                input.weapon = choice.Item2;
                combat.Tick(.3f, input, default);
                presentation.Render(state, 0, 0, 0, options, .3f);
                Assert.That(state.first.weapon, Is.EqualTo(choice.Item3));
                int before = state.first.shotEvent;
                input.fire++;
                combat.Tick(.3f, input, default);
                Assert.That(state.first.shotEvent, Is.EqualTo(before + 1));
                presentation.Render(state, 0, 0, 0, options, .3f);
                presentation.Render(state, 0, 0, 0, options, .02f);
                Assert.That(presentation.WeaponAudio.Clip(choice.Item3, WeaponSound.Fire), Is.SameAs(art.shots[choice.Item3]));
                Assert.That(presentation.WeaponAudio.Submitted(choice.Item3, WeaponSound.Fire, false), Is.EqualTo(1));
                yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BootAndTrainingKeepOneActiveListener()
        {
            var load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(StrikeZoneGame.BootScene);
            yield return load;
            var game = Object.FindAnyObjectByType<StrikeZoneGame>();
            Assert.That(game, Is.Not.Null);
            float previousVolume = AudioListener.volume;
            try
            {
                AssertOneListener();
                game.Profiles.EnterGuest("Prueba de audio");
                game.StartTraining();
                float deadline = Time.realtimeSinceStartup + 20;
                while (game.Presentation?.VisualReady != true && Time.realtimeSinceStartup < deadline)
                {
                    AssertOneListener();
                    yield return null;
                }
                Assert.That(game.Presentation?.VisualReady, Is.True);
                game.Leave(false);
                while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != StrikeZoneGame.BootScene &&
                    Time.realtimeSinceStartup < deadline)
                {
                    AssertOneListener();
                    yield return null;
                }
                Assert.That(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Is.EqualTo(StrikeZoneGame.BootScene));
                AssertOneListener();
            }
            finally
            {
                if (game != null) Object.Destroy(game.gameObject);
                AudioListener.volume = previousVolume;
            }
            yield return null;

            static void AssertOneListener() => Assert.That(Object.FindObjectsByType<AudioListener>()
                .Count(item => item.isActiveAndEnabled), Is.EqualTo(1));
        }

#endif

        [UnityTest]
        public IEnumerator OptionalPracticeAttackDamagesPlayerAndKeepsTrainingIsolated()
        {
            var combat = Setup(true, out var state);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Stationary), Is.True);
            weapons[WeaponSpec.Rifle].spread = 0;
            combat.Tick(.02f,default,default);
            for (int i = 0; i < 100; i++) combat.Tick(.02f,default,default);
            Assert.That(state.first.health, Is.EqualTo(100));
            combat.SetPracticeAttacks(true);
            for (int i = 0; i < 100; i++) combat.Tick(.02f,default,default);
            Assert.That(state.first.health, Is.EqualTo(80));
            Assert.That(state.impacts[0].victim, Is.Zero);
            Assert.That(state.first.hits, Is.Zero);
            Assert.That(combat.TargetHitEvent, Is.Zero);
            Assert.That(state.feedCount, Is.Zero);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Off), Is.True);
            Assert.That(combat.PracticeAttacks, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompetitiveArenaCannotEnablePracticeBot()
        {
            var combat = Setup(false, out var state);
            Assert.That(combat.SetPracticeBot(PracticeBotMode.Patrol), Is.False);
            Assert.That(state.players[DuelSimulation.PracticeSlot].connected, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StandingAndCrouchedTargetsRespectWallsAndExclusions()
        {
            Setup(false,out var state);
            var fighter = state.second;
            var player = state.players[1];
            var ray = new Ray(new Vector3(0,1.55f,-3),Vector3.forward);
            float distance = AimVisibility.CapsuleDistance(ray,fighter.position,false);
            Assert.That(distance,Is.InRange(5f,6f));
            Assert.That(distance,Is.LessThan(AimVisibility.Obstruction(ray,20)));
            ArenaLayout.Shape(root.transform,"Muro",PrimitiveType.Cube,new Vector3(0,1,0),new Vector3(2,2,.1f),material);
            Physics.SyncTransforms();
            Assert.That(distance,Is.GreaterThan(AimVisibility.Obstruction(ray,20)));
            Assert.That(AimVisibility.CapsuleDistance(ray,fighter.position,true),Is.EqualTo(float.PositiveInfinity));
            Assert.That(AimVisibility.Eligible(player),Is.True);
            player.spectator = true;
            Assert.That(AimVisibility.Eligible(player),Is.False);
            player.spectator = false;
            player.fighter.health = 0;
            Assert.That(AimVisibility.Eligible(player),Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TiedTimerEntersSuddenDeathThenFinishesDraw()
        {
            var combat = Setup(false, out var state);
            combat.Tick(.02f, default, default);
            state.remaining = .01f;
            combat.Tick(.02f, default, default);
            Assert.That(state.phase, Is.EqualTo(MatchPhase.SuddenDeath));
            state.remaining = .01f;
            combat.Tick(.02f, default, default);
            Assert.That(state.phase, Is.EqualTo(MatchPhase.Finished));
            Assert.That(state.reason, Is.EqualTo(EndReason.Draw));
            Assert.That(state.winner, Is.EqualTo(-1));
            yield return null;
        }
    }
}
