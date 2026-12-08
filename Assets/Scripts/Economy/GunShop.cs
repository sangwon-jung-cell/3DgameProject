using Allike.Combat;

namespace Allike.Economy
{
    /// <summary>상점에서 총 하나를 사려고 한 결과.</summary>
    public enum PurchaseResult
    {
        /// <summary>샀고, 그 총의 칸에 장착했다.</summary>
        Purchased,
        /// <summary>이미 가진 총이라 사지 않았다 (장착은 Loadout.Equip).</summary>
        AlreadyOwned,
        /// <summary>확정된 동전이 가격보다 적다.</summary>
        NotEnoughCoins,
        /// <summary>상점 목록(GunCatalog)에 없는 총이다.</summary>
        NotForSale,
    }

    /// <summary>
    /// 타이틀 화면 상점의 구매 규칙. 동전을 쓰고, 산 총 목록에 넣고, 그 칸에 바로 장착한 뒤 한 번에 저장한다.
    /// 화면(ShopMenu)은 결과만 보여주고 검사는 여기서 스스로 한다.
    /// </summary>
    public static class GunShop
    {
        /// <summary>지금 동전으로 이 총을 살 수 있는지 (이미 가졌으면 false).</summary>
        public static bool CanBuy(GunCatalog catalog, GunData gun)
        {
            return IsForSale(catalog, gun) && !Loadout.Owns(catalog, gun) && Wallet.BankedCoins >= gun.Price;
        }

        public static PurchaseResult TryBuy(GunCatalog catalog, GunData gun)
        {
            if (!IsForSale(catalog, gun)) { return PurchaseResult.NotForSale; }
            if (Loadout.Owns(catalog, gun)) { return PurchaseResult.AlreadyOwned; }
            if (!Wallet.TrySpend(gun.Price)) { return PurchaseResult.NotEnoughCoins; }

            SaveFile.Current.ownedGunIds.Add(gun.GunId);

            // 산 총은 바로 든다. Equip이 저장하므로 동전·산 총·장착이 한 번에 파일에 들어간다.
            Loadout.Equip(catalog, gun);
            return PurchaseResult.Purchased;
        }

        private static bool IsForSale(GunCatalog catalog, GunData gun)
        {
            return catalog != null && gun != null && !string.IsNullOrEmpty(gun.GunId) && catalog.Find(gun.GunId) == gun;
        }
    }
}
