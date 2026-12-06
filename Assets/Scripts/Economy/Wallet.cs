using System;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 가진 동전 수. 씬을 넘어 유지돼야 해서 MonoBehaviour 싱글톤 대신 static으로 둔다.
    /// 지금(커밋 30)은 게임을 끄면 사라진다. 파일 저장, 스테이지 클리어 때 확정, 죽으면 그 스테이지 몫을 되돌리는 건 커밋 31에서 넣는다.
    /// </summary>
    public static class Wallet
    {
        public static int Coins { get; private set; }

        /// <summary>동전 수가 바뀔 때 발행. 인자는 바뀐 뒤의 동전 수.</summary>
        public static event Action<int> OnCoinsChanged;

        public static void Add(int amount)
        {
            if (amount <= 0) { return; }

            Coins += amount;
            OnCoinsChanged?.Invoke(Coins);
        }

        /// <summary>
        /// 이 프로젝트는 Play 들어갈 때 도메인을 다시 불러오지 않아(Enter Play Mode Options) static 값이 지난 Play에서 남는다.
        /// Play를 시작할 때마다 비운다. (커밋 31부터는 여기서 저장 파일을 불러온다)
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            Coins = 0;
            OnCoinsChanged = null;
        }
    }
}
