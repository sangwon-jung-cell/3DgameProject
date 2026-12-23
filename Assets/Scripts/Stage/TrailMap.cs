using System.Collections.Generic;
using UnityEngine;

namespace Allike.Stage
{
    /// <summary>
    /// 맵이 알려 주는 자리들: 탈출 지점, 좀비가 서 있을 만한 곳. 맵을 만드는 도구(Rebuild Mountain)가 채운다.
    /// 규칙(EscapeDirector)은 맵 모양을 모르고 이것만 읽는다 → 다른 맵을 만들어도 이것만 채우면 된다.
    /// </summary>
    [DisallowMultipleComponent]
    public class TrailMap : MonoBehaviour
    {
        [Tooltip("여기에 닿으면 탈출")]
        [SerializeField] private Transform exit;

        [Tooltip("길을 따라 놓인 좀비 후보 자리들. 판마다 이 중 일부만 골라 쓴다")]
        [SerializeField] private List<Vector3> zombieSpots = new List<Vector3>();

        public Transform Exit => exit;
        public IReadOnlyList<Vector3> ZombieSpots => zombieSpots;

        /// <summary>맵 생성 도구가 부른다.</summary>
        public void SetUp(Transform exitPoint, List<Vector3> spots)
        {
            exit = exitPoint;
            zombieSpots = spots;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.3f, 0.2f, 0.9f);
            foreach (Vector3 spot in zombieSpots) { Gizmos.DrawWireSphere(spot + Vector3.up, 0.6f); }

            if (exit == null) { return; }
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.9f);
            Gizmos.DrawWireSphere(exit.position, 3f);
        }
    }
}
