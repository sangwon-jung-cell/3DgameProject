using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 스킬 1개의 정의. 시전자 주변 원형 범위를 때리는 근접 공격 형태로 고정이다.
    /// 플레이어·몬스터 어느 쪽이든 같은 정의를 쓸 수 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "SkillData", menuName = "Allike/Skill Data")]
    public class SkillData : ScriptableObject
    {
        [Tooltip("로그·UI 표시용 이름")]
        [SerializeField] private string displayName = "휘두르기";

        [Header("위력")]
        [Min(0f)]
        [SerializeField] private float damage = 15f;

        [Tooltip("시전자를 중심으로 한 히트 반경 (m)")]
        [Min(0.1f)]
        [SerializeField] private float radius = 3f;

        [Tooltip("앞쪽 부채꼴의 전체 각도 (°). 360이면 사방")]
        [Range(10f, 360f)]
        [SerializeField] private float arcAngle = 360f;

        [Tooltip("맞은 대상을 잠깐 느리게 하는 비율 (0 = 안 느려짐)")]
        [Range(0f, 1f)]
        [SerializeField] private float slow;

        [Tooltip("느려졌다가 원래 속도로 돌아오는 시간 (초)")]
        [Min(0f)]
        [SerializeField] private float slowDuration;

        [Tooltip("한 번에 때릴 수 있는 최대 대상 수. 히트 판정 버퍼 크기를 겸한다")]
        [Min(1)]
        [SerializeField] private int maxTargets = 16;

        [Header("사용")]
        [Tooltip("재사용 대기시간 (초)")]
        [Min(0f)]
        [SerializeField] private float cooldown = 0.6f;

        [Tooltip("히트 판정 대상 레이어. 시전자 자신은 레이어와 무관하게 항상 제외된다")]
        [SerializeField] private LayerMask targetMask = ~0;

        [Tooltip("이 레이어(보통 Default = 벽·나무·바위)가 시전자와 대상 사이를 막으면 맞지 않는다. 0(Nothing)이면 검사하지 않는다 (벽 너머로도 맞음)")]
        [SerializeField] private LayerMask obstacleMask = 0;

        [Header("연출")]
        [Tooltip("슬라이스 범위 밖. 비워둔다")]
        [SerializeField] private GameObject effectPrefab;

        public string DisplayName => displayName;
        public float Damage => damage;
        public float Radius => radius;
        public int MaxTargets => maxTargets;
        public float ArcAngle => arcAngle;
        public float Slow => slow;
        public float SlowDuration => slowDuration;
        public float Cooldown => cooldown;
        public LayerMask TargetMask => targetMask;
        public LayerMask ObstacleMask => obstacleMask;
        public GameObject EffectPrefab => effectPrefab;
    }
}
