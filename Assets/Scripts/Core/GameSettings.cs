using System;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>플레이어가 고른 설정 (마우스 감도·소리 크기). PlayerPrefs에 저장하고, 앱을 켤 때 소리 크기를 적용한다.</summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "MouseSensitivity";
        private const string VolumeKey = "MasterVolume";
        private const float DefaultValue = 1f;

        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        /// <summary>기본 감도(PlayerStats)에 곱하는 값.</summary>
        public static float Sensitivity { get; private set; } = DefaultValue;

        /// <summary>전체 소리 크기 (0~1).</summary>
        public static float Volume { get; private set; } = DefaultValue;

        public static void SetSensitivity(float value)
        {
            Sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(SensitivityKey, Sensitivity);
        }

        public static void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(VolumeKey, Volume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultValue), MinSensitivity, MaxSensitivity);
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultValue));
            AudioListener.volume = Volume;
            AudioListener.pause = false;
        }
    }
}
