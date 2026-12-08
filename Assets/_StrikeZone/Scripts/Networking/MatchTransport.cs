using System;
using System.Collections.Generic;

namespace StrikeZone
{
    public static class MatchProtocol
    {
        public static int Version(bool detailed, bool distribution) => distribution ? 23 : detailed ? 22 : 21;
    }

    public sealed class MatchRoom
    {
        public string Address, Name, Host, Status;
        public int Port, Occupancy, Capacity;
        public float Seen, Latency;
    }

    public interface IMatchTransport : IDisposable
    {
        bool Host { get; }
        bool Active { get; }
        bool Connected { get; }
        int LocalSlot { get; }
        string Error { get; }
        string Endpoint { get; }
        float PingMs { get; }
        DuelFrame Received { get; }
        IReadOnlyList<MatchRoom> Rooms { get; }
        CombatInput InputFor(int slot, string match);
        string NameFor(int slot);
        float LatencyFor(int slot);
        bool StartHost(int port, MatchRules rules, string name);
        bool StartClient(string address, int port, string name);
        void Search();
        void StopSearch();
        void Update(float time, DuelFrame authoritative, CombatInput input);
        void Kick(int slot);
        void Close();
    }
}
