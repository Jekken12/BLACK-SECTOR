namespace StrikeZone
{
    public static class LoadoutCatalog
    {
        public const int Count = 2;
        public const int Slots = 2;

        public readonly struct Loadout
        {
            public readonly string Name, Description;
            public readonly int Primary;
            public Loadout(string name, string description, int primary)
            { Name = name; Description = description; Primary = primary; }
        }

        static readonly Loadout[] Classes =
        {
            new("ASSAULT", "Equipamiento equilibrado.", WeaponSpec.Rifle),
            new("BREACHER", "Equipamiento de combate cercano.", WeaponSpec.Shotgun)
        };

        public static bool TrySelect(ref ParticipantFrame player, int request, bool canChange)
        {
            int selection = request - 1;
            if (!canChange || !player.connected || player.spectator || !Valid(selection) ||
                player.selectedLoadout == selection) return false;
            player.selectedLoadout = selection;
            return true;
        }

        public static bool Valid(int id) => id >= 0 && id < Count;
        public static int Normalize(int id) => Valid(id) ? id : 0;
        public static Loadout For(int id) => Classes[Normalize(id)];
        public static int Weapon(int id, int slot) => slot == 1 ? WeaponSpec.Pistol : For(id).Primary;
    }
}
