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

        [Tooltip("Assets/Input/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction pointerPositionAction;
        private InputAction moveAction;
        private InputAction meleeAttackAction;
        private InputAction fireGunAction;
        private InputAction reloadAction;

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
            moveAction = playerMap.FindAction(MoveActionName);
            meleeAttackAction = playerMap.FindAction(MeleeAttackActionName);
            fireGunAction = playerMap.FindAction(FireGunActionName);
            reloadAction = playerMap.FindAction(ReloadActionName);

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
