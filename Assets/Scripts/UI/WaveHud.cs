using Allike.Stage;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 웨이브 정보(좌상단), 웨이브 사이 안내(화면 아래: 준비·상점 키), 웨이브 시작·클리어·승리·패배 알림(화면 중앙)을 보여준다.
    /// WaveDirector의 이벤트에만 반응한다. Update는 잠깐 띄운 알림을 지우는 시간만 잰다.
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveHud : MonoBehaviour
    {
        private static readonly Color WaveStartColor = Color.white;
        private static readonly Color ClearColor = new Color(0.55f, 0.95f, 0.55f);
        private static readonly Color DeathColor = new Color(1f, 0.38f, 0.33f);
        private static readonly Color VictoryColor = new Color(1f, 0.86f, 0.35f);

        [SerializeField] private WaveDirector director;

        [Tooltip("좌상단: 웨이브 번호와 남은 적 수 (웨이브 사이엔 다음 웨이브)")]
        [SerializeField] private TMP_Text statusLabel;

        [Tooltip("화면 중앙: 웨이브 시작·클리어·승리·패배 알림. 평소에는 숨긴다")]
        [SerializeField] private TMP_Text bannerLabel;

        [Tooltip("화면 아래 가운데: 웨이브 사이의 준비(F)·상점(B) 안내. 싸우는 동안엔 숨긴다")]
        [SerializeField] private TMP_Text promptLabel;

        [Tooltip("웨이브 시작 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float waveStartBannerDuration = 1.5f;

        [Tooltip("웨이브 클리어 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float waveClearBannerDuration = 3f;

        /// <summary>잠깐 띄운 알림이 사라지기까지 남은 시간. 0 이하면 계속 띄워 둔다 (승리·패배).</summary>
        private float bannerRemaining;

        private void Awake()
        {
            if (director == null) { director = FindAnyObjectByType<WaveDirector>(); }

            if (director == null || statusLabel == null || bannerLabel == null || promptLabel == null)
            {
                Debug.LogError($"[{nameof(WaveHud)}] {name}: WaveDirector 또는 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            bannerLabel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (director == null) { return; }

            director.OnStatusChanged += Refresh;
            director.OnWaveStarted += HandleWaveStarted;
            director.OnWaveCleared += HandleWaveCleared;
            director.OnVictory += HandleVictory;
            director.OnPlayerDied += HandlePlayerDied;
            director.OnHouseDestroyed += HandleHouseDestroyed;
        }

        private void OnDisable()
        {
            if (director == null) { return; }

            director.OnStatusChanged -= Refresh;
            director.OnWaveStarted -= HandleWaveStarted;
            director.OnWaveCleared -= HandleWaveCleared;
            director.OnVictory -= HandleVictory;
            director.OnPlayerDied -= HandlePlayerDied;
            director.OnHouseDestroyed -= HandleHouseDestroyed;
        }

        /// <summary>Awake 순서가 보장되지 않으므로 초기 표시는 Start에서 맞춘다.</summary>
        private void Start()
        {
            Refresh();
        }

        private void Update()
        {
            if (bannerRemaining <= 0f) { return; }

            bannerRemaining -= Time.deltaTime;
            if (bannerRemaining <= 0f) { bannerLabel.gameObject.SetActive(false); }
        }

        private void HandleWaveStarted(int wave)
        {
            ShowBanner($"WAVE {wave}", WaveStartColor, waveStartBannerDuration);
        }

        private void HandleWaveCleared(int wave)
        {
            // 마지막 웨이브는 곧 승리 알림이 덮는다.
            if (wave >= director.TotalWaves) { return; }

            ShowBanner($"WAVE {wave} CLEAR\n<size=55%>[B] SHOP   [F] NEXT WAVE</size>", ClearColor, waveClearBannerDuration);
        }

        private void HandleVictory()
        {
            ShowBanner($"VICTORY\n<size=55%>ALL {director.TotalWaves} WAVES SURVIVED - {director.TotalKills} ZOMBIES</size>", VictoryColor, 0f);
        }

        private void HandlePlayerDied()
        {
            ShowBanner($"YOU DIED\n<size=55%>WAVE {director.CurrentWave} - {director.TotalKills} ZOMBIES</size>", DeathColor, 0f);
        }

        private void HandleHouseDestroyed()
        {
            ShowBanner($"HOUSE DESTROYED\n<size=55%>WAVE {director.CurrentWave} - {director.TotalKills} ZOMBIES</size>", DeathColor, 0f);
        }

        private void Refresh()
        {
            int total = director.TotalWaves;

            switch (director.CurrentPhase)
            {
                case WaveDirector.Phase.Preparing:
                case WaveDirector.Phase.Break:
                    statusLabel.text = $"WAVE {director.NextWave} / {total}\nGET READY";
                    promptLabel.text = BuildPrompt();
                    promptLabel.gameObject.SetActive(true);
                    break;

                case WaveDirector.Phase.Fighting:
                    statusLabel.text = $"WAVE {director.CurrentWave} / {total}\nZOMBIES {director.RemainingEnemies}";
                    promptLabel.gameObject.SetActive(false);
                    break;

                default:
                    promptLabel.gameObject.SetActive(false);
                    break;
            }
        }

        /// <summary>웨이브 사이 안내: 준비 상태·인원과 키.</summary>
        private string BuildPrompt()
        {
            string votes = $"({director.ReadyCount}/{director.RequiredReady})";

            if (director.CountdownSeconds > 0)
            {
                return $"WAVE {director.NextWave} STARTS IN {director.CountdownSeconds}   <size=70%>[F] CANCEL {votes}</size>";
            }

            string ready = director.IsLocalPlayerReady ? "WAITING FOR OTHERS" : "[F] START WAVE";
            return $"{ready} {votes}   <size=70%>[B] SHOP</size>";
        }

        /// <param name="duration">띄워 두는 시간 (초). 0이면 계속 띄워 둔다.</param>
        private void ShowBanner(string message, Color color, float duration)
        {
            bannerLabel.text = message;
            bannerLabel.color = color;
            bannerLabel.gameObject.SetActive(true);
            bannerRemaining = duration;
        }
    }
}
