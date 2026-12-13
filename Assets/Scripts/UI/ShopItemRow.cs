using System;
using Allike.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 웨이브 사이 상점의 상품 한 줄: 이름 · 설명(성능·지금 상태) · 가격 · 버튼.
    /// 상품(ShopItem)이 알려 주는 대로 보여주기만 하고, 버튼이 눌리면 BreakShopMenu에 알린다 (사기 규칙은 ShopItem).
    /// BreakShopMenu가 숨겨 둔 견본 줄을 상품마다 복제해서 만든다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShopItemRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text detailLabel;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionLabel;

        [Header("색")]
        [Tooltip("살 수 있는 가격")]
        [SerializeField] private Color accentColor = new Color(1f, 0.86f, 0.35f);

        [Tooltip("돈이 모자란 가격")]
        [SerializeField] private Color unaffordableColor = new Color(0.95f, 0.36f, 0.33f);

        [Tooltip("꺼진 버튼 문구")]
        [SerializeField] private Color mutedColor = new Color(0.62f, 0.65f, 0.72f);

        [Tooltip("누를 수 있는 버튼 문구")]
        [SerializeField] private Color buttonTextColor = Color.white;

        private ShopItem item;
        private Action<ShopItemRow> onAction;

        public ShopItem Item => item;

        public bool IsValid =>
            nameLabel != null && detailLabel != null && priceLabel != null && actionButton != null && actionLabel != null;

        /// <summary>이 줄이 보여줄 상품과 버튼을 눌렀을 때 부를 곳을 정한다. 복제한 직후 한 번 부른다.</summary>
        public void Bind(ShopItem shopItem, Action<ShopItemRow> actionHandler)
        {
            item = shopItem;
            onAction = actionHandler;
            actionButton.onClick.AddListener(HandleClick);
        }

        public void Refresh()
        {
            if (item == null) { return; }

            nameLabel.text = item.Title;
            detailLabel.text = item.Detail;

            ShopAvailability availability = item.Availability;
            actionButton.interactable = availability == ShopAvailability.Buyable;

            switch (availability)
            {
                case ShopAvailability.Buyable:
                    SetPrice(accentColor);
                    SetAction("BUY", buttonTextColor);
                    break;
                case ShopAvailability.TooExpensive:
                    SetPrice(unaffordableColor);
                    SetAction("BUY", mutedColor);
                    break;
                default:
                    SetPrice(mutedColor);
                    SetAction(item.BlockedReason, mutedColor);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (actionButton != null) { actionButton.onClick.RemoveListener(HandleClick); }
        }

        private void HandleClick()
        {
            if (item != null) { onAction?.Invoke(this); }
        }

        private void SetPrice(Color color)
        {
            priceLabel.text = item.Price > 0 ? $"{item.Price}" : "-";
            priceLabel.color = color;
        }

        private void SetAction(string text, Color color)
        {
            actionLabel.text = text;
            actionLabel.color = color;
        }
    }
}
