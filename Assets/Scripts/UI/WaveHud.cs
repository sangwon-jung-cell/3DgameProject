using Allike.Stage;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 웨이브 정보(좌상단)와 웨이브 시작·클리어·승리·사망 알림(화면 중앙)을 보여준다.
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

        [Tooltip("좌상단: 웨이브 번호와 남은 적 수 (쉬는 동안엔 다음 웨이브까지 남은 초)")]
        [SerializeField] private TMP_Text statusLabel;

        [Tooltip("화면 중앙: 웨이브 시작·클리어·승리·사망 알림. 평소에는 숨긴다")]
        [SerializeField] private TMP_Text bannerLabel;

        [Tooltip("웨이브 시작 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float waveStartBannerDuration = 1.5f;

        [Tooltip("웨이브 클리어 알림을 띄워 두는 시간 (초)")]
        [Min(0.1f)]
        [SerializeField] private float waveClearBannerDuration = 2.5f;

        /// <summary>잠깐 띄운 알림이 사라지기까지 남은 시간. 0 이하면 계속 띄워 둔다 (승리·사망).</summary>
        private float bannerRemaining;

        private void Awake()
        {
            if (director == null) { director = FindAnyObjectByType<WaveDirector>(); }

            if (director == null || statusLabel == null || bannerLabel == null)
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

            director.OnWaveStarted += HandleWaveStarted;
            director.OnRemainingEnemiesChanged += HandleRemainingChanged;
            director.OnCountdownChanged += HandleCountdownChanged;
            director.OnWaveCleared += HandleWaveCleared;
            director.OnVictory += HandleVictory;
            director.OnPlayerDied += HandlePlayerDied;
            director.OnHouseDestroyed += HandleHouseDestroyed;
        }

        private void OnDisable()
        {
            if (director == null) { return; }

            director.OnWaveStarted -= HandleWaveStarted;
            director.OnRemainingEnemiesChanged -= HandleRemainingChanged;
            director.OnCountdownChanged -= HandleCountdownChanged;
            director.OnWaveCleared -= HandleWaveCleared;
            director.OnVictory -= HandleVictory;
            director.OnPlayerDied -= HandlePlayerDied;
            director.OnHouseDestroyed -= HandleHouseDestroyed;
        }

        /// <summary>Awake 순서가 보장되지 않으므로 초기 표시는 Start에서 맞춘다.</summary>
        private void Start()
        {
            RefreshStatus();
        }

        private void Update()
        {
            if (bannerRemaining <= 0f) { return; }

            bannerRemaining -= Time.deltaTime;
            if (bannerRemaining <= 0f) { bannerLabel.gameObject.SetActive(false); }
        }

        private void HandleWaveStarted(int wave)
        {
            RefreshStatus();
            ShowBanner($"WAVE {wave}", WaveStartColor, waveStartBannerDuration);
        }

        private void HandleRemainingChanged(int remaining) => RefreshStatus();

        private void HandleCountdownChanged(int seconds) => RefreshStatus();

        private void HandleWaveCleared(int wave)
        {
            RefreshStatus();

            // 마지막 웨이브는 곧 승리 알림이 덮는다.
            if (wave >= director.TotalWaves) { return; }

            ShowBanner($"WAVE {wave} CLEAR\n<size=55%>AMMO REFILLED</size>", ClearColor, waveClearBannerDuration);
        }

        private void HandleVictory(int coinsSaved)
        {
            ShowBanner($"VICTORY\n<size=55%>+{coinsSaved} COINS SAVED</size>", VictoryColor, 0f);
        }

        private void HandlePlayerDied(int coinsLost)
        {
            ShowBanner($"YOU DIED\n<size=55%>WAVE {director.CurrentWave} - {coinsLost} COINS LOST</size>", DeathColor, 0f);
        }

        private void HandleHouseDestroyed(int coinsLost)
        {
            ShowBanner($"HOUSE DESTROYED\n<size=55%>WAVE {director.CurrentWave} - {coinsLost} COINS LOST</size>", DeathColor, 0f);
        }

        private void RefreshStatus()
        {
            int total = director.TotalWaves;

            switch (director.CurrentPhase)
            {
                case WaveDirector.Phase.Starting:
                case WaveDirector.Phase.Break:
                    // 쉬는 동안엔 다음 웨이브 번호와 남은 초.
                    statusLabel.text = $"WAVE {director.CurrentWave + 1} / {total}\nSTARTS IN {director.CountdownSeconds}";
                    break;

                default:
                    statusLabel.text = $"WAVE {Mathf.Max(1, director.CurrentWave)} / {total}\nENEMIES {director.RemainingEnemies}";
                    break;
            }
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
