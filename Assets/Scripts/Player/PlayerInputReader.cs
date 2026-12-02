using UnityEngine;
using UnityEngine.InputSystem;

namespace Allike.Player
{
    /// <summary>
    /// Input System에서 입력을 읽어 게임 로직이 쓰기 좋은 형태로 노출한다.
    /// 이동/스킬 로직이 InputAction을 직접 다루지 않도록 하는 것이 목적이다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerInputReader : MonoBehaviour
    {
        private const string PlayerMapName = "Player";
        private const string PointerPositionActionName = "PointerPosition";
        private const string MoveActionName = "Move";
        private const string MeleeAttackActionName = "MeleeAttack";
        private const string FireGunActionName = "FireGun";
        private const string ReloadActionName = "Reload";
        private const string LookActionName = "Look";
        private const string ToggleViewActionName = "ToggleView";
        private const string WalkActionName = "Walk";

        [Tooltip("Assets/Input/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction pointerPositionAction;
        private InputAction moveAction;
        private InputAction meleeAttackAction;
        private InputAction fireGunAction;
        private InputAction reloadAction;
        private InputAction lookAction;
        private InputAction toggleViewAction;
        private InputAction walkAction;

        /// <summary>입력을 읽을 준비가 됐는지. false면 에셋 연결이 빠진 것이다.</summary>
        public bool IsReady => playerMap != null;

        /// <summary>화면 좌표계의 포인터 위치 (픽셀).</summary>
        public Vector2 PointerPosition =>
            pointerPositionAction != null ? pointerPositionAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// 이동 입력 (WASD / 방향키 / 게임패드 왼쪽 스틱). x는 좌우, y는 앞뒤.
        /// 길이는 0~1이고 대각선으로 눌러도 1을 넘지 않는다.
        /// </summary>
        public Vector2 MoveInput =>
            moveAction != null ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>
        /// 근접 공격 키(스페이스)를 이번 프레임에 눌렀는지.
        /// 누르고 있는 동안 연타되지 않도록 '눌림 상태'가 아니라 '누른 순간'으로 노출한다.
        /// </summary>
        public bool WasMeleeAttackPressedThisFrame =>
            meleeAttackAction != null && meleeAttackAction.WasPressedThisFrame();

        /// <summary>사격 버튼(좌클릭)을 이번 프레임에 눌렀는지.</summary>
        public bool WasFireGunPressedThisFrame =>
            fireGunAction != null && fireGunAction.WasPressedThisFrame();

        /// <summary>사격 버튼(좌클릭)을 누르고 있는지. 자동 소총 연사에 쓴다.</summary>
        public bool IsFireGunHeld =>
            fireGunAction != null && fireGunAction.IsPressed();

        /// <summary>재장전 키(R)를 이번 프레임에 눌렀는지.</summary>
        public bool WasReloadPressedThisFrame =>
            reloadAction != null && reloadAction.WasPressedThisFrame();

        /// <summary>
        /// 이번 프레임의 마우스 이동량 (픽셀). 1인칭 시점에서 고개를 돌릴 때 쓴다.
        /// 템플릿의 Look 액션이라 패드 오른쪽 스틱도 묶여 있지만, 시험판은 마우스 기준으로만 맞춰 두었다.
        /// </summary>
        public Vector2 LookDelta =>
            lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>시점 전환 키(V)를 이번 프레임에 눌렀는지.</summary>
        public bool WasToggleViewPressedThisFrame =>
            toggleViewAction != null && toggleViewAction.WasPressedThisFrame();

        /// <summary>
        /// 걷기 키(왼쪽 Shift / 패드 왼쪽 스틱 누르기)를 누르고 있는지. 누르는 동안만 걷는다 (발로란트 기본값과 같은 hold 방식).
        /// 템플릿의 Sprint 액션도 같은 키지만 코드에서 읽지 않는다.
        /// </summary>
        public bool IsWalkHeld => walkAction != null && walkAction.IsPressed();

        private void Awake()
        {
            if (inputActions == null)
            {
                Debug.LogError($"[{nameof(PlayerInputReader)}] {name}: InputActionAsset이 연결되지 않아 입력을 읽을 수 없습니다.", this);
                return;
            }

            playerMap = inputActions.FindActionMap(PlayerMapName);
            if (playerMap == null)
            {
                Debug.LogError($"[{nameof(PlayerInputReader)}] '{PlayerMapName}' 액션 맵을 찾을 수 없습니다.", this);
                return;
            }

            pointerPositionAction = playerMap.FindAction(PointerPositionActionName);
            moveAction = playerMap.FindAction(MoveActionName);
            meleeAttackAction = playerMap.FindAction(MeleeAttackActionName);
            fireGunAction = playerMap.FindAction(FireGunActionName);
            reloadAction = playerMap.FindAction(ReloadActionName);

            // 1인칭 시험판용. 없어도 쿼터뷰는 그대로 동작하므로 필수 목록에 넣지 않고 경고만 한다.
            lookAction = playerMap.FindAction(LookActionName);
            toggleViewAction = playerMap.FindAction(ToggleViewActionName);

            // 없으면 항상 달리기만 한다. 이동 자체는 되므로 경고만 한다.
            walkAction = playerMap.FindAction(WalkActionName);
            if (walkAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{WalkActionName}' 액션이 없어 걷기를 쓸 수 없습니다.", this);
            }
            if (lookAction == null || toggleViewAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{LookActionName}' / '{ToggleViewActionName}' 액션이 없어 1인칭 전환을 쓸 수 없습니다.", this);
            }

            if (pointerPositionAction == null || moveAction == null
                || meleeAttackAction == null || fireGunAction == null || reloadAction == null)
            {
                Debug.LogError(
                    $"[{nameof(PlayerInputReader)}] '{PointerPositionActionName}' / '{MoveActionName}' / "
                    + $"'{MeleeAttackActionName}' / '{FireGunActionName}' / '{ReloadActionName}' 중 일부 액션을 찾을 수 없습니다.",
                    this);
            }
        }

        private void OnEnable() => playerMap?.Enable();

        private void OnDisable() => playerMap?.Disable();
    }
}
