using UnityEngine;
using UnityEngine.AI;

namespace Allike.Stage
{
    /// <summary>
    /// 웨이브 적이 나올 자리를 고른다: 맵 가장자리 띠의 아무 데서나, 플레이어에게서 충분히 멀고, 되도록 시야 밖,
    /// 그리고 플레이어까지 NavMesh 길이 이어진 곳. 길이 끊긴 나무 사이 틈에서 나오면 갇혀서 웨이브가 끝나지 않는다.
    /// </summary>
    public static class EdgeSpawnPicker
    {
        /// <summary>한 번 고를 때 해 보는 횟수. 다 실패하면 다음 프레임에 다시 시도한다.</summary>
        private const int MaxAttempts = 40;

        /// <summary>이 횟수까지는 시야 안 자리를 건너뛴다. 그 뒤로는 멀기만 하면 받아들인다.</summary>
        private const int ViewAvoidAttempts = 25;

        /// <summary>무작위로 찍은 점에서 이 거리 안의 NavMesh 위로 옮긴다 (m).</summary>
        private const float SampleRadius = 2f;

        /// <summary>
        /// 플레이어 위치에서 NavMesh를 찾는 거리 (m). 몸 기준점이 땅에서 1m 떠 있고 점프하면 1.15m 더 뜨므로 넉넉히.
        /// </summary>
        private const float PlayerSampleRadius = 3f;

        private const int SideCount = 4;

        private static readonly NavMeshPath ReusablePath = new NavMeshPath();

        public static bool TryPick(WaveSettings settings, Vector3 playerPosition, Vector3 playerForward, out Vector3 spawnPoint)
        {
            spawnPoint = Vector3.zero;
            if (settings == null) { return false; }

            Vector3 flatForward = new Vector3(playerForward.x, 0f, playerForward.z);
            bool hasForward = flatForward.sqrMagnitude > Mathf.Epsilon;

            if (!NavMesh.SamplePosition(playerPosition, out NavMeshHit playerOnMesh, PlayerSampleRadius, NavMesh.AllAreas))
            {
                return false;
            }

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                Vector3 candidate = RandomEdgePoint(settings);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, SampleRadius, NavMesh.AllAreas)) { continue; }

                Vector3 toSpawn = hit.position - playerPosition;
                toSpawn.y = 0f;
                if (toSpawn.magnitude < settings.MinSpawnDistance) { continue; }

                bool inView = hasForward && Vector3.Angle(flatForward, toSpawn) < settings.AvoidViewHalfAngle;
                if (inView && attempt < ViewAvoidAttempts) { continue; }

                if (!NavMesh.CalculatePath(hit.position, playerOnMesh.position, NavMesh.AllAreas, ReusablePath) ||
                    ReusablePath.status != NavMeshPathStatus.PathComplete)
                {
                    continue;
                }

                spawnPoint = hit.position;
                return true;
            }

            return false;
        }

        /// <summary>정사각형 맵의 네 변 중 하나를 고르고, 그 변에서 안쪽으로 띠 폭만큼 들어온 무작위 점.</summary>
        private static Vector3 RandomEdgePoint(WaveSettings settings)
        {
            float half = settings.MapHalfSize;
            float along = Random.Range(-half, half);
            float inset = Random.Range(settings.EdgeInsetMin, settings.EdgeInsetMax);
            float edge = half - inset;

            switch (Random.Range(0, SideCount))
            {
                case 0: return new Vector3(along, 0f, edge);   // 북
                case 1: return new Vector3(along, 0f, -edge);  // 남
                case 2: return new Vector3(edge, 0f, along);   // 동
                default: return new Vector3(-edge, 0f, along); // 서
            }
        }
    }
}
