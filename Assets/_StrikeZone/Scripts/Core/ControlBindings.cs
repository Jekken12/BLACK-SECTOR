using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public enum DuelControl
    {
        Forward, Back, Left, Right, Run, Crouch, Jump, Reload, Interact, Primary, Secondary, Scoreboard, Pause
    }

    public sealed class ControlBindings
    {
        static readonly Key[] Defaults =
        {
            Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.LeftCtrl, Key.Space, Key.R,
            Key.E, Key.Digit1, Key.Digit2, Key.Tab, Key.Escape
        };

        readonly Key[] keys = (Key[])Defaults.Clone();
        public static int Count => Defaults.Length;

        public ControlBindings()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var key = (Key)PlayerPrefs.GetInt(Preference(i), LegacyFallback(i));
                if (IsSupported(key, i)) keys[i] = key;
            }
            for (int i = 0; i < keys.Length; i++)
                if (Array.IndexOf(keys, keys[i]) != i)
                {
                    Array.Copy(Defaults, keys, Defaults.Length);
                    break;
                }
        }

        public Key this[DuelControl control] => keys[(int)control];

        public string DisplayName(DuelControl control)
        {
            var key = this[control];
            return Keyboard.current?[key].displayName ?? key.ToString();
        }

        public bool Held(Keyboard keyboard, DuelControl control) => keyboard != null && keyboard[this[control]].isPressed;
        public bool Pressed(Keyboard keyboard, DuelControl control) => keyboard != null && keyboard[this[control]].wasPressedThisFrame;

        public string Set(DuelControl control, Key key)
        {
            int index = (int)control;
            if (!IsSupported(key, index)) return "Esa tecla está reservada.";
            int conflict = Array.IndexOf(keys, key);
            if (conflict != -1 && conflict != index) return "Esa tecla ya está asignada a otro control.";
            keys[index] = key;
            PlayerPrefs.SetInt(Preference(index), (int)key);
            PlayerPrefs.Save();
            return null;
        }

        public void Reset()
        {
            Array.Copy(Defaults, keys, Defaults.Length);
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.DeleteKey(Preference(i));
            foreach (string key in new[] { "Pistol", "Rifle", "Shotgun" })
                PlayerPrefs.DeleteKey("sz.binding." + key);
            PlayerPrefs.Save();
        }

        static int LegacyFallback(int index)
        {
            // Keep customized weapon actions and adopt the new defaults for legacy default values.
            var previous = (DuelControl)index switch
            {
                DuelControl.Primary => ("Rifle", Key.Digit2),
                DuelControl.Secondary => ("Pistol", Key.Digit1),
                _ => (null, Key.None)
            };
            if (previous.Item1 == null) return (int)Defaults[index];
            int legacy = PlayerPrefs.GetInt("sz.binding." + previous.Item1, (int)previous.Item2);
            return legacy == (int)previous.Item2 ? (int)Defaults[index] : legacy;
        }

        static string Preference(int index) => "sz.binding." + ((DuelControl)index);
        static bool IsSupported(Key key, int index) =>
            key > Key.None && key <= Key.OEM5 && Enum.IsDefined(typeof(Key), key) &&
            (key != Key.Escape || index == (int)DuelControl.Pause);
    }
}
