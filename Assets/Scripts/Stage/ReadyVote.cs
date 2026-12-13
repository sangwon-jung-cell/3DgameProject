using System.Collections.Generic;

namespace Allike.Stage
{
    /// <summary>
    /// 다음 웨이브를 시작할지 정하는 준비 투표. 플레이어마다 준비(F)를 켜고 끈다.
    /// 과반수(절반 초과)가 준비하면 시작한다: 혼자 1/1, 둘이면 2/2, 셋이면 2/3.
    /// 지금은 혼자 하는 게임이라 플레이어 ID는 0 하나뿐이다. 나중에 멀티플레이를 붙이면 접속한 플레이어 수와 ID를 넘긴다.
    /// Unity 오브젝트 없이 동작하는 규칙이라 일반 C# 클래스로 둔다.
    /// </summary>
    public sealed class ReadyVote
    {
        private readonly HashSet<int> readyPlayers = new HashSet<int>();

        /// <summary>지금 준비한 플레이어 수.</summary>
        public int ReadyCount => readyPlayers.Count;

        /// <summary>players명 중 시작에 필요한 준비 수 (과반수).</summary>
        public static int RequiredFor(int players) => players <= 0 ? 1 : players / 2 + 1;

        public bool IsReady(int playerId) => readyPlayers.Contains(playerId);

        /// <summary>그 플레이어의 준비를 켜거나 끈다. 바뀐 뒤 준비 상태를 돌려준다.</summary>
        public bool Toggle(int playerId)
        {
            if (readyPlayers.Remove(playerId)) { return false; }

            readyPlayers.Add(playerId);
            return true;
        }

        /// <summary>나간 플레이어의 표를 뺀다 (멀티플레이용).</summary>
        public void Remove(int playerId) => readyPlayers.Remove(playerId);

        /// <summary>웨이브가 시작되면 모두 다시 준비 안 함으로.</summary>
        public void Clear() => readyPlayers.Clear();

        /// <summary>players명 중 과반수가 준비했는지.</summary>
        public bool HasMajority(int players) => players > 0 && readyPlayers.Count >= RequiredFor(players);
    }
}
