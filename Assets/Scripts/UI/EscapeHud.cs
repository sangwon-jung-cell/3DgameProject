using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 시작할 때 목표를 화면 가운데에 잠깐 띄운다. 결과는 ResultMenu가 맡는다.
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class EscapeHud : MonoBehaviour
    {
        private static readonly Color StartColor = new Color(0.9f, 0.92f, 0.95f);

        [Tooltip("화면 중앙 알림. 평소에는 숨긴다")]
        [SerializeField] private TMP_Text bannerLabel;

        [Tooltip("시작 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float startBannerDuration = 5f;

        /// <summary>시작 알림이 사라지기까지 남은 시간. 0 이하면 세지 않는다.</summary>
        private float bannerRemaining;

        private void Awake()
        {
            if (bannerLabel == null)
            {
                Debug.LogError($"[{nameof(EscapeHud)}] {name}: 알림 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            bannerLabel.gameObject.SetActive(false);
        }

        private void Start()
        {
            Show("LOST IN THE MOUNTAINS\n<size=50%>THE WAY OUT IS SOUTH. FOLLOW THE TRAIL SIGNS</size>", StartColor);
            bannerRemaining = startBannerDuration;
        }

        private void Update()
        {
            if (bannerRemaining <= 0f) { return; }

            bannerRemaining -= Time.deltaTime;
            if (bannerRemaining <= 0f) { bannerLabel.gameObject.SetActive(false); }
        }

        private void Show(string message, Color color)
        {
            bannerRemaining = 0f;
            bannerLabel.text = message;
            bannerLabel.color = color;
            bannerLabel.gameObject.SetActive(true);
        }
    }
}
