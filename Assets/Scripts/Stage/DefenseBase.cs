using System.Collections.Generic;
using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Stage
{
    /// <summary>
    /// 숲 가운데에서 지키는 집(거점). HP가 0이 되면 그 판은 진다 (WaveDirector가 Health.OnDied를 듣는다).
    /// 좀비는 집 둘레의 '두드리는 자리'(attackSpotsRoot의 자식) 중 하나로 가서 벽을 할퀸다.
    /// HP(Health)는 콜라이더가 없는 자식(HouseCore)에 둔다: 벽 콜라이더의 부모 줄에 Health가 있으면
    /// 플레이어 탄·근접이 벽에 맞을 때 GetComponentInParent로 집을 찾아 집이 깎이기 때문이다.
    /// 최대 HP는 WaveSettings에 있고 WaveDirector가 넣는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class DefenseBase : MonoBehaviour
    {
        /// <summary>나올 자리에서 가까운 두드리는 자리 이만큼 중 하나를 무작위로 고른다 → 같은 쪽에서 온 좀비가 한 점에 몰리지 않는다.</summary>
        private const int NearestSpotChoices = 4;

        /// <summary>두드리는 자리를 NavMesh 위로 옮길 때 찾는 거리 (m).</summary>
        private const float SpotSampleRadius = 1f;

        /// <summary>두드리는 자리가 하나도 없을 때 집 가운데에서 이만큼 떨어진 곳을 쓴다 (m).</summary>
        private const float FallbackSpotDistance = 5f;

        [Tooltip("집의 HP. 벽 콜라이더의 부모 줄이 아닌 곳(HouseCore)에 둔다 — 부모 줄에 있으면 플레이어 탄이 집을 깎는다")]
        [SerializeField] private Health health;

        [Tooltip("좀비가 서서 벽을 두드리는 자리들의 부모. 자식 하나가 한 자리. 문 앞은 비워 둔다 (문을 막지 않게)")]
        [SerializeField] private Transform attackSpotsRoot;

        private readonly List<Transform> spotBuffer = new List<Transform>();

        public Health Health => health;

        /// <summary>집 가운데 (바닥). 두드리는 좀비가 이쪽을 바라본다.</summary>
        public Vector3 Center => transform.position;

        /// <summary>
        /// from(좀비가 나온 자리)에서 가까운 두드리는 자리 중 하나를 NavMesh 위로 골라 준다.
        /// 숲 북쪽에서 나온 좀비는 북쪽 벽으로 간다.
        /// </summary>
        public Vector3 PickAttackPoint(Vector3 from)
        {
            spotBuffer.Clear();
            if (attackSpotsRoot != null)
            {
                foreach (Transform spot in attackSpotsRoot) { spotBuffer.Add(spot); }
            }

            Vector3 point;
            if (spotBuffer.Count == 0)
            {
                Vector3 away = from - Center;
                away.y = 0f;
                point = Center + (away.sqrMagnitude > Mathf.Epsilon ? away.normalized : Vector3.forward) * FallbackSpotDistance;
            }
            else
            {
                spotBuffer.Sort((a, b) => (a.position - from).sqrMagnitude.CompareTo((b.position - from).sqrMagnitude));
                int choices = Mathf.Min(NearestSpotChoices, spotBuffer.Count);
                point = spotBuffer[Random.Range(0, choices)].position;
            }

            return NavMesh.SamplePosition(point, out NavMeshHit hit, SpotSampleRadius, NavMesh.AllAreas) ? hit.position : point;
        }

        private void OnDrawGizmos()
        {
            if (attackSpotsRoot == null) { return; }

            // 주황 = 좀비가 서서 벽을 두드리는 자리
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            foreach (Transform spot in attackSpotsRoot) { Gizmos.DrawWireSphere(spot.position, 0.25f); }
        }
    }
}
