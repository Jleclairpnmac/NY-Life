using System;
using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Settings
{
    public interface ISettingsStore
    {
        bool HasKey(string key);
        float GetFloat(string key);
        void SetFloat(string key, float value);
        void Save();
    }

    public class PlayerPrefsSettingsStore : ISettingsStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public float GetFloat(string key) => PlayerPrefs.GetFloat(key);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    public class MemorySettingsStore : ISettingsStore
    {
        readonly Dictionary<string, float> values = new Dictionary<string, float>();
        public bool HasKey(string key) => values.ContainsKey(key);
        public float GetFloat(string key) => values[key];
        public void SetFloat(string key, float value) => values[key] = value;
        public void Save() { }
    }

    public class GameSettings
    {
        const string SensitivityKey = "nyc.sensitivity";
        const string InvertKey = "nyc.invertY";
        const string VolumeKey = "nyc.volume";
        const string QualityKey = "nyc.quality";

        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 5f;
        public const int MaxQuality = 2;

        readonly ISettingsStore store;
        float sensitivity = 1f;
        bool invertY;
        float volume = 0.8f;
        int quality = Application.isMobilePlatform ? 0 : 1;   // phones start on Low; a saved choice wins

        public event Action Changed;

        public GameSettings(ISettingsStore store)
        {
            this.store = store;
            if (store.HasKey(SensitivityKey)) sensitivity = Mathf.Clamp(store.GetFloat(SensitivityKey), MinSensitivity, MaxSensitivity);
            if (store.HasKey(InvertKey)) invertY = store.GetFloat(InvertKey) > 0.5f;
            if (store.HasKey(VolumeKey)) volume = Mathf.Clamp01(store.GetFloat(VolumeKey));
            if (store.HasKey(QualityKey)) quality = Mathf.Clamp(Mathf.RoundToInt(store.GetFloat(QualityKey)), 0, MaxQuality);
        }

        public float MouseSensitivity
        {
            get => sensitivity;
            set => Set(ref sensitivity, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
        }

        public bool InvertY
        {
            get => invertY;
            set { if (invertY == value) return; invertY = value; Changed?.Invoke(); }
        }

        public float Volume
        {
            get => volume;
            set => Set(ref volume, Mathf.Clamp01(value));
        }

        public int Quality
        {
            get => quality;
            set
            {
                int clamped = Mathf.Clamp(value, 0, MaxQuality);
                if (quality == clamped) return;
                quality = clamped;
                Changed?.Invoke();
            }
        }

        public void Save()
        {
            store.SetFloat(SensitivityKey, sensitivity);
            store.SetFloat(InvertKey, invertY ? 1f : 0f);
            store.SetFloat(VolumeKey, volume);
            store.SetFloat(QualityKey, quality);
            store.Save();
        }

        void Set(ref float field, float value)
        {
            if (Mathf.Approximately(field, value)) return;
            field = value;
            Changed?.Invoke();
        }
    }
}
