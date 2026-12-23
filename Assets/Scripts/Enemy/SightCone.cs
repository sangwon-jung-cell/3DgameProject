using UnityEngine;

namespace Allike.Enemy
{
    /// <summary>
    /// 눈앞 부채꼴 시야 판정: 거리 안 + 시야각 안 + 벽에 가리지 않음.
    /// 판정만 하는 순수 함수라 MonoBehaviour가 아니다 (SkillExecutor·HitscanShooter와 같은 역할).
    /// 높이는 보지 않는다 — 평평한 맵에서 수평으로만 본다.
    /// </summary>
    public static class SightCone
    {
        /// <summary>몸 기준점(가운데)에서 레이를 쏘고 받는 높이 (m). 바닥의 잔 굴곡에 시야가 막히지 않게 가슴 위로 올린다.</summary>
        private const float SightHeight = 0.4f;

        /// <summary>상대 몸 표면까지 닿도록 레이를 조금 더 길게 (m).</summary>
        private const float LineMargin = 0.5f;

        /// <param name="eye">눈 위치 (몸 중심)</param>
        /// <param name="forward">바라보는 방향. 수평 성분만 쓴다</param>
        /// <param name="target">볼 대상. 대상이나 그 자식 콜라이더에 시선이 먼저 닿아야 보인 것</param>
        /// <param name="range">시야 거리 (m)</param>
        /// <param name="fullAngle">부채꼴 전체 각도 (도). 정면 기준 좌우로 절반씩</param>
        /// <param name="sightMask">시선을 가리거나 받는 레이어 (벽 + 대상)</param>
        public static bool CanSee(Vector3 eye, Vector3 forward, Transform target, float range, float fullAngle,
            LayerMask sightMask)
        {
            if (target == null) { return false; }

            Vector3 toTarget = target.position - eye;
            Vector3 lineOfSight = toTarget;
            toTarget.y = 0f;

            float distance = toTarget.magnitude;
            if (distance > range) { return false; }

            // 붙어 있으면 방향을 따질 수 없다. 몸이 닿을 만큼 가까우면 본 것으로 친다.
            if (distance < Mathf.Epsilon) { return true; }

            forward.y = 0f;
            if (forward.sqrMagnitude > Mathf.Epsilon
                && Vector3.Angle(forward, toTarget) > fullAngle * 0.5f)
            {
                return false;
            }

            // 레이는 눈높이에서 상대 가슴 높이로, 비탈의 높낮이까지 따라 쏜다.
            // 수평으로 쏘면 비탈에선 땅에 박히거나 머리 위로 지나가 바로 앞도 못 본다.
            Vector3 from = eye + Vector3.up * SightHeight;
            float lineLength = lineOfSight.magnitude;
            Vector3 direction = lineOfSight / lineLength;

            // 대상까지 레이를 쏴서 대상보다 벽이 먼저 맞으면 가려진 것이다.
            if (!Physics.Raycast(from, direction, out RaycastHit hit, lineLength + LineMargin, sightMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            return hit.collider.transform.IsChildOf(target);
        }
    }
}
