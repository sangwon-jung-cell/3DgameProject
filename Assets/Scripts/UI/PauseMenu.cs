using Allike.Player;
using Allike.Stage;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// Esc로 여닫는 일시정지: 계속 / 다시 시작 / 타이틀 + 감도·소리. 열려 있는 동안 시간과 소리가 멈춘다.
    /// 판이 끝난 뒤(결과 화면)에는 열리지 않는다. 앱에서 다른 창으로 넘어가면 저절로 열린다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseMenu : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float PausedTimeScale = 0f;
        private const float NormalTimeScale = 1f;

        [Tooltip("여닫을 화면 (평소 꺼 둠)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button titleButton;

        private EscapeDirector director;
        private PlayerInputReader input;
        private PlayerFirstPersonView view;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            input = player != null ? player.GetComponent<PlayerInputReader>() : null;
            view = player != null ? player.GetComponent<PlayerFirstPersonView>() : null;
            director = FindAnyObjectByType<EscapeDirector>();
            if (panel == null || resumeButton == null || restartButton == null || titleButton == null || input == null || view == null)
            {
                Debug.LogError($"[{nameof(PauseMenu)}] {name}: 화면·버튼·플레이어 중 빠진 게 있어 일시정지를 쓸 수 없습니다.", this);
                enabled = false;
                return;
            }

            resumeButton.onClick.AddListener(() => SetOpen(false));
            restartButton.onClick.AddListener(() => Load(SceneManager.GetActiveScene().buildIndex));
            titleButton.onClick.AddListener(() => Load(StageOrder.TitleBuildIndex));
            panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (IsOpen) { ReleaseTime(); }
        }

        private void Update()
        {
            if (input.WasPausePressedThisFrame) { SetOpen(!IsOpen); }
        }

#if !UNITY_EDITOR
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && isActiveAndEnabled) { SetOpen(true); }
        }
#endif

        public void SetOpen(bool open)
        {
            if (open == IsOpen) { return; }
            if (open && director != null && director.CurrentPhase != EscapeDirector.Phase.Playing) { return; }

            IsOpen = open;
            panel.SetActive(open);
            view.SetUiOpen(open);
            Time.timeScale = open ? PausedTimeScale : NormalTimeScale;
            AudioListener.pause = open;
        }

        private void Load(int buildIndex)
        {
            ReleaseTime();
            SceneManager.LoadScene(buildIndex);
        }

        private static void ReleaseTime()
        {
            Time.timeScale = NormalTimeScale;
            AudioListener.pause = false;
        }
    }
}
