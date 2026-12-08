using Allike.Combat;
using Allike.Economy;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools
{
    /// <summary>
    /// 저장 파일 테스트용 메뉴 (Allike → Save). 에디터에서만 있다 (Editor 폴더).
    /// Play 중에 써도 되고, 멈춘 상태에서 써도 다음 Play에 반영된다.
    /// </summary>
    public static class SaveDataMenu
    {
        private const string Root = "Allike/Save/";
        private const int TestGrantAmount = 100;

        [MenuItem(Root + "Log Save Contents")]
        private static void LogContents()
        {
            string where = SaveFile.Exists ? SaveFile.FilePath : $"{SaveFile.FilePath} (아직 없음)";
            Debug.Log($"[저장] {where}\n{JsonUtility.ToJson(SaveFile.Current, true)}\n미확정 동전: {Wallet.PendingCoins}");
        }

        [MenuItem(Root + "Reveal Save File")]
        private static void Reveal()
        {
            EditorUtility.RevealInFinder(SaveFile.Exists ? SaveFile.FilePath : Application.persistentDataPath);
        }

        [MenuItem(Root + "Add 100 Coins")]
        private static void Grant()
        {
            Wallet.GrantForTesting(TestGrantAmount);
            Debug.Log($"[저장] 동전 {TestGrantAmount}개 추가 → {Wallet.BankedCoins}");
        }

        [MenuItem(Root + "Give All Guns (Equip Best)")]
        private static void GiveAllGuns()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(GunCatalog));
            if (guids.Length == 0)
            {
                Debug.LogWarning("[저장] GunCatalog 에셋이 없습니다.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<GunCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
            foreach (GunData gun in catalog.Guns)
            {
                Loadout.GrantAndEquipForTesting(catalog, gun);
            }

            Debug.Log($"[저장] 총 {catalog.Guns.Count}개를 모두 갖고 장착했습니다 (목록 뒤쪽 총이 그 칸에 남음). 다음 스테이지 시작부터 적용됩니다.\n{JsonUtility.ToJson(SaveFile.Current, true)}");
        }

        [MenuItem(Root + "Reset Save (Delete File)")]
        private static void ResetSave()
        {
            if (!EditorUtility.DisplayDialog("저장 초기화", "저장 파일을 지우고 동전·산 총을 모두 처음 상태로 되돌립니다. 되돌릴 수 없습니다.", "지우기", "취소"))
            {
                return;
            }

            Wallet.ResetAllForTesting();
            Debug.Log("[저장] 저장 파일을 지우고 처음 상태로 되돌렸습니다.");
        }
    }
}
