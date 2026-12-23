using System;
using System.Collections.Generic;
using Allike.Combat;
using UnityEngine;

namespace Allike.Loot
{
    /// <summary>물건 한 종류와 개수.</summary>
    [Serializable]
    public class LootGroup
    {
        public Pickup prefab;

        [Min(0)] public int count = 1;
    }

    /// <summary>한 판에 길에 놓이는 물건의 규칙. LootPlacer가 읽는다.</summary>
    [CreateAssetMenu(fileName = "LootSettings", menuName = "Allike/Loot Settings")]
    public class LootSettings : ScriptableObject
    {
        [Header("길가")]
        [Tooltip("길을 따라 흩어 놓는 물건들")]
        [SerializeField] private List<LootGroup> trail = new List<LootGroup>();

        [Tooltip("길가 물건끼리 떨어져 있는 거리 (m). 자리가 모자라면 조금씩 줄인다")]
        [Min(0f)]
        [SerializeField] private float trailSpacing = 38f;

        [Header("막다른 길 끝의 볼거리 (야영지·전망대·산장·돌탑)")]
        [Tooltip("볼거리마다 주무기 하나를 놓는다. 총은 이 목록에서 겹치지 않게 섞는다")]
        [SerializeField] private Pickup weaponPrefab;
        [SerializeField] private List<GunData> weapons = new List<GunData>();

        [Tooltip("주무기 말고 볼거리마다 함께 놓는 물건들")]
        [SerializeField] private List<LootGroup> areaExtras = new List<LootGroup>();

        public IReadOnlyList<LootGroup> Trail => trail;
        public float TrailSpacing => trailSpacing;
        public Pickup WeaponPrefab => weaponPrefab;
        public IReadOnlyList<GunData> Weapons => weapons;
        public IReadOnlyList<LootGroup> AreaExtras => areaExtras;
    }
}
