using Allike.Stage;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 산속 탈출의 화면 중앙 알림: 시작할 때 목표를 잠깐, 끝나면 결과(걸린 시간·잡은 좀비)를 계속 보여 준다.
    /// EscapeDirector의 이벤트에만 반응한다. Update는 시작 알림을 지우는 시간만 잰다.
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class EscapeHud : MonoBehaviour
    {
        private static readonly Color StartColor = new Color(0.9f, 0.92f, 0.95f);
        private static readonly Color EscapeColor = new Color(1f, 0.86f, 0.35f);
        private static readonly Color DeathColor = new Color(1f, 0.38f, 0.33f);
        private const int SecondsPerMinute = 60;

        [Tooltip("화면 중앙 알림. 평소에는 숨긴다")]
        [SerializeField] private TMP_Text bannerLabel;

        [Tooltip("시작 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float startBannerDuration = 5f;

        private EscapeDirector director;

        /// <summary>시작 알림이 사라지기까지 남은 시간. 0 이하면 세지 않는다 (결과 알림은 계속 띄운다).</summary>
        private float bannerRemaining;

        private void Awake()
        {
            director = FindAnyObjectByType<EscapeDirector>();
            if (bannerLabel == null)
            {
                Debug.LogError($"[{nameof(EscapeHud)}] {name}: 알림 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            bannerLabel.gameObject.SetActive(false);

            // 진행 담당이 없는 시험용 씬이면 조용히 쉰다.
            if (director == null) { enabled = false; }
        }

        private void OnEnable()
        {
            if (director == null) { return; }

            director.OnEscaped += HandleEscaped;
            director.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            if (director == null) { return; }

            director.OnEscaped -= HandleEscaped;
            director.OnPlayerDied -= HandlePlayerDied;
        }

        private void Start()
        {
            Show("LOST IN THE MOUNTAINS\n<size=50%>FOLLOW THE TRAIL DOWN AND GET OUT</size>", StartColor);
            bannerRemaining = startBannerDuration;
        }

        private void Update()
        {
            if (bannerRemaining <= 0f) { return; }

            bannerRemaining -= Time.deltaTime;
            if (bannerRemaining <= 0f) { bannerLabel.gameObject.SetActive(false); }
        }

        private void HandleEscaped() => Show($"YOU ESCAPED\n<size=50%>{Result()}</size>", EscapeColor);

        private void HandlePlayerDied() => Show($"YOU DIED\n<size=50%>{Result()}</size>", DeathColor);

        private string Result()
        {
            int seconds = Mathf.FloorToInt(director.ElapsedTime);
            return $"TIME {seconds / SecondsPerMinute}:{seconds % SecondsPerMinute:00}  -  {director.TotalKills} ZOMBIES KILLED";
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
