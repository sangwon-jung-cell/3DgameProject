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
        private const string MoveCommandActionName = "MoveCommand";
        private const string MeleeAttackActionName = "MeleeAttack";
        private const string FireGunActionName = "FireGun";
        private const string ReloadActionName = "Reload";

        [Tooltip("Assets/Input/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction pointerPositionAction;
        private InputAction moveCommandAction;
        private InputAction meleeAttackAction;
        private InputAction fireGunAction;
        private InputAction reloadAction;

        /// <summary>입력을 읽을 준비가 됐는지. false면 에셋 연결이 빠진 것이다.</summary>
        public bool IsReady => playerMap != null;

        /// <summary>화면 좌표계의 포인터 위치 (픽셀).</summary>
        public Vector2 PointerPosition =>
            pointerPositionAction != null ? pointerPositionAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// 이동 명령 버튼(좌클릭)을 누르고 있는지.
        /// 디아블로처럼 누르고 있는 동안 목적지가 계속 갱신되도록 '눌림 상태'로 노출한다.
        /// </summary>
        public bool IsMoveCommandHeld => moveCommandAction != null && moveCommandAction.IsPressed();

        /// <summary>
        /// 근접 공격 키(Q)를 이번 프레임에 눌렀는지.
        /// 누르고 있는 동안 연타되지 않도록 '눌림 상태'가 아니라 '누른 순간'으로 노출한다.
        /// </summary>
        public bool WasMeleeAttackPressedThisFrame =>
            meleeAttackAction != null && meleeAttackAction.WasPressedThisFrame();

        /// <summary>사격 버튼(우클릭)을 이번 프레임에 눌렀는지.</summary>
        public bool WasFireGunPressedThisFrame =>
            fireGunAction != null && fireGunAction.WasPressedThisFrame();

        /// <summary>재장전 키(R)를 이번 프레임에 눌렀는지.</summary>
        public bool WasReloadPressedThisFrame =>
            reloadAction != null && reloadAction.WasPressedThisFrame();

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
            moveCommandAction = playerMap.FindAction(MoveCommandActionName);
            meleeAttackAction = playerMap.FindAction(MeleeAttackActionName);
            fireGunAction = playerMap.FindAction(FireGunActionName);
            reloadAction = playerMap.FindAction(ReloadActionName);

            if (pointerPositionAction == null || moveCommandAction == null
                || meleeAttackAction == null || fireGunAction == null || reloadAction == null)
            {
                Debug.LogError(
                    $"[{nameof(PlayerInputReader)}] '{PointerPositionActionName}' / '{MoveCommandActionName}' / "
                    + $"'{MeleeAttackActionName}' / '{FireGunActionName}' / '{ReloadActionName}' 중 일부 액션을 찾을 수 없습니다.",
                    this);
            }
        }

        private void OnEnable() => playerMap?.Enable();

        private void OnDisable() => playerMap?.Disable();
    }
}
