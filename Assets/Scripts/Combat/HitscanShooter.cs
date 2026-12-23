using Allike.Core;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔 1발의 판정만 담당한다: 퍼짐 적용 → 레이캐스트 → 데미지 → 예광선.
    /// MonoBehaviour가 아니므로 쏘는 쪽이 플레이어든 몬스터든 같은 규칙으로 쏜다 (SkillExecutor와 같은 역할).
    /// 언제 쏠지(쿨다운·탄약·조준)와 어디서 쏠지(총구 또는 1인칭 눈)는 호출하는 쪽이 정한다.
    /// 탄은 3D로 날아간다: 퍼짐은 조준 방향 둘레의 원뿔 안에서 위아래·좌우 모두로 튄다.
    /// 사거리 제한은 없다. 탄은 무언가(벽·적·플레이어)에 닿을 때까지 날아간다.
    /// </summary>
    public static class HitscanShooter
    {
        /// <summary>판정 레이의 길이. 사거리 제한이 없으므로 끝이 없다 (벽에 닿으면 거기서 막힌다).</summary>
        private const float MaxShotDistance = Mathf.Infinity;

        /// <summary>아무것도 맞지 않았을 때(하늘로 쏨) 예광선을 그리는 길이 (m). 스테이지(약 60m)보다 넉넉히 길게.</summary>
        private const float MissTracerLength = 200f;

        /// <summary>한 발 쏜다. 예광선은 탄이 나간 곳(origin)에서 그린다.</summary>
        public static HitConfirm Fire(GunData gun, Vector3 origin, Vector3 aimDirection, float movementSpreadAngle,
            float extraSpreadAngle, HitscanTracer tracer, out RaycastHit hit)
        {
            return Fire(gun, origin, aimDirection, movementSpreadAngle, extraSpreadAngle, tracer, origin, out hit);
        }

        /// <summary>
        /// 한 발 쏜다.
        /// </summary>
        /// <param name="gun">총 정의</param>
        /// <param name="origin">탄이 출발하는 점. 보통 MuzzlePosition, 1인칭 플레이어는 눈 위치</param>
        /// <param name="aimDirection">조준한 방향 (3D, 정규화). 몬스터는 수평, 플레이어는 고개 각도까지 들어 있다</param>
        /// <param name="movementSpreadAngle">
        /// 쏘는 순간의 움직임으로 정해진 퍼짐 (도). 쏘는 쪽이 GunData.GetSpreadAngle로 구한다
        /// (몬스터는 이동 속도만, 플레이어는 점프·착지까지 따짐)
        /// </param>
        /// <param name="extraSpreadAngle">이동 퍼짐에 더할 퍼짐 (도). 연사 퍼짐(GunData.GetSprayExtraAngle)을 넣는다. 없으면 0</param>
        /// <param name="tracer">예광선. null이면 그리지 않는다</param>
        /// <param name="tracerStart">
        /// 예광선을 그리기 시작할 점. 판정은 origin에서 한다.
        /// 1인칭은 눈에서 쏘므로 눈에서 그리면 선이 화면 정중앙의 점으로만 보인다 → 총 위치쯤에서 그린다
        /// </param>
        /// <param name="hit">맞은 것. 아무것도 안 맞았으면 collider가 null</param>
        /// <returns>살아 있는 IDamageable에 데미지를 줬는지, 머리였는지, 그 탄에 죽었는지</returns>
        public static HitConfirm Fire(GunData gun, Vector3 origin, Vector3 aimDirection, float movementSpreadAngle,
            float extraSpreadAngle, HitscanTracer tracer, Vector3 tracerStart, out RaycastHit hit)
        {
            hit = default;
            if (gun == null) { return default; }

            // 실제 방향으로 판정하고 예광선도 그 방향을 그리므로 빗나간 게 화면에 보인다.
            Vector3 direction = ApplySpread(aimDirection, movementSpreadAngle + Mathf.Max(0f, extraSpreadAngle));
            Vector3 endPoint = origin + direction * MissTracerLength;
            HitConfirm confirm = default;

            if (Physics.Raycast(origin, direction, out hit, MaxShotDistance, gun.HitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;

                // 부위 콜라이더(HitZone)는 자식에 있고 Health는 본체에 있다. 데미지는 맞은 부위로 정하고, 부위도 같이 넘긴다.
                // 감속(태깅)도 같이 싣는다. 쓸지는 받는 쪽이 정한다 (지금은 몬스터만 느려진다).
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    BodyPart part = HitZone.Resolve(hit.collider);
                    target.TakeDamage(new DamageInfo(gun.GetDamage(part), part, DamageKind.Gun,
                        gun.GetTagSlow(hit.distance), gun.TagDuration, origin));
                    confirm = new HitConfirm(true, part == BodyPart.Head, !target.IsAlive);
                }
            }

            if (tracer != null) { tracer.Show(tracerStart, endPoint); }

            return confirm;
        }

        /// <summary>
        /// 최대 각도(움직임 퍼짐 + 연사 퍼짐)를 반지름으로 하는 원뿔 안에서 조준 방향을 무작위로 튼다.
        /// 원 안에서 고르게 뽑으므로 위아래·좌우가 같은 확률로 벗어난다. 최대 각도가 0이면 조준 방향 그대로다.
        /// </summary>
        public static Vector3 ApplySpread(Vector3 aimDirection, float maxAngle)
        {
            if (maxAngle <= 0f || aimDirection.sqrMagnitude < Mathf.Epsilon) { return aimDirection; }

            // x = 좌우(요), y = 위아래(피치) 벗어남 (도)
            Vector2 offset = Random.insideUnitCircle * maxAngle;

            // 고개 각도는 ±85°로 묶여 있어 조준 방향이 수직이 되지 않는다 → LookRotation이 뒤집히지 않는다.
            Quaternion aim = Quaternion.LookRotation(aimDirection, Vector3.up);
            return aim * Quaternion.Euler(-offset.y, offset.x, 0f) * Vector3.forward;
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
