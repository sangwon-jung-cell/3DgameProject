using System.Collections;
using Allike.Player;
using Allike.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>탈출하거나 죽으면 잠시 뒤 결과를 띄운다: 걸린 시간·가장 빠른 기록·잡은 좀비 + 다시 하기 / 타이틀.</summary>
    [DisallowMultipleComponent]
    public class ResultMenu : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const string HighlightColor = "#FFDB59";
        private static readonly Color EscapeColor = new Color(1f, 0.86f, 0.35f);
        private static readonly Color DeathColor = new Color(1f, 0.33f, 0.28f);

        [Tooltip("띄울 화면 (평소 꺼 둠)")]
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text detailLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button titleButton;

        [Tooltip("판이 끝나면 치울 조준점·조준경")]
        [SerializeField] private ScopeHud scopeHud;

        [Tooltip("탈출한 뒤 화면이 뜨기까지 (초)")]
        [Min(0f)]
        [SerializeField] private float escapeDelay = 0.6f;

        [Tooltip("죽은 뒤 화면이 뜨기까지 (초). 쓰러지는 것을 볼 시간")]
        [Min(0f)]
        [SerializeField] private float deathDelay = 1.6f;

        [Tooltip("화면이 서서히 뜨는 시간 (초)")]
        [Min(0.01f)]
        [SerializeField] private float fadeDuration = 0.5f;

        private EscapeDirector director;
        private PlayerFirstPersonView view;

        private void Awake()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            view = player != null ? player.GetComponent<PlayerFirstPersonView>() : null;
            director = FindAnyObjectByType<EscapeDirector>();
            if (panel == null || titleLabel == null || detailLabel == null || retryButton == null || titleButton == null || director == null)
            {
                Debug.LogError($"[{nameof(ResultMenu)}] {name}: 화면 요소 또는 EscapeDirector가 없어 결과를 띄울 수 없습니다.", this);
                enabled = false;
                return;
            }

            retryButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            titleButton.onClick.AddListener(() => SceneManager.LoadScene(StageOrder.TitleBuildIndex));
            panel.gameObject.SetActive(false);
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

        private void HandleEscaped()
        {
            bool isRecord = EscapeRecord.Submit(director.ElapsedTime);
            string best = isRecord ? $"<color={HighlightColor}>NEW BEST TIME</color>" : $"BEST  {EscapeRecord.Format(EscapeRecord.Best)}";
            StartCoroutine(Show("YOU ESCAPED", EscapeColor, best, escapeDelay));
        }

        private void HandlePlayerDied()
        {
            float left = director.DistanceToExit;
            StartCoroutine(Show("YOU DIED", DeathColor, $"THE EXIT WAS {Mathf.RoundToInt(left)}M AWAY", deathDelay));
        }

        private IEnumerator Show(string title, Color color, string extra, float delay)
        {
            if (scopeHud != null) { scopeHud.Hide(); }

            titleLabel.text = title;
            titleLabel.color = color;
            detailLabel.text = $"TIME  {EscapeRecord.Format(director.ElapsedTime)}\n{extra}\n{director.TotalKills} {(director.TotalKills == 1 ? "ZOMBIE" : "ZOMBIES")} KILLED";
            yield return new WaitForSeconds(delay);

            panel.gameObject.SetActive(true);
            if (view != null) { view.SetUiOpen(true); }

            for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
            {
                panel.alpha = t / fadeDuration;
                yield return null;
            }

            panel.alpha = 1f;
        }
    }
}
