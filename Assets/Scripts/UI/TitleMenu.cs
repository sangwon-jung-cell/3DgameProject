using Allike.Stage;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 게임을 켜면 처음 나오는 타이틀 화면. START는 숲 맵(웨이브 생존)을 불러오고, QUIT는 게임을 끈다.
    /// 웹(WebGL)에선 끌 수 없어서 QUIT를 숨긴다. 상점은 판 안(웨이브 사이)에만 있다 (2026-12-13 타이틀 상점 없앰).
    /// 버튼 연결은 코드에서 한다 (인스펙터의 OnClick 목록은 비워 둔다).
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class TitleMenu : MonoBehaviour
    {
        private const float NormalTimeScale = 1f;

        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;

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

#if UNITY_WEBGL && !UNITY_EDITOR
            // 브라우저 탭은 게임이 닫을 수 없다.
            quitButton.gameObject.SetActive(false);
#endif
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
                Debug.LogError($"[{nameof(TitleMenu)}] 빌드 설정에 게임(숲) 씬이 없습니다 (buildIndex {StageOrder.GameBuildIndex}).", this);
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
