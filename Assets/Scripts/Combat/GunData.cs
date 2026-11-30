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
        public LayerMask HitMask => hitMask;
        public float MuzzleHeightOffset => muzzleHeightOffset;
        public float MuzzleForward => muzzleForward;
    }
}
