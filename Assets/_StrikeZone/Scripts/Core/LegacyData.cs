using System;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace StrikeZone
{
    public static class LegacyData
    {
        public const string Product = "BLACK SECTOR";
        public const string Subtitle = "TACTICAL MULTIPLAYER FPS";
        const string Previous = "STRIKE ZONE: LAN ARENA";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MigratePreferences()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (Application.productName != Product || PlayerPrefs.HasKey("sz.brandMigrated")) return;
            string prefix = Application.isEditor ? @"Software\Unity\UnityEditor\StrikeZone\" : @"Software\StrikeZone\";
            var currentUser = new IntPtr(unchecked((int)0x80000001));
            const int keyQueryValue = 1;
            int status = RegOpenKeyEx(currentUser,prefix + Previous,0,keyQueryValue,out var key);
            if (status != 0 && status != 2)
            {
                Debug.LogWarning("BLACK SECTOR: no se pudieron leer las preferencias anteriores.");
                return;
            }
            if (status == 0)
            {
                try { CopyPrefs(key); }
                finally { RegCloseKey(key); }
            }
            PlayerPrefs.SetInt("sz.brandMigrated",1);
            PlayerPrefs.Save();
#endif
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        static void CopyPrefs(IntPtr key)
        {
            const int noMoreItems = 259, moreData = 234;
            const int regString = 1, regBinary = 3, regDword = 4;
            var nameBuffer = new StringBuilder(260);
            var data = new byte[4096];
            for (uint index = 0; index < 1024; index++)
            {
                nameBuffer.Clear();
                uint nameLength = (uint)nameBuffer.Capacity;
                uint length = (uint)data.Length;
                int code = RegEnumValue(key,index,nameBuffer,ref nameLength,IntPtr.Zero,out uint type,data,ref length);
                if (code == noMoreItems) break;
                if (code == moreData) continue;
                if (code != 0) break;
                string stored = nameBuffer.ToString();
                int split = stored.LastIndexOf("_h",StringComparison.Ordinal);
                if (split < 0) continue;
                string pref = stored.Substring(0,split);
                if (!pref.StartsWith("sz.",StringComparison.Ordinal) || PlayerPrefs.HasKey(pref)) continue;
                if (pref == "sz.username" && (type == regString || type == regBinary))
                {
                    var encoding = type == regString ? Encoding.Unicode : Encoding.UTF8;
                    PlayerPrefs.SetString(pref,encoding.GetString(data,0,(int)length).TrimEnd('\0'));
                }
                else if (length == sizeof(int) && (type == regDword || type == regBinary))
                {
                    if (pref is "sz.master" or "sz.effects" or "sz.music" or "sz.ui" or "sz.ambience" or
                        "sz.sensitivity" or "sz.fov" or "sz.sway" or "sz.crosshair")
                    {
                        float value = BitConverter.ToSingle(data,0);
                        if (!float.IsNaN(value) && !float.IsInfinity(value)) PlayerPrefs.SetFloat(pref,value);
                    }
                    else PlayerPrefs.SetInt(pref,BitConverter.ToInt32(data,0));
                }
            }
        }

        [DllImport("advapi32.dll",CharSet = CharSet.Unicode,EntryPoint = "RegOpenKeyExW")]
        static extern int RegOpenKeyEx(IntPtr key, string subKey, int options, int access, out IntPtr result);

        [DllImport("advapi32.dll",CharSet = CharSet.Unicode,EntryPoint = "RegEnumValueW")]
        static extern int RegEnumValue(IntPtr key, uint index, StringBuilder name, ref uint nameLength, IntPtr reserved,
            out uint type, [Out] byte[] data, ref uint dataLength);

        [DllImport("advapi32.dll")]
        static extern int RegCloseKey(IntPtr key);
#endif

        public static string ProfilesDirectory()
        {
            string current = Application.persistentDataPath;
            if (Application.productName != Product) return current;
            string parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent)) return current;
            foreach (string oldName in new[] { "STRIKE ZONE_ LAN ARENA", "STRIKE ZONE LAN ARENA" })
            {
                string legacy = Path.Combine(parent,oldName);
                if (File.Exists(Path.Combine(legacy,"profiles-v1.json")) ||
                    File.Exists(Path.Combine(legacy,"profiles-v1.json.bak"))) return legacy;
            }
            return current;
        }
    }
}
