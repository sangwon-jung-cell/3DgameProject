using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.Player
{
    /// <summary>
    /// 1인칭 화면을 위한 플레이어 쪽 준비: 마우스 커서를 잠그고, 카메라를 가리는 내 몸을 숨긴다 (그림자는 남김).
    /// 시선·사격·카메라 위치는 PlayerMover·PlayerGunner·FirstPersonCameraFollow가 맡는다.
    /// (2026-12-03 쿼터뷰를 없애기 전에는 시점 전환을 맡던 PlayerViewMode였다. 프리팹 참조를 지키려고 같은 스크립트 파일을 이름만 바꿨다.)
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerFirstPersonView : MonoBehaviour
    {
        [Tooltip("숨길 몸 렌더러 (그림자만 남긴다). 비우면 이 오브젝트 자신의 Renderer. 자식 예광선·손에 든 총은 넣지 않는다")]
        [SerializeField] private Renderer[] bodyRenderers;

        private void Awake()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponents<Renderer>();
            }
        }

        private void OnEnable()
        {
            SetCursorLocked(true);
            SetBodyVisible(false);
        }

        private void OnDisable()
        {
            // 씬이 바뀌거나(타이틀 등) 꺼질 때 커서를 돌려준다. 몸도 다시 보이게 한다.
            SetCursorLocked(false);
            SetBodyVisible(true);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void SetBodyVisible(bool visible)
        {
            if (bodyRenderers == null) { return; }

            foreach (Renderer body in bodyRenderers)
            {
                if (body == null) { continue; }
                body.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            }
        }
    }
}
