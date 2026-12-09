using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone.Tests
{
    public sealed class CoreTests
    {
        string directory;

        [SetUp]
        public void SetUp() => directory = Path.Combine(Application.temporaryCachePath, "sz-test-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }

        [Test]
        public void OperatorColorsAreDistinctInBothSlotLayoutsAndIsolatedPerRenderer()
        {
            Assert.That(Enumerable.Range(0, 8).Select(OperatorPalette.ForSlot).Distinct().Count(), Is.EqualTo(8));
            Assert.That(Enumerable.Range(1, 8).Select(OperatorPalette.ForSlot).Distinct().Count(), Is.EqualTo(8));
            var parent = new GameObject("Prueba de colores");
            var material = ArenaLayout.MaterialFor(Color.gray);
            material.name = "Man_Cloth_Up_01";
            try
            {
                for (int slot = 0; slot < 8; slot++)
                {
                    var operatorObject = new GameObject("Operador");
                    operatorObject.transform.SetParent(parent.transform);
                    var renderer = operatorObject.AddComponent<SkinnedMeshRenderer>();
                    renderer.sharedMaterial = material;
                    OperatorPalette.Apply(operatorObject.AddComponent<AnimatedRig>(), slot);
                }
                var properties = new MaterialPropertyBlock();
                for (int slot = 0; slot < parent.transform.childCount; slot++)
                {
                    var renderer = parent.transform.GetChild(slot).GetComponent<SkinnedMeshRenderer>();
                    renderer.GetPropertyBlock(properties, 0);
                    Assert.That(Vector4.Distance(properties.GetColor("_BaseColor"), OperatorPalette.ForSlot(slot)), Is.LessThan(.0001f));
                    Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                }
                Assert.That(Vector4.Distance(material.color, Color.gray), Is.LessThan(.0001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void AllControlBindingsPersistRejectConflictsAndReset()
        {
            var actions = (DuelControl[])Enum.GetValues(typeof(DuelControl));
            Assert.That(ControlBindings.Count, Is.EqualTo(actions.Length));
            var keys = actions.Select(action => "sz.binding." + action)
                .Concat(new[] { "sz.binding.Pistol", "sz.binding.Rifle", "sz.binding.Shotgun" }).ToArray();
            var saved = keys.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetInt(key));
            try
            {
                var bindings = new ControlBindings();
                bindings.Reset();
                Assert.That(actions.Select(action => bindings[action]).Distinct().Count(), Is.EqualTo(actions.Length));
                Assert.That(bindings[DuelControl.Interact], Is.EqualTo(Key.E));
                Assert.That(bindings[DuelControl.Pause], Is.EqualTo(Key.Escape));
                Assert.That(bindings.Set(DuelControl.Interact, Key.W), Is.Not.Null);
                Assert.That(bindings.Set(DuelControl.Interact, Key.Escape), Is.Not.Null);
                Assert.That(bindings.Set(DuelControl.Interact, Key.F), Is.Null);
                Assert.That(bindings.Set(DuelControl.Pause, Key.F10), Is.Null);
                var reopened = new ControlBindings();
                Assert.That(reopened[DuelControl.Interact], Is.EqualTo(Key.F));
                Assert.That(reopened[DuelControl.Pause], Is.EqualTo(Key.F10));
                reopened.Reset();
                reopened = new ControlBindings();
                Assert.That(reopened[DuelControl.Interact], Is.EqualTo(Key.E));
                Assert.That(reopened[DuelControl.Pause], Is.EqualTo(Key.Escape));
            }
            finally
            {
                foreach (string key in keys)
                    if (saved.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
                    else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ProfilesValidatePersistAndRecover()
        {
            var store = new ProfileStore(directory);
            const string password = "Frase-1234567";
            Assert.That(store.Register("", "", "", ""), Is.Not.Null);
            Assert.That(store.Register("Lince uno", "lince", "corta", "corta"), Is.Not.Null);
            Assert.That(store.Register("Lince uno", "lince", password, "no-coincide"), Is.Not.Null);
            Assert.That(store.Register("Lince uno", "lince", password, password), Is.Null);
            Assert.That(store.Register("Lince dos", "LINCE", password, password), Is.Not.Null);
            Assert.That(store.Login("lince", "clave-inválida"), Is.Not.Null);
            Assert.That(store.Login("LINCE", password), Is.Null);
            string file = Path.Combine(directory, "profiles-v1.json");
            Assert.That(File.ReadAllText(file), Does.Not.Contain(password));
            store.Logout();
            Assert.That(store.Current, Is.Null);
            File.WriteAllText(file, "{malformed");
            var reopened = new ProfileStore(directory);
            Assert.That(reopened.Login("lince", password), Is.Null);
            Assert.That(reopened.Notice, Does.Contain("respaldo"));
            Assert.That(reopened.Current.displayName, Is.EqualTo("Lince uno"));
        }

        [Test]
        public void MatchIsRecordedOnlyOnce()
        {
            var store = new ProfileStore(directory);
            const string password = "Frase-1234567";
            Assert.That(store.Register("Lince uno", "lince", password, password), Is.Null);
            Assert.That(store.Login("lince", password), Is.Null);
            string match = Guid.NewGuid().ToString("N");
            var frame = new FighterFrame { kills = 10, deaths = 3, shots = 30, hits = 20, best = 4 };
            Assert.That(store.Record(match, true, false, false, frame, 98), Is.Null);
            Assert.That(store.Record(match, true, false, false, frame, 98), Is.Null);
            Assert.That(store.Current.played, Is.EqualTo(1));
            Assert.That(store.Current.won, Is.EqualTo(1));
            Assert.That(store.Current.playedLan, Is.EqualTo(1));
            Assert.That(store.Current.playedOnline, Is.Zero);
            Assert.That(store.Current.kills, Is.EqualTo(10));
            Assert.That(store.Current.Accuracy, Is.EqualTo(2f / 3).Within(.001));
        }

        [Test]
        public void GuestAndCentralStatisticsAreSeparatedAndIdempotent()
        {
            var store = new ProfileStore(directory);
            const string password = "Prueba-1234567";
            Assert.That(store.Register("Perfil local","usuario",password,password),Is.Null);
            var original = File.ReadAllText(Path.Combine(directory,"profiles-v1.json"));
            var identity = new ExhibitionIdentity { id = 12, usuario = "usuario", alias = "Perfil central" };
            string round = Guid.NewGuid().ToString("N");
            store.EnterGuest("Invitado");
            Assert.That(store.Record(round,true,false,false,default,25),Is.Null);
            Assert.That(store.Current.played,Is.Zero);
            store.EnterCentral("https://192.168.1.20:5050",identity);
            Assert.That(store.Record(round,true,false,false,new FighterFrame { kills = 3 },25),Is.Null);
            Assert.That(store.Record(round,true,false,false,new FighterFrame { kills = 3 },25),Is.Null);
            Assert.That(store.Current.played,Is.EqualTo(1));
            Assert.That(File.ReadAllText(Path.Combine(directory,"profiles-v1.json")),Is.EqualTo(original));
            var reopened = new ProfileStore(directory);
            reopened.EnterCentral("https://192.168.1.20:5050",identity);
            Assert.That(reopened.Current.kills,Is.EqualTo(3));
            reopened.EnterCentral("https://192.168.1.21:5050",identity);
            Assert.That(reopened.Current.played,Is.Zero);
            Assert.That(reopened.Login("usuario",password),Is.Null);
            Assert.That(reopened.Current.played,Is.Zero);
        }

        [TestCase("localhost", true)]
        [TestCase("192.168.0.12", true)]
        [TestCase("10.20.30.40", true)]
        [TestCase("224.20.30.40", false)]
        [TestCase("::1", false)]
        [TestCase("7.1", false)]
        [TestCase("192.168.0.256", false)]
        public void AddressValidation(string address, bool valid) =>
            Assert.That(LanSession.ParseAddress(address, out _), Is.EqualTo(valid));

        [Test]
        public void RemoteInputCannotCarryInvalidCoordinatesOrUnknownWeapons()
        {
            Assert.That(new CombatInput { yaw = 10, weapon = 1 }.Valid, Is.True);
            Assert.That(new CombatInput { horizontal = float.NaN }.Valid, Is.False);
            Assert.That(new CombatInput { pitch = 180 }.Valid, Is.False);
            Assert.That(new CombatInput { weapon = 2 }.Valid, Is.False);
            Assert.That(LanSession.ValidPort(LanSession.DiscoveryPort), Is.False);
        }

        [Test]
        public void ExhibitionCatalogAndSelectionAreBounded()
        {
            Assert.That(MapCatalog.Count,Is.EqualTo(1));
            Assert.That(MapCatalog.For(0).Scene,Is.EqualTo(StrikeZoneGame.ArenaScene));
            Assert.That(new MatchRules { mapId = 1 }.Valid,Is.False);
            Assert.That(new MatchRules { mapId = 2 }.Valid,Is.False);
            int[] primaries = { WeaponSpec.Rifle, WeaponSpec.Shotgun };
            for (int i = 0; i < LoadoutCatalog.Count; i++)
            {
                Assert.That(LoadoutCatalog.Weapon(i,0),Is.EqualTo(primaries[i]));
                Assert.That(LoadoutCatalog.Weapon(i,1),Is.EqualTo(WeaponSpec.Pistol));
            }
            var player = new ParticipantFrame { connected = true };
            Assert.That(LoadoutCatalog.TrySelect(ref player,5,true),Is.False);
            Assert.That(LoadoutCatalog.TrySelect(ref player,2,false),Is.False);
            Assert.That(LoadoutCatalog.TrySelect(ref player,3,true),Is.False);
            Assert.That(LoadoutCatalog.TrySelect(ref player,4,true),Is.False);
            Assert.That(LoadoutCatalog.TrySelect(ref player,2,true),Is.True);
            Assert.That(player.selectedLoadout,Is.EqualTo(1));
            player.spectator = true;
            Assert.That(LoadoutCatalog.TrySelect(ref player,1,true),Is.False);
            Assert.That(new CombatInput { loadoutRequest = 3 }.Valid,Is.False);
            Assert.That(new CombatInput { loadoutRequest = 4 }.Valid,Is.False);
            Assert.That(MatchProtocol.Version(true,false),Is.GreaterThan(11));
        }

        [Test]
        public void PracticeSlotIsLocalAndExcludedFromCompetitiveStanding()
        {
            var frame = new DuelFrame { host = "Operador", rules = new MatchRules() };
            frame.players[0] = new ParticipantFrame { name = "Operador", connected = true };
            int practice = DuelFrame.MaxPlayers - 1;
            frame.players[practice] = new ParticipantFrame
                { name = "Bot de práctica", connected = true, practiceTarget = true };
            Assert.That(frame.ConnectedCount, Is.EqualTo(1));
            Assert.That(frame.Ranked(), Is.EqualTo(new[] { 0 }));
            Assert.That(frame.AllReady, Is.False);
            Assert.That(System.Attribute.IsDefined(typeof(ParticipantFrame).GetField("practiceTarget"),
                typeof(System.NonSerializedAttribute)), Is.True);
            Assert.That(new[] { MatchProtocol.Version(false,false), MatchProtocol.Version(true,false), MatchProtocol.Version(true,true) },
                Is.EqualTo(new[] { 24, 25, 26 }));
        }

        [Test]
        public void ImpactHistoryIsBoundedAndRetainsOriginalWeaponIds()
        {
            var frame = new DuelFrame { host = "Operador", rules = new MatchRules() };
            for (int i = 0; i < 31; i++) frame.AddImpact(1,2,WeaponSpec.Shotgun,Vector3.one,Vector3.up);
            frame.AddKill(0,1,WeaponSpec.Shotgun);
            frame.players[0].fighter.hitEvent = 2;
            frame.players[0].fighter.headshotEvent = 1;
            var copy = JsonUtility.FromJson<DuelFrame>(JsonUtility.ToJson(frame));
            Assert.That(copy.Valid,Is.True);
            Assert.That(copy.impactSequence,Is.EqualTo(31));
            Assert.That(copy.impacts[(31 - 1) % DuelFrame.ImpactCapacity].sequence,Is.EqualTo(31));
            Assert.That(copy.impacts[(31 - 1) % DuelFrame.ImpactCapacity].weapon, Is.EqualTo(WeaponSpec.Shotgun));
            Assert.That(copy.feed[0].weapon,Is.EqualTo(WeaponSpec.Shotgun));
            Assert.That(copy.first.headshotEvent, Is.EqualTo(1));
            copy.players[0].fighter.headshotEvent = 3;
            Assert.That(copy.Valid, Is.False);
            Assert.That(FusionFighterInput.Pack(new CombatInput { weapon = 1, loadoutRequest = 2 }, 7)
                .Unpack().loadoutRequest,Is.EqualTo(2));
        }

        [Test]
        public void LongAliasesKeepVisibleTextAndWholeCombiningCharacters()
        {
            float Width(string value) => new System.Globalization.StringInfo(value).LengthInTextElements * 10;
            Assert.That(KillFeedLayout.FitAlias("Luz",90,Width),Is.EqualTo("Luz"));
            Assert.That(KillFeedLayout.FitAlias("Ángel-del-Sector_09",60,Width),Is.EqualTo("Ángel…"));
            Assert.That(KillFeedLayout.FitAlias("A\u0301lvaro",30,Width),Is.EqualTo("A\u0301l…"));
        }

        [Test]
        public void PartiallyFilledRoomCanStartAndRanksByKillsThenDeaths()
        {
            var frame = new DuelFrame { host = "Anfitrión", rules = new MatchRules { capacity = 8 } };
            frame.players[0] = new ParticipantFrame { name = "Anfitrión", connected = true, ready = true };
            Assert.That(frame.AllReady,Is.False);
            frame.players[3] = new ParticipantFrame { name = "Invitado tres", connected = true };
            Assert.That(frame.AllReady,Is.False);
            frame.players[3].ready = true;
            frame.players[6] = new ParticipantFrame { name = "Invitado seis", connected = true, ready = true };
            Assert.That(frame.AllReady,Is.True);
            frame.players[0].fighter.kills = 7;
            frame.players[0].fighter.deaths = 4;
            frame.players[3].fighter.kills = 7;
            frame.players[3].fighter.deaths = 1;
            frame.players[6].fighter.kills = 2;
            Assert.That(frame.Ranked(),Is.EqualTo(new[] { 3,0,6 }));
        }

        [TestCase(2,false)]
        [TestCase(3,false)]
        [TestCase(4,false)]
        [TestCase(5,false)]
        [TestCase(6,false)]
        [TestCase(7,false)]
        [TestCase(8,false)]
        [TestCase(2,true)]
        [TestCase(8,true)]
        public void LanAssignsUniqueSlotsAndRejectsOverCapacity(int capacity,bool exhibition)
        {
            int port;
            using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
                port = ((IPEndPoint)socket.Client.LocalEndPoint).Port;
            var rules = new MatchRules { capacity = capacity, exhibition = exhibition };
            var frame = new DuelFrame { host = "Anfitrión", rules = rules };
            frame.players[0] = new ParticipantFrame { name = frame.host, connected = true, spectator = exhibition };
            using var host = new LanSession();
            Assert.That(host.StartHost(port,rules,"Anfitrión"),Is.True);
            var clients = new LanSession[rules.ConnectionCapacity];
            var assigned = new System.Collections.Generic.HashSet<int>();
            float now = 0;
            try
            {
                for (int i = 0; i < clients.Length; i++)
                {
                    clients[i] = new LanSession();
                    Assert.That(clients[i].StartClient("127.0.0.1",port,"Invitado " + i),Is.True);
                    for (int tick = 0; tick < 30; tick++)
                    {
                        now += .03f;
                        host.Update(now,frame,default);
                        for (int other = 0; other <= i; other++)
                            clients[other].Update(now,null,new CombatInput { ready = true, weapon = other % LoadoutCatalog.Slots, loadoutRequest = other % LoadoutCatalog.Count + 1 });
                        Thread.Sleep(1);
                    }
                    if (i == clients.Length - 1)
                    {
                        Assert.That(clients[i].Connected,Is.False);
                        Assert.That(clients[i].Error,Does.Contain("llena"));
                        continue;
                    }
                    Assert.That(clients[i].Connected,Is.True);
                    Assert.That(clients[i].Received.rules.mapId,Is.EqualTo(rules.mapId));
                    Assert.That(assigned.Add(clients[i].LocalSlot),Is.True);
                    Assert.That(host.NameFor(clients[i].LocalSlot),Is.EqualTo("Invitado " + i));
                    Assert.That(host.InputFor(clients[i].LocalSlot,null).ready,Is.True);
                    Assert.That(host.InputFor(clients[i].LocalSlot,null).weapon,Is.EqualTo(i % LoadoutCatalog.Slots));
                    Assert.That(host.InputFor(clients[i].LocalSlot,null).loadoutRequest,Is.EqualTo(i % LoadoutCatalog.Count + 1));
                }
                clients[0].Close();
                for (int step = 0; step < 10; step++) host.Update(now += .03f,frame,default);
                Assert.That(host.NameFor(1),Is.Null);
                if (rules.ConnectionCapacity > 2) Assert.That(host.NameFor(2),Is.EqualTo("Invitado 1"));
            }
            finally
            {
                foreach (var client in clients) client?.Dispose();
            }
        }

        [Test]
        public void SpectatorDoesNotCountAndTiesSharePlacement()
        {
            var frame = new DuelFrame { host = "Operador", rules = new MatchRules { exhibition = true } };
            frame.players[0] = new ParticipantFrame { name = frame.host, connected = true, spectator = true };
            frame.players[1] = new ParticipantFrame { name = "Lince Uno", connected = true, ready = true };
            Assert.That(frame.AllReady,Is.False);
            frame.players[8] = new ParticipantFrame { name = "Lince Dos", connected = true, ready = true };
            Assert.That(frame.AllReady,Is.True);
            Assert.That(frame.Ranked(),Is.EqualTo(new[] { 1,8 }));
            Assert.That(frame.Leaders(true),Is.EqualTo(new[] { 1,8 }));
            Assert.That(frame.Position(8,frame.Ranked()),Is.EqualTo(1));
            frame.players[1].fighter.deaths = 1;
            Assert.That(frame.Leaders(true),Is.EqualTo(new[] { 8 }));
            for (int i = 1; i <= 8; i++) { frame.elapsed = i; frame.AddKill(8,1,2); }
            Assert.That(frame.feedCount,Is.EqualTo(6));
            Assert.That(frame.feed[0].at,Is.EqualTo(3));
            Assert.That(frame.Valid,Is.True);
            frame.rules.mapId = 90;
            Assert.That(frame.Valid,Is.False);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void LoopbackDiscoveryVersionCapacityReadinessAndDisconnect(bool detailedMap, bool distribution)
        {
            int port;
            using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = ((IPEndPoint)socket.Client.LocalEndPoint).Port;
            using var host = new LanSession(detailedMap, distribution);
            using var client = new LanSession(detailedMap, distribution);
            using var third = new LanSession(detailedMap, distribution);
            using var otherProfile = new LanSession(!detailedMap);
            using var incompatible = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            var frame = new DuelFrame { host = "Lince uno", rules = new MatchRules { capacity = 2 } };
            float now = Time.unscaledTime;
            Assert.That(host.StartHost(port), Is.True, host.Error);
            Assert.That(host.Error, Is.Null);
            client.Search();
            void Pump(int iterations)
            {
                for (int i = 0; i < iterations; i++)
                {
                    now += .03f;
                    host.Update(now, frame, default);
                    client.Update(now, null, new CombatInput { ready = true });
                    third.Update(now, null, default);
                    otherProfile.Update(now, null, default);
                    Thread.Sleep(2);
                }
            }
            Pump(18);
            Assert.That(client.Rooms.Count, Is.GreaterThan(0));
            otherProfile.Search();
            Pump(18);
            Assert.That(otherProfile.Rooms, Is.Empty);
            string token = Guid.NewGuid().ToString("N");
            var oldJoin = Encoding.UTF8.GetBytes("{\"magic\":\"SZLA\",\"version\":22,\"kind\":\"join\",\"token\":\"" + token +
                "\",\"name\":\"Lince viejo\"}");
            incompatible.Send(oldJoin, oldJoin.Length, new IPEndPoint(IPAddress.Loopback, port));
            Pump(12);
            Assert.That(incompatible.Available, Is.GreaterThan(0));
            var responseFrom = new IPEndPoint(IPAddress.Any, 0);
            Assert.That(Encoding.UTF8.GetString(incompatible.Receive(ref responseFrom)), Does.Contain("incompatible"));
            Assert.That(otherProfile.StartClient("127.0.0.1", port, "Otro perfil"), Is.True);
            Pump(13);
            Assert.That(otherProfile.Connected, Is.False);
            Assert.That(otherProfile.Error, Does.Contain("incompatible"));
            Assert.That(client.StartClient("localhost", port, "Lince dos"), Is.True);
            frame.players[0].fighter.hitEvent = frame.players[0].fighter.headshotEvent = 1;
            frame.players[0].fighter.pickupEvent = 1;
            frame.pickups = 29;
            Pump(40);
            Assert.That(host.Guest, Is.EqualTo("Lince dos"));
            Assert.That(client.Connected, Is.True);
            Assert.That(client.Received.first.headshotEvent, Is.EqualTo(1));
            Assert.That(client.Received.first.pickupEvent, Is.EqualTo(1));
            Assert.That(SupplyPoints.Available(client.Received.pickups,1), Is.False);
            frame.pickups = 31;
            Pump(8);
            Assert.That(SupplyPoints.Available(client.Received.pickups,1), Is.True);
            Assert.That(client.Received.first.pickupEvent, Is.EqualTo(1));
            Assert.That(host.RemoteInput.ready, Is.True);
            Assert.That(third.StartClient("127.0.0.1", port, "Lince tres"), Is.True);
            Pump(40);
            Assert.That(third.Connected, Is.False);
            Assert.That(third.Error, Does.Contain("llena"));
            client.Close();
            Pump(8);
            Assert.That(host.HasGuest, Is.False);
            Assert.That(client.StartClient("127.0.0.1", port, "Lince dos"), Is.True);
            Pump(40);
            host.Close();
            Pump(8);
            Assert.That(client.Active, Is.False);
            Assert.That(client.Error, Does.Contain("cerró"));
        }
    }
}
