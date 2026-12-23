using System.Collections.Generic;
using Allike.Combat;
using Allike.Stage;
using UnityEngine;

namespace Allike.Loot
{
    /// <summary>
    /// 판을 시작할 때 줍는 물건을 놓는다. 자리는 TrailMap, 규칙은 LootSettings.
    /// - 길가: 탄약·구급상자·지뢰를 드문드문 (판마다 자리가 다르다)
    /// - 볼거리: 저마다 주무기 하나 + 덤. 어느 볼거리에 어떤 총이 있는지는 판마다 바뀐다
    /// </summary>
    [DisallowMultipleComponent]
    public class LootPlacer : MonoBehaviour
    {
        private const string ContainerName = "Loot";

        [SerializeField] private LootSettings settings;

        private Transform container;

        private void Start()
        {
            var map = FindAnyObjectByType<TrailMap>();
            if (settings == null || map == null)
            {
                Debug.LogError($"[{nameof(LootPlacer)}] {name}: LootSettings 또는 TrailMap이 없어 물건을 놓지 못합니다.", this);
                return;
            }

            container = new GameObject(ContainerName).transform;
            PlaceTrailLoot(map);
            PlaceAreaLoot(map);
            Debug.Log($"[{nameof(LootPlacer)}] 물건 {container.childCount}개 배치", this);
        }

        private void PlaceTrailLoot(TrailMap map)
        {
            List<Pickup> queue = Expand(settings.Trail);
            Shuffle(queue);
            List<Vector3> spots = SpotPicker.Pick(map.TrailLootSpots, queue.Count, Vector3.zero, 0f, settings.TrailSpacing);
            for (int i = 0; i < spots.Count; i++) { Place(queue[i], spots[i]); }
        }

        private void PlaceAreaLoot(TrailMap map)
        {
            var guns = new List<GunData>(settings.Weapons);
            Shuffle(guns);
            for (int i = 0; i < map.LootAreas.Count; i++)
            {
                var spots = new List<Vector3>(map.LootAreas[i].spots);
                if (spots.Count == 0) { continue; }

                // 첫 자리(상자·탁자 위)가 가장 눈에 띈다 → 총은 늘 거기에.
                if (guns.Count > 0 && settings.WeaponPrefab != null)
                {
                    Place(settings.WeaponPrefab, spots[0]).SetGun(guns[i % guns.Count]);
                    spots.RemoveAt(0);
                }

                Shuffle(spots);
                List<Pickup> extras = Expand(settings.AreaExtras);
                for (int k = 0; k < extras.Count && k < spots.Count; k++) { Place(extras[k], spots[k]); }
            }
        }

        private Pickup Place(Pickup prefab, Vector3 spot)
        {
            return Instantiate(prefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), container);
        }

        private static List<Pickup> Expand(IReadOnlyList<LootGroup> groups)
        {
            var list = new List<Pickup>();
            foreach (LootGroup group in groups)
            {
                for (int i = 0; i < group.count && group.prefab != null; i++) { list.Add(group.prefab); }
            }

            return list;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
