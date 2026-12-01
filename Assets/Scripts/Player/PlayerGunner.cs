using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 커서 방향으로 히트스캔 사격을 한다.
    /// 총구 높이에서 수평으로 쏘기 때문에 바닥에 박히지 않고, 벽·장애물에는 막힌다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerGunner : MonoBehaviour
    {
        [SerializeField] private GunData gun;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private HitscanTracer tracer;

        [Tooltip("비워두면 Camera.main을 사용한다.")]
        [SerializeField] private Camera viewCamera;

        [Tooltip("커서가 가리키는 조준 지점을 찾을 때 레이가 맞출 레이어. 보통 바닥.")]
        [SerializeField] private LayerMask aimMask = ~0;

        private Health health;

        /// <summary>이동 속도를 읽어 탄 퍼짐을 정한다. 없으면 항상 정확히 쏜다.</summary>
        private PlayerMover mover;
        private float cooldownRemaining;
        private float reloadRemaining;

        /// <summary>남은 발사 대기시간 (초).</summary>
        public float CooldownRemaining => cooldownRemaining;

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
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }

            TickReload();

            if (inputReader.WasReloadPressedThisFrame) { TryStartReload(); }

            if (!inputReader.WasFireGunPressedThisFrame) { return; }

            // 빈 탄창으로 방아쇠를 당기면 알아서 재장전한다.
            if (AmmoInMagazine <= 0)
            {
                TryStartReload();
                return;
            }

            if (!IsReady) { return; }

            if (!TryGetAimDirection(out Vector3 direction)) { return; }

            Fire(direction);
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

        /// <summary>커서가 가리키는 지점을 향한 수평 방향을 구한다.</summary>
        private bool TryGetAimDirection(out Vector3 direction)
        {
            direction = Vector3.zero;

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

            cooldownRemaining = gun.Cooldown;

            AmmoInMagazine--;
            OnAmmoChanged?.Invoke();

            // 몸의 방향은 PlayerMover가 매 프레임 커서 쪽으로 맞춘다. 판정은 방향(direction)으로만 한다.
            // 움직이면서 쏘면 조준 방향에서 좌우로 흔들린다. 예광선도 실제 방향을 그리므로 빗나간 게 보인다.
            Vector3 direction = ApplyMovementSpread(aimDirection);

            // 몸 중심 높이에서 수평으로 쏜다. 바닥(y=0)을 겨냥해도 지면에 박히지 않는다.
            Vector3 muzzle = MuzzlePosition(direction);

            Vector3 endPoint = muzzle + direction * gun.Range;
            string hitName = "허공";

            if (Physics.Raycast(muzzle, direction, out RaycastHit hit, gun.Range, gun.HitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                hitName = hit.collider.name;

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(gun.Damage);
                }
            }

            if (tracer != null) { tracer.Show(muzzle, endPoint); }

            Debug.Log($"[{nameof(PlayerGunner)}] {gun.DisplayName} 발사 → {hitName}", this);
        }

        /// <summary>
        /// 이동 속도에 비례해 조준 방향을 좌우(수평)로 무작위로 틀어 실제 발사 방향을 만든다.
        /// 멈춰 있으면(퍼짐 0°) 조준 방향 그대로다.
        /// </summary>
        private Vector3 ApplyMovementSpread(Vector3 aimDirection)
        {
            float speedRatio = mover != null ? mover.NormalizedSpeed : 0f;
            float maxAngle = gun.GetSpreadAngle(speedRatio);

            if (maxAngle <= 0f) { return aimDirection; }

            float angle = UnityEngine.Random.Range(-maxAngle, maxAngle);
            return Quaternion.AngleAxis(angle, Vector3.up) * aimDirection;
        }

        /// <summary>총구 위치. 몸 중심에서 앞·위로 조금 띄워 자기 콜라이더에 막히지 않게 한다.</summary>
        private Vector3 MuzzlePosition(Vector3 direction)
        {
            return transform.position
                   + Vector3.up * gun.MuzzleHeightOffset
                   + direction * gun.MuzzleForward;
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
            Vector3 muzzle = MuzzlePosition(transform.forward);
            Gizmos.DrawLine(muzzle, muzzle + transform.forward * gun.Range);

            // 최고 속도로 움직일 때 탄이 튈 수 있는 좌우 한계
            Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.5f);
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 edge = Quaternion.AngleAxis(sign * gun.MovingSpreadAngle, Vector3.up) * transform.forward;
                Gizmos.DrawLine(muzzle, muzzle + edge * gun.Range);
            }
        }
    }
}
