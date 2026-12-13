using System;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 이번 판에 가진 동전. 좀비를 잡아 주운 동전이 쌓이고, 웨이브 사이 상점에서 쓴다.
    /// 판을 넘어 남지 않는다 — 새 판(WaveDirector.Awake)마다 0부터 시작한다 (2026-12-13 타이틀 상점·저장을 없앰).
    /// 나중에 멀티플레이를 붙이면 플레이어마다 따로 가진다 (사용자 결정: 각자 지갑). 지금은 혼자라 static 하나다.
    /// </summary>
    public static class Wallet
    {
        private static int coins;

        /// <summary>지금 가진 동전.</summary>
        public static int Coins => coins;

        /// <summary>동전 수가 바뀔 때 발행. 인자는 바뀐 뒤의 Coins.</summary>
        public static event Action<int> OnCoinsChanged;

        /// <summary>주운 동전을 더한다.</summary>
        public static void Add(int amount)
        {
            if (amount <= 0) { return; }

            coins += amount;
            Notify();
        }

        /// <summary>살 수 있는지 (가진 동전 ≥ 가격).</summary>
        public static bool CanAfford(int amount) => amount >= 0 && amount <= coins;

        /// <summary>
        /// amount만큼 쓴다. 모자라면 아무것도 하지 않고 false.
        /// 상점의 각 상품이 사기 전에 스스로 부른다 (부르는 쪽을 믿지 않는다).
        /// </summary>
        public static bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) { return false; }
            if (amount == 0) { return true; }

            coins -= amount;
            Notify();
            return true;
        }

        /// <summary>새 판을 0부터. WaveDirector가 숲에 들어올 때 부른다.</summary>
        public static void ResetForNewRun()
        {
            coins = 0;
            Notify();
        }

        /// <summary>[테스트용] 동전을 바로 더한다. 에디터 메뉴(Allike → Test)에서 쓴다.</summary>
        public static void GrantForTesting(int amount) => Add(amount);

        private static void Notify() => OnCoinsChanged?.Invoke(coins);

        /// <summary>
        /// 이 프로젝트는 Play 들어갈 때 도메인을 다시 불러오지 않아 static 값이 지난 Play에서 남는다.
        /// Play를 시작할 때마다 동전과 구독자를 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            coins = 0;
            OnCoinsChanged = null;
        }
    }
}
