using Allike.Combat;

namespace Allike.Economy
{
    /// <summary>
    /// 산 총과 1·2번 칸에 장착한 총 (저장 파일의 ownedGunIds·primaryGunId·secondaryGunId)을 GunData로 읽고 쓴다.
    /// 시작 권총(GunCatalog.StartingSecondary)은 사지 않아도 항상 가진 것으로 친다.
    /// </summary>
    public static class Loadout
    {
        /// <summary>이 총을 가졌는지. 시작 권총은 항상 가졌다.</summary>
        public static bool Owns(GunCatalog catalog, GunData gun)
        {
            if (catalog == null || gun == null) { return false; }
            if (gun == catalog.StartingSecondary) { return true; }

            return SaveFile.Current.ownedGunIds.Contains(gun.GunId);
        }

        /// <summary>
        /// 이 칸에 들고 나갈 총. 저장된 ID가 비었거나, 목록에 없거나, 칸이 안 맞거나, 갖지 않은 총이면 기본값으로 돌린다
        /// (1번 = 없음, 2번 = 시작 권총). 저장 파일을 손으로 고쳐도 이상한 총을 들지 않게 한다.
        /// </summary>
        public static GunData GetEquipped(GunCatalog catalog, WeaponSlot slot)
        {
            if (catalog == null) { return null; }

            SaveData save = SaveFile.Current;
            string id = slot == WeaponSlot.Primary ? save.primaryGunId : save.secondaryGunId;
            GunData gun = catalog.Find(id);

            if (gun != null && gun.Slot == slot && Owns(catalog, gun)) { return gun; }

            return slot == WeaponSlot.Secondary ? catalog.StartingSecondary : null;
        }

        /// <summary>가진 총을 그 총의 칸에 장착하고 저장한다. 갖지 않은 총이면 아무것도 하지 않는다.</summary>
        public static bool Equip(GunCatalog catalog, GunData gun)
        {
            if (!Owns(catalog, gun)) { return false; }

            SaveData save = SaveFile.Current;
            if (gun.Slot == WeaponSlot.Primary) { save.primaryGunId = gun.GunId; }
            else { save.secondaryGunId = gun.GunId; }

            SaveFile.Save();
            return true;
        }

        /// <summary>[테스트용] 동전 없이 총을 가진 것으로 만들고 장착한다. 에디터 메뉴(Give All Guns)에서 쓴다. 실제 구매는 GunShop.</summary>
        public static void GrantAndEquipForTesting(GunCatalog catalog, GunData gun)
        {
            if (catalog == null || gun == null || string.IsNullOrEmpty(gun.GunId)) { return; }

            if (gun != catalog.StartingSecondary && !SaveFile.Current.ownedGunIds.Contains(gun.GunId))
            {
                SaveFile.Current.ownedGunIds.Add(gun.GunId);
            }

            Equip(catalog, gun);
        }
    }
}
