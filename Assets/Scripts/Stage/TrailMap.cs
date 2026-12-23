using System;
using System.Collections.Generic;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>줍는 물건을 놓을 수 있는 볼거리 하나 (야영지·전망대·산장·돌탑). 자리는 물건 밑바닥이 닿는 점.</summary>
    [Serializable]
    public class LootArea
    {
        public string name;
        public List<Vector3> spots = new List<Vector3>();

        public LootArea() { }

        public LootArea(string name, List<Vector3> spots)
        {
            this.name = name;
            this.spots = spots;
        }
    }

    /// <summary>
    /// 맵이 알려 주는 자리들: 탈출 지점, 좀비가 서 있을 만한 곳, 물건이 놓일 곳. 맵을 만드는 도구(Rebuild Mountain)가 채운다.
    /// 규칙(EscapeDirector·LootPlacer)은 맵 모양을 모르고 이것만 읽는다 → 다른 맵을 만들어도 이것만 채우면 된다.
    /// </summary>
    [DisallowMultipleComponent]
    public class TrailMap : MonoBehaviour
    {
        [Tooltip("여기에 닿으면 탈출")]
        [SerializeField] private Transform exit;

        [Tooltip("길을 따라 놓인 좀비 후보 자리들. 판마다 이 중 일부만 골라 쓴다")]
        [SerializeField] private List<Vector3> zombieSpots = new List<Vector3>();

        [Tooltip("좀비가 모여 있는 곳(옛길·볼거리 둘레)의 후보 자리들. 길보다 빽빽하게 놓는다")]
        [SerializeField] private List<Vector3> denSpots = new List<Vector3>();

        [Tooltip("길가에 물건이 떨어져 있을 만한 자리들")]
        [SerializeField] private List<Vector3> trailLootSpots = new List<Vector3>();

        [Tooltip("막다른 길 끝의 볼거리들. 좋은 물건이 여기 놓인다")]
        [SerializeField] private List<LootArea> lootAreas = new List<LootArea>();

        public Transform Exit => exit;
        public IReadOnlyList<Vector3> ZombieSpots => zombieSpots;
        public IReadOnlyList<Vector3> DenSpots => denSpots;
        public IReadOnlyList<Vector3> TrailLootSpots => trailLootSpots;
        public IReadOnlyList<LootArea> LootAreas => lootAreas;

        /// <summary>맵 생성 도구가 부른다.</summary>
        public void SetUp(Transform exitPoint, List<Vector3> zombies, List<Vector3> dens, List<Vector3> trailLoot, List<LootArea> areas)
        {
            exit = exitPoint;
            zombieSpots = zombies;
            denSpots = dens;
            trailLootSpots = trailLoot;
            lootAreas = areas;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.3f, 0.2f, 0.9f);
            foreach (Vector3 spot in zombieSpots) { Gizmos.DrawWireSphere(spot + Vector3.up, 0.6f); }

            Gizmos.color = new Color(0.9f, 0.1f, 0.6f, 0.9f);
            foreach (Vector3 spot in denSpots) { Gizmos.DrawWireSphere(spot + Vector3.up, 0.8f); }

            Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.9f);
            foreach (Vector3 spot in trailLootSpots) { Gizmos.DrawWireCube(spot + Vector3.up * 0.2f, Vector3.one * 0.4f); }

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            foreach (LootArea area in lootAreas)
            {
                foreach (Vector3 spot in area.spots) { Gizmos.DrawWireCube(spot + Vector3.up * 0.2f, Vector3.one * 0.4f); }
            }

            if (exit == null) { return; }
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            Gizmos.DrawWireSphere(exit.position, 3f);
        }
    }
}
