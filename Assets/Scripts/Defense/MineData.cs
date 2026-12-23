using UnityEngine;

namespace Allike.Defense
{
    /// <summary>
    /// 지뢰 한 종류의 튜닝값. 좀비가 밟으면(triggerRadius 안) 잠깐 뒤 터져 둘레의 좀비에게 거리에 따라 데미지를 준다.
    /// 플레이어·집은 다치지 않는다 (같이 하는 게임이라 아군 피해 없음).
    /// </summary>
    [CreateAssetMenu(fileName = "MineData", menuName = "Allike/Defense/Mine Data")]
    public class MineData : ScriptableObject
    {
        [Header("설치")]
        [Tooltip("한 번에 들고 다닐 수 있는 지뢰 수")]
        [Min(1)]
        [SerializeField] private int maxCarried = 10;

        [Tooltip("숲에 동시에 깔려 있을 수 있는 지뢰 수")]
        [Min(1)]
        [SerializeField] private int maxActive = 15;

        [Tooltip("다른 지뢰와 이보다 가까이는 못 놓는다 (m). 한곳에 몰아 한 번에 다 터지지 않게")]
        [Min(0f)]
        [SerializeField] private float minSpacing = 1.2f;

        [Tooltip("놓고 나서 이 시간이 지나야 밟혀도 터진다 (초)")]
        [Min(0f)]
        [SerializeField] private float armDelay = 1f;

        [Header("터짐")]
        [Tooltip("좀비 몸이 지뢰 중심에서 이 거리(m, 수평) 안에 들어오면 밟은 것")]
        [Min(0.1f)]
        [SerializeField] private float triggerRadius = 1f;

        [Tooltip("밟힌 뒤 터지기까지 (초). 짧게 삑 하는 틈")]
        [Min(0f)]
        [SerializeField] private float fuseDelay = 0.2f;

        [Tooltip("폭발 반경 (m). 이 안의 좀비가 다친다")]
        [Min(0.5f)]
        [SerializeField] private float blastRadius = 4.5f;

        [Tooltip("폭발 한가운데의 데미지. 일반 좀비 HP 150, 덩치 700")]
        [Min(0f)]
        [SerializeField] private float maxDamage = 400f;

        [Tooltip("폭발 반경 가장자리의 데미지. 가운데에서 가장자리로 갈수록 줄어든다")]
        [Min(0f)]
        [SerializeField] private float minDamage = 100f;

        [Tooltip("터질 때 좀비가 듣는 거리 (m)")]
        [Min(0f)]
        [SerializeField] private float noiseRadius = 50f;

        [Tooltip("폭발에 다치는 레이어 (Enemy)")]
        [SerializeField] private LayerMask damageMask;

        [Tooltip("좀비가 밟았는지 찾는 간격 (초). 매 프레임 찾지 않아도 충분하다")]
        [Min(0.02f)]
        [SerializeField] private float scanInterval = 0.08f;

        [Header("연출")]
        [Tooltip("터질 때 만드는 폭발 연출 (불덩이·빛·소리)")]
        [SerializeField] private ExplosionEffect explosionPrefab;

        [Tooltip("평소 빨간 불이 깜빡이는 간격 (초). 밟히면 빨라진다")]
        [Min(0.05f)]
        [SerializeField] private float blinkInterval = 0.8f;

        public float NoiseRadius => noiseRadius;
        public int MaxCarried => maxCarried;
        public int MaxActive => maxActive;
        public float MinSpacing => minSpacing;
        public float ArmDelay => armDelay;
        public float TriggerRadius => triggerRadius;
        public float FuseDelay => fuseDelay;
        public float BlastRadius => blastRadius;
        public LayerMask DamageMask => damageMask;
        public float ScanInterval => scanInterval;
        public ExplosionEffect ExplosionPrefab => explosionPrefab;
        public float BlinkInterval => blinkInterval;

        /// <summary>폭발 중심에서 distance(m) 떨어진 대상이 받는 데미지. 반경 밖이면 0.</summary>
        public float GetDamage(float distance)
        {
            if (distance > blastRadius) { return 0f; }
            return Mathf.Lerp(maxDamage, minDamage, Mathf.Clamp01(distance / blastRadius));
        }
    }
}
