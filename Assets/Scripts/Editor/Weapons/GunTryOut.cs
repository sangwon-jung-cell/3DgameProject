using Allike.Combat;
using Allike.Player;
using UnityEditor;
using UnityEngine;

namespace Allike.EditorTools.Weapons
{
    /// <summary>
    /// 에디터에서 총을 하나씩 들어 보는 시험용 메뉴. 줍는 것과 같은 길(PlayerGunner.EquipPrimary)로 주고 예비 탄까지 채운다.
    /// Play 중에만 눌린다. 게임 중엔 커서가 잠겨 있으므로 Esc로 일시정지한 뒤 고른다.
    /// </summary>
    public static class GunTryOut
    {
        private const string MenuRoot = "Allike/Weapon/Try In Play/";
        private const string GunFolder = "Assets/Data/Skills";

        [MenuItem(MenuRoot + "Pistol", priority = 100)]
        private static void TryPistol() => Hold("Pistol");

        [MenuItem(MenuRoot + "SMG", priority = 101)]
        private static void TrySmg() => Hold("SMG");

        [MenuItem(MenuRoot + "Shotgun", priority = 102)]
        private static void TryShotgun() => Hold("Shotgun");

        [MenuItem(MenuRoot + "Rifle", priority = 103)]
        private static void TryRifle() => Hold("Rifle");

        [MenuItem(MenuRoot + "Sniper", priority = 104)]
        private static void TrySniper() => Hold("Sniper");

        [MenuItem(MenuRoot + "Pistol", true)]
        [MenuItem(MenuRoot + "SMG", true)]
        [MenuItem(MenuRoot + "Shotgun", true)]
        [MenuItem(MenuRoot + "Rifle", true)]
        [MenuItem(MenuRoot + "Sniper", true)]
        private static bool CanTry() => Application.isPlaying && Object.FindAnyObjectByType<PlayerGunner>() != null;

        private static void Hold(string gunName)
        {
            var gun = AssetDatabase.LoadAssetAtPath<GunData>($"{GunFolder}/Gun_{gunName}.asset");
            var gunner = Object.FindAnyObjectByType<PlayerGunner>();
            if (gun == null || gunner == null)
            {
                Debug.LogError($"[{nameof(GunTryOut)}] {gunName}: 총 데이터나 플레이어를 찾지 못했습니다.");
                return;
            }

            // 권총은 늘 2번 칸에 있으니 바꿔 들기만 한다.
            if (gun.Slot == WeaponSlot.Primary) { gunner.EquipPrimary(gun); }
            else { gunner.TrySwitchTo(gun.Slot); }

            gunner.AddReserveAmmo(gun.Slot, gun.MaxReserveAmmo);
        }
    }
}
