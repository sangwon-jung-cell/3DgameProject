using System.Collections.Generic;
using Allike.Core;
using UnityEngine;

namespace Allike.Defense
{
    /// <summary>
    /// 바닥에 깔린 지뢰 하나. 놓고 armDelay가 지나면 준비되고, 좀비가 밟으면 fuseDelay 뒤 터진다.
    /// 폭발은 반경 안의 좀비(MineData.DamageMask)에게 거리에 따라 데미지를 주고, 지뢰는 사라진다.
    /// 콜라이더가 없어 사격·이동 판정에 끼지 않는다. 밟았는지는 짧은 간격으로 OverlapSphere로 잰다.
    /// </summary>
    [DisallowMultipleComponent]
    public class LandMine : MonoBehaviour
    {
        /// <summary>한 번에 찾는 콜라이더 수 상한. 좀비 한 마리 = 콜라이더 3~4개.</summary>
        private const int OverlapBufferSize = 64;

        /// <summary>밟힌 뒤 깜빡임이 평소보다 이만큼 빨라진다.</summary>
        private const float FuseBlinkSpeedUp = 6f;

        /// <summary>지금 숲에 깔린 지뢰들. 설치 수 제한·간격 검사에 쓴다.</summary>
        private static readonly List<LandMine> ActiveMines = new List<LandMine>();

        private static readonly Collider[] OverlapBuffer = new Collider[OverlapBufferSize];
        private static readonly HashSet<Health> HitTargets = new HashSet<Health>();

        [SerializeField] private MineData data;

        [Tooltip("깜빡이는 빨간 불 (렌더러를 켰다 껐다)")]
        [SerializeField] private Renderer blinkLight;

        private float armRemaining;
        private float scanRemaining;
        private float fuseRemaining = -1f;
        private float blinkRemaining;

        public static IReadOnlyList<LandMine> Active => ActiveMines;

        public MineData Data => data;

        private void Awake()
        {
            if (data == null)
            {
                Debug.LogError($"[{nameof(LandMine)}] {name}: MineData가 비어 있어 터지지 않습니다.", this);
                enabled = false;
                return;
            }

            armRemaining = data.ArmDelay;
        }

        private void OnEnable() => ActiveMines.Add(this);

        private void OnDisable() => ActiveMines.Remove(this);

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickBlink(deltaTime);

            if (fuseRemaining >= 0f)
            {
                fuseRemaining -= deltaTime;
                if (fuseRemaining <= 0f) { Explode(); }
                return;
            }

            if (armRemaining > 0f)
            {
                armRemaining -= deltaTime;
                return;
            }

            scanRemaining -= deltaTime;
            if (scanRemaining > 0f) { return; }

            scanRemaining = data.ScanInterval;
            if (IsSteppedOn()) { fuseRemaining = data.FuseDelay; }
        }

        /// <summary>살아 있는 좀비 몸이 밟는 반경 안에 있는지.</summary>
        private bool IsSteppedOn()
        {
            // 지뢰는 바닥에 있고 좀비 몸 판정은 바닥에서 0~1.8m라, 위로 1m 띄운 구로 잰다.
            Vector3 center = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(center, data.TriggerRadius, OverlapBuffer, data.DamageMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Health health = OverlapBuffer[i].GetComponentInParent<Health>();
                if (health != null && health.IsAlive) { return true; }
            }

            return false;
        }

        private void Explode()
        {
            Vector3 center = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(center, data.BlastRadius, OverlapBuffer, data.DamageMask, QueryTriggerInteraction.Ignore);

            // 한 좀비의 여러 부위 콜라이더가 잡혀도 한 번만 다치게 한다.
            HitTargets.Clear();
            for (int i = 0; i < count; i++)
            {
                Health health = OverlapBuffer[i].GetComponentInParent<Health>();
                if (health == null || !health.IsAlive || !HitTargets.Add(health)) { continue; }

                Vector3 offset = health.transform.position - transform.position;
                offset.y = 0f;
                float damage = data.GetDamage(offset.magnitude);
                if (damage > 0f) { health.TakeDamage(new DamageInfo(damage, BodyPart.Body, DamageKind.Explosion, transform.position)); }
            }

            NoiseBus.Emit(transform.position, data.NoiseRadius);
            if (data.ExplosionPrefab != null)
            {
                ExplosionEffect effect = Instantiate(data.ExplosionPrefab, transform.position, Quaternion.identity);
                effect.Play(data.BlastRadius);
            }

            Debug.Log($"[{nameof(LandMine)}] 쾅 — {HitTargets.Count}마리 맞음", this);
            Destroy(gameObject);
        }

        private void TickBlink(float deltaTime)
        {
            if (blinkLight == null) { return; }

            float speed = fuseRemaining >= 0f ? FuseBlinkSpeedUp : 1f;
            blinkRemaining -= deltaTime * speed;
            if (blinkRemaining > 0f) { return; }

            blinkRemaining = data.BlinkInterval * 0.5f;
            // 준비 전엔 꺼 둔다 → 놓은 직후 불이 들어오는 것으로 준비됐다는 걸 알 수 있다.
            blinkLight.enabled = armRemaining <= 0f && !blinkLight.enabled;
        }

        /// <summary>point에서 minSpacing 안에 다른 지뢰가 있는지.</summary>
        public static bool IsTooCloseToOther(Vector3 point, float minSpacing)
        {
            foreach (LandMine mine in ActiveMines)
            {
                Vector3 offset = mine.transform.position - point;
                offset.y = 0f;
                if (offset.sqrMagnitude < minSpacing * minSpacing) { return true; }
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null) { return; }

            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, data.TriggerRadius);
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, data.BlastRadius);
        }
    }
}
