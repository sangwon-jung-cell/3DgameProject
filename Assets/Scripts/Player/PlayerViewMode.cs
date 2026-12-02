using System;
using Allike.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.Player
{
    public enum ViewMode
    {
        TopDown,
        FirstPerson,
    }

    /// <summary>
    /// [1인칭 시험판] 쿼터뷰 ↔ 1인칭 시점을 V키로 바꾼다.
    /// 이 컴포넌트는 '지금 어느 시점인가'만 정하고 알린다. 실제 반응은 구독자가 한다.
    /// - PlayerMover: 1인칭이면 마우스 이동량으로 몸을 돌린다
    /// - PlayerGunner: 1인칭이면 몸의 정면으로 쏜다
    /// - FirstPersonCameraFollow(카메라), CrosshairHud(UI): 카메라 위치·조준점 표시
    /// 여기서 직접 하는 일은 커서 잠금과, 1인칭에서 카메라를 가리는 내 몸 숨기기(그림자는 남김)뿐이다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerViewMode : MonoBehaviour
    {
        /// <summary>
        /// 스테이지를 넘어가거나 죽어서 씬이 다시 열려도 고른 시점을 유지한다.
        /// 저장은 하지 않으므로 게임을 새로 켜면 쿼터뷰로 시작한다.
        /// </summary>
        private static ViewMode lastSelected = ViewMode.TopDown;

        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("1인칭에서 숨길 몸 렌더러 (그림자만 남긴다). 비우면 이 오브젝트 자신의 Renderer. 자식 예광선은 넣지 않는다")]
        [SerializeField] private Renderer[] bodyRenderers;

        private Health health;

        /// <summary>
        /// 필드 초기값으로 잡아 둔다. 카메라·HUD가 이 컴포넌트의 Awake보다 먼저 읽어도 올바른 값이 나온다.
        /// </summary>
        private ViewMode current = lastSelected;

        public ViewMode Current => current;

        public bool IsFirstPerson => current == ViewMode.FirstPerson;

        /// <summary>시점이 바뀔 때 발행. 인자는 바뀐 뒤의 시점.</summary>
        public event Action<ViewMode> OnViewModeChanged;

        private void Awake()
        {
            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
            health = GetComponent<Health>();

            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponents<Renderer>();
            }
        }

        private void OnEnable()
        {
            ApplyLocalEffects();
        }

        private void OnDisable()
        {
            // 씬이 바뀌거나(타이틀 등) 꺼질 때 커서를 돌려준다. 몸도 다시 보이게 한다.
            SetCursorLocked(false);
            SetBodyVisible(true);
        }

        private void Update()
        {
            if (inputReader == null || !inputReader.WasToggleViewPressedThisFrame) { return; }
            if (health != null && !health.IsAlive) { return; }

            SetMode(IsFirstPerson ? ViewMode.TopDown : ViewMode.FirstPerson);
        }

        public void SetMode(ViewMode mode)
        {
            if (mode == current) { return; }

            current = mode;
            lastSelected = mode;
            ApplyLocalEffects();

            Debug.Log($"[{nameof(PlayerViewMode)}] 시점 전환 → {mode}", this);
            OnViewModeChanged?.Invoke(mode);
        }

        private void ApplyLocalEffects()
        {
            SetCursorLocked(IsFirstPerson);
            SetBodyVisible(!IsFirstPerson);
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
