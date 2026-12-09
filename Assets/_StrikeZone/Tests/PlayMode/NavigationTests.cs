using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StrikeZone.Tests
{
    public sealed class NavigationTests
    {
        [UnityTest]
        public IEnumerator EscapeGoesBackAndKeepsTheActiveRoom()
        {
            var root = new GameObject("Prueba de navegación");
            root.SetActive(false);
            var game = root.AddComponent<StrikeZoneGame>();
            var menu = root.GetComponent<StrikeZoneInterface>();
            try
            {
                root.SetActive(true);
                game.Profiles.EnterGuest("Prueba ESC");
                game.Navigate(GamePage.Menu);
                yield return null;
                Escape();
                Assert.That(Flag("confirmExit"), Is.True);
                Escape();
                Assert.That(Flag("confirmExit"), Is.False);

                game.OpenSecondary(GamePage.Controls);
                yield return null;
                typeof(StrikeZoneInterface).GetField("bindingIndex", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(menu, (int)DuelControl.Pause);
                Escape();
                Assert.That(game.Page, Is.EqualTo(GamePage.Controls));
                Escape();
                Assert.That(game.Page, Is.EqualTo(GamePage.Menu));

                game.SelectNetwork(false);
                game.Navigate(GamePage.Create);
                Escape();
                Assert.That(game.Page, Is.EqualTo(GamePage.Network));
                int port;
                using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                    port = ((IPEndPoint)socket.Client.LocalEndPoint).Port;
                Assert.That(game.Host(new MatchRules { capacity = 2 }, port), Is.True, game.Message);
                yield return null;
                Escape();
                Assert.That(game.Page, Is.EqualTo(GamePage.Lobby));
                Assert.That(game.Lan.Active, Is.True);
                Assert.That(Flag("confirmLeave"), Is.True);
                Escape();
                Assert.That(Flag("confirmLeave"), Is.False);

                game.Navigate(GamePage.Arena);
                Escape();
                Assert.That(game.Paused, Is.True);
                Assert.That(game.Lan.Active, Is.True);
                game.OpenSecondary(GamePage.Controls);
                yield return null;
                Assert.That(game.Page, Is.EqualTo(GamePage.Controls));
                Escape();
                Assert.That(game.Page, Is.EqualTo(GamePage.Arena));
                Assert.That(game.Paused, Is.True);
                Escape();
                Assert.That(game.Paused, Is.False);
            }
            finally
            {
                Object.Destroy(root);
            }
            yield return null;

            bool Flag(string name) => (bool)typeof(StrikeZoneInterface)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(menu);

            void Escape()
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(StrikeZoneInterface).GetMethod("UpdatePageState", flags).Invoke(menu, null);
                typeof(StrikeZoneInterface).GetMethod("NavigateBack", flags).Invoke(menu, null);
            }
        }
    }
}
