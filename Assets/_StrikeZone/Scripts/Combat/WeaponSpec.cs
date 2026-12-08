using UnityEngine;

namespace StrikeZone
{
    public sealed class WeaponSpec : ScriptableObject
    {
        public const int Pistol = 0, Rifle = 1, Shotgun = 2, Count = 3;
        public static bool Valid(int id) => id >= 0 && id < Count;
        public string title, description;
        public Color color;
        public int capacity, initialReserve, maxReserve, damage, pellets;
        public float cadence, range, reload, spread, recoil;
        public bool automatic;
        public Sprite icon;
        public AudioClip fireSound, reloadSound;

        public static WeaponSpec Create(int index)
        {
            if (!Valid(index)) throw new System.ArgumentOutOfRangeException(nameof(index));
            var weapon = CreateInstance<WeaponSpec>();
            weapon.title = new[] { "Pistola", "Rifle de asalto", "Escopeta" }[index];
            weapon.description = new[] { "Semiautomática", "Automático", "Dispersión corta" }[index];
            weapon.color = new[] { new Color(.57f, .63f, .68f), new Color(.3f, .33f, .36f), new Color(.43f, .28f, .16f) }[index];
            weapon.capacity = new[] { 12, 30, 8 }[index];
            weapon.initialReserve = new[] { 48, 90, 24 }[index];
            weapon.maxReserve = weapon.initialReserve * 2;
            weapon.damage = new[] { 25, 20, 12 }[index];
            weapon.pellets = index == 2 ? 8 : 1;
            weapon.cadence = new[] { .26f, .105f, .76f }[index];
            weapon.range = new[] { 45f, 70f, 27f }[index];
            weapon.reload = new[] { 1.2f, 1.6f, 2.05f }[index];
            weapon.spread = new[] { .45f, .7f, 5.2f }[index];
            weapon.recoil = new[] { 1.1f, .67f, 2.7f }[index];
            weapon.automatic = index == Rifle;
            return weapon;
        }
    }
}
