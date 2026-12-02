using Allike.Player;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// [1인칭 시험판] 1인칭일 때만 화면 중앙에 조준점을 보여준다.
    /// 조준점 오브젝트를 켜고 끄기만 하므로, 이 컴포넌트는 조준점이 아니라 항상 켜져 있는 부모(UI 루트)에 둔다.
    /// </summary>
    [DisallowMultipleComponent]
    public class CrosshairHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("비워두면 Awake에서 Player 태그 오브젝트의 PlayerViewMode를 찾는다. 프리팹에는 씬 참조를 저장할 수 없어 보통 비워둔다")]
        [SerializeField] private PlayerViewMode viewMode;

        [Tooltip("켜고 끌 조준점")]
        [SerializeField] private GameObject crosshair;

        private void Awake()
        {
            if (viewMode == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
                if (player != null) { viewMode = player.GetComponent<PlayerViewMode>(); }
            }

            if (viewMode == null || crosshair == null)
            {
                if (crosshair != null) { crosshair.SetActive(false); }
                Debug.LogWarning($"[{nameof(CrosshairHud)}] {name}: PlayerViewMode 또는 조준점이 없어 조준점을 표시하지 않습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            viewMode.OnViewModeChanged += HandleViewModeChanged;
            HandleViewModeChanged(viewMode.Current);
        }

        private void OnDisable()
        {
            viewMode.OnViewModeChanged -= HandleViewModeChanged;
        }

        private void HandleViewModeChanged(ViewMode mode)
        {
            crosshair.SetActive(mode == ViewMode.FirstPerson);
        }
    }
}
