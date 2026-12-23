using System.Text;
using Allike.Combat;
using Allike.Core;
using Allike.Player;
using UnityEngine;

namespace Allike.Loot
{
    /// <summary>줍는 물건의 종류.</summary>
    public enum PickupKind
    {
        /// <summary>들고 있는 총마다 탄 한 묶음(GunData.AmmoPackSize)씩.</summary>
        Ammo,
        /// <summary>그 자리에서 HP를 회복한다.</summary>
        Medkit,
        /// <summary>지뢰 몇 개.</summary>
        Mine,
        /// <summary>주무기. 들고 있던 주무기는 버린다. 같은 총이면 탄으로 바뀐다.</summary>
        Weapon,
    }

    /// <summary>
    /// 길에 놓인 물건 하나. E로 줍는다 (PlayerInteractor). 지금 필요 없으면(탄 가득·HP 가득) 줍지 않고 남겨 둔다 → 나중에 돌아와 주울 수 있다.
    /// </summary>
    [DisallowMultipleComponent]
    public class Pickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private PickupKind kind;

        [Tooltip("구급상자 = 회복량, 지뢰 = 개수. 탄약·총은 쓰지 않는다")]
        [Min(0)]
        [SerializeField] private int amount = 1;

        [Tooltip("총을 눕혀 놓을 자리 (총 줍기만). 모델은 GunData의 1인칭 모델을 쓴다")]
        [SerializeField] private Transform modelAnchor;

        private static readonly WeaponSlot[] Slots = { WeaponSlot.Secondary, WeaponSlot.Primary };

        public PickupKind Kind => kind;

        /// <summary>총 줍기일 때 어떤 총인지. 놓을 때 SetGun으로 정한다.</summary>
        public GunData Gun { get; private set; }

        /// <summary>어떤 총인지 정하고 그 총의 모델을 바닥에 눕혀 놓는다.</summary>
        public void SetGun(GunData gun)
        {
            Gun = gun;
            if (gun == null || gun.ViewModelPrefab == null || modelAnchor == null) { return; }

            GameObject model = Instantiate(gun.ViewModelPrefab, modelAnchor, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // 1인칭 모델은 Weapon 레이어(손에 든 총 전용 카메라)라, 세상에 놓을 땐 이 물건의 레이어로 바꿔야 보인다.
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true)) { part.gameObject.layer = gameObject.layer; }

            var reloadMotion = model.GetComponent<ViewModelReloadMotion>();
            if (reloadMotion != null) { reloadMotion.enabled = false; }
        }

        public string GetPrompt(GameObject user, out bool canUse)
        {
            canUse = true;
            switch (kind)
            {
                case PickupKind.Ammo:
                    canUse = NeedsAmmo(user.GetComponent<PlayerGunner>());
                    return canUse ? "AMMO" : "AMMO FULL";

                case PickupKind.Medkit:
                    var health = user.GetComponent<Health>();
                    canUse = health != null && !health.IsFull;
                    return canUse ? $"MEDKIT  +{amount} HP" : "HP FULL";

                case PickupKind.Mine:
                    var deployer = user.GetComponent<PlayerDeployer>();
                    canUse = deployer != null && deployer.CanCarryMoreMines;
                    return canUse ? $"MINE x{amount}" : "MINES FULL";

                default:
                    return WeaponPrompt(user.GetComponent<PlayerGunner>(), out canUse);
            }
        }

        public bool TryInteract(GameObject user)
        {
            GetPrompt(user, out bool canUse);
            if (!canUse) { return false; }

            string message = Give(user);
            if (message == null) { return false; }

            GameMessage.Post(message, GameMessage.Tone.Good);

            // Destroy는 프레임 끝에 일어난다. 같은 프레임에 두 번 줍지 않게 먼저 끈다.
            gameObject.SetActive(false);
            Destroy(gameObject);
            return true;
        }

        private string Give(GameObject user)
        {
            switch (kind)
            {
                case PickupKind.Ammo:
                    return GiveAmmo(user.GetComponent<PlayerGunner>());

                case PickupKind.Medkit:
                    return $"+{Mathf.RoundToInt(user.GetComponent<Health>().Heal(amount))} HP";

                case PickupKind.Mine:
                    return $"+{user.GetComponent<PlayerDeployer>().AddMines(amount)} MINE  [G] TO PLACE";

                default:
                    var gunner = user.GetComponent<PlayerGunner>();
                    if (gunner.GetGun(WeaponSlot.Primary) == Gun)
                    {
                        return $"+{gunner.AddReserveAmmo(WeaponSlot.Primary, Gun.StartingTotalAmmo)} {Gun.DisplayName.ToUpperInvariant()} AMMO";
                    }

                    return gunner.EquipPrimary(Gun) ? $"{Gun.DisplayName.ToUpperInvariant()} EQUIPPED" : null;
            }
        }

        private string WeaponPrompt(PlayerGunner gunner, out bool canUse)
        {
            canUse = false;
            if (gunner == null || Gun == null) { return "BROKEN WEAPON"; }

            GunData held = gunner.GetGun(WeaponSlot.Primary);
            string gunName = Gun.DisplayName.ToUpperInvariant();
            if (held == Gun)
            {
                canUse = !gunner.IsReserveFull(WeaponSlot.Primary);
                return canUse ? $"{gunName} AMMO" : "AMMO FULL";
            }

            canUse = true;
            return held == null ? gunName : $"{gunName}  (DROP {held.DisplayName.ToUpperInvariant()})";
        }

        private static bool NeedsAmmo(PlayerGunner gunner)
        {
            if (gunner == null) { return false; }

            foreach (WeaponSlot slot in Slots)
            {
                if (gunner.GetGun(slot) != null && !gunner.IsReserveFull(slot)) { return true; }
            }

            return false;
        }

        private static string GiveAmmo(PlayerGunner gunner)
        {
            var text = new StringBuilder();
            foreach (WeaponSlot slot in Slots)
            {
                GunData gun = gunner.GetGun(slot);
                if (gun == null) { continue; }

                int added = gunner.AddReserveAmmo(slot, gun.AmmoPackSize);
                if (added > 0) { text.Append(text.Length > 0 ? "   " : string.Empty).Append($"+{added} {gun.DisplayName.ToUpperInvariant()} AMMO"); }
            }

            return text.Length > 0 ? text.ToString() : null;
        }
    }
}
