using Allike.Stage;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 스테이지 정보(좌상단)와 클리어·사망 같은 큰 알림(화면 중앙)을 보여준다.
    /// StageDirector의 이벤트에만 반응한다.
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class StageHud : MonoBehaviour
    {
        private static readonly Color ClearColor = new Color(0.55f, 0.95f, 0.55f);
        private static readonly Color DeathColor = new Color(1f, 0.38f, 0.33f);
        private static readonly Color GameClearColor = new Color(1f, 0.86f, 0.35f);

        [SerializeField] private StageDirector director;

        [Tooltip("좌상단: 스테이지 번호와 남은 적 수")]
        [SerializeField] private TMP_Text statusLabel;

        [Tooltip("화면 중앙: 클리어·사망 알림. 평소에는 숨긴다")]
        [SerializeField] private TMP_Text bannerLabel;

        private void Awake()
        {
            if (director == null) { director = FindFirstObjectByType<StageDirector>(); }

            if (director == null || statusLabel == null || bannerLabel == null)
            {
                Debug.LogError($"[{nameof(StageHud)}] {name}: StageDirector 또는 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            bannerLabel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            director.OnRemainingEnemiesChanged += HandleRemainingChanged;
            director.OnStageCleared += HandleStageCleared;
            director.OnGameCleared += HandleGameCleared;
            director.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            director.OnRemainingEnemiesChanged -= HandleRemainingChanged;
            director.OnStageCleared -= HandleStageCleared;
            director.OnGameCleared -= HandleGameCleared;
            director.OnPlayerDied -= HandlePlayerDied;
        }

        /// <summary>Awake 순서가 보장되지 않으므로 초기 표시는 Start에서 맞춘다.</summary>
        private void Start()
        {
            RefreshStatus();
        }

        private void HandleRemainingChanged(int remaining) => RefreshStatus();

        private void HandleStageCleared() => ShowBanner($"STAGE {director.StageNumber} CLEAR", ClearColor);

        private void HandleGameCleared() => ShowBanner("GAME CLEAR", GameClearColor);

        private void HandlePlayerDied() => ShowBanner("YOU DIED", DeathColor);

        private void RefreshStatus()
        {
            string stage = director.StageNumber > 0
                ? $"STAGE {director.StageNumber} / {director.TotalStages}"
                : "STAGE ?";
            statusLabel.text = $"{stage}\nENEMIES {director.RemainingEnemies}";
        }

        private void ShowBanner(string message, Color color)
        {
            bannerLabel.text = message;
            bannerLabel.color = color;
            bannerLabel.gameObject.SetActive(true);
        }
    }
}
