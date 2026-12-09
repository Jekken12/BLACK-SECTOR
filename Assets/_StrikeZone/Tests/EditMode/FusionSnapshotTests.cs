using System;
using System.Reflection;
using Fusion;
using Fusion.Sockets;
using NUnit.Framework;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace StrikeZone.Tests
{
    public sealed class FusionSnapshotTests
    {
        [Test]
        public void NewestSnapshotKeepsConfirmedEventsWhenOlderFramesArrive()
        {
            int version = MatchProtocol.Version(true, false);
            using var client = new FusionSession(true, "sa");
            typeof(FusionSession).GetProperty(nameof(FusionSession.Active)).SetValue(client, true);
            var frame = new DuelFrame
            {
                host = "Anfitrión de prueba", rules = new MatchRules { exhibition = true },
                phase = MatchPhase.Playing, match = "98765432101234567890123456789012", elapsed = 90, remaining = 210
            };
            frame.players[0] = new ParticipantFrame { name = frame.host, connected = true, spectator = true };
            for (int i = 1; i < DuelFrame.MaxPlayers; i++)
                frame.players[i] = new ParticipantFrame
                {
                    name = "Combatiente " + i, connected = true, latency = 32.5f + i,
                    fighter = new FighterFrame { position = new Vector3(i * .31f, 1.35f, -i * 2.41f),
                        health = 100 - i, spawn = i, shotEvent = i + 5, hitEvent = i - 1, headshotEvent = i / 2,
                        speed = 2.01f * i / 2f, yaw = i * 21.34f }
                };
            for (int i = 0; i < DuelFrame.ImpactCapacity; i++)
                frame.AddImpact(1 + i % 8, 1 + i % 8, i % WeaponSpec.Count, Vector3.one * i * .17f, Vector3.up);
            for (int i = 0; i < frame.feed.Length; i++) frame.AddKill(1, 2 + i, i % WeaponSpec.Count);
            frame.pickups = 29;
            frame.players[4].fighter.pickupEvent = 1;
            Assert.That(frame.Valid, Is.True);
            var newest = Encode(frame, 15, version);
            var older = Encode(frame, 12, version);
            var newestKey = ReliableKey.FromInts(0x4253, 15, 4, version);
            var olderKey = ReliableKey.FromInts(0x4253, 12, 4, version);
            client.OnReliableDataReceived(null, PlayerRef.None, newestKey, newest);
            Assert.That(client.LocalSlot, Is.EqualTo(4));
            Assert.That(client.Received.Fighter(4).headshotEvent, Is.EqualTo(2));
            Assert.That(client.Received.impactSequence, Is.EqualTo(DuelFrame.ImpactCapacity));
            Assert.That(client.Received.feedCount, Is.EqualTo(frame.feedCount));
            Assert.That(SupplyPoints.Available(client.Received.pickups, 1), Is.False);
            Assert.That(client.Received.Fighter(4).pickupEvent, Is.EqualTo(1));
            var accepted = client.Received;
            for (int i = 0; i < 64; i++) client.OnReliableDataReceived(null, PlayerRef.None, olderKey, older);
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 1024; i++) client.OnReliableDataReceived(null, PlayerRef.None, olderKey, older);
            watch.Stop();
            Assert.That(client.Received, Is.SameAs(accepted));
            Debug.Log(FormattableString.Invariant($"BS snapshot fixture: {older.Length} bytes compressed; 1024 stale callbacks in {watch.Elapsed.TotalMilliseconds:F3} ms"));

            frame.players[4].fighter.headshotEvent++;
            frame.pickups = 31;
            byte[] next = Encode(frame, 16, version);
            var wrongVersion = ReliableKey.FromInts(0x4253, 16, 4, version - 1);
            var wrongSlot = ReliableKey.FromInts(0x4253, 16, 3, version);
            var wrongSequence = ReliableKey.FromInts(0x4253, 19, 4, version);
            client.OnReliableDataReceived(null, PlayerRef.None, wrongVersion, next);
            client.OnReliableDataReceived(null, PlayerRef.None, wrongSlot, next);
            client.OnReliableDataReceived(null, PlayerRef.None, wrongSequence, next);
            Assert.That(client.Received, Is.SameAs(accepted));
            client.OnReliableDataReceived(null, PlayerRef.None, ReliableKey.FromInts(0x4253, 16, 4, version), next);
            Assert.That(client.Received.Fighter(4).headshotEvent, Is.EqualTo(3));
            Assert.That(SupplyPoints.Available(client.Received.pickups, 1), Is.True);
            Assert.That(client.Received.Fighter(4).pickupEvent, Is.EqualTo(1));
        }

        static byte[] Encode(DuelFrame frame, int sequence, int version)
        {
            var snapshotType = typeof(FusionSession).GetNestedType("Snapshot", BindingFlags.NonPublic);
            var snapshot = Activator.CreateInstance(snapshotType, nonPublic: true);
            snapshotType.GetField("frame").SetValue(snapshot, frame);
            snapshotType.GetField("version").SetValue(snapshot, version);
            snapshotType.GetField("slot").SetValue(snapshot, 4);
            snapshotType.GetField("sequence").SetValue(snapshot, sequence);
            return (byte[])typeof(FusionSession).GetMethod("Encode", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { snapshot });
        }
    }
}
