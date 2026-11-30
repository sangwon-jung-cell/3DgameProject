using UnityEngine;
using UnityEngine.AI;

namespace Allike.Player
{
    /// <summary>
    /// 포인터가 가리키는 바닥 지점으로 NavMeshAgent를 보낸다 (디아블로식 클릭 이동).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerMover : MonoBehaviour
    {
        /// <summary>카메라에서 바닥을 찾을 때 쏘는 레이의 최대 길이 (m).</summary>
        private const float PickRayDistance = 300f;

        /// <summary>레이가 맞은 지점에서 이 반경 안의 NavMesh를 목적지로 삼는다 (m).</summary>
        private const float NavMeshSampleRadius = 2f;

        [SerializeField] private PlayerStats stats;
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("비워두면 Camera.main을 사용한다.")]
        [SerializeField] private Camera viewCamera;

        [Tooltip("클릭 지점을 찾을 때 레이가 맞출 레이어. 플레이어 자신은 제외해야 한다.")]
        [SerializeField] private LayerMask groundMask = ~0;

        private NavMeshAgent agent;

        /// <summary>현재 목적지로 이동 중인지. 애니메이션/연출 연결용.</summary>
        public bool IsMoving => agent != null && !agent.pathPending && agent.remainingDistance > agent.stoppingDistance;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            ApplyStats();
        }

        private void Update()
        {
            if (inputReader == null || !inputReader.IsMoveCommandHeld)
            {
                return;
            }

            if (TryGetPointerDestination(out Vector3 destination))
            {
                agent.SetDestination(destination);
            }
        }

        /// <summary>ScriptableObject의 튜닝값을 NavMeshAgent에 반영한다.</summary>
        private void ApplyStats()
        {
            if (stats == null)
            {
                Debug.LogWarning($"[{nameof(PlayerMover)}] {name}: PlayerStats가 없어 NavMeshAgent 기본값으로 움직입니다.", this);
                return;
            }

            agent.speed = stats.MoveSpeed;
            agent.angularSpeed = stats.AngularSpeed;
            agent.acceleration = stats.Acceleration;
            agent.stoppingDistance = stats.StoppingDistance;
        }

        /// <summary>
        /// 포인터 아래의 바닥 지점을 NavMesh 위의 좌표로 변환한다.
        /// 벽을 클릭한 경우에는 그 근처의 걸을 수 있는 지점으로 보정된다.
        /// </summary>
        private bool TryGetPointerDestination(out Vector3 destination)
        {
            destination = Vector3.zero;

            if (viewCamera == null || inputReader == null)
            {
                return false;
            }

            Ray ray = viewCamera.ScreenPointToRay(inputReader.PointerPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, PickRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, NavMeshSampleRadius, NavMesh.AllAreas))
            {
                return false;
            }

            destination = navHit.position;
            return true;
        }
    }
}
