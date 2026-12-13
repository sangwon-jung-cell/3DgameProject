using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Allike.Player
{
    /// <summary>
    /// Input System에서 입력을 읽어 게임 로직이 쓰기 좋은 형태로 노출한다.
    /// 이동/스킬 로직이 InputAction을 직접 다루지 않도록 하는 것이 목적이다.
    /// 상점이 열려 있거나 커서가 풀려 있으면(웹에서 Esc) 누군가 AddBlock으로 막는다 → 그동안 이동·시선·사격·설치 입력은 0/false.
    /// 상점(B)·준비(F) 키는 막혀 있어도 읽힌다 (상점을 닫고 웨이브를 시작해야 하니까).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerInputReader : MonoBehaviour
    {
        private const string PlayerMapName = "Player";
        private const string MoveActionName = "Move";
        private const string MeleeAttackActionName = "MeleeAttack";
        private const string JumpActionName = "Jump";
        private const string FireGunActionName = "FireGun";
        private const string ReloadActionName = "Reload";
        private const string LookActionName = "Look";
        private const string WalkActionName = "Walk";
        private const string SelectPrimaryActionName = "SelectPrimary";
        private const string SelectSecondaryActionName = "SelectSecondary";
        private const string AimActionName = "Aim";
        private const string ReadyActionName = "Ready";
        private const string ShopActionName = "Shop";
        private const string PlaceMineActionName = "PlaceMine";
        private const string PlaceTurretActionName = "PlaceTurret";

        [Tooltip("Assets/Input/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction meleeAttackAction;
        private InputAction jumpAction;
        private InputAction fireGunAction;
        private InputAction reloadAction;
        private InputAction lookAction;
        private InputAction walkAction;
        private InputAction selectPrimaryAction;
        private InputAction selectSecondaryAction;
        private InputAction aimAction;
        private InputAction readyAction;
        private InputAction shopAction;
        private InputAction placeMineAction;
        private InputAction placeTurretAction;

        /// <summary>게임 조작을 막고 있는 쪽들 (상점 화면, 풀린 커서 등). 하나라도 있으면 막힌다.</summary>
        private readonly HashSet<object> blockers = new HashSet<object>();

        /// <summary>이동·시선·사격·설치 입력이 막혀 있는지.</summary>
        public bool IsGameplayBlocked => blockers.Count > 0;

        /// <summary>owner가 게임 조작을 막는다. 같은 owner가 RemoveBlock할 때까지.</summary>
        public void AddBlock(object owner)
        {
            if (owner != null) { blockers.Add(owner); }
        }

        /// <summary>owner가 걸어 둔 막기를 푼다.</summary>
        public void RemoveBlock(object owner)
        {
            if (owner != null) { blockers.Remove(owner); }
        }

        private bool Pressed(InputAction action) => !IsGameplayBlocked && action != null && action.WasPressedThisFrame();
        private bool Held(InputAction action) => !IsGameplayBlocked && action != null && action.IsPressed();

        /// <summary>입력을 읽을 준비가 됐는지. false면 에셋 연결이 빠진 것이다.</summary>
        public bool IsReady => playerMap != null;

        /// <summary>
        /// 이동 입력 (WASD / 방향키 / 게임패드 왼쪽 스틱). x는 좌우, y는 앞뒤.
        /// 길이는 0~1이고 대각선으로 눌러도 1을 넘지 않는다.
        /// </summary>
        public Vector2 MoveInput =>
            moveAction != null && !IsGameplayBlocked ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>
        /// 근접 공격 키(V)를 이번 프레임에 눌렀는지.
        /// 누르고 있는 동안 연타되지 않도록 '눌림 상태'가 아니라 '누른 순간'으로 노출한다.
        /// </summary>
        public bool WasMeleeAttackPressedThisFrame => Pressed(meleeAttackAction);

        /// <summary>
        /// 점프 키(스페이스 / 패드 A)를 이번 프레임에 눌렀는지. 템플릿에 있던 Jump 액션을 그대로 쓴다.
        /// 누르고 있어도 한 번만 뛴다 (착지할 때마다 다시 눌러야 한다).
        /// </summary>
        public bool WasJumpPressedThisFrame => Pressed(jumpAction);

        /// <summary>사격 버튼(좌클릭)을 이번 프레임에 눌렀는지.</summary>
        public bool WasFireGunPressedThisFrame => Pressed(fireGunAction);

        /// <summary>사격 버튼(좌클릭)을 누르고 있는지. 자동 소총 연사에 쓴다.</summary>
        public bool IsFireGunHeld => Held(fireGunAction);

        /// <summary>재장전 키(R)를 이번 프레임에 눌렀는지.</summary>
        public bool WasReloadPressedThisFrame => Pressed(reloadAction);

        /// <summary>
        /// 이번 프레임의 마우스 이동량 (픽셀). 몸과 고개를 돌릴 때 쓴다.
        /// 템플릿의 Look 액션이라 패드 오른쪽 스틱도 묶여 있지만, 감도는 마우스 기준으로만 맞춰 두었다.
        /// </summary>
        public Vector2 LookDelta =>
            lookAction != null && !IsGameplayBlocked ? lookAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// 걷기 키(왼쪽 Shift / 패드 왼쪽 스틱 누르기)를 누르고 있는지. 누르는 동안만 걷는다 (발로란트 기본값과 같은 hold 방식).
        /// 템플릿의 Sprint 액션도 같은 키지만 코드에서 읽지 않는다.
        /// </summary>
        public bool IsWalkHeld => Held(walkAction);

        /// <summary>1번 칸(주무기) 키를 이번 프레임에 눌렀는지.</summary>
        public bool WasSelectPrimaryPressedThisFrame => Pressed(selectPrimaryAction);

        /// <summary>2번 칸(권총) 키를 이번 프레임에 눌렀는지.</summary>
        public bool WasSelectSecondaryPressedThisFrame => Pressed(selectSecondaryAction);

        /// <summary>조준 버튼(우클릭)을 이번 프레임에 눌렀는지. 누를 때마다 조준경이 있는 총(저격총)의 확대를 켜고 끈다.</summary>
        public bool WasAimPressedThisFrame => Pressed(aimAction);

        /// <summary>지뢰 설치 키(G)를 이번 프레임에 눌렀는지.</summary>
        public bool WasPlaceMinePressedThisFrame => Pressed(placeMineAction);

        /// <summary>포탑 설치 키(T)를 이번 프레임에 눌렀는지.</summary>
        public bool WasPlaceTurretPressedThisFrame => Pressed(placeTurretAction);

        /// <summary>웨이브 준비 키(F)를 이번 프레임에 눌렀는지. 게임 조작이 막혀 있어도(상점 화면) 읽힌다.</summary>
        public bool WasReadyPressedThisFrame => readyAction != null && readyAction.WasPressedThisFrame();

        /// <summary>상점 열기/닫기 키(B)를 이번 프레임에 눌렀는지. 게임 조작이 막혀 있어도 읽힌다.</summary>
        public bool WasShopPressedThisFrame => shopAction != null && shopAction.WasPressedThisFrame();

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

            moveAction = playerMap.FindAction(MoveActionName);
            meleeAttackAction = playerMap.FindAction(MeleeAttackActionName);
            fireGunAction = playerMap.FindAction(FireGunActionName);
            reloadAction = playerMap.FindAction(ReloadActionName);
            lookAction = playerMap.FindAction(LookActionName);

            // 없으면 무기를 바꿀 수 없지만 지금 든 총으로는 싸울 수 있으므로 경고만 한다.
            selectPrimaryAction = playerMap.FindAction(SelectPrimaryActionName);
            selectSecondaryAction = playerMap.FindAction(SelectSecondaryActionName);
            if (selectPrimaryAction == null || selectSecondaryAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{SelectPrimaryActionName}' / '{SelectSecondaryActionName}' 액션이 없어 무기를 바꿀 수 없습니다.", this);
            }

            // 웨이브 사이 조작(준비·상점)과 설치·조준. 없으면 그 기능만 못 쓴다.
            aimAction = playerMap.FindAction(AimActionName);
            readyAction = playerMap.FindAction(ReadyActionName);
            shopAction = playerMap.FindAction(ShopActionName);
            placeMineAction = playerMap.FindAction(PlaceMineActionName);
            placeTurretAction = playerMap.FindAction(PlaceTurretActionName);
            if (aimAction == null || readyAction == null || shopAction == null || placeMineAction == null || placeTurretAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{AimActionName}' / '{ReadyActionName}' / '{ShopActionName}' / '{PlaceMineActionName}' / '{PlaceTurretActionName}' 중 없는 액션이 있습니다.", this);
            }

            // 없으면 뛸 수 없지만 이동·사격은 되므로 경고만 한다.
            jumpAction = playerMap.FindAction(JumpActionName);
            if (jumpAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{JumpActionName}' 액션이 없어 점프를 쓸 수 없습니다.", this);
            }

            // 없으면 항상 달리기만 한다. 이동 자체는 되므로 경고만 한다.
            walkAction = playerMap.FindAction(WalkActionName);
            if (walkAction == null)
            {
                Debug.LogWarning($"[{nameof(PlayerInputReader)}] '{WalkActionName}' 액션이 없어 걷기를 쓸 수 없습니다.", this);
            }

            if (lookAction == null || moveAction == null
                || meleeAttackAction == null || fireGunAction == null || reloadAction == null)
            {
                Debug.LogError(
                    $"[{nameof(PlayerInputReader)}] '{LookActionName}' / '{MoveActionName}' / "
                    + $"'{MeleeAttackActionName}' / '{FireGunActionName}' / '{ReloadActionName}' 중 일부 액션을 찾을 수 없습니다.",
                    this);
            }
        }

        private void OnEnable() => playerMap?.Enable();

        private void OnDisable() => playerMap?.Disable();
    }
}
