using System;
using System.Linq;
using UnityEngine;

namespace StrikeZone
{
    public enum MatchPhase { Lobby, Loading, Countdown, Playing, SuddenDeath, Finished, Rematch }
    public enum EndReason { None, KillLimit, Time, SuddenDeath, Draw, Departure, Administrative }
    public enum ImpactSurface { Air, Concrete, Metal, Earth, Wood, Player }

    [Serializable]
    public sealed class MatchRules
    {
        public string room = "Arena industrial";
        public int duration = 300, limit = 10, respawn = 3;
        public bool suddenDeath = true, privateRoom, exhibition;
        public int capacity = 8, mapId;
        public int ConnectionCapacity => capacity + (exhibition ? 1 : 0);
        public bool Valid => ProfileStore.ValidDisplay(room) && duration >= 60 && duration <= 900 &&
            limit >= 1 && limit <= 50 && respawn >= 1 && respawn <= 15 && capacity >= 2 && capacity <= 8 && MapCatalog.Valid(mapId);
    }

    [Serializable]
    public struct CombatInput
    {
        public float horizontal, vertical, yaw, pitch;
        public int weapon, jump, fire, reload, interact, loadoutRequest;
        public bool sprint, crouch, aiming, trigger, autoReload, ready, rematch, lobby, arenaReady, resultSeen;
        public bool Valid => Mathf.Abs(horizontal) <= 1 && Mathf.Abs(vertical) <= 1 &&
            yaw >= 0 && yaw <= 360 && Mathf.Abs(pitch) <= 87 && weapon >= 0 && weapon < LoadoutCatalog.Slots && loadoutRequest >= 0 && loadoutRequest <= LoadoutCatalog.Count &&
            jump >= 0 && fire >= 0 && reload >= 0 && interact >= 0;
    }

    [Serializable]
    public struct FighterFrame
    {
        public Vector3 position;
        public float yaw, pitch, speed, respawn, protection, reload;
        public int health, weapon, magazine, reserve, kills, deaths, shots, hits, streak, best;
        public int shotEvent, hitEvent, headshotEvent, emptyEvent, pickupEvent, spawn, loadout, shotWeapon;
        public Vector3 shotEnd;
        public ImpactSurface surface;
        public bool crouch, aiming, grounded, sprint;

        public float Accuracy => shots == 0 ? 0 : hits / (float)shots;
        public float Ratio => kills / (float)Mathf.Max(1, deaths);
        public bool Valid => position.sqrMagnitude < 1000000 && shotEnd.sqrMagnitude < 1000000 &&
            Mathf.Abs(yaw) <= 360 && Mathf.Abs(pitch) <= 87 && speed >= 0 && speed <= 12 &&
            health >= 0 && health <= 100 && WeaponSpec.Valid(weapon) && WeaponSpec.Valid(shotWeapon) && LoadoutCatalog.Valid(loadout) &&
            magazine >= 0 && magazine <= 30 && reserve >= 0 && reserve <= 180 &&
            ValidTime(respawn) && ValidTime(protection) && ValidTime(reload) &&
            kills >= 0 && deaths >= 0 && shots >= 0 && hits >= 0 && hits <= shots && best >= 0 &&
            surface >= ImpactSurface.Air && surface <= ImpactSurface.Player &&
            shotEvent >= 0 && hitEvent >= 0 && headshotEvent >= 0 && headshotEvent <= hitEvent &&
            emptyEvent >= 0 && pickupEvent >= 0 && spawn >= 0;
        static bool ValidTime(float value) => value >= 0 && value <= 20;
    }

    [Serializable]
    public struct ParticipantFrame
    {
        public string name;
        public bool connected, ready, rematch, spectator;
        [NonSerialized] public bool practiceTarget;
        public float latency;
        public int selectedLoadout;
        public FighterFrame fighter;
    }

    [Serializable]
    public struct KillEntry
    {
        public int attacker, victim, weapon;
        public float at;
        public bool Valid => attacker >= 0 && attacker < DuelFrame.MaxPlayers && victim >= 0 &&
            victim < DuelFrame.MaxPlayers && victim != attacker && WeaponSpec.Valid(weapon) && at >= 0 && at <= 1100;
    }

    [Serializable]
    public struct CharacterImpact
    {
        public Vector3 point, normal;
        public int sequence, victim, spawn, weapon;
        public float at;
        public bool Valid => sequence > 0 && victim >= 0 && victim < DuelFrame.MaxPlayers &&
            spawn > 0 && WeaponSpec.Valid(weapon) && point.sqrMagnitude < 1000000 && normal.sqrMagnitude <= 1.01f && at >= 0 && at <= 1100;
    }

    [Serializable]
    public sealed class DuelFrame
    {
        public MatchPhase phase;
        public EndReason reason;
        public MatchRules rules;
        public string host, guest, match;
        public const int MaxPlayers = 9;
        public ParticipantFrame[] players = new ParticipantFrame[MaxPlayers];
        public float remaining, elapsed;
        public KillEntry[] feed = new KillEntry[6];
        public int feedCount;
        public const int ImpactCapacity = 24;
        public CharacterImpact[] impacts = new CharacterImpact[ImpactCapacity];
        public int impactSequence;

        public void AddImpact(int victim, int spawn, int weapon, Vector3 point, Vector3 normal)
        {
            int sequence = ++impactSequence;
            impacts[(sequence - 1) % ImpactCapacity] = new CharacterImpact
                { sequence = sequence, victim = victim, spawn = spawn, weapon = weapon, point = point, normal = normal, at = elapsed };
        }
        public void AddKill(int attacker,int victim,int weapon)
        {
            if (feedCount == feed.Length) Array.Copy(feed,1,feed,0,feed.Length - 1);
            else feedCount++;
            feed[feedCount - 1] = new KillEntry { attacker = attacker, victim = victim, weapon = weapon, at = elapsed };
        }
        public int winner = -1, pickups;
        public FighterFrame first => Fighter(0);
        public FighterFrame second => Fighter(1);
        public int ConnectedCount => players.Count(player => player.connected && !player.spectator && !player.practiceTarget);
        public bool AllReady => ConnectedCount >= 2 && players.All(player => !player.connected || player.spectator || player.practiceTarget || player.ready);
        public int[] Leaders(bool connectedOnly)
        {
            var order = Ranked().Where(slot => !connectedOnly || players[slot].connected).ToArray();
            return order.Length == 0 ? order : order.TakeWhile(slot => SameRank(slot,order[0])).ToArray();
        }
        public bool SameRank(int firstSlot,int secondSlot) => Fighter(firstSlot).kills == Fighter(secondSlot).kills &&
            Fighter(firstSlot).deaths == Fighter(secondSlot).deaths;
        public int Position(int slot,int[] order)
        {
            int index = Array.IndexOf(order,slot);
            if (index < 0) return 0;
            while (index > 0 && SameRank(slot,order[index - 1])) index--;
            return index + 1;
        }

        public bool InCombat => phase == MatchPhase.Playing || phase == MatchPhase.SuddenDeath;
        public bool InArena => phase != MatchPhase.Lobby && phase != MatchPhase.Loading;
        public FighterFrame Fighter(int slot) => slot >= 0 && slot < players.Length ? players[slot].fighter : default;
        public int[] Ranked() => Enumerable.Range(0,players.Length)
            .Where(slot => !players[slot].spectator && !players[slot].practiceTarget && !string.IsNullOrEmpty(players[slot].name))
            .OrderByDescending(slot => players[slot].fighter.kills)
            .ThenBy(slot => players[slot].fighter.deaths)
            .ThenBy(slot => slot)
            .ToArray();
        public bool Valid => (int)phase >= 0 && phase <= MatchPhase.Rematch && (int)reason >= 0 &&
            reason <= EndReason.Administrative && rules != null && rules.Valid && ProfileStore.ValidDisplay(host) &&
            (string.IsNullOrEmpty(guest) || ProfileStore.ValidDisplay(guest)) &&
            (phase == MatchPhase.Lobby || phase == MatchPhase.Loading || Guid.TryParseExact(match, "N", out _)) &&
            winner >= -1 && winner < MaxPlayers && (!rules.exhibition || winner != 0) && remaining >= 0 && remaining <= 900 &&
            elapsed >= 0 && elapsed <= 1100 && pickups >= 0 && pickups <= 31 && players != null && players.Length == MaxPlayers &&
            feed != null && feed.Length == 6 && feedCount >= 0 && feedCount <= feed.Length &&
            Array.FindIndex(feed,0,feedCount,entry => !entry.Valid) < 0 &&
            impacts != null && impacts.Length == ImpactCapacity && impactSequence >= 0 &&
            Array.TrueForAll(impacts, impact => impact.sequence == 0 || impact.Valid && impact.sequence <= impactSequence) &&
            players[0].spectator == rules.exhibition && Array.FindIndex(players,1,MaxPlayers - 1,player => player.spectator) < 0 &&
            Array.TrueForAll(players, player => (string.IsNullOrEmpty(player.name) || ProfileStore.ValidDisplay(player.name)) &&
              (!player.connected || !string.IsNullOrEmpty(player.name)) && player.latency >= 0 && player.latency <= 10000 && LoadoutCatalog.Valid(player.selectedLoadout) && player.fighter.Valid);
    }
}
