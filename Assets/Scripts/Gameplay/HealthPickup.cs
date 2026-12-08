using Fusion;
using UnityEngine;

namespace SimpleFPS
{
    /// <summary>
    /// Refills health of a player that enters the pickup trigger collider, then goes on cooldown.
    /// Runs on the state authority only, so it reacts directly to OnTriggerEnter/OnTriggerStay (no resimulations there).
    /// </summary>
    public class HealthPickup : NetworkBehaviour
    {
        public float      Heal = 50f;
        public float      Cooldown = 30f;
        public GameObject ActiveObject;
        public GameObject InactiveObject;

        public bool IsActive => _activationTimer.ExpiredOrNotRunning(Runner);

        [Networked]
        private TickTimer _activationTimer { get; set; }

        public override void Spawned()
        {
            ActiveObject.SetActive(IsActive);
            InactiveObject.SetActive(IsActive == false);
        }

        public override void Render()
        {
            ActiveObject.SetActive(IsActive);
            InactiveObject.SetActive(IsActive == false);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryCollect(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryCollect(other);
        }

        private void TryCollect(Collider other)
        {
            // Pickups are processed only on state authority.
            // On clients the collision callbacks are not reliable due to resimulations.
            if (HasStateAuthority == false)
                return;

            if (IsActive == false)
                return;

            // Check for Health component on collider game object or any parent.
            var health = other.GetComponentInParent<Health>();
            if (health != null && health.AddHealth(Heal))
            {
                // Pickup was successful, activating timer.
                _activationTimer = TickTimer.CreateFromSeconds(Runner, Cooldown);
            }
        }
    }
}
