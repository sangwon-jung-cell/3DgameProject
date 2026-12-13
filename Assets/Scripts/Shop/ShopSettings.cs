using UnityEngine;

namespace Allike.Shop
{
    /// <summary>
    /// 웨이브 사이 상점에서 파는 것들 중 총이 아닌 것의 가격과 양. 총·탄약 가격은 각 GunData에 있다.
    /// 지뢰·포탑을 몇 개까지 들 수 있는지는 MineData·TurretData에 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopSettings", menuName = "Allike/Shop Settings")]
    public class ShopSettings : ScriptableObject
    {
        [Header("HP 회복")]
        [Tooltip("한 번 사면 오르는 HP (최대 HP를 넘지 않음)")]
        [Min(1f)]
        [SerializeField] private float healAmount = 25f;

        [Min(0)]
        [SerializeField] private int healPrice = 20;

        [Header("집 수리")]
        [Tooltip("한 번 사면 오르는 집 HP (최대 HP를 넘지 않음)")]
        [Min(1f)]
        [SerializeField] private float repairAmount = 200f;

        [Min(0)]
        [SerializeField] private int repairPrice = 30;

        [Header("설치물")]
        [Tooltip("지뢰 1개 가격")]
        [Min(0)]
        [SerializeField] private int minePrice = 25;

        [Tooltip("기관총 포탑 1개 가격")]
        [Min(0)]
        [SerializeField] private int turretPrice = 200;

        public float HealAmount => healAmount;
        public int HealPrice => healPrice;
        public float RepairAmount => repairAmount;
        public int RepairPrice => repairPrice;
        public int MinePrice => minePrice;
        public int TurretPrice => turretPrice;
    }
}
