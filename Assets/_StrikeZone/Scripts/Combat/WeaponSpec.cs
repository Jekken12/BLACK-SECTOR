using UnityEngine;

namespace StrikeZone
{
    public enum HitZone { Head, Torso, Arms, Legs }

    public sealed class WeaponSpec : ScriptableObject
    {
        public const int Pistol = 0, Rifle = 1, Shotgun = 2, Count = 3;
        public static bool Valid(int id) => id >= 0 && id < Count;
        public string title, description;
        public Color color;
        public int capacity, initialReserve, maxReserve, damage, pellets;
        public float cadence, range, reload, spread, recoil;
        [Header("Daño por zona")]
        [Min(0)] public float headMultiplier = 2f, torsoMultiplier = 1f, armsMultiplier = .75f, legsMultiplier = .65f;
        [Header("Caída del daño por distancia")]
        [Min(0)] public float falloffStart, falloffEnd;
        [Range(0, 1)] public float falloffEndMultiplier = 1f;
        public bool automatic;
        public Sprite icon;
        public AudioClip fireSound, reloadSound;

        public int DamageAt(HitZone zone, float distance)
        {
            float multiplier = zone switch
            {
                HitZone.Head => headMultiplier,
                HitZone.Arms => armsMultiplier,
                HitZone.Legs => legsMultiplier,
                _ => torsoMultiplier
            };
            float falloff = Mathf.Lerp(1, falloffEndMultiplier, Mathf.InverseLerp(falloffStart, falloffEnd, distance));
            return Mathf.Max(0, Mathf.RoundToInt(damage * multiplier * falloff));
        }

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
            weapon.falloffStart = new[] { 11f, 25f, 4f }[index];
            weapon.falloffEnd = weapon.range;
            weapon.falloffEndMultiplier = new[] { .55f, .65f, .26f }[index];
            weapon.reload = new[] { 1.2f, 1.6f, 2.05f }[index];
            weapon.spread = new[] { .45f, .7f, 5.2f }[index];
            weapon.recoil = new[] { 1.1f, .67f, 2.7f }[index];
            weapon.automatic = index == Rifle;
            return weapon;
        }
    }
}
