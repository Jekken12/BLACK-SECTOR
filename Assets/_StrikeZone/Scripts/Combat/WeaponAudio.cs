using UnityEngine;

namespace StrikeZone
{
    public enum WeaponSound { Fire, Reload, Equip, Empty }

    public sealed class WeaponAudio
    {
        readonly AudioClip[,] clips = new AudioClip[WeaponSpec.Count, 4];
        readonly int[,,] requests = new int[WeaponSpec.Count, 4, 2];
        readonly int[,,] submitted = new int[WeaponSpec.Count, 4, 2];

        public WeaponAudio(WeaponSpec[] specs, OperatorVisual art)
        {
            for (int id = 0; id < WeaponSpec.Count; id++)
            {
                var fire = ClipAt(art?.shots, id);
                var reload = ClipAt(art?.reloads, id);
                clips[id, (int)WeaponSound.Fire] = fire != null ? fire : specs[id].fireSound;
                clips[id, (int)WeaponSound.Reload] = reload != null ? reload : specs[id].reloadSound;
                clips[id, (int)WeaponSound.Equip] = art != null ? art.switchWeapon : null;
                clips[id, (int)WeaponSound.Empty] = ClipAt(art?.empty, id);
            }
        }

        public AudioClip Clip(int weapon, WeaponSound kind) => clips[weapon, (int)kind];

        public int Requests(int weapon, WeaponSound kind, bool spatial) => requests[weapon, (int)kind, spatial ? 1 : 0];
        public int Submitted(int weapon, WeaponSound kind, bool spatial) => submitted[weapon, (int)kind, spatial ? 1 : 0];

        public static float Gain(WeaponSound kind, bool spatial) => kind switch
        {
            WeaponSound.Fire => spatial ? .72f : .55f,
            WeaponSound.Reload => .60f,
            WeaponSound.Equip => .55f,
            _ => .90f
        };

        public bool Play(AudioSource source, int weapon, WeaponSound kind, float effects, bool spatial)
        {
            int channel = spatial ? 1 : 0;
            requests[weapon, (int)kind, channel]++;
            var clip = Clip(weapon, kind);
            if (clip == null || clip.loadState == AudioDataLoadState.Failed ||
                source == null || !source.isActiveAndEnabled || effects <= 0) return false;

            source.PlayOneShot(clip, Mathf.Clamp01(effects) * Gain(kind, spatial));
            submitted[weapon, (int)kind, channel]++;
            return true;
        }

        static AudioClip ClipAt(AudioClip[] values, int index) =>
            values != null && index < values.Length ? values[index] : null;
    }
}
