using System.Collections.Generic;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Defense
{
    /// <summary>
    /// 자동 기관총 포탑. 사거리 안에서 벽에 가리지 않은 가장 가까운 좀비를 골라, 머리(yawPivot)를 돌려 겨누고 연사한다.
    /// 판정은 플레이어 총과 같은 HitscanShooter를 쓴다 (총구에서 과녁 쪽으로, 총의 정지 퍼짐만큼 흔들림). 탄은 무한.
    /// 콜라이더가 없어 사격·이동 판정에 끼지 않고, 좀비도 포탑을 노리지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class AutoTurret : MonoBehaviour
    {
        private const int OverlapBufferSize = 128;

        /// <summary>지금 숲에 놓인 포탑들. 설치 수 제한·간격 검사에 쓴다.</summary>
        private static readonly List<AutoTurret> ActiveTurrets = new List<AutoTurret>();

        private static readonly Collider[] OverlapBuffer = new Collider[OverlapBufferSize];

        [SerializeField] private TurretData data;

        [Tooltip("좌우로 도는 머리")]
        [SerializeField] private Transform yawPivot;

        [Tooltip("총구 끝. 여기서 탄이 나간다")]
        [SerializeField] private Transform muzzle;

        [SerializeField] private HitscanTracer tracer;

        [Tooltip("총소리 (3D)")]
        [SerializeField] private AudioSource audioSource;

        private Health target;
        private float retargetRemaining;
        private float cooldownRemaining;
        private int lastSoundIndex = -1;

        public static IReadOnlyList<AutoTurret> Active => ActiveTurrets;

        private void Awake()
        {
            if (data == null || data.Gun == null || yawPivot == null || muzzle == null)
            {
                Debug.LogError($"[{nameof(AutoTurret)}] {name}: TurretData·총·머리·총구 중 빠진 게 있어 쏘지 않습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable() => ActiveTurrets.Add(this);

        private void OnDisable() => ActiveTurrets.Remove(this);

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            cooldownRemaining = Mathf.Max(-deltaTime, cooldownRemaining - deltaTime);

            retargetRemaining -= deltaTime;
            if (retargetRemaining <= 0f || !IsValidTarget(target))
            {
                retargetRemaining = data.RetargetInterval;
                target = FindTarget();
            }

            if (target == null) { return; }

            Vector3 aimPoint = AimPointOf(target);
            Vector3 flat = aimPoint - yawPivot.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) { return; }

            Quaternion wanted = Quaternion.LookRotation(flat);
            yawPivot.rotation = Quaternion.RotateTowards(yawPivot.rotation, wanted, data.TurnSpeed * deltaTime);

            if (cooldownRemaining > 0f) { return; }
            if (Quaternion.Angle(yawPivot.rotation, wanted) > data.FireAngle) { return; }

            Fire(aimPoint);
        }

        private void Fire(Vector3 aimPoint)
        {
            GunData gun = data.Gun;
            cooldownRemaining += gun.Cooldown;
            if (cooldownRemaining < 0f) { cooldownRemaining = gun.Cooldown; }

            Vector3 origin = muzzle.position;
            Vector3 direction = (aimPoint - origin).normalized;
            HitscanShooter.Fire(gun, origin, direction, gun.StationarySpreadAngle, 0f, tracer, out _);
            PlayFireSound(gun);
        }

        private void PlayFireSound(GunData gun)
        {
            if (audioSource == null || gun.FireSounds.Count == 0) { return; }

            int index = Random.Range(0, gun.FireSounds.Count);
            if (gun.FireSounds.Count > 1 && index == lastSoundIndex) { index = (index + 1) % gun.FireSounds.Count; }
            lastSoundIndex = index;

            AudioClip clip = gun.FireSounds[index];
            if (clip == null) { return; }

            // PlayOneShot은 울리고 있는 앞 발의 음높이까지 바꾸므로 발마다 흔들지 않고 총의 기본 음높이만 쓴다.
            audioSource.pitch = gun.FirePitch;
            audioSource.PlayOneShot(clip, gun.FireVolume);
        }

        /// <summary>사거리 안에서 벽에 가리지 않은 가장 가까운 살아 있는 좀비.</summary>
        private Health FindTarget()
        {
            Vector3 origin = muzzle.position;
            int count = Physics.OverlapSphereNonAlloc(origin, data.Range, OverlapBuffer, data.TargetMask, QueryTriggerInteraction.Ignore);

            Health best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Health health = OverlapBuffer[i].GetComponentInParent<Health>();
                if (health == null || health == best || !health.IsAlive) { continue; }

                float distance = (health.transform.position - origin).sqrMagnitude;
                if (distance >= bestDistance) { continue; }
                if (!HasLineOfSight(health)) { continue; }

                best = health;
                bestDistance = distance;
            }

            return best;
        }

        private bool IsValidTarget(Health candidate)
        {
            if (candidate == null || !candidate.IsAlive) { return false; }

            Vector3 offset = candidate.transform.position - muzzle.position;
            return offset.sqrMagnitude <= data.Range * data.Range;
        }

        private bool HasLineOfSight(Health candidate)
        {
            return !Physics.Linecast(muzzle.position, AimPointOf(candidate), data.SightBlockMask, QueryTriggerInteraction.Ignore);
        }

        private Vector3 AimPointOf(Health candidate) => candidate.transform.position + Vector3.up * data.AimHeightOffset;

        /// <summary>point에서 minSpacing 안에 다른 포탑이 있는지.</summary>
        public static bool IsTooCloseToOther(Vector3 point, float minSpacing)
        {
            foreach (AutoTurret turret in ActiveTurrets)
            {
                Vector3 offset = turret.transform.position - point;
                offset.y = 0f;
                if (offset.sqrMagnitude < minSpacing * minSpacing) { return true; }
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null) { return; }

            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, data.Range);
        }
    }
}
