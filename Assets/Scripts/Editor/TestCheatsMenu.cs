using Allike.Economy;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools
{
    /// <summary>
    /// 시험용 메뉴 (에디터 전용, Play 중에만). 동전 없이 상점·포탑·지뢰를 시험할 때 쓴다.
    /// 동전은 판마다 0부터라 판이 끝나면 사라진다 (저장 없음).
    /// </summary>
    public static class TestCheatsMenu
    {
        private const int GrantAmount = 500;

        [MenuItem("Allike/Test/Add 500 Coins")]
        private static void AddCoins()
        {
            Wallet.GrantForTesting(GrantAmount);
            Debug.Log($"[시험] 동전 {GrantAmount}개 추가 → {Wallet.Coins}");
        }

        [MenuItem("Allike/Test/Add 500 Coins", true)]
        private static bool AddCoinsValidate() => Application.isPlaying;
    }
}
