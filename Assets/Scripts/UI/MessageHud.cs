using Allike.Core;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// GameMessage로 온 짧은 알림을 화면에 잠깐 띄운다 (예: "MINE PLACED", "CAN'T PLACE THERE").
    /// 새 알림이 오면 앞 알림을 덮고, displayDuration 뒤 fadeDuration 동안 옅어지며 사라진다.
    /// </summary>
    [DisallowMultipleComponent]
    public class MessageHud : MonoBehaviour
    {
        private static readonly Color InfoColor = new Color(0.92f, 0.94f, 0.96f);
        private static readonly Color GoodColor = new Color(0.55f, 0.95f, 0.55f);
        private static readonly Color WarningColor = new Color(1f, 0.6f, 0.35f);

        [SerializeField] private TMP_Text label;

        [Tooltip("알림을 또렷하게 보여주는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float displayDuration = 1.6f;

        [Tooltip("옅어지며 사라지는 시간 (초)")]
        [Min(0.01f)]
        [SerializeField] private float fadeDuration = 0.4f;

        private float elapsed;
        private Color baseColor;

        private void Awake()
        {
            if (label == null) { label = GetComponent<TMP_Text>(); }

            if (label == null)
            {
                Debug.LogError($"[{nameof(MessageHud)}] {name}: 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            label.enabled = false;
        }

        private void OnEnable() => GameMessage.OnPosted += HandlePosted;

        private void OnDisable() => GameMessage.OnPosted -= HandlePosted;

        private void Update()
        {
            if (!label.enabled) { return; }

            elapsed += Time.deltaTime;
            float fade = Mathf.Clamp01((elapsed - displayDuration) / fadeDuration);

            Color color = baseColor;
            color.a = 1f - fade;
            label.color = color;

            if (fade >= 1f) { label.enabled = false; }
        }

        private void HandlePosted(string text, GameMessage.Tone tone)
        {
            baseColor = tone == GameMessage.Tone.Good ? GoodColor
                      : tone == GameMessage.Tone.Warning ? WarningColor
                      : InfoColor;

            label.text = text;
            label.color = baseColor;
            label.enabled = true;
            elapsed = 0f;
        }
    }
}
