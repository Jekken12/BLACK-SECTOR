using UnityEngine;

namespace StrikeZone
{
    public sealed class AnimatedRig : MonoBehaviour
    {
        public Animator animator;
        public GameObject[] carried;
        public Animator[] weaponAnimators;
        public RuntimeAnimatorController[] hands;
        public Transform hand;
        public Transform[] leftGrips;
        public Transform[] muzzles;
        public bool firstPerson;

        static readonly int Fire = Animator.StringToHash("Fire"), Reload = Animator.StringToHash("Reload"),
            Reloading = Animator.StringToHash("IsReloading"), Show = Animator.StringToHash("Show"),
            Grounded = Animator.StringToHash("IsGrounded"), Alive = Animator.StringToHash("IsAlive"),
            Jump = Animator.StringToHash("Jump"), Look = Animator.StringToHash("Look"),
            Speed = Animator.StringToHash("MoveSpeed"), MoveX = Animator.StringToHash("MoveX"),
            MoveZ = Animator.StringToHash("MoveZ"), WeaponId = Animator.StringToHash("WeaponID"),
            Locomotion = Animator.StringToHash("LocomotionTime");
        int current = -1;
        Transform chest;
        float reaction;

        void Awake()
        {
            if (!firstPerson && animator != null && animator.isHuman)
                chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        }

        public void React() => reaction = .16f;

        public void WarmAppearances()
        {
            foreach (var item in carried)
            foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null || !material.HasProperty("_BaseMap")) continue;
                if (material.GetTexture("_BaseMap") is Texture2D texture && texture.streamingMipmaps)
                    texture.requestedMipmapLevel = 0;
            }
        }

        public void UpdateFrame(FighterFrame frame, FighterFrame previous, float delta)
        {
            int index = frame.weapon;
            if (previous.health == 0 && frame.health > 0 && frame.spawn != previous.spawn)
            {
                animator.Rebind();
                current = -1;
                reaction = 0;
            }
            if (!firstPerson && frame.health == 0)
            {
                if (previous.health > 0 || current >= 0 || previous.spawn == 0)
                {
                    animator.SetFloat(WeaponId, frame.crouch ? WeaponSpec.Pistol : index);
                    animator.SetBool(Alive, false);
                    foreach (var item in carried) item.SetActive(false);
                    current = -1;
                }
                return;
            }
            if (current != index)
            {
                current = index;
                for (int i = 0; i < carried.Length; i++) carried[i].SetActive(i == index);
                if (firstPerson)
                {
                    animator.runtimeAnimatorController = hands[index];
                    animator.SetTrigger(Show);
                }
                else animator.SetFloat(WeaponId, index);
            }
            animator.SetBool(Reloading, frame.reload > 0);
            var weaponAnimator = weaponAnimators[index];
            if (frame.reload > previous.reload + .1f && weaponAnimator != null) weaponAnimator.SetTrigger(Reload);
            if (frame.shotEvent > previous.shotEvent && frame.shotWeapon == index)
            {
                animator.SetTrigger(Fire);
                if (weaponAnimator != null) weaponAnimator.SetTrigger(Fire);
            }
            reaction = Mathf.Max(0, reaction - delta);
            if (firstPerson) return;
            var velocity = delta > .001f && frame.spawn == previous.spawn
                ? Quaternion.Euler(0, -frame.yaw, 0) * (frame.position - previous.position) / delta : Vector3.zero;
            var planar = Vector2.ClampMagnitude(new Vector2(velocity.x, velocity.z) / 4.7f, 1);
            animator.SetFloat(MoveX, planar.x, .065f, delta);
            animator.SetFloat(MoveZ, planar.y, .065f, delta);
            animator.SetFloat(Speed, Mathf.Clamp01(frame.speed / 4.7f));
            animator.SetFloat(Locomotion, Time.time * 2);
            animator.SetFloat(Look, -frame.pitch / 90);
            animator.SetBool(Alive, frame.health > 0);
            animator.SetBool(Grounded, frame.grounded);
            if (previous.grounded && !frame.grounded && velocity.y > .2f) animator.SetTrigger(Jump);
        }

        void LateUpdate()
        {
            if (chest != null && reaction > 0 && current >= 0)
                chest.localRotation *= Quaternion.Euler(-6 * Mathf.Sin(reaction / .16f * Mathf.PI), 0, 0);
            if (!firstPerson || hand == null || current < 0 || leftGrips[current] == null) return;
            var position = leftGrips[current].position;
            if ((hand.position - position).sqrMagnitude <= .01f) hand.position = position;
        }
    }
}
