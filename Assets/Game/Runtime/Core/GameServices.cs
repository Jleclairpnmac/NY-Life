using NycGame.Settings;
using UnityEngine;

namespace NycGame.Core
{
    /// <summary>Process-wide services shared by every scene.</summary>
    public static class GameServices
    {
        static GameSettings settings;

        public static GameSettings Settings
        {
            get
            {
                if (settings == null)
                {
                    settings = new GameSettings(new PlayerPrefsSettingsStore());
                    settings.Changed += Apply;
                    Apply();
                }
                return settings;
            }
        }

        static void Apply()
        {
            AudioListener.volume = settings.Volume;
            int level = Mathf.Clamp(settings.Quality, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => settings = null;
    }
}
