using System;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 가진 동전. 확정된 몫(저장 파일)과 이번 판에서 주운 미확정 몫으로 나뉜다.
    /// - 줍기(Add)는 미확정 몫에 더한다
    /// - 마지막 웨이브까지 깨면(살아 나가면) ConfirmPending → 확정 몫으로 옮기고 파일에 저장
    /// - 죽으면 DiscardPending → 이번 판 몫을 전부 버린다
    /// 판 도중에 게임을 끄면 미확정 몫은 저장되지 않으니 자연히 사라진다.
    /// 씬을 넘어 유지돼야 해서 MonoBehaviour 싱글톤 대신 static으로 둔다.
    /// </summary>
    public static class Wallet
    {
        private static int pendingCoins;

        /// <summary>확정된 동전 (저장 파일에 있는 수).</summary>
        public static int BankedCoins => SaveFile.Current.coins;

        /// <summary>이번 판에서 주웠지만 아직 확정되지 않은 동전.</summary>
        public static int PendingCoins => pendingCoins;

        /// <summary>화면에 보여줄 동전 = 확정 + 미확정.</summary>
        public static int Coins => BankedCoins + pendingCoins;

        /// <summary>동전 수가 바뀔 때 발행. 인자는 바뀐 뒤의 Coins.</summary>
        public static event Action<int> OnCoinsChanged;

        /// <summary>주운 동전. 이번 판을 끝까지 살아 나가기 전까지는 미확정이다.</summary>
        public static void Add(int amount)
        {
            if (amount <= 0) { return; }

            pendingCoins += amount;
            Notify();
        }

        /// <summary>살아 나왔다(마지막 웨이브 클리어). 미확정 몫을 확정하고 저장한다.</summary>
        public static void ConfirmPending()
        {
            if (pendingCoins <= 0) { return; }

            SaveFile.Current.coins += pendingCoins;
            pendingCoins = 0;
            SaveFile.Save();
            Notify();
        }

        /// <summary>미확정 몫을 버린다. 버린 수를 돌려준다.</summary>
        public static int DiscardPending()
        {
            int discarded = pendingCoins;
            if (discarded <= 0) { return 0; }

            pendingCoins = 0;
            Notify();
            return discarded;
        }

        /// <summary>
        /// 확정된 동전에서 amount만큼 쓴다. 모자라면 아무것도 하지 않고 false.
        /// 저장은 부르는 쪽이 한다 — 구매처럼 동전과 함께 바뀌는 것(산 총 목록)을 한 번에 저장하려고.
        /// 미확정 몫은 쓸 수 없다 (상점은 타이틀에만 있어 그때 미확정 몫은 늘 0이다).
        /// </summary>
        public static bool TrySpend(int amount)
        {
            if (amount < 0 || amount > BankedCoins) { return false; }
            if (amount == 0) { return true; }

            SaveFile.Current.coins -= amount;
            Notify();
            return true;
        }

        /// <summary>[테스트용] 확정 몫에 바로 더하고 저장한다. 에디터 메뉴에서 쓴다.</summary>
        public static void GrantForTesting(int amount)
        {
            if (amount <= 0) { return; }

            SaveFile.Current.coins += amount;
            SaveFile.Save();
            Notify();
        }

        /// <summary>[테스트용] 저장 파일을 지우고 동전을 0으로. 에디터 메뉴에서 쓴다.</summary>
        public static void ResetAllForTesting()
        {
            pendingCoins = 0;
            SaveFile.DeleteAndReset();
            Notify();
        }

        private static void Notify() => OnCoinsChanged?.Invoke(Coins);

        /// <summary>
        /// 이 프로젝트는 Play 들어갈 때 도메인을 다시 불러오지 않아 static 값이 지난 Play에서 남는다.
        /// Play를 시작할 때마다 미확정 몫과 구독자를 비운다. 확정 몫은 SaveFile이 파일에서 다시 읽는다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            pendingCoins = 0;
            OnCoinsChanged = null;
        }
    }
}
