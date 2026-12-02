using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔 총기 1정의 정의. 발사 즉시 레이캐스트로 판정하고, 예광선으로 방향만 보여준다.
    /// 범위 공격인 SkillData와 판정 방식이 달라 별도 타입으로 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "GunData", menuName = "Allike/Gun Data")]
    public class GunData : ScriptableObject
    {
        [SerializeField] private string displayName = "권총";

        [Header("위력")]
        [Min(0f)]
        [SerializeField] private float damage = 20f;

        [Tooltip("탄이 닿는 최대 거리 (m). 몬스터 발견 거리(14m)보다 길면 먼저 쏠 수 있다")]
        [Min(1f)]
        [SerializeField] private float range = 20f;

        [Header("사용")]
        [Min(0f)]
        [SerializeField] private float cooldown = 1f;

        [Tooltip("탄이 맞을 수 있는 레이어. 벽·장애물도 포함해야 탄이 막힌다")]
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("명중")]
        [Tooltip("멈춰 있을 때 탄이 좌우로 벗어날 수 있는 최대 각도 (도). 0이면 조준한 곳으로 정확히 간다")]
        [Range(0f, 45f)]
        [SerializeField] private float stationarySpreadAngle = 0f;

        [Tooltip("걷는 속도 구간에서 탄이 좌우로 벗어날 수 있는 최대 각도 (도)")]
        [Range(0f, 45f)]
        [SerializeField] private float walkingSpreadAngle = 3f;

        [Tooltip("달리는 속도 구간에서 탄이 좌우로 벗어날 수 있는 최대 각도 (도)")]
        [Range(0f, 45f)]
        [SerializeField] private float movingSpreadAngle = 15f;

        [Tooltip("속도 비율(현재 ÷ 최고 속도)이 이 값 이하면 멈춘 것과 똑같이 정확하다. 발로란트 근사치 0.275 (최고 속도의 27.5%)")]
        [Range(0f, 1f)]
        [SerializeField] private float accurateSpeedRatio = 0.275f;

        [Tooltip("속도 비율이 이 값 이하면 걷기 퍼짐, 넘으면 달리기 퍼짐. 쏘는 쪽의 걷기 속도 비율보다 조금 크게 둔다 (플레이어 걷기 4.1 ÷ 달리기 6.75 ≈ 0.61)")]
        [Range(0f, 1f)]
        [SerializeField] private float walkSpeedRatio = 0.65f;

        [Header("탄약")]
        [Tooltip("탄창 1개에 들어가는 탄 수")]
        [Min(1)]
        [SerializeField] private int magazineSize = 8;

        [Tooltip("시작할 때 가진 총 탄약 수 (장전된 탄창 포함). 24발이면 8발 장전 + 예비 16발")]
        [Min(0)]
        [SerializeField] private int startingTotalAmmo = 24;

        [Tooltip("재장전에 걸리는 시간 (초). 이 동안에는 쏠 수 없다")]
        [Min(0.1f)]
        [SerializeField] private float reloadDuration = 1.2f;

        [Header("총구")]
        [Tooltip("몸 중심에서 위아래로 얼마나 떨어진 곳에서 쏘는지 (m). 0이면 몬스터 캡슐 중심과 같은 높이라 수평 사격이 정확히 맞는다")]
        [SerializeField] private float muzzleHeightOffset = 0f;

        [Tooltip("총구가 몸 중심에서 앞으로 얼마나 나와 있는지 (m). 자기 콜라이더에 막히지 않을 만큼은 필요하다")]
        [Min(0f)]
        [SerializeField] private float muzzleForward = 0.6f;

        public string DisplayName => displayName;
        public float Damage => damage;
        public float Range => range;
        public float Cooldown => cooldown;
        public int MagazineSize => magazineSize;
        public int StartingTotalAmmo => startingTotalAmmo;
        public float ReloadDuration => reloadDuration;
        public LayerMask HitMask => hitMask;
        public float StationarySpreadAngle => stationarySpreadAngle;
        public float WalkingSpreadAngle => walkingSpreadAngle;
        public float MovingSpreadAngle => movingSpreadAngle;

        /// <summary>
        /// 이동 속도 비율(0 = 멈춤, 1 = 최고 속도)에 따른 최대 퍼짐 각도 (도). 발로란트식 3단계다.
        /// 정확 구간(accurateSpeedRatio 이하)이면 멈춘 것과 같고, 걷기 구간이면 걷기 퍼짐, 그 위는 달리기 퍼짐.
        /// 그래서 완전히 서지 않아도 충분히 느려진 순간부터 정확하다 (멈춰 쏘기·카운터 스트레이핑).
        /// 총의 성질이라 여기 둔다. 실제 무작위 각도는 이 범위 안에서 뽑는다.
        /// </summary>
        public float GetSpreadAngle(float normalizedSpeed)
        {
            float ratio = Mathf.Clamp01(normalizedSpeed);

            if (ratio <= accurateSpeedRatio) { return stationarySpreadAngle; }
            if (ratio <= walkSpeedRatio) { return walkingSpreadAngle; }
            return movingSpreadAngle;
        }
        public float MuzzleHeightOffset => muzzleHeightOffset;
        public float MuzzleForward => muzzleForward;
    }
}
