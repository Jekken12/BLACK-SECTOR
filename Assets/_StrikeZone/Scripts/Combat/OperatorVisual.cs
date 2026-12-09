using UnityEngine;
using UnityEngine.Audio;

namespace StrikeZone
{
    public sealed class OperatorVisual : ScriptableObject
    {
        public GameObject factory, arms, opponent, target;
        public Mesh healthSupplyMesh;
        public Material[] healthSupplyMaterials;
        public Vector3[] candidates;
        public Vector3 inspectionPoint;
        public Material skybox;
        public Color ambientSky, ambientEquator, ambientGround;
        public AudioClip ambience, step, jump, impact, characterImpact, switchWeapon, pickup, menuClick;
        public AudioClip[] shots, reloads, empty;
        public AudioMixerGroup effects, ambienceGroup, interfaceGroup, musicGroup;
    }
}
