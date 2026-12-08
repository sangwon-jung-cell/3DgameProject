using System;
using Allike.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>상점 한 줄의 상태. 무엇을 할 수 있는지에 따라 버튼 문구·색이 바뀐다.</summary>
    public enum ShopRowState
    {
        /// <summary>갖지 않았고 살 돈이 있다.</summary>
        Buyable,
        /// <summary>갖지 않았고 돈이 모자란다 (버튼 꺼짐).</summary>
        TooExpensive,
        /// <summary>가졌지만 그 칸에 든 총이 아니다.</summary>
        Owned,
        /// <summary>그 칸에 장착한 총 (버튼 꺼짐).</summary>
        Equipped,
    }

    /// <summary>
    /// 상점 목록의 총 한 줄. 총 정보를 보여주고 버튼이 눌리면 ShopMenu에 알리기만 한다 (구매 규칙은 GunShop).
    /// ShopMenu가 숨겨 둔 견본 줄을 총마다 복제해서 만든다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShopRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text slotLabel;
        [SerializeField] private TMP_Text statsLabel;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionLabel;

        [Header("색")]
        [Tooltip("살 수 있는 가격, 장착됨 문구")]
        [SerializeField] private Color accentColor = new Color(1f, 0.86f, 0.35f);

        [Tooltip("돈이 모자란 가격")]
        [SerializeField] private Color unaffordableColor = new Color(0.95f, 0.36f, 0.33f);

        [Tooltip("OWNED 문구, 꺼진 버튼 문구")]
        [SerializeField] private Color mutedColor = new Color(0.62f, 0.65f, 0.72f);

        [Tooltip("누를 수 있는 버튼 문구")]
        [SerializeField] private Color buttonTextColor = Color.white;

        private GunData gun;
        private Action<GunData> onAction;

        public GunData Gun => gun;
        public Button ActionButton => actionButton;

        public bool IsValid =>
            nameLabel != null && slotLabel != null && statsLabel != null &&
            priceLabel != null && actionButton != null && actionLabel != null;

        /// <summary>이 줄이 보여줄 총과 버튼을 눌렀을 때 부를 곳을 정한다. 복제한 직후 한 번 부른다.</summary>
        public void Bind(GunData data, Action<GunData> actionHandler)
        {
            gun = data;
            onAction = actionHandler;

            nameLabel.text = data.DisplayName.ToUpperInvariant();
            slotLabel.text = data.Slot == WeaponSlot.Primary ? "SLOT 1  PRIMARY" : "SLOT 2  SECONDARY";
            statsLabel.text = FormatStats(data);

            actionButton.onClick.AddListener(HandleClick);
        }

        public void Refresh(ShopRowState state, bool isStarter)
        {
            bool canPress = state == ShopRowState.Buyable || state == ShopRowState.Owned;
            actionButton.interactable = canPress;

            switch (state)
            {
                case ShopRowState.Buyable:
                    SetPrice(accentColor);
                    SetAction("BUY", buttonTextColor);
                    break;
                case ShopRowState.TooExpensive:
                    SetPrice(unaffordableColor);
                    SetAction("BUY", mutedColor);
                    break;
                case ShopRowState.Owned:
                    SetOwned(isStarter);
                    SetAction("EQUIP", buttonTextColor);
                    break;
                case ShopRowState.Equipped:
                    SetOwned(isStarter);
                    SetAction("EQUIPPED", accentColor);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (actionButton != null) { actionButton.onClick.RemoveListener(HandleClick); }
        }

        private void HandleClick()
        {
            if (gun != null) { onAction?.Invoke(gun); }
        }

        private void SetPrice(Color color)
        {
            priceLabel.text = $"{gun.Price} COINS";
            priceLabel.color = color;
        }

        private void SetOwned(bool isStarter)
        {
            priceLabel.text = isStarter ? "STARTER" : "OWNED";
            priceLabel.color = mutedColor;
        }

        private void SetAction(string text, Color color)
        {
            actionLabel.text = text;
            actionLabel.color = color;
        }

        /// <summary>부위별 데미지 / 연사 방식·속도 / 탄창·총 탄약. 영어로만 쓴다 (TMP 기본 폰트에 한글 없음).</summary>
        private static string FormatStats(GunData data)
        {
            string fireMode = data.IsAutomatic ? "AUTO" : "SEMI";
            float shotsPerSecond = data.Cooldown > 0f ? 1f / data.Cooldown : 0f;

            return $"HEAD {data.HeadDamage:0}   BODY {data.Damage:0}   LEGS {data.LegDamage:0}\n" +
                   $"{fireMode} {shotsPerSecond:0.#}/s   MAG {data.MagazineSize}   AMMO {data.StartingTotalAmmo}";
        }
    }
}
