using Allike.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>마우스 감도·소리 크기 막대. 타이틀과 일시정지가 같이 쓴다. 움직이는 즉시 적용하고 저장한다.</summary>
    [DisallowMultipleComponent]
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValue;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValue;

        private void Awake()
        {
            if (sensitivitySlider == null || volumeSlider == null)
            {
                Debug.LogError($"[{nameof(SettingsPanel)}] {name}: 막대가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            sensitivitySlider.minValue = GameSettings.MinSensitivity;
            sensitivitySlider.maxValue = GameSettings.MaxSensitivity;
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            sensitivitySlider.onValueChanged.AddListener(HandleSensitivity);
            volumeSlider.onValueChanged.AddListener(HandleVolume);
        }

        private void OnEnable()
        {
            if (sensitivitySlider == null || volumeSlider == null) { return; }

            sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
            Refresh();
        }

        private void OnDisable() => PlayerPrefs.Save();

        private void HandleSensitivity(float value)
        {
            GameSettings.SetSensitivity(value);
            Refresh();
        }

        private void HandleVolume(float value)
        {
            GameSettings.SetVolume(value);
            Refresh();
        }

        private void Refresh()
        {
            if (sensitivityValue != null) { sensitivityValue.text = GameSettings.Sensitivity.ToString("0.00"); }
            if (volumeValue != null) { volumeValue.text = $"{Mathf.RoundToInt(GameSettings.Volume * 100f)}%"; }
        }
    }
}
