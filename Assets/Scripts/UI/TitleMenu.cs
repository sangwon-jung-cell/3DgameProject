using Allike.Stage;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 게임을 켜면 처음 나오는 타이틀 화면. START는 1스테이지를 불러오고, SHOP은 상점(ShopMenu)을 열고, QUIT는 게임을 끈다.
    /// 상점이 열려 있는 동안엔 메인 메뉴(mainMenuRoot)를 숨긴다.
    /// 버튼 연결은 코드에서 한다 (인스펙터의 OnClick 목록은 비워 둔다).
    /// 문구는 영어로 둔다 — 현재 TMP 기본 폰트(LiberationSans)에 한글 글리프가 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public class TitleMenu : MonoBehaviour
    {
        private const float NormalTimeScale = 1f;

        [SerializeField] private Button startButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button quitButton;

        [Tooltip("상점이 열리면 숨길 메인 메뉴 묶음 (제목·버튼·조작 안내)")]
        [SerializeField] private GameObject mainMenuRoot;

        [SerializeField] private ShopMenu shopMenu;

        private void Awake()
        {
            // 이전 씬에서 시간이 멈춘 채(timeScale=0) 넘어와도 버튼 연출이 정상 속도로 흐르게 한다.
            Time.timeScale = NormalTimeScale;

            if (startButton == null || shopButton == null || quitButton == null || mainMenuRoot == null || shopMenu == null)
            {
                Debug.LogError($"[{nameof(TitleMenu)}] {name}: START/SHOP/QUIT 버튼·메인 메뉴·상점이 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            startButton.onClick.AddListener(StartGame);
            shopButton.onClick.AddListener(OpenShop);
            quitButton.onClick.AddListener(QuitGame);
            shopMenu.OnClosed += HandleShopClosed;

            mainMenuRoot.SetActive(true);
            shopMenu.gameObject.SetActive(false);
        }

        private void Start()
        {
            // 처음부터 START를 골라 두면 Enter·패드 A로도 바로 시작할 수 있다.
            if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(startButton.gameObject); }
        }

        private void OnDestroy()
        {
            if (startButton != null) { startButton.onClick.RemoveListener(StartGame); }
            if (shopButton != null) { shopButton.onClick.RemoveListener(OpenShop); }
            if (quitButton != null) { quitButton.onClick.RemoveListener(QuitGame); }
            if (shopMenu != null) { shopMenu.OnClosed -= HandleShopClosed; }
        }

        private void OpenShop()
        {
            mainMenuRoot.SetActive(false);
            shopMenu.Open();
        }

        private void HandleShopClosed()
        {
            mainMenuRoot.SetActive(true);

            // 돌아오면 SHOP을 골라 두어 키보드·패드로 이어서 움직일 수 있게 한다.
            if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(shopButton.gameObject); }
        }

        private void StartGame()
        {
            if (SceneManager.sceneCountInBuildSettings <= StageOrder.FirstStageBuildIndex)
            {
                Debug.LogError($"[{nameof(TitleMenu)}] 빌드 설정에 스테이지 씬이 없습니다 (buildIndex {StageOrder.FirstStageBuildIndex}).", this);
                return;
            }

            // 두 번 눌러 씬을 두 번 불러오지 않게 막는다.
            startButton.interactable = false;
            shopButton.interactable = false;
            quitButton.interactable = false;
            SceneManager.LoadScene(StageOrder.FirstStageBuildIndex);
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
