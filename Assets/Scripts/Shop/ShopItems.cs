using Allike.Combat;
using Allike.Core;
using Allike.Economy;
using Allike.Player;
using UnityEngine;

namespace Allike.Shop
{
    /// <summary>상점 상품이 어느 칸(열)에 들어가는지.</summary>
    public enum ShopCategory
    {
        Weapon,
        Ammo,
        Supply
    }

    /// <summary>지금 이 상품을 살 수 있는지.</summary>
    public enum ShopAvailability
    {
        /// <summary>살 수 있다.</summary>
        Buyable,
        /// <summary>동전이 모자란다.</summary>
        TooExpensive,
        /// <summary>돈과 상관없이 지금은 못 산다 (이미 가짐, 가득 참 등). 이유는 BlockedReason.</summary>
        Blocked
    }

    /// <summary>상품이 손댈 대상들. 상점 화면이 숲에 들어올 때 한 번 찾아 넘긴다.</summary>
    public sealed class ShopContext
    {
        public PlayerGunner Gunner;
        public Health PlayerHealth;
        public PlayerDeployer Deployer;

        /// <summary>지킬 집의 HP. 집이 없는 씬이면 null.</summary>
        public Health HouseHealth;

        public ShopSettings Settings;
    }

    /// <summary>
    /// 상점 상품 하나. 이름·설명·가격과 '지금 살 수 있는지'를 알려 주고, 사기(TryBuy)는 스스로 다시 검사한다 (부르는 쪽을 믿지 않는다).
    /// 문구는 영어로 쓴다 — TMP 기본 폰트에 한글 글리프가 없다.
    /// </summary>
    public abstract class ShopItem
    {
        protected readonly ShopContext Context;

        protected ShopItem(ShopContext context)
        {
            Context = context;
        }

        public abstract ShopCategory Category { get; }
        public abstract string Title { get; }

        /// <summary>둘째 줄 설명 (성능·지금 상태).</summary>
        public abstract string Detail { get; }

        public abstract int Price { get; }

        /// <summary>Blocked일 때 버튼에 보일 짧은 이유 (OWNED, FULL, MAX 등).</summary>
        public virtual string BlockedReason => string.Empty;

        /// <summary>돈과 상관없이 지금 살 수 있는 상태인지 (이미 가짐·가득 참이면 false).</summary>
        protected abstract bool IsPurchasable { get; }

        /// <summary>실제로 주는 일. 돈은 이미 빠졌다.</summary>
        protected abstract void Deliver();

        public ShopAvailability Availability
        {
            get
            {
                if (!IsPurchasable) { return ShopAvailability.Blocked; }
                return Wallet.CanAfford(Price) ? ShopAvailability.Buyable : ShopAvailability.TooExpensive;
            }
        }

        /// <summary>살 수 있으면 동전을 내고 받는다. 못 사면 아무것도 바뀌지 않고 false.</summary>
        public bool TryBuy()
        {
            if (!IsPurchasable) { return false; }
            if (!Wallet.TrySpend(Price)) { return false; }

            Deliver();
            Debug.Log($"[Shop] {Title} 구매 ({Price}) → 남은 동전 {Wallet.Coins}");
            return true;
        }

        protected bool IsPlayerAlive => Context.PlayerHealth == null || Context.PlayerHealth.IsAlive;
    }

    /// <summary>주무기(1번 칸) 하나. 사면 원래 주무기를 버리고 바로 든다.</summary>
    public sealed class GunItem : ShopItem
    {
        private readonly GunData gun;

        public GunItem(ShopContext context, GunData gun) : base(context)
        {
            this.gun = gun;
        }

        public GunData Gun => gun;
        public override ShopCategory Category => ShopCategory.Weapon;
        public override string Title => gun.DisplayName.ToUpperInvariant();
        public override int Price => gun.Price;

        public override string Detail
        {
            get
            {
                string mode = gun.PelletsPerShot > 1 ? $"{gun.PelletsPerShot} PELLETS" : gun.IsAutomatic ? "AUTO" : "SEMI";
                float perSecond = gun.Cooldown > 0f ? 1f / gun.Cooldown : 0f;
                return $"DMG {gun.HeadDamage:0}/{gun.Damage:0}  {mode} {perSecond:0.#}/s  MAG {gun.MagazineSize}  AMMO {gun.StartingTotalAmmo}";
            }
        }

        public override string BlockedReason => "EQUIPPED";

        protected override bool IsPurchasable => IsPlayerAlive && Context.Gunner.GetGun(WeaponSlot.Primary) != gun;

        protected override void Deliver() => Context.Gunner.EquipPrimary(gun);
    }

    /// <summary>한 칸(주무기·권총) 총의 탄약 한 묶음. 예비 탄으로 들어간다.</summary>
    public sealed class AmmoItem : ShopItem
    {
        private readonly WeaponSlot slot;

        public AmmoItem(ShopContext context, WeaponSlot slot) : base(context)
        {
            this.slot = slot;
        }

        private GunData Gun => Context.Gunner.GetGun(slot);

        public override ShopCategory Category => ShopCategory.Ammo;

        public override string Title => Gun != null ? $"{Gun.DisplayName.ToUpperInvariant()} AMMO +{Gun.AmmoPackSize}" : "PRIMARY AMMO";

        public override string Detail => Gun != null
            ? $"RESERVE {Context.Gunner.GetReserve(slot)} / {Gun.MaxReserveAmmo}   (MAG {Context.Gunner.GetMagazine(slot)})"
            : "BUY A PRIMARY WEAPON FIRST";

        public override int Price => Gun != null ? Gun.AmmoPackPrice : 0;

        public override string BlockedReason => Gun == null ? "-" : "FULL";

        protected override bool IsPurchasable => IsPlayerAlive && Gun != null && !Context.Gunner.IsReserveFull(slot);

        protected override void Deliver() => Context.Gunner.AddReserveAmmo(slot, Gun.AmmoPackSize);
    }

    /// <summary>플레이어 HP 회복.</summary>
    public sealed class HealItem : ShopItem
    {
        public HealItem(ShopContext context) : base(context) { }

        public override ShopCategory Category => ShopCategory.Supply;
        public override string Title => $"HEAL +{Context.Settings.HealAmount:0} HP";
        public override string Detail => $"HP {Mathf.CeilToInt(Context.PlayerHealth.CurrentHealth)} / {Mathf.CeilToInt(Context.PlayerHealth.MaxHealth)}";
        public override int Price => Context.Settings.HealPrice;
        public override string BlockedReason => "FULL";
        protected override bool IsPurchasable => IsPlayerAlive && !Context.PlayerHealth.IsFull;
        protected override void Deliver() => Context.PlayerHealth.Heal(Context.Settings.HealAmount);
    }

    /// <summary>지킬 집 수리.</summary>
    public sealed class RepairItem : ShopItem
    {
        public RepairItem(ShopContext context) : base(context) { }

        public override ShopCategory Category => ShopCategory.Supply;
        public override string Title => $"REPAIR HOUSE +{Context.Settings.RepairAmount:0}";
        public override string Detail => $"HOUSE {Mathf.CeilToInt(Context.HouseHealth.CurrentHealth)} / {Mathf.CeilToInt(Context.HouseHealth.MaxHealth)}";
        public override int Price => Context.Settings.RepairPrice;
        public override string BlockedReason => "FULL";
        protected override bool IsPurchasable => IsPlayerAlive && Context.HouseHealth.IsAlive && !Context.HouseHealth.IsFull;
        protected override void Deliver() => Context.HouseHealth.Heal(Context.Settings.RepairAmount);
    }

    /// <summary>지뢰 1개. G로 놓는다.</summary>
    public sealed class MineItem : ShopItem
    {
        public MineItem(ShopContext context) : base(context) { }

        public override ShopCategory Category => ShopCategory.Supply;
        public override string Title => "LAND MINE";
        public override string Detail => $"PLACE WITH [G]   CARRYING {Context.Deployer.MinesCarried} / {Context.Deployer.MineData.MaxCarried}";
        public override int Price => Context.Settings.MinePrice;
        public override string BlockedReason => "MAX";
        protected override bool IsPurchasable => IsPlayerAlive && Context.Deployer.CanCarryMoreMines;
        protected override void Deliver() => Context.Deployer.AddMines(1);
    }

    /// <summary>기관총 포탑 1개. T로 놓는다.</summary>
    public sealed class TurretItem : ShopItem
    {
        public TurretItem(ShopContext context) : base(context) { }

        public override ShopCategory Category => ShopCategory.Supply;
        public override string Title => "MACHINE GUN TURRET";
        public override string Detail => $"PLACE WITH [T]   CARRYING {Context.Deployer.TurretsCarried} / {Context.Deployer.TurretData.MaxCarried}";
        public override int Price => Context.Settings.TurretPrice;
        public override string BlockedReason => "MAX";
        protected override bool IsPurchasable => IsPlayerAlive && Context.Deployer.CanCarryMoreTurrets;
        protected override void Deliver() => Context.Deployer.AddTurrets(1);
    }
}
