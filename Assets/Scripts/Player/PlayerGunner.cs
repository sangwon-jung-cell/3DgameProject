using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 두 칸(1 주무기 / 2 권총)의 총을 들고, 눈에서 시선 방향(고개 위아래·반동 포함 = 화면 중앙)으로 히트스캔 사격을 한다.
    /// - 판 시작엔 시작 권총(GunCatalog.StartingSecondary)만 든다. 1번 칸(주무기)은 새 총을 얻으면 채워진다 (EquipPrimary)
    /// - 탄은 저절로 채워지지 않는다. 예비 탄을 얻어야 한다 (AddReserveAmmo)
    /// - 숫자키 1·2로 바꿔 든다. 칸마다 탄약을 따로 기억하고, 꺼내는 동안(GunData.EquipDuration)은 쏘거나 재장전할 수 없다.
    ///   바꾸면 하던 재장전은 취소되고 연사 퍼짐은 처음으로 돌아간다
    /// - 자동 소총(GunData.IsAutomatic)이면 누르고 있는 동안 연사하고, 연속으로 쏠수록 퍼짐이 커진다 (연사 퍼짐)
    /// - 산탄총은 한 발에 탄알 여러 개(GunData.PelletsPerShot), 저격총은 우클릭으로 조준(확대)한다
    /// - 재장전은 탄창째 채우거나, 한 발씩 넣는 총(GunData.LoadsOneByOne)이면 빈 만큼만 되풀이해 넣는다.
    ///   한 발씩 넣는 총은 넣는 도중에 방아쇠를 당기면 멈추고 바로 쏜다 (넣은 탄은 남는다)
    /// 벽·장애물에는 막힌다. 예광선은 손에 든 총 모델의 총구(WeaponHolder.Muzzle)에서 그린다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerGunner : MonoBehaviour
    {
        /// <summary>
        /// 마지막 발 뒤 '발사 간격 × 이 배수'가 지나야 연사 퍼짐이 회복되기 시작한다.
        /// 연사 중에는 발 사이 간격이 정확히 발사 간격이라, 이 여유가 없으면 쏘는 도중에도 회복돼 퍼짐이 쌓이지 않는다.
        /// </summary>
        private const float SprayRecoveryGraceRatio = 1.5f;

        /// <summary>
        /// '반동 바로 회복' 총은 쏜 뒤 '반동 부드러움 시간 × 이 배수'가 지나면 반동이 내려오기 시작한다.
        /// 부드러움 시간의 두 배면 반동이 약 90% 실린 때라, 다 올라간 뒤 바로 내려온다.
        /// </summary>
        private const float RecoilSettleRatio = 2f;

        /// <summary>씬 뷰에서 조준·퍼짐 선을 그리는 길이 (m). 사거리 제한이 없어 보여주기용 길이만 정해 둔다.</summary>
        private const float GizmoRayLength = 20f;

        private static readonly WeaponSlot[] AllSlots = { WeaponSlot.Primary, WeaponSlot.Secondary };

        /// <summary>한 칸에 든 총과 그 총의 남은 탄. 바꿔 들어도 탄은 칸마다 남는다.</summary>
        private sealed class SlotState
        {
            public GunData Gun;
            public int Magazine;
            public int Reserve;
        }

        [Tooltip("플레이어용 총 목록. 시작 권총(Starting Secondary)을 여기서 읽는다")]
        [SerializeField] private GunCatalog catalog;

        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private HitscanTracer tracer;

        [Tooltip("비워두면 같은 오브젝트의 WeaponHolder. 지금 든 총 모델의 총구에서 예광선을 그린다 (판정은 눈에서)")]
        [SerializeField] private WeaponHolder weaponHolder;

        private Health health;

        /// <summary>눈 위치·시선과 이동 속도(탄 퍼짐)를 읽는다. 반동과 총 무게(이동 배율)도 여기에 준다.</summary>
        private PlayerMover mover;

        private readonly SlotState[] slots = new SlotState[AllSlots.Length];
        private WeaponSlot currentSlot = WeaponSlot.Secondary;

        private float cooldownRemaining;
        private bool isReloading;

        /// <summary>재장전 진행도 (0~1). 한 발씩 넣는 총은 한 발 넣을 때마다 넣는 구간의 처음으로 되돌아간다.</summary>
        private float reloadProgress;

        /// <summary>이번 재장전에서 한 발씩 넣은 수.</summary>
        private int roundsInserted;
        private float equipRemaining;

        /// <summary>이번에 방아쇠를 당긴 동안 이미 딸깍했는지. 놓으면 풀린다.</summary>
        private bool dryFireLatched;

        private bool isZoomed;

        /// <summary>우클릭으로 조준을 켜 둔 상태인지. 재장전·꺼내기·조작 막힘·사망 때 꺼진다.</summary>
        private bool zoomToggledOn;

        /// <summary>이번 연사에서 쏜 발수. 쉬는 동안 줄어든다 (소수면 부분 회복 중).</summary>
        private float shotsInSpray;
        private float timeSinceLastShot = float.MaxValue;

        private SlotState Current => slots[(int)currentSlot];

        /// <summary>지금 든 총. 총이 하나도 없으면 null.</summary>
        public GunData CurrentGun => Current?.Gun;

        public WeaponSlot CurrentSlot => currentSlot;

        /// <summary>그 칸에 든 총. 비어 있으면 null.</summary>
        public GunData GetGun(WeaponSlot slot) => slots[(int)slot]?.Gun;

        /// <summary>남은 발사 대기시간 (초).</summary>
        public float CooldownRemaining => Mathf.Max(0f, cooldownRemaining);

        /// <summary>지금 쏘면 연사로 더해지는 퍼짐 (도).</summary>
        public float CurrentSprayExtraAngle => CurrentGun != null ? CurrentGun.GetSprayExtraAngle(shotsInSpray) : 0f;

        /// <summary>지금 든 총의 탄창에 남은 탄 수.</summary>
        public int AmmoInMagazine => Current != null ? Current.Magazine : 0;

        /// <summary>지금 든 총의 탄창 밖 예비 탄 수.</summary>
        public int ReserveAmmo => Current != null ? Current.Reserve : 0;

        /// <summary>지금 든 총의 탄창 최대치. UI가 GunData를 직접 참조하지 않도록 여기서 알려준다.</summary>
        public int MagazineSize => CurrentGun != null ? CurrentGun.MagazineSize : 0;

        public bool IsReloading => isReloading;

        /// <summary>
        /// 재장전이 얼마나 진행됐는지 (0 = 막 시작, 1 = 끝). 재장전 중이 아니면 0. 1인칭 재장전 모션과 소리가 같은 자로 쓴다.
        /// 한 발씩 넣는 총은 넣을 탄이 남아 있는 동안 넣는 구간(GunData.RoundInsertStart~End)을 오간다.
        /// </summary>
        public float ReloadProgress => isReloading ? reloadProgress : 0f;

        /// <summary>이번 재장전에서 이미 한 발 이상 넣었는지 (한 발씩 넣는 총만). 앞 발의 '툭' 충격이 다음 발로 이어지게 할 때 쓴다.</summary>
        public bool HasInsertedRound => isReloading && roundsInserted > 0;

        /// <summary>총을 꺼내는 중이라 아직 쏠 수 없다.</summary>
        public bool IsEquipping => equipRemaining > 0f;

        /// <summary>마지막 발 뒤 다음 발까지 얼마나 지났는지 (0~1). 펌프·노리쇠 모션이 읽는다.</summary>
        public float ShotCycleProgress => CurrentGun == null || CurrentGun.Cooldown <= 0f ? 1f : Mathf.Clamp01(timeSinceLastShot / CurrentGun.Cooldown);

        /// <summary>지금 든 총이 발사도 재장전도 불가능한 완전 탄약 고갈 상태.</summary>
        public bool IsOutOfAmmo => AmmoInMagazine <= 0 && ReserveAmmo <= 0;

        public bool IsReady => cooldownRemaining <= 0f && !IsReloading && !IsEquipping && AmmoInMagazine > 0;

        /// <summary>조준경으로 확대 중인지 (저격총 + 우클릭, 재장전·꺼내기 중엔 풀림).</summary>
        public bool IsZoomed => isZoomed;

        /// <summary>그 칸 총의 탄창에 남은 탄. 비어 있는 칸이면 0.</summary>
        public int GetMagazine(WeaponSlot slot) => slots[(int)slot] != null ? slots[(int)slot].Magazine : 0;

        /// <summary>그 칸 총의 예비 탄. 비어 있는 칸이면 0.</summary>
        public int GetReserve(WeaponSlot slot) => slots[(int)slot] != null ? slots[(int)slot].Reserve : 0;

        /// <summary>그 칸 총의 예비 탄이 최대치라 더 살 수 없는지. 빈 칸이면 true.</summary>
        public bool IsReserveFull(WeaponSlot slot)
        {
            SlotState state = slots[(int)slot];
            return state == null || state.Reserve >= state.Gun.MaxReserveAmmo;
        }

        /// <summary>조준 상태가 바뀌었다. 인자 = 지금 조준 중인지. 카메라 확대·총 모델 숨기기가 구독한다.</summary>
        public event Action<bool> OnZoomChanged;

        /// <summary>탄약 수나 재장전 상태가 바뀔 때마다 발행 (바꿔 들 때도). UI가 매 프레임 폴링하지 않도록 한다.</summary>
        public event Action OnAmmoChanged;

        /// <summary>한 발 쏠 때마다 발행. 손에 든 총이 튀는 모션(WeaponHolder) 같은 연출용.</summary>
        public event Action OnFired;

        /// <summary>쏜 탄이 살아 있는 적을 맞혔을 때 한 발에 한 번 (산탄은 탄알을 합쳐 한 번). 히트마커·맞힌 소리용.</summary>
        public event Action<HitConfirm> OnHitConfirmed;

        /// <summary>바꿔 들었을 때 발행. 인자는 새로 든 총. 처음 든 총은 구독자가 Start에서 CurrentGun으로 읽는다.</summary>
        public event Action<GunData> OnWeaponChanged;

        /// <summary>빈 탄창으로 방아쇠를 당겼을 때 발행 (방아쇠를 당길 때마다 한 번). 딸깍 소리가 구독.</summary>
        public event Action OnDryFire;

        /// <summary>재장전을 시작했을 때 발행 (재장전 소리가 구독).</summary>
        public event Action OnReloadStarted;

        /// <summary>한 발을 넣고 다음 발을 넣으러 되돌아갈 때 발행 (한 발씩 넣는 총만). 넣는 소리를 다시 낼 때 쓴다.</summary>
        public event Action OnReloadRepeated;

        /// <summary>재장전이 끝났을 때 발행. 인자 true = 다 채움, false = 도중에 취소됨 (총 교체·장전 중 발사·사망).</summary>
        public event Action<bool> OnReloadEnded;

        private void Awake()
        {
            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
            if (weaponHolder == null) { weaponHolder = GetComponent<WeaponHolder>(); }
            health = GetComponent<Health>();
            mover = GetComponent<PlayerMover>();

            if (catalog == null || inputReader == null || mover == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: GunCatalog·PlayerInputReader·PlayerMover 중 빠진 게 있어 사격할 수 없습니다.", this);
                enabled = false;
                return;
            }

            LoadStartingGuns();

            if (CurrentGun == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: 들 수 있는 총이 없습니다 (GunCatalog의 시작 권총 확인).", this);
                enabled = false;
                return;
            }

            ApplyGunHandlingToMover();
        }

        /// <summary>든 총의 무게(이동 속도 배율)와 반동 부드러움을 이동·시선 쪽에 알린다. 이동 코드는 총을 모르고 숫자만 받는다.</summary>
        private void ApplyGunHandlingToMover()
        {
            mover.SetSpeedMultiplier(CurrentGun.MoveSpeedMultiplier);
            mover.SetRecoilSmoothTime(CurrentGun.RecoilSmoothTime);
        }

        /// <summary>
        /// 새로 얻은 주무기를 1번 칸에 넣고 바로 든다. 원래 주무기는 버린다 (한 칸에 하나).
        /// 새 총은 처음 탄약(GunData.StartingTotalAmmo)을 가득 들고 온다. 죽었으면 아무것도 하지 않는다.
        /// </summary>
        public bool EquipPrimary(GunData gun)
        {
            if (gun == null || gun.Slot != WeaponSlot.Primary) { return false; }
            if (health != null && !health.IsAlive) { return false; }

            slots[(int)WeaponSlot.Primary] = CreateFullSlot(gun);

            if (currentSlot == WeaponSlot.Primary)
            {
                // 같은 칸이라 TrySwitchTo가 무시한다 → 새 총을 꺼내는 동작을 직접 한다.
                CancelReload();
                BeginEquip();
                return true;
            }

            return TrySwitchTo(WeaponSlot.Primary);
        }

        /// <summary>
        /// 그 칸 총의 예비 탄을 amount만큼 늘린다 (GunData.MaxReserveAmmo를 넘지 않음). 실제로 늘어난 수를 돌려준다.
        /// 탄약을 얻을 때 쓴다. 빈 칸이면 0.
        /// </summary>
        public int AddReserveAmmo(WeaponSlot slot, int amount)
        {
            SlotState state = slots[(int)slot];
            if (state == null || amount <= 0) { return 0; }

            int added = Mathf.Min(amount, state.Gun.MaxReserveAmmo - state.Reserve);
            if (added <= 0) { return 0; }

            state.Reserve += added;
            OnAmmoChanged?.Invoke();
            return added;
        }

        /// <summary>처음 탄약을 가득 넣은 칸. 75발 / 탄창 25발이면 25 장전 + 예비 50.</summary>
        private static SlotState CreateFullSlot(GunData gun)
        {
            int loaded = Mathf.Min(gun.MagazineSize, gun.StartingTotalAmmo);
            return new SlotState { Gun = gun, Magazine = loaded, Reserve = gun.StartingTotalAmmo - loaded };
        }

        /// <summary>판 시작: 시작 권총만 가득 장전해 든다. 1번 칸은 비어 있다.</summary>
        private void LoadStartingGuns()
        {
            GunData pistol = catalog.StartingSecondary;
            if (pistol == null) { return; }

            slots[(int)WeaponSlot.Secondary] = CreateFullSlot(pistol);
            currentSlot = WeaponSlot.Secondary;
        }

        private void OnEnable()
        {
            if (health != null) { health.OnDied += HandleDied; }
        }

        private void OnDisable()
        {
            if (health != null) { health.OnDied -= HandleDied; }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            // 0 아래로 한 프레임까지는 내려가게 둔다. 넘친 시간을 다음 발에서 빼야 연사 속도가 프레임 경계에 깎이지 않는다
            // (60fps에서 0.1026초 간격을 그냥 두면 7프레임마다 쏴서 9.75발/초가 8.6발/초로 떨어진다).
            cooldownRemaining = Mathf.Max(-deltaTime, cooldownRemaining - deltaTime);
            equipRemaining = Mathf.Max(0f, equipRemaining - deltaTime);

            TickSprayRecovery(deltaTime);
            TickReload();

            if (inputReader.WasSelectPrimaryPressedThisFrame) { TrySwitchTo(WeaponSlot.Primary); }
            if (inputReader.WasSelectSecondaryPressedThisFrame) { TrySwitchTo(WeaponSlot.Secondary); }

            if (inputReader.WasReloadPressedThisFrame) { TryStartReload(); }

            bool pressedThisFrame = inputReader.WasFireGunPressedThisFrame;
            bool wantsToFire = pressedThisFrame || (CurrentGun.IsAutomatic && inputReader.IsFireGunHeld);

            // 조준을 먼저 정해야 같은 프레임에 쏜 탄이 조준 퍼짐을 쓴다.
            UpdateZoom();
            HandleTrigger(wantsToFire, pressedThisFrame);
        }

        /// <summary>
        /// 조준경이 있는 총이면 우클릭 한 번으로 확대를 켜고, 다시 누르면 끈다 (누르고 있을 필요 없음).
        /// 재장전·꺼내기를 시작하거나 커서 풀림으로 조작이 막히면 꺼지고, 그게 끝나도 저절로 다시 켜지지 않는다.
        /// </summary>
        private void UpdateZoom()
        {
            bool canZoomNow = CurrentGun.CanZoom && !IsReloading && !IsEquipping && !inputReader.IsGameplayBlocked;
            if (!canZoomNow)
            {
                zoomToggledOn = false;
            }
            else if (inputReader.WasAimPressedThisFrame)
            {
                zoomToggledOn = !zoomToggledOn;
            }

            SetZoom(zoomToggledOn);
        }

        private void SetZoom(bool zoom)
        {
            if (zoom == isZoomed) { return; }

            isZoomed = zoom;
            mover.SetLookSensitivityMultiplier(zoom ? CurrentGun.ZoomLookSensitivity : 1f);
            OnZoomChanged?.Invoke(zoom);
        }

        /// <summary>
        /// 그 칸의 총으로 바꿔 든다. 이미 들고 있거나 빈 칸이면 아무것도 하지 않는다.
        /// 재장전은 취소되고(한 발씩 넣는 총은 이미 넣은 탄이 남는다), 꺼내는 시간 동안 쏠 수 없으며, 이동 속도는 새 총 기준이 된다.
        /// </summary>
        public bool TrySwitchTo(WeaponSlot slot)
        {
            if (!isActiveAndEnabled) { return false; }
            if (slot == currentSlot || slots[(int)slot] == null) { return false; }

            CancelReload();
            currentSlot = slot;
            BeginEquip();
            return true;
        }

        /// <summary>지금 칸의 총을 꺼내기 시작한다 (꺼내는 동안 쏘기·재장전 불가, 연사·조준은 처음부터).</summary>
        private void BeginEquip()
        {
            cooldownRemaining = 0f;
            equipRemaining = CurrentGun.EquipDuration;
            SetZoom(false);

            // 다른 총이니 연사는 처음부터. 쌓인 화면 반동은 TickSprayRecovery가 평소처럼 되돌린다.
            shotsInSpray = 0f;
            timeSinceLastShot = float.MaxValue;

            ApplyGunHandlingToMover();

            Debug.Log($"[{nameof(PlayerGunner)}] {(int)currentSlot + 1}번 {CurrentGun.DisplayName} 꺼내기 ({CurrentGun.EquipDuration}초)", this);
            OnWeaponChanged?.Invoke(CurrentGun);
            OnAmmoChanged?.Invoke();
        }

        /// <summary>쏘고 싶다는 입력을 받아 실제로 쏠 수 있으면 한 발 쏜다. 연사는 매 프레임 이게 불리면서 쿨다운마다 쏜다.</summary>
        private void HandleTrigger(bool wantsToFire, bool pressedThisFrame)
        {
            if (!wantsToFire)
            {
                // 방아쇠를 놓았다 → 다음에 당기면 다시 딸깍할 수 있다.
                dryFireLatched = false;
                return;
            }

            if (IsEquipping) { return; }

            if (AmmoInMagazine <= 0)
            {
                HandleEmptyTrigger(pressedThisFrame);
                return;
            }

            if (pressedThisFrame && CanInterruptReload) { CancelReload(); }

            if (!IsReady) { return; }

            Vector3 direction = mover.LookDirection;
            if (direction.sqrMagnitude < Mathf.Epsilon) { return; }

            Fire(direction);
        }

        /// <summary>
        /// 방아쇠로 장전을 끊고 바로 쏠 수 있는지 (한 발씩 넣는 총만). 발사 간격이 남아 있으면 끊어도 못 쏘므로 장전을 계속한다.
        /// </summary>
        private bool CanInterruptReload => isReloading && CurrentGun.LoadsOneByOne && AmmoInMagazine > 0 && cooldownRemaining <= 0f;

        /// <summary>
        /// 빈 탄창으로 방아쇠를 당기면 딸깍(OnDryFire)하고 알아서 재장전을 시작한다. 예비 탄이 없으면 딸깍만 한다.
        /// 한 번 당길 때 한 번만 (자동 소총을 누르고 있어도). 재장전 중엔 딸깍하지 않는다.
        /// 누른 채 탄이 떨어졌으면 다음 발이 나갈 때(발사 간격이 끝난 뒤) 딸깍한다 → 마지막 총소리에 묻히지 않는다.
        /// </summary>
        private void HandleEmptyTrigger(bool pressedThisFrame)
        {
            if (dryFireLatched || IsReloading) { return; }
            if (!pressedThisFrame && cooldownRemaining > 0f) { return; }

            dryFireLatched = true;
            OnDryFire?.Invoke();
            TryStartReload();
        }

        /// <summary>
        /// 방아쇠를 놓고 잠시 지나면 연사 발수가 줄어들어 퍼짐이 첫 발 정확도로 돌아온다.
        /// 반동은 보통 같은 때 원래 시선으로 돌아오고, '반동 바로 회복' 총(산탄·저격)은 다 올라가자마자 내려온다.
        /// </summary>
        private void TickSprayRecovery(float deltaTime)
        {
            timeSinceLastShot += deltaTime;

            GunData gun = CurrentGun;
            float sprayRecoveryDelay = gun.Cooldown * SprayRecoveryGraceRatio;
            float recoilRecoveryDelay = gun.RecoilRecoversRightAway ? gun.RecoilSmoothTime * RecoilSettleRatio : sprayRecoveryDelay;

            if (timeSinceLastShot > recoilRecoveryDelay)
            {
                mover.RecoverRecoil(gun.RecoilRecoverySpeed * deltaTime);
            }

            if (timeSinceLastShot > sprayRecoveryDelay)
            {
                shotsInSpray = Mathf.Max(0f, shotsInSpray - gun.SprayRecoveryShotsPerSecond * deltaTime);
            }
        }

        private void TickReload()
        {
            if (!isReloading) { return; }

            float previous = reloadProgress;
            reloadProgress += Time.deltaTime / CurrentGun.ReloadDuration;

            if (CurrentGun.LoadsOneByOne && previous < CurrentGun.RoundInsertEnd) { InsertRounds(CurrentGun); }
            if (reloadProgress >= 1f) { FinishReload(); }
        }

        /// <summary>넣는 구간의 끝에 닿을 때마다 한 발 넣고, 더 넣을 수 있으면 구간의 처음으로 되돌아간다. 프레임이 길어도 발 수는 맞다.</summary>
        private void InsertRounds(GunData gun)
        {
            while (reloadProgress >= gun.RoundInsertEnd)
            {
                roundsInserted++;
                LoadFromReserve(1);
                if (!CanLoadMore) { return; }

                OnReloadRepeated?.Invoke();
                reloadProgress -= gun.RoundInsertEnd - gun.RoundInsertStart;
            }
        }

        private bool CanLoadMore => AmmoInMagazine < MagazineSize && ReserveAmmo > 0;

        /// <summary>예비 탄에서 탄창으로 많아야 rounds발 옮긴다. 빈 자리와 남은 예비 탄을 넘지 않는다.</summary>
        private void LoadFromReserve(int rounds)
        {
            SlotState state = Current;
            int loaded = Mathf.Min(rounds, state.Gun.MagazineSize - state.Magazine, state.Reserve);

            state.Magazine += loaded;
            state.Reserve -= loaded;
            OnAmmoChanged?.Invoke();
        }

        /// <summary>재장전을 시작한다. 꺼내는 중이거나, 이미 가득 찼거나, 예비 탄이 없으면 아무 일도 일어나지 않는다.</summary>
        public bool TryStartReload()
        {
            // 꺼진 상태(사망 등)에서는 Update가 돌지 않아 재장전이 끝나지 않는다.
            if (!isActiveAndEnabled || Current == null) { return false; }

            if (IsReloading || IsEquipping) { return false; }

            if (AmmoInMagazine >= MagazineSize) { return false; }

            if (ReserveAmmo <= 0)
            {
                Debug.Log($"[{nameof(PlayerGunner)}] {CurrentGun.DisplayName} 예비 탄약이 없습니다.", this);
                return false;
            }

            isReloading = true;
            reloadProgress = 0f;
            roundsInserted = 0;
            OnAmmoChanged?.Invoke();
            OnReloadStarted?.Invoke();
            return true;
        }

        /// <summary>재장전 중이면 멈춘다. 탄창째 가는 총은 넣기 전 그대로, 한 발씩 넣는 총은 넣은 데까지 남는다.</summary>
        private void CancelReload()
        {
            if (!IsReloading) { return; }

            isReloading = false;
            OnReloadEnded?.Invoke(false);
        }

        private void FinishReload()
        {
            isReloading = false;

            // 한 발씩 넣는 총은 넣을 때마다 이미 채웠다. 여기서는 화면 표시만 재장전 전으로 돌아간다.
            LoadFromReserve(CurrentGun.LoadsOneByOne ? 0 : MagazineSize);
            OnReloadEnded?.Invoke(true);
        }

        private void Fire(Vector3 aimDirection)
        {
            // 호출하는 쪽을 믿지 않는다. 탄을 소모하는 메서드가 직접 확인해야
            // 다른 경로로 불려도 탄약이 음수로 내려가지 않는다.
            SlotState state = Current;
            if (state == null || state.Magazine <= 0 || IsReloading || IsEquipping) { return; }

            GunData gun = state.Gun;

            // 연사 중이면 이번 프레임에 넘친 시간(음수)만큼 다음 발을 당긴다. 쉬다가 쏜 첫 발은 넘친 시간이 없다.
            bool isContinuous = timeSinceLastShot <= gun.Cooldown + Time.deltaTime;
            cooldownRemaining = gun.Cooldown + (isContinuous ? Mathf.Min(0f, cooldownRemaining) : 0f);

            state.Magazine--;
            OnAmmoChanged?.Invoke();

            // 연사 퍼짐·반동은 이번 발이 연사의 몇 번째인지로 정한다. 쉬면 shotsInSpray가 줄어 패턴 앞쪽으로 돌아간다.
            float sprayAngle = gun.GetSprayExtraAngle(shotsInSpray);
            int shotIndex = Mathf.FloorToInt(shotsInSpray);
            shotsInSpray += 1f;
            timeSinceLastShot = 0f;

            // 눈(카메라)에서 쏜다. 그래야 화면 중앙 = 탄 방향이다.
            Vector3 origin = mover.EyePosition;

            // 예광선은 손에 든 총의 총구에서 나간다. 화면 오른쪽 아래 총구 → 화면 중앙의 맞은 곳으로 그어진다.
            Transform muzzle = weaponHolder != null ? weaponHolder.Muzzle : null;
            Vector3 tracerStart = muzzle != null ? muzzle.position : origin;

            // 움직이면서 쏘면 조준 방향 둘레로 위아래·좌우로 흔들린다 (몬스터와 같은 HitscanShooter 규칙). 연사 퍼짐은 그 위에 더해진다.
            // 공중이거나 막 착지했으면 점프 퍼짐이 이동 퍼짐을 대신한다 (더 큰 쪽).
            float movementSpread = gun.GetSpreadAngle(mover.NormalizedSpeed, mover.IsAirborne, mover.TimeSinceLanded);

            // 조준경이 있는 총(저격총)은 조준하지 않고 쏘면 더 부정확하다.
            if (gun.CanZoom && !isZoomed) { movementSpread += gun.UnzoomedExtraSpread; }

            RaycastHit hit;
            HitConfirm confirm;
            if (gun.PelletsPerShot <= 1)
            {
                confirm = HitscanShooter.Fire(gun, origin, aimDirection, movementSpread, sprayAngle, tracer, tracerStart, out hit);
            }
            else
            {
                // 산탄: 이동·연사 퍼짐으로 가운데 방향을 한 번 정하고, 탄알마다 그 둘레로 따로 퍼진다.
                Vector3 center = HitscanShooter.ApplySpread(aimDirection, movementSpread + sprayAngle);
                hit = default;
                confirm = default;
                for (int i = 0; i < gun.PelletsPerShot; i++)
                {
                    Vector3 pellet = HitscanShooter.ApplySpread(center, gun.PelletSpreadAngle);
                    confirm = confirm.Merge(HitscanShooter.Fire(gun, origin, pellet, 0f, 0f, tracer, tracerStart, out RaycastHit pelletHit));
                    if (hit.collider == null) { hit = pelletHit; }
                }
            }

            // 쏜 직후 시선이 패턴대로 튄다 (몇 프레임에 걸쳐 부드럽게 올라감). 다음 발은 그때의 시선(= 화면 중앙)으로 나간다.
            mover.AddRecoil(gun.GetRecoilKick(shotIndex));

            OnFired?.Invoke();
            NoiseBus.Emit(transform.position, gun.NoiseRadius);
            if (confirm.Hit) { OnHitConfirmed?.Invoke(confirm); }

            string hitName = hit.collider != null ? $"{hit.collider.name} ({HitZone.Resolve(hit.collider)})" : "허공";
            Debug.Log($"[{nameof(PlayerGunner)}] {gun.DisplayName} 발사 → {hitName}", this);
        }

        /// <summary>죽은 플레이어는 총을 쏘지 못한다.</summary>
        private void HandleDied()
        {
            CancelReload();
            zoomToggledOn = false;
            SetZoom(false);
            enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            GunData gun = Application.isPlaying ? CurrentGun : (catalog != null ? catalog.StartingSecondary : null);
            if (gun == null) { return; }

            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
            Vector3 muzzle = HitscanShooter.MuzzlePosition(gun, transform.position, transform.forward);
            Gizmos.DrawLine(muzzle, muzzle + transform.forward * GizmoRayLength);

            // 최고 속도로 움직이며 끝까지 연사할 때 탄이 튈 수 있는 좌우 한계
            Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.5f);
            foreach (float sign in new[] { -1f, 1f })
            {
                float angle = gun.MovingSpreadAngle + gun.SprayMaxExtraAngle;
                Vector3 edge = Quaternion.AngleAxis(sign * angle, Vector3.up) * transform.forward;
                Gizmos.DrawLine(muzzle, muzzle + edge * GizmoRayLength);
            }
        }
    }
}
