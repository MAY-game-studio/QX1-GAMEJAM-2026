using System;
using System.IO;
using UnityEngine;

namespace Prison.Runtime
{
    [Serializable]
    public sealed class PlayerSettingsData
    {
        public int version = 1;
        public float masterVolume = 1;
        public bool showDebug = true;
    }

    // Inspired by Lustline's injected save root; persists preferences, not match rules.
    public sealed class SettingsStore
    {
        private readonly string path;
        public SettingsStore(string root) { path = Path.Combine(root, "settings.json"); }
        public PlayerSettingsData Load()
        {
            if (!File.Exists(path)) return new PlayerSettingsData();
            try
            {
                var data = JsonUtility.FromJson<PlayerSettingsData>(File.ReadAllText(path));
                if (data == null || data.version != 1) throw new InvalidDataException("Unsupported settings version");
                data.masterVolume = float.IsNaN(data.masterVolume) ? 1 : Mathf.Clamp01(data.masterVolume);
                return data;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            { Debug.LogWarning("Settings could not be loaded; defaults used. " + e.Message); return new PlayerSettingsData(); }
        }
        public void Save(PlayerSettingsData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.masterVolume = Mathf.Clamp01(data.masterVolume);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
    }
}
