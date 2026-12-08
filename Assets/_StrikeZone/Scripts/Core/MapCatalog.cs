namespace StrikeZone
{
    public static class MapCatalog
    {
        public readonly struct Map
        {
            public readonly string Name, Scene;
            public Map(string name, string scene) { Name = name; Scene = scene; }
        }

        static readonly Map Industrial = new("Industrial Sector", StrikeZoneGame.ArenaScene);

        public const int Count = 1;
        public static bool Valid(int id) => id == 0;
        public static Map For(int id) => Industrial;
    }
}
