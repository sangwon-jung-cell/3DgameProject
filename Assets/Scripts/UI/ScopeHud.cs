using Allike.Player;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>저격총을 조준하면 조준경 그림을 씌우고 평소 조준점을 숨긴다.</summary>
    [DisallowMultipleComponent]
    public class ScopeHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("조준경 그림 전체 (평소 꺼 둠)")]
        [SerializeField] private GameObject scope;

        [Tooltip("평소 조준점")]
        [SerializeField] private GameObject crosshair;

        private PlayerGunner gunner;

        private void Awake()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            gunner = player != null ? player.GetComponent<PlayerGunner>() : null;
            if (gunner == null || scope == null || crosshair == null)
            {
                Debug.LogError($"[{nameof(ScopeHud)}] {name}: PlayerGunner·조준경·조준점 중 빠진 게 있습니다.", this);
                enabled = false;
                return;
            }

            HandleZoomChanged(false);
        }

        private void OnEnable()
        {
            if (gunner != null) { gunner.OnZoomChanged += HandleZoomChanged; }
        }

        private void OnDisable()
        {
            if (gunner != null) { gunner.OnZoomChanged -= HandleZoomChanged; }
        }

        /// <summary>판이 끝나면 조준경도 조준점도 치운다. 다시 나타나지 않는다.</summary>
        public void Hide()
        {
            enabled = false;
            if (scope != null) { scope.SetActive(false); }
            if (crosshair != null) { crosshair.SetActive(false); }
        }

        private void HandleZoomChanged(bool zoomed)
        {
            scope.SetActive(zoomed);
            crosshair.SetActive(!zoomed);
        }
    }
}
