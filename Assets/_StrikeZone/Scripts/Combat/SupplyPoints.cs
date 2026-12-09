using UnityEngine;

namespace StrikeZone
{
    public static class SupplyPoints
    {
        public static bool Health(int index) => index >= 3;
        public static int AmmoWeapon(int index, int loadout) => index == 0 ? WeaponSpec.Pistol : LoadoutCatalog.For(loadout).Primary;
        public static bool Available(int mask, int index) => (mask & (1 << index)) != 0;
        public static Color ColorFor(int index) => Health(index) ? new Color32(108, 235, 158, 255) : new Color32(255, 193, 84, 255);

        public static bool WithinReach(Vector3 feet, Vector3 pickup, int playerLayer) =>
            (pickup - feet).sqrMagnitude <= 2.15f &&
            !Physics.Linecast(feet + Vector3.up * .55f, pickup, ~(1 << playerLayer), QueryTriggerInteraction.Ignore);

        public static int NearbyForClient(ArenaLayout arena, DuelFrame state, int slot, WeaponSpec[] weapons)
        {
            if (!state.InCombat) return -1;
            var fighter = state.Fighter(slot);
            if (fighter.health == 0) return -1;
            int layer = LayerMask.NameToLayer(SpawnPlacement.MotorLayer);
            for (int index = 0; index < arena.pickupPositions.Length; index++)
            {
                if (!Available(state.pickups, index) || !WithinReach(fighter.position, arena.pickupPositions[index], layer))
                    continue;
                int ammo = AmmoWeapon(index, fighter.loadout);
                bool useful = Health(index) ? fighter.health < 100 : fighter.weapon != ammo || fighter.reserve < weapons[ammo].maxReserve;
                if (useful) return index;
            }
            return -1;
        }
    }
}
