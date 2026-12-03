using System.Collections.Generic;
using Allike.Core;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 스킬 1회 시전의 히트 판정만 담당한다.
    /// MonoBehaviour가 아니므로 시전자가 플레이어든 몬스터든 그대로 재사용할 수 있다.
    /// 인스턴스를 재사용하면 시전할 때마다 배열을 새로 잡지 않는다.
    /// </summary>
    public class SkillExecutor
    {
        /// <summary>
        /// 대상 하나에 콜라이더가 몇 개쯤 있다고 보고 버퍼를 잡을지. 몬스터는 머리·몸통·다리 3개라
        /// 버퍼를 대상 수만큼만 잡으면 콜라이더가 먼저 차서 대상 수 한도보다 적게 때린다.
        /// </summary>
        private const int CollidersPerTarget = 4;

        private readonly Collider[] hitBuffer;
        private readonly int maxTargets;

        /// <summary>콜라이더가 여러 개인 대상을 중복으로 때리지 않기 위한 집합.</summary>
        private readonly HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        public SkillExecutor(int maxTargets)
        {
            this.maxTargets = Mathf.Max(1, maxTargets);
            hitBuffer = new Collider[this.maxTargets * CollidersPerTarget];
        }

        /// <summary>
        /// origin을 중심으로 한 원형 범위를 때린다.
        /// </summary>
        /// <param name="skill">사용할 스킬 정의</param>
        /// <param name="origin">히트 판정의 중심 (보통 시전자 위치)</param>
        /// <param name="caster">시전자. 자기 자신은 맞지 않도록 제외한다. null이면 제외하지 않는다</param>
        /// <returns>실제로 데미지를 받은 대상 수</returns>
        public int Execute(SkillData skill, Vector3 origin, GameObject caster)
        {
            if (skill == null) { return 0; }

            damagedTargets.Clear();

            int found = Physics.OverlapSphereNonAlloc(
                origin, skill.Radius, hitBuffer, skill.TargetMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < found; i++)
            {
                Collider hit = hitBuffer[i];
                if (hit == null) { continue; }

                // 시전자 자신과 그 자식은 제외. IsChildOf는 자기 자신에도 true다.
                if (caster != null && hit.transform.IsChildOf(caster.transform)) { continue; }

                // 콜라이더가 자식에 달려 있어도 본체의 Health를 찾는다.
                IDamageable target = hit.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) { continue; }

                // 같은 대상에 콜라이더가 여러 개여도 한 번만 때린다.
                if (!damagedTargets.Add(target)) { continue; }

                // 범위 공격은 부위를 가리지 않는다 → 몸통으로 치고 근접이라고 표시한다 (근접 처치 = 동전 1개).
                target.TakeDamage(new DamageInfo(skill.Damage, BodyPart.Body, DamageKind.Melee));

                if (damagedTargets.Count >= maxTargets) { break; }
            }

            return damagedTargets.Count;
        }
    }
}
