using System;
using System.Collections;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace StrikeZone.Tests
{
    public sealed class SpectatorRoomTests
    {
        [UnityTest]
        public IEnumerator IndependentGuestManagesOwnLanRoomWithTwoCombatants()
        {
            const string modeKey = "sz.centralMode", serverKey = "sz.apiAddress";
            bool savedMode = PlayerPrefs.HasKey(modeKey), savedServer = PlayerPrefs.HasKey(serverKey);
            int previousMode = PlayerPrefs.GetInt(modeKey);
            string previousServer = PlayerPrefs.GetString(serverKey);
            PlayerPrefs.SetInt(modeKey, 0);
            PlayerPrefs.SetString(serverKey, "https://127.0.0.1:1");

            var root = new GameObject("Prueba de espectador independiente");
            root.SetActive(false);
            var game = root.AddComponent<StrikeZoneGame>();
            bool detailed = DetailedArena.Usable(Resources.Load<OperatorVisual>("BlackSector/OperatorVisual"));
#if UNITY_EDITOR
            detailed |= StrikeZoneGame.InternalArtAvailable?.Invoke() == true;
#endif
            using var first = new LanSession(detailed);
            using var second = new LanSession(detailed);
            try
            {
                root.SetActive(true);
                Assert.That(game.CanHostIndependentSpectator, Is.False);
                game.Access.EnterGuest("Espectador local", error => Assert.That(error, Is.Null));
                Assert.That(game.CanHostIndependentSpectator, Is.True);
                Assert.That(game.Access.IsAdmin, Is.False);
                game.Access.AdminUsers((users, error) =>
                {
                    Assert.That(users, Is.Null);
                    Assert.That(error, Is.Not.Empty);
                });
                game.SelectNetwork(false, SpectatorHostMode.Exhibition);
                Assert.That(game.HostMode, Is.EqualTo(SpectatorHostMode.None));

                game.SelectNetwork(false, SpectatorHostMode.Independent);
                int port;
                using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                    port = ((IPEndPoint)socket.Client.LocalEndPoint).Port;
                Assert.That(game.Host(new MatchRules { capacity = 2 }, port), Is.True, game.Message);
                Assert.That(game.CanManageSpectatorRoom, Is.True);
                Assert.That(game.Frame.rules.ConnectionCapacity, Is.EqualTo(3));
                Assert.That(game.Frame.players[0].spectator, Is.True);
                Assert.That(first.StartClient("localhost", port, "Combatiente uno"), Is.True);
                Assert.That(second.StartClient("localhost", port, "Combatiente dos"), Is.True);
                yield return WaitFor(() => game.CanStart && first.Connected && second.Connected);
                Assert.That(game.Frame.ConnectedCount, Is.EqualTo(2));
                Assert.That(game.Frame.Ranked(), Is.EquivalentTo(new[] { 1, 2 }));
                Assert.That(first.Received.players[0].spectator && second.Received.players[0].spectator, Is.True);

                game.StartMatch();
                string round = game.Frame.match;
                yield return WaitFor(() => game.Observer != null && game.Frame.InCombat);
                Assert.That(game.Frame.first.spawn, Is.Zero);
                Assert.That(game.Frame.first.health, Is.Zero);
                Assert.That(game.Frame.first.shots, Is.Zero);
                var director = game.Observer;
                Assert.That(director.Dual, Is.True);
                Assert.That(director.Target, Is.EqualTo(Math.Min(first.LocalSlot,second.LocalSlot)));
                Assert.That(director.RightTarget, Is.EqualTo(Math.Max(first.LocalSlot,second.LocalSlot)));
                var cameras = Object.FindObjectsByType<Camera>();
                var left = cameras.Single(camera => camera.enabled && camera.rect == new Rect(0,0,.5f,1));
                var right = cameras.Single(camera => camera.enabled && camera.rect == new Rect(.5f,0,.5f,1));
                Assert.That(left.targetDisplay, Is.EqualTo(0));
                Assert.That(right.targetDisplay, Is.EqualTo(0));
                Assert.That(Object.FindObjectsByType<AudioListener>().Count(listener => listener.isActiveAndEnabled), Is.EqualTo(1));
                director.TogglePerspective(SpectatorDirector.Side.Right);
                yield return null;
                Assert.That(director.LeftFirst && !director.RightFirst, Is.True);
                Assert.That(right.GetComponentInChildren<AnimatedRig>(true).gameObject.activeInHierarchy, Is.False);
                int leftTarget = director.Target;
                director.Cycle(game.Frame,SpectatorDirector.Side.Left,1);
                Assert.That(director.Target, Is.EqualTo(director.RightTarget));
                director.Cycle(game.Frame,SpectatorDirector.Side.Left,1);
                Assert.That(director.Target, Is.EqualTo(leftTarget));
                director.Mode = SpectatorDirector.View.FreeCamera;
                yield return null;
                Assert.That(right.enabled, Is.False);
                Assert.That(left.rect, Is.EqualTo(new Rect(0,0,1,1)));
                director.Mode = SpectatorDirector.View.Dual;
                yield return null;
                Assert.That(right.enabled, Is.True);
                Assert.That(game.Access.Busy, Is.False);

                game.AdminNextRound();
                yield return WaitFor(() => game.Frame?.phase == MatchPhase.Lobby && game.CanStart);
                game.StartMatch();
                Assert.That(game.Frame.match, Is.Not.EqualTo(round));
                yield return WaitFor(() => game.Frame.InCombat && game.Observer is { Dual: true, RightTarget: >= 0 });
                Assert.That(game.Observer.Target, Is.Not.EqualTo(game.Observer.RightTarget));
                Assert.That(game.Lan.Active, Is.True);
            }
            finally
            {
                Object.Destroy(root);
                if (savedMode) PlayerPrefs.SetInt(modeKey, previousMode); else PlayerPrefs.DeleteKey(modeKey);
                if (savedServer) PlayerPrefs.SetString(serverKey, previousServer); else PlayerPrefs.DeleteKey(serverKey);
            }
            yield return null;

            IEnumerator WaitFor(Func<bool> condition)
            {
                float deadline = Time.realtimeSinceStartup + 25;
                while (!condition() && Time.realtimeSinceStartup < deadline)
                {
                    var input = new CombatInput { ready = true, arenaReady = true, resultSeen = true };
                    first.Update(Time.unscaledTime, null, input);
                    second.Update(Time.unscaledTime, null, input);
                    yield return null;
                }
                Assert.That(condition(), Is.True, $"Fase {game.Frame?.phase}, página {game.Page}, sala {game.Frame?.ConnectedCount}. {game.Message}");
            }
        }
    }
}
