using System.Collections.Generic;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 플레이어가 가질 수 있는 총 전체와 시작 권총. 저장 파일의 총 ID를 GunData로 바꿀 때 여기서 찾는다.
    /// 상점(커밋 33)도 이 목록을 판다. 몬스터 총은 넣지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "GunCatalog", menuName = "Allike/Gun Catalog")]
    public class GunCatalog : ScriptableObject
    {
        [Tooltip("플레이어용 총 전부. 각 총의 Gun Id가 겹치면 안 된다")]
        [SerializeField] private List<GunData> guns = new List<GunData>();

        [Tooltip("처음부터 가진 2번 칸 권총. 사지 않아도 항상 가진 것으로 친다")]
        [SerializeField] private GunData startingSecondary;

        public IReadOnlyList<GunData> Guns => guns;
        public GunData StartingSecondary => startingSecondary;

        /// <summary>ID로 총을 찾는다. 없으면 null (저장 파일에 지금은 없는 총 ID가 남아 있을 수 있다).</summary>
        public GunData Find(string gunId)
        {
            if (string.IsNullOrEmpty(gunId)) { return null; }

            foreach (GunData gun in guns)
            {
                if (gun != null && gun.GunId == gunId) { return gun; }
            }

            return null;
        }

        private void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (GunData gun in guns)
            {
                if (gun == null) { continue; }

                if (string.IsNullOrEmpty(gun.GunId))
                {
                    Debug.LogWarning($"[{nameof(GunCatalog)}] {gun.name}의 Gun Id가 비어 있어 저장할 수 없습니다.", gun);
                }
                else if (!seen.Add(gun.GunId))
                {
                    Debug.LogWarning($"[{nameof(GunCatalog)}] Gun Id '{gun.GunId}'가 겹칩니다 ({gun.name}).", gun);
                }
            }

            if (startingSecondary != null && !guns.Contains(startingSecondary))
            {
                Debug.LogWarning($"[{nameof(GunCatalog)}] 시작 권총 {startingSecondary.name}이 목록에 없습니다.", this);
            }
        }
    }
}
