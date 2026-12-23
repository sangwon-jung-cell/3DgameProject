using Allike.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 게임을 켜면 처음 나오는 타이틀 화면. START는 산 맵(산속 탈출)을 불러오고, QUIT는 게임을 끈다.
    /// 버튼 연결은 코드에서 한다 (인스펙터의 OnClick 목록은 비워 둔다).
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class TitleMenu : MonoBehaviour
    {
        private const float NormalTimeScale = 1f;

        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button settingsButton;

        [Tooltip("감도·소리 화면 (평소 꺼 둠). SETTINGS로 여닫는다")]
        [SerializeField] private GameObject settingsPanel;

        [Tooltip("가장 빠른 탈출 기록. 기록이 없으면 숨긴다")]
        [SerializeField] private TMP_Text bestLabel;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채(timeScale=0) 넘어와도 버튼 연출이 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;

            if (startButton == null || quitButton == null)
            {
                Debug.LogError($"[{nameof(TitleMenu)}] {name}: START/QUIT 버튼이 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            startButton.onClick.AddListener(StartGame);
            quitButton.onClick.AddListener(QuitGame);
            if (settingsButton != null && settingsPanel != null)
            {
                settingsPanel.SetActive(false);
                settingsButton.onClick.AddListener(() => settingsPanel.SetActive(!settingsPanel.activeSelf));
            }

            if (bestLabel != null)
            {
                bestLabel.gameObject.SetActive(EscapeRecord.HasBest);
                if (EscapeRecord.HasBest) { bestLabel.text = $"BEST ESCAPE  {EscapeRecord.Format(EscapeRecord.Best)}"; }
            }

        }

        private void Start()
        {
            // 처음부터 START를 골라 두면 Enter·패드 A로도 바로 시작할 수 있다.
            if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(startButton.gameObject); }
        }

        private void OnDestroy()
        {
            if (startButton != null) { startButton.onClick.RemoveListener(StartGame); }
            if (quitButton != null) { quitButton.onClick.RemoveListener(QuitGame); }
        }

        private void StartGame()
        {
            if (SceneManager.sceneCountInBuildSettings <= StageOrder.GameBuildIndex)
            {
                Debug.LogError($"[{nameof(TitleMenu)}] 빌드 설정에 게임(산) 씬이 없습니다 (buildIndex {StageOrder.GameBuildIndex}).", this);
                return;
            }

            // 두 번 눌러 씬을 두 번 불러오지 않게 막는다.
            startButton.interactable = false;
            quitButton.interactable = false;
            SceneManager.LoadScene(StageOrder.GameBuildIndex);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
