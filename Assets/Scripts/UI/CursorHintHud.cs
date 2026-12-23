using Allike.Player;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 커서가 풀려 게임 조작이 멈춘 동안(에디터에서 Esc 등) 화면 가운데에 "CLICK TO PLAY"를 띄운다.
    /// PlayerFirstPersonView.OnCursorFreeChanged에만 반응한다. 안내 오브젝트(hint)만 켜고 끈다.
    /// </summary>
    [DisallowMultipleComponent]
    public class CursorHintHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("켜고 끌 안내 (어두운 배경 + CLICK TO PLAY 글자)")]
        [SerializeField] private GameObject hint;

        private PlayerFirstPersonView view;

        private void Awake()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            view = player != null ? player.GetComponent<PlayerFirstPersonView>() : null;

            if (hint == null || view == null)
            {
                Debug.LogError($"[{nameof(CursorHintHud)}] {name}: 안내 오브젝트 또는 PlayerFirstPersonView를 찾지 못했습니다.", this);
                enabled = false;
                return;
            }

            hint.SetActive(false);
        }

        private void OnEnable()
        {
            if (view != null) { view.OnCursorFreeChanged += HandleCursorFreeChanged; }
        }

        private void OnDisable()
        {
            if (view != null) { view.OnCursorFreeChanged -= HandleCursorFreeChanged; }
        }

        private void HandleCursorFreeChanged(bool free) => hint.SetActive(free);
    }
}
