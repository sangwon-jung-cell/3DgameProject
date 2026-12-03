using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 커서 방향으로 히트스캔 사격을 한다.
    /// 쿼터뷰는 총구 높이에서 수평으로, 1인칭은 눈에서 시선 방향(고개 위아래 포함)으로 쏜다. 벽·장애물에는 막힌다.
    /// 자동 소총(GunData.IsAutomatic)이면 누르고 있는 동안 연사하고, 연속으로 쏠수록 퍼짐이 커진다 (연사 퍼짐).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerGunner : MonoBehaviour
    {
        /// <summary>
        /// 마지막 발 뒤 '발사 간격 × 이 배수'가 지나야 연사 퍼짐이 회복되기 시작한다.
        /// 연사 중에는 발 사이 간격이 정확히 발사 간격이라, 이 여유가 없으면 쏘는 도중에도 회복돼 퍼짐이 쌓이지 않는다.
        /// </summary>
        private const float SprayRecoveryGraceRatio = 1.5f;

        [SerializeField] private GunData gun;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private HitscanTracer tracer;

        [Tooltip("들고 있는 총 모델의 총구 끝. 예광선을 여기서 그린다 (판정은 눈·몸에서). 비우면 판정 시작점에서 그린다")]
        [SerializeField] private Transform muzzle;

        [Tooltip("비워두면 Camera.main을 사용한다.")]
        [SerializeField] private Camera viewCamera;

        [Tooltip("커서가 가리키는 조준 지점을 찾을 때 레이가 맞출 레이어. 보통 바닥.")]
        [SerializeField] private LayerMask aimMask = ~0;

        private Health health;

        /// <summary>이동 속도를 읽어 탄 퍼짐을 정한다. 없으면 항상 정확히 쏜다.</summary>
        private PlayerMover mover;

        /// <summary>[1인칭 시험판] 1인칭이면 커서 대신 몸의 정면으로 쏜다.</summary>
        private PlayerViewMode viewMode;
        private float cooldownRemaining;
        private float reloadRemaining;

        /// <summary>이번 연사에서 쏜 발수. 쉬는 동안 줄어든다 (소수면 부분 회복 중).</summary>
        private float shotsInSpray;
        private float timeSinceLastShot = float.MaxValue;

        /// <summary>남은 발사 대기시간 (초).</summary>
        public float CooldownRemaining => Mathf.Max(0f, cooldownRemaining);

        /// <summary>지금 쏘면 연사로 더해지는 퍼짐 (도).</summary>
        public float CurrentSprayExtraAngle => gun != null ? gun.GetSprayExtraAngle(shotsInSpray) : 0f;

        /// <summary>탄창에 남은 탄 수.</summary>
        public int AmmoInMagazine { get; private set; }

        /// <summary>탄창 밖에 남은 예비 탄 수.</summary>
        public int ReserveAmmo { get; private set; }

        /// <summary>탄창 최대치. UI가 GunData를 직접 참조하지 않도록 여기서 알려준다.</summary>
        public int MagazineSize => gun != null ? gun.MagazineSize : 0;

        public bool IsReloading => reloadRemaining > 0f;

        /// <summary>발사도 재장전도 불가능한 완전 탄약 고갈 상태.</summary>
        public bool IsOutOfAmmo => AmmoInMagazine <= 0 && ReserveAmmo <= 0;

        public bool IsReady => cooldownRemaining <= 0f && !IsReloading && AmmoInMagazine > 0;

        /// <summary>탄약 수나 재장전 상태가 바뀔 때마다 발행. UI가 매 프레임 폴링하지 않도록 한다.</summary>
        public event Action OnAmmoChanged;

        /// <summary>한 발 쏠 때마다 발행. 손에 든 총이 튀는 모션(WeaponHolder) 같은 연출용.</summary>
        public event Action OnFired;

        private void Awake()
        {
            if (gun == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: GunData가 비어 있습니다. 사격할 수 없습니다.", this);
                enabled = false;
                return;
            }

            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }

            if (inputReader == null)
            {
                Debug.LogError($"[{nameof(PlayerGunner)}] {name}: PlayerInputReader를 찾을 수 없습니다.", this);
                enabled = false;
                return;
            }

            if (viewCamera == null) { viewCamera = Camera.main; }

            health = GetComponent<Health>();
            mover = GetComponent<PlayerMover>();
            viewMode = GetComponent<PlayerViewMode>();

            // 보유 탄약 중 한 탄창분을 먼저 장전한다. 24발 / 탄창 8발이면 8 + 예비 16.
            AmmoInMagazine = Mathf.Min(gun.MagazineSize, gun.StartingTotalAmmo);
            ReserveAmmo = gun.StartingTotalAmmo - AmmoInMagazine;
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

            TickSprayRecovery(deltaTime);
            TickReload();

            if (inputReader.WasReloadPressedThisFrame) { TryStartReload(); }

            bool pressedThisFrame = inputReader.WasFireGunPressedThisFrame;
            bool wantsToFire = pressedThisFrame || (gun.IsAutomatic && inputReader.IsFireGunHeld);

            HandleTrigger(wantsToFire);
        }

        /// <summary>쏘고 싶다는 입력을 받아 실제로 쏠 수 있으면 한 발 쏜다. 연사는 매 프레임 이게 불리면서 쿨다운마다 쏜다.</summary>
        private void HandleTrigger(bool wantsToFire)
        {
            if (!wantsToFire) { return; }

            // 빈 탄창으로 방아쇠를 당기면(자동 소총은 누르고 있으면) 알아서 재장전한다.
            if (AmmoInMagazine <= 0)
            {
                TryStartReload();
                return;
            }

            if (!IsReady) { return; }

            if (!TryGetAimDirection(out Vector3 direction)) { return; }

            Fire(direction);
        }

        /// <summary>방아쇠를 놓고 잠시 지나면 연사 발수가 줄어들어 퍼짐이 첫 발 정확도로 돌아온다.</summary>
        /// <summary>반동도 같은 때 원래 시선으로 돌아온다.</summary>
        private void TickSprayRecovery(float deltaTime)
        {
            timeSinceLastShot += deltaTime;

            if (timeSinceLastShot <= gun.Cooldown * SprayRecoveryGraceRatio) { return; }

            shotsInSpray = Mathf.Max(0f, shotsInSpray - gun.SprayRecoveryShotsPerSecond * deltaTime);
            if (mover != null) { mover.RecoverRecoil(gun.RecoilRecoverySpeed * deltaTime); }
        }

        private void TickReload()
        {
            if (reloadRemaining <= 0f) { return; }

            reloadRemaining = Mathf.Max(0f, reloadRemaining - Time.deltaTime);

            if (reloadRemaining <= 0f) { FinishReload(); }
        }

        /// <summary>재장전을 시작한다. 이미 가득 찼거나 예비 탄이 없으면 아무 일도 일어나지 않는다.</summary>
        public bool TryStartReload()
        {
            // 꺼진 상태(사망 등)에서는 Update가 돌지 않아 재장전이 끝나지 않는다.
            if (!isActiveAndEnabled) { return false; }

            if (IsReloading) { return false; }

            if (AmmoInMagazine >= gun.MagazineSize) { return false; }

            if (ReserveAmmo <= 0)
            {
                Debug.Log($"[{nameof(PlayerGunner)}] 예비 탄약이 없습니다.", this);
                return false;
            }

            reloadRemaining = gun.ReloadDuration;
            OnAmmoChanged?.Invoke();
            return true;
        }

        private void FinishReload()
        {
            int needed = gun.MagazineSize - AmmoInMagazine;
            int loaded = Mathf.Min(needed, ReserveAmmo);

            AmmoInMagazine += loaded;
            ReserveAmmo -= loaded;

            OnAmmoChanged?.Invoke();
        }

        private bool IsFirstPerson => viewMode != null && viewMode.IsFirstPerson && mover != null;

        /// <summary>
        /// 조준 방향을 구한다. 쿼터뷰는 커서가 가리키는 지점을 향한 수평 방향,
        /// 1인칭은 시선 방향(고개 위아래 포함 = 화면 중앙)이다.
        /// </summary>
        private bool TryGetAimDirection(out Vector3 direction)
        {
            direction = Vector3.zero;

            if (IsFirstPerson)
            {
                direction = mover.LookDirection;
                return direction.sqrMagnitude > Mathf.Epsilon;
            }

            if (!PointerPicker.TryPickWorldPoint(viewCamera, inputReader.PointerPosition, aimMask, out Vector3 aimPoint))
            {
                return false;
            }

            Vector3 flat = aimPoint - transform.position;
            flat.y = 0f;

            if (flat.sqrMagnitude < Mathf.Epsilon) { return false; }

            direction = flat.normalized;
            return true;
        }

        private void Fire(Vector3 aimDirection)
        {
            // 호출하는 쪽을 믿지 않는다. 탄을 소모하는 메서드가 직접 확인해야
            // 다른 경로로 불려도 탄약이 음수로 내려가지 않는다.
            if (AmmoInMagazine <= 0 || IsReloading) { return; }

            // 연사 중이면 이번 프레임에 넘친 시간(음수)만큼 다음 발을 당긴다. 쉬다가 쏜 첫 발은 넘친 시간이 없다.
            bool isContinuous = timeSinceLastShot <= gun.Cooldown + Time.deltaTime;
            cooldownRemaining = gun.Cooldown + (isContinuous ? Mathf.Min(0f, cooldownRemaining) : 0f);

            AmmoInMagazine--;
            OnAmmoChanged?.Invoke();

            // 연사 퍼짐·반동은 이번 발이 연사의 몇 번째인지로 정한다. 쉬면 shotsInSpray가 줄어 패턴 앞쪽으로 돌아간다.
            float sprayAngle = gun.GetSprayExtraAngle(shotsInSpray);
            int shotIndex = Mathf.FloorToInt(shotsInSpray);
            shotsInSpray += 1f;
            timeSinceLastShot = 0f;

            // 쿼터뷰는 몸 중심 높이의 총구에서, 1인칭은 눈(카메라)에서 쏜다. 그래야 화면 중앙 = 탄 방향이다.
            Vector3 origin = HitscanShooter.MuzzlePosition(gun, transform.position, aimDirection);
            if (IsFirstPerson) { origin = mover.EyePosition; }

            // 예광선은 손에 든 총의 총구에서 나간다. 1인칭은 화면 오른쪽 아래 총구 → 화면 중앙의 맞은 곳으로 그어진다.
            Vector3 tracerStart = muzzle != null ? muzzle.position : origin;

            // 움직이면서 쏘면 조준 방향 둘레로 위아래·좌우로 흔들린다 (몬스터와 같은 HitscanShooter 규칙). 연사 퍼짐은 그 위에 더해진다.
            float speedRatio = mover != null ? mover.NormalizedSpeed : 0f;
            HitscanShooter.Fire(gun, origin, aimDirection, speedRatio, sprayAngle, tracer, tracerStart, out RaycastHit hit);

            // [1인칭] 쏜 직후 시선이 패턴대로 튄다. 다음 발은 튄 시선(= 화면 중앙)으로 나간다.
            if (mover != null) { mover.AddRecoil(gun.GetRecoilKick(shotIndex)); }

            OnFired?.Invoke();

            string hitName = hit.collider != null ? $"{hit.collider.name} ({HitZone.Resolve(hit.collider)})" : "허공";
            Debug.Log($"[{nameof(PlayerGunner)}] {gun.DisplayName} 발사 → {hitName}", this);
        }

        /// <summary>죽은 플레이어는 총을 쏘지 못한다.</summary>
        private void HandleDied()
        {
            reloadRemaining = 0f;
            enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (gun == null) { return; }

            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
            Vector3 muzzle = HitscanShooter.MuzzlePosition(gun, transform.position, transform.forward);
            Gizmos.DrawLine(muzzle, muzzle + transform.forward * gun.Range);

            // 최고 속도로 움직이며 끝까지 연사할 때 탄이 튈 수 있는 좌우 한계
            Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.5f);
            foreach (float sign in new[] { -1f, 1f })
            {
                float angle = gun.MovingSpreadAngle + gun.SprayMaxExtraAngle;
                Vector3 edge = Quaternion.AngleAxis(sign * angle, Vector3.up) * transform.forward;
                Gizmos.DrawLine(muzzle, muzzle + edge * gun.Range);
            }
        }
    }
}
