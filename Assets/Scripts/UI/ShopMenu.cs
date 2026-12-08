using System;
using System.Collections.Generic;
using Allike.Combat;
using Allike.Economy;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 타이틀 화면의 상점. GunCatalog의 총마다 한 줄씩 만들어 사기·장착을 받는다. 규칙 검사와 저장은 GunShop·Loadout이 한다.
    /// TitleMenu가 Open으로 열고, BACK·Esc(패드 B)로 닫히면 OnClosed를 알린다.
    /// 오브젝트는 꺼진 채로 두어도 된다 — 처음 열 때 Awake에서 줄을 만든다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShopMenu : MonoBehaviour
    {
        [Tooltip("파는 총 목록 (Data/Skills/GunCatalog)")]
        [SerializeField] private GunCatalog catalog;

        [Tooltip("줄이 들어갈 곳 (VerticalLayoutGroup)")]
        [SerializeField] private RectTransform rowContainer;

        [Tooltip("복제할 견본 줄. 꺼 둔다")]
        [SerializeField] private ShopRow rowTemplate;

        [SerializeField] private Button backButton;

        private readonly List<ShopRow> rows = new List<ShopRow>();
        private InputAction cancelAction;
        private bool isReady;

        /// <summary>상점이 닫혔다 (BACK 또는 Esc).</summary>
        public event Action OnClosed;

        private void Awake()
        {
            if (catalog == null || rowContainer == null || rowTemplate == null || !rowTemplate.IsValid || backButton == null)
            {
                Debug.LogError($"[{nameof(ShopMenu)}] {name}: 목록·견본 줄·BACK 버튼이 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }

            rowTemplate.gameObject.SetActive(false);
            foreach (GunData gun in catalog.Guns)
            {
                if (gun == null) { continue; }

                ShopRow row = Instantiate(rowTemplate, rowContainer);
                row.name = $"Row_{gun.GunId}";
                row.gameObject.SetActive(true);
                row.Bind(gun, HandleRowAction);
                rows.Add(row);
            }

            backButton.onClick.AddListener(Close);
            isReady = true;
        }

        private void OnEnable()
        {
            if (!isReady) { return; }

            Wallet.OnCoinsChanged += HandleCoinsChanged;

            // Esc·패드 B는 UI 입력 모듈의 Cancel 액션으로 받는다 (버튼은 Cancel을 받지 않아서).
            if (EventSystem.current != null && EventSystem.current.currentInputModule is InputSystemUIInputModule module &&
                module.cancel != null)
            {
                cancelAction = module.cancel.action;
                if (cancelAction != null) { cancelAction.performed += HandleCancel; }
            }
        }

        private void OnDisable()
        {
            Wallet.OnCoinsChanged -= HandleCoinsChanged;

            if (cancelAction != null)
            {
                cancelAction.performed -= HandleCancel;
                cancelAction = null;
            }
        }

        private void OnDestroy()
        {
            if (backButton != null) { backButton.onClick.RemoveListener(Close); }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (!isReady) { return; }

            RefreshAll();
            SelectFirstAvailable();
        }

        public void Close()
        {
            if (!gameObject.activeSelf) { return; }

            gameObject.SetActive(false);
            OnClosed?.Invoke();
        }

        private void HandleRowAction(GunData gun)
        {
            if (Loadout.Owns(catalog, gun))
            {
                Loadout.Equip(catalog, gun);
            }
            else
            {
                PurchaseResult result = GunShop.TryBuy(catalog, gun);
                Debug.Log($"[{nameof(ShopMenu)}] {gun.DisplayName} 구매: {result} → 남은 동전 {Wallet.BankedCoins}", this);
            }

            RefreshAll();

            // 누른 버튼이 꺼졌으면(EQUIPPED가 됨) 패드·키보드 선택이 사라지지 않게 다른 버튼으로 옮긴다.
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Selectable selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            if (selectable == null || !selectable.IsInteractable()) { SelectFirstAvailable(); }
        }

        private void HandleCoinsChanged(int coins) => RefreshAll();

        private void HandleCancel(InputAction.CallbackContext context) => Close();

        private void RefreshAll()
        {
            foreach (ShopRow row in rows)
            {
                row.Refresh(GetState(row.Gun), row.Gun == catalog.StartingSecondary);
            }
        }

        private ShopRowState GetState(GunData gun)
        {
            if (Loadout.Owns(catalog, gun))
            {
                return Loadout.GetEquipped(catalog, gun.Slot) == gun ? ShopRowState.Equipped : ShopRowState.Owned;
            }

            return GunShop.CanBuy(catalog, gun) ? ShopRowState.Buyable : ShopRowState.TooExpensive;
        }

        private void SelectFirstAvailable()
        {
            if (EventSystem.current == null) { return; }

            GameObject target = backButton.gameObject;
            foreach (ShopRow row in rows)
            {
                if (row.ActionButton.IsInteractable())
                {
                    target = row.ActionButton.gameObject;
                    break;
                }
            }

            EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
