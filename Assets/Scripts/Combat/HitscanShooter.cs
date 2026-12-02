using Allike.Core;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔 1발의 판정만 담당한다: 퍼짐 적용 → 총구 위치 → 레이캐스트 → 데미지 → 예광선.
    /// MonoBehaviour가 아니므로 쏘는 쪽이 플레이어든 몬스터든 같은 규칙으로 쏜다 (SkillExecutor와 같은 역할).
    /// 언제 쏠지(쿨다운·탄약·조준)는 호출하는 쪽이 정한다.
    /// </summary>
    public static class HitscanShooter
    {
        /// <summary>
        /// 한 발 쏜다.
        /// </summary>
        /// <param name="gun">총 정의</param>
        /// <param name="bodyPosition">쏘는 몸의 중심</param>
        /// <param name="aimDirection">조준한 수평 방향 (정규화)</param>
        /// <param name="normalizedSpeed">쏘는 순간의 이동 속도 비율 (0 = 멈춤, 1 = 최고 속도). 퍼짐 크기를 정한다</param>
        /// <param name="extraSpreadAngle">이동 퍼짐에 더할 퍼짐 (도). 연사 퍼짐(GunData.GetSprayExtraAngle)을 넣는다. 없으면 0</param>
        /// <param name="tracer">예광선. null이면 그리지 않는다</param>
        /// <param name="hit">맞은 것. 아무것도 안 맞았으면 collider가 null</param>
        /// <returns>살아 있는 IDamageable에 데미지를 줬는지</returns>
        public static bool Fire(GunData gun, Vector3 bodyPosition, Vector3 aimDirection, float normalizedSpeed,
            float extraSpreadAngle, HitscanTracer tracer, out RaycastHit hit)
        {
            hit = default;
            if (gun == null) { return false; }

            // 실제 방향으로 판정하고 예광선도 그 방향을 그리므로 빗나간 게 화면에 보인다.
            Vector3 direction = ApplySpread(gun, aimDirection, normalizedSpeed, extraSpreadAngle);
            Vector3 muzzle = MuzzlePosition(gun, bodyPosition, direction);
            Vector3 endPoint = muzzle + direction * gun.Range;
            bool damaged = false;

            if (Physics.Raycast(muzzle, direction, out hit, gun.Range, gun.HitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(gun.Damage);
                    damaged = true;
                }
            }

            if (tracer != null) { tracer.Show(muzzle, endPoint); }

            return damaged;
        }

        /// <summary>
        /// 이동 속도로 정한 퍼짐 + 추가 퍼짐(연사)을 합친 최대 각도 안에서 조준 방향을 좌우(수평)로 무작위로 튼다.
        /// 최대 각도가 0이면 조준 방향 그대로다. 위아래 반동은 없다 (사격이 수평 히트스캔이라).
        /// </summary>
        public static Vector3 ApplySpread(GunData gun, Vector3 aimDirection, float normalizedSpeed, float extraSpreadAngle)
        {
            float maxAngle = gun.GetSpreadAngle(normalizedSpeed) + Mathf.Max(0f, extraSpreadAngle);
            if (maxAngle <= 0f) { return aimDirection; }

            float angle = Random.Range(-maxAngle, maxAngle);
            return Quaternion.AngleAxis(angle, Vector3.up) * aimDirection;
        }

        /// <summary>총구 위치. 몸 중심에서 앞·위로 조금 띄워 자기 콜라이더에 막히지 않게 한다.</summary>
        public static Vector3 MuzzlePosition(GunData gun, Vector3 bodyPosition, Vector3 direction)
        {
            return bodyPosition
                   + Vector3.up * gun.MuzzleHeightOffset
                   + direction * gun.MuzzleForward;
        }
    }
}
