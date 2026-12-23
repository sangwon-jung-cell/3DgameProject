using System;
using Allike.Core;
using Allike.Defense;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Player
{
    /// <summary>
    /// 주운 지뢰를 들고 있다가, G를 누르면 조준한 바닥에 놓는다.
    /// 놓을 곳: 눈에서 시선 방향으로 placeRange 안에 닿은 평평한 바닥 중 NavMesh 위.
    /// 너무 멀거나, 벽·하늘을 보고 있거나, 다른 지뢰와 너무 가깝거나, 이미 최대 수가 놓여 있으면 놓지 않고 알림만 띄운다.
    /// 언제든(싸우는 중에도) 놓을 수 있다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerDeployer : MonoBehaviour
    {
        /// <summary>바닥으로 칠 면의 최소 기울기 (법선의 y). 0.7이면 약 45°까지.</summary>
        private const float MinFloorNormalY = 0.7f;

        /// <summary>닿은 점에서 NavMesh를 찾는 거리 (m). 땅 위 바로 그 자리여야 한다.</summary>
        private const float NavMeshSnapDistance = 0.5f;

        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("놓을 지뢰 프리팹 (LandMine)")]
        [SerializeField] private LandMine minePrefab;

        [Tooltip("지뢰 규칙 (들고 다닐 수·최대 설치 수·간격)")]
        [SerializeField] private MineData mineData;

        [Tooltip("눈에서 이 거리(m) 안의 바닥에만 놓을 수 있다")]
        [Min(1f)]
        [SerializeField] private float placeRange = 5f;

        [Tooltip("조준 레이가 닿는 레이어 (Default = 땅·나무·바위)")]
        [SerializeField] private LayerMask placementMask = 1;

        private PlayerMover mover;
        private Health health;
        private Transform deployedContainer;

        public int MinesCarried { get; private set; }

        public MineData MineData => mineData;

        /// <summary>들고 있는 지뢰 수가 바뀌었다 (HUD).</summary>
        public event Action OnInventoryChanged;

        private void Awake()
        {
            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
            mover = GetComponent<PlayerMover>();
            health = GetComponent<Health>();

            if (inputReader == null || mover == null || minePrefab == null || mineData == null)
            {
                Debug.LogError($"[{nameof(PlayerDeployer)}] {name}: 입력·이동·지뢰 연결 중 빠진 게 있어 설치할 수 없습니다.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (health != null && !health.IsAlive) { return; }

            if (inputReader.WasPlaceMinePressedThisFrame) { TryPlaceMine(); }
        }

        /// <summary>지뢰를 더 들 수 있는지.</summary>
        public bool CanCarryMoreMines => MinesCarried < mineData.MaxCarried;


        /// <summary>얻은 지뢰를 넣는다. 들고 다닐 수 있는 만큼만. 실제로 넣은 수를 돌려준다.</summary>
        public int AddMines(int count)
        {
            int added = Mathf.Clamp(count, 0, mineData.MaxCarried - MinesCarried);
            if (added <= 0) { return 0; }

            MinesCarried += added;
            OnInventoryChanged?.Invoke();
            return added;
        }

        private void TryPlaceMine()
        {
            if (MinesCarried <= 0) { GameMessage.Post("NO MINES", GameMessage.Tone.Warning); return; }
            if (LandMine.Active.Count >= mineData.MaxActive) { GameMessage.Post($"MINE LIMIT ({mineData.MaxActive})", GameMessage.Tone.Warning); return; }
            if (!TryFindPlacePoint(out Vector3 point)) { return; }
            if (LandMine.IsTooCloseToOther(point, mineData.MinSpacing)) { GameMessage.Post("TOO CLOSE TO ANOTHER MINE", GameMessage.Tone.Warning); return; }

            Instantiate(minePrefab, point, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), GetContainer());
            MinesCarried--;
            OnInventoryChanged?.Invoke();
            GameMessage.Post("MINE PLACED", GameMessage.Tone.Good);
        }

        /// <summary>조준한 곳이 놓을 수 있는 바닥이면 그 NavMesh 위 점을 준다. 아니면 알림을 띄우고 false.</summary>
        private bool TryFindPlacePoint(out Vector3 point)
        {
            point = default;

            if (!Physics.Raycast(mover.EyePosition, mover.LookDirection, out RaycastHit hit, placeRange, placementMask, QueryTriggerInteraction.Ignore))
            {
                GameMessage.Post("AIM AT THE GROUND NEARBY", GameMessage.Tone.Warning);
                return false;
            }

            if (hit.normal.y < MinFloorNormalY || !NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, NavMeshSnapDistance, NavMesh.AllAreas))
            {
                GameMessage.Post("CAN'T PLACE THERE", GameMessage.Tone.Warning);
                return false;
            }

            point = navHit.position;
            return true;
        }

        /// <summary>놓은 지뢰를 모아 둘 빈 오브젝트 (계층 창을 어지럽히지 않게).</summary>
        private Transform GetContainer()
        {
            if (deployedContainer == null) { deployedContainer = new GameObject("Deployed").transform; }
            return deployedContainer;
        }
    }
}
