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
            return Execute(skill, origin, caster, out _);
        }

        /// <summary>Execute와 같고, 맞힌 결과(누구라도 맞았는지·죽었는지)를 함께 알려 준다. 근접은 부위가 없어 머리는 늘 false.</summary>
        public int Execute(SkillData skill, Vector3 origin, GameObject caster, out HitConfirm confirm)
        {
            confirm = default;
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

                // 벽 너머는 때리지 않는다 (집 벽 너머의 플레이어 등). 창문처럼 뚫린 곳으로는 닿는다.
                // 이 콜라이더가 가려져도 같은 대상의 다른 부위(머리·다리)가 보이면 그쪽으로 맞는다.
                if (!IsInArc(skill, origin, hit, caster)) { continue; }
                if (IsBlocked(skill, origin, hit)) { continue; }

                // 같은 대상에 콜라이더가 여러 개여도 한 번만 때린다.
                if (!damagedTargets.Add(target)) { continue; }

                // 범위 공격은 부위를 가리지 않는다 → 몸통으로 치고 근접이라고 표시한다 (근접 처치 = 동전 1개).
                target.TakeDamage(new DamageInfo(skill.Damage, BodyPart.Body, DamageKind.Melee, skill.Slow, skill.SlowDuration, origin));
                confirm = confirm.Merge(new HitConfirm(true, false, !target.IsAlive));

                if (damagedTargets.Count >= maxTargets) { break; }
            }

            return damagedTargets.Count;
        }

        /// <summary>휘두른 쪽이 보는 방향의 부채꼴 안인지. 높이는 보지 않는다 (비탈에서도 맞게).</summary>
        private static bool IsInArc(SkillData skill, Vector3 origin, Collider hit, GameObject caster)
        {
            if (skill.ArcAngle >= 360f || caster == null) { return true; }

            Vector3 to = hit.bounds.center - origin, forward = caster.transform.forward;
            to.y = forward.y = 0f;
            return to.sqrMagnitude < Mathf.Epsilon || Vector3.Angle(forward, to) <= skill.ArcAngle * 0.5f;
        }

        /// <summary>시전 중심에서 콜라이더 중심까지 장애물이 막고 있는지. 장애물 레이어가 비어 있으면 막지 않는다.</summary>
        private static bool IsBlocked(SkillData skill, Vector3 origin, Collider hit)
        {
            if (skill.ObstacleMask.value == 0) { return false; }

            return Physics.Linecast(origin, hit.bounds.center, skill.ObstacleMask, QueryTriggerInteraction.Ignore);
        }
    }
}
