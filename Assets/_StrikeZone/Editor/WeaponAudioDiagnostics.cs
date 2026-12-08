using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StrikeZone.Editor
{
    internal sealed class WeaponAudioDiagnostics : EditorWindow
    {
        static readonly WeaponSound[] Actions = (WeaponSound[])Enum.GetValues(typeof(WeaponSound));
        static readonly string[] OriginalShots =
        {
            "ada807241eefef54681c5e9f2e838300",
            "8f04b3ff514c3254898fc3754113a032",
            "91a5e612c16fffc4a890c03753f68e2f"
        };
        const BindingFlags PreviewFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Type AudioUtil = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        static readonly MethodInfo PreviewClip = AudioUtil?.GetMethod("PlayPreviewClip", PreviewFlags,
            null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
        static readonly MethodInfo StopPreview = AudioUtil?.GetMethod("StopAllPreviewClips", PreviewFlags);
        static readonly PropertyInfo GameViewMute = typeof(EditorUtility).GetProperty("audioMasterMute", PreviewFlags);
        WeaponAudio editorBank;
        WeaponSpec[] specs;
        OperatorVisual art;
        Vector2 scroll;
        int selected;

        [MenuItem("Tools/Strike Zone/Diagnose Weapon Audio")]
        static void Open() => GetWindow<WeaponAudioDiagnostics>("Audio de armas");

        static WeaponSpec[] Specs()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_StrikeZone/Prefabs/Boot.prefab");
            return prefab.GetComponent<StrikeZoneGame>().weapons;
        }

        internal static void Validate(OperatorVisual art)
        {
            var specs = Specs();
            var bank = new WeaponAudio(specs, art);
            for (int id = 0; id < WeaponSpec.Count; id++)
                foreach (var kind in Actions)
                {
                    var clip = bank.Clip(id, kind);
                    if (clip == null || clip.loadState == AudioDataLoadState.Failed)
                        throw new InvalidOperationException($"Falta audio de {specs[id].title} ({kind}).");
                }
        }

        internal static void ValidatePacked(string[] paths, OperatorVisual stagedArt)
        {
            var bank = new WeaponAudio(Specs(), stagedArt);
            for (int id = 0; id < WeaponSpec.Count; id++)
                foreach (var kind in Actions)
                {
                    var path = AssetDatabase.GetAssetPath(bank.Clip(id, kind));
                    if (string.IsNullOrEmpty(path) || !paths.Contains(path))
                        throw new InvalidOperationException($"Falta audio empaquetado del arma {id} ({kind}): {path}");
                }
        }

        void Reload()
        {
            specs = Specs();
            art = AssetDatabase.LoadAssetAtPath<OperatorVisual>(InternalArtBake.Asset);
            editorBank = new WeaponAudio(specs, art);
        }

        void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        void OnGUI()
        {
            if (editorBank == null) Reload();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Actualizar referencias")) Reload();
                if (GUILayout.Button("Detener preescucha")) StopPreview?.Invoke(null, null);
            }

            selected = EditorGUILayout.Popup("Arma", selected, specs.Select(spec => spec.title).ToArray());
            var game = EditorApplication.isPlaying ? Object.FindAnyObjectByType<StrikeZoneGame>() : null;
            var presentation = game?.Presentation;
            var bank = presentation?.WeaponAudio ?? editorBank;
            var original = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(OriginalShots[selected]));
            var options = game != null ? game.Options : new GameOptions();
            var listeners = Object.FindObjectsByType<AudioListener>().Where(item => item.isActiveAndEnabled).ToArray();
            bool muted = GameViewMute?.GetValue(null) is true;
            EditorGUILayout.LabelField($"AudioListener activos {listeners.Length} · máster {options.master:F2} · efectos {options.effects:F2}");
            EditorGUILayout.LabelField($"Volumen del listener {AudioListener.volume:F2} · pausa {AudioListener.pause} · mute de Game View {muted}");

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var kind in Actions)
            {
                var clip = bank.Clip(selected, kind);
                bool fire = kind == WeaponSound.Fire;
                EditorGUILayout.LabelField(kind.ToString(), EditorStyles.boldLabel);
                EditorGUILayout.SelectableLabel(Info(clip), EditorStyles.wordWrappedMiniLabel, GUILayout.Height(37));
                using (new EditorGUILayout.HorizontalScope())
                {
                    Preview("Escuchar asignado", clip);
                    if (fire) Preview("Escuchar original", original);
                }

                Describe("Local", presentation == null ? null : fire ? presentation.LocalWeaponAttack : presentation.LocalWeaponEffects, false);
                Describe("Remoto", presentation?.RemoteWeaponSource(fire), true);

                void Describe(string label, AudioSource source, bool spatial)
                {
                    int requests = bank.Requests(selected, kind, spatial);
                    int submitted = bank.Submitted(selected, kind, spatial);
                    float level = options.effects * WeaponAudio.Gain(kind, spatial);
                    if (source == null)
                    {
                        EditorGUILayout.LabelField($"{label} · ganancia configurada {level:F2} · fuente disponible en partida");
                        return;
                    }

                    if (source.mute || !source.isActiveAndEnabled || AudioListener.pause || muted || listeners.Length == 0)
                        level = 0;
                    else
                    {
                        level *= source.volume * AudioListener.volume;
                        if (spatial)
                        {
                            float distance = Vector3.Distance(listeners[0].transform.position, source.transform.position);
                            level *= 1 - Mathf.InverseLerp(source.minDistance, source.maxDistance, distance);
                        }
                    }
                    string mixer = source.outputAudioMixerGroup != null
                        ? $"{source.outputAudioMixerGroup.audioMixer.name}/{source.outputAudioMixerGroup.name}" : "salida directa";
                    EditorGUILayout.LabelField($"{label} · {source.name} · pitch {source.pitch:F2} · mixer {mixer}");
                    EditorGUILayout.LabelField($"Ganancia estimada antes del mixer {level:F3} · enviados {submitted}/{requests}");
                }
            }
            EditorGUILayout.EndScrollView();
        }

        static string Info(AudioClip clip) => clip == null ? "Clip ausente" :
            $"{clip.name} · {clip.length:F3} s · {clip.loadState}\n{AssetDatabase.GetAssetPath(clip)}";

        static void Preview(string label, AudioClip clip)
        {
            using (new EditorGUI.DisabledScope(clip == null))
                if (GUILayout.Button(label))
                {
                    if (PreviewClip == null) { Selection.activeObject = clip; return; }
                    StopPreview?.Invoke(null, null);
                    PreviewClip.Invoke(null, new object[] { clip, 0, false });
                }
        }
    }
}
