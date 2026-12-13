using System.Collections.Generic;
using Allike.Combat;
using Allike.Core;
using Allike.Economy;
using Allike.Player;
using Allike.Shop;
using Allike.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Allike.UI
{
    /// <summary>
    /// 웨이브 사이(준비·쉬는 시간)에 B로 여는 상점 화면.
    /// 왼쪽 열 = 주무기·탄약, 오른쪽 열 = HP 회복·집 수리·지뢰·포탑. 상품 줄은 숨겨 둔 견본 줄(ShopItemRow)을 복제해 만든다.
    /// 열려 있는 동안 커서가 보이고 이동·사격이 막힌다 (PlayerFirstPersonView.SetUiOpen). 게임 시간은 멈추지 않는다.
    /// B·Esc·CLOSE로 닫고, READY 버튼은 F와 같다. 웨이브가 시작되거나 죽으면 저절로 닫힌다.
    /// 이 컴포넌트는 늘 켜진 오브젝트에 두고, 보이는 화면(panel)만 켜고 끈다 (꺼진 동안에도 B를 읽어야 해서).
    /// </summary>
    [DisallowMultipleComponent]
    public class BreakShopMenu : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [Tooltip("파는 주무기 목록 (Data/Skills/GunCatalog). 시작 권총은 팔지 않는다")]
        [SerializeField] private GunCatalog catalog;

        [Tooltip("HP 회복·집 수리·지뢰·포탑 가격")]
        [SerializeField] private ShopSettings settings;

        [Tooltip("켜고 끄는 상점 화면 전체")]
        [SerializeField] private GameObject panel;

        [Tooltip("왼쪽 열 (주무기·탄약)")]
        [SerializeField] private RectTransform leftColumn;

        [Tooltip("오른쪽 열 (회복·수리·설치물)")]
        [SerializeField] private RectTransform rightColumn;

        [Tooltip("복제할 견본 줄. 꺼 둔다")]
        [SerializeField] private ShopItemRow rowTemplate;

        [Tooltip("복제할 견본 제목 (WEAPONS 등). 꺼 둔다")]
        [SerializeField] private TMP_Text headerTemplate;

        [Tooltip("위쪽 제목 (다음 웨이브·가진 동전)")]
        [SerializeField] private TMP_Text titleLabel;

        [SerializeField] private Button closeButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonLabel;

        private readonly List<ShopItemRow> rows = new List<ShopItemRow>();
        private WaveDirector director;
        private PlayerInputReader input;
        private PlayerFirstPersonView view;
        private PlayerGunner gunner;
        private PlayerDeployer deployer;
        private Health playerHealth;
        private InputAction cancelAction;
        private bool isReady;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (panel != null) { panel.SetActive(false); }
        }

        /// <summary>
        /// Start에서 찾고 만드는 이유: 집 HP(WaveDirector.Awake가 채움)와 플레이어 구성요소의 Awake가 모두 끝난 뒤여야 한다.
        /// </summary>
        private void Start()
        {
            director = FindAnyObjectByType<WaveDirector>();
            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            if (player != null)
            {
                input = player.GetComponent<PlayerInputReader>();
                view = player.GetComponent<PlayerFirstPersonView>();
                gunner = player.GetComponent<PlayerGunner>();
                deployer = player.GetComponent<PlayerDeployer>();
                playerHealth = player.GetComponent<Health>();
            }

            if (catalog == null || settings == null || panel == null || leftColumn == null || rightColumn == null ||
                rowTemplate == null || !rowTemplate.IsValid || headerTemplate == null || closeButton == null || readyButton == null)
            {
                Debug.LogError($"[{nameof(BreakShopMenu)}] {name}: 목록·화면·견본 줄·버튼 연결이 빠졌습니다.", this);
                enabled = false;
                return;
            }

            if (director == null || input == null || view == null || gunner == null || deployer == null || playerHealth == null)
            {
                Debug.LogError($"[{nameof(BreakShopMenu)}] {name}: WaveDirector 또는 플레이어 구성요소를 찾지 못해 상점을 열 수 없습니다.", this);
                enabled = false;
                return;
            }

            BuildRows();
            closeButton.onClick.AddListener(Close);
            readyButton.onClick.AddListener(HandleReadyClicked);
            Subscribe();
            isReady = true;
        }

        private void BuildRows()
        {
            var context = new ShopContext
            {
                Gunner = gunner,
                PlayerHealth = playerHealth,
                Deployer = deployer,
                HouseHealth = director.House != null ? director.House.Health : null,
                Settings = settings,
            };

            rowTemplate.gameObject.SetActive(false);
            headerTemplate.gameObject.SetActive(false);

            AddHeader(leftColumn, "WEAPONS  (REPLACES SLOT 1)");
            foreach (GunData gun in catalog.Guns)
            {
                if (gun == null || gun == catalog.StartingSecondary || gun.Slot != WeaponSlot.Primary) { continue; }
                AddRow(leftColumn, new GunItem(context, gun));
            }

            AddHeader(leftColumn, "AMMO");
            AddRow(leftColumn, new AmmoItem(context, WeaponSlot.Primary));
            AddRow(leftColumn, new AmmoItem(context, WeaponSlot.Secondary));

            AddHeader(rightColumn, "SUPPLIES");
            AddRow(rightColumn, new HealItem(context));
            if (context.HouseHealth != null) { AddRow(rightColumn, new RepairItem(context)); }

            AddHeader(rightColumn, "DEFENSES");
            AddRow(rightColumn, new MineItem(context));
            AddRow(rightColumn, new TurretItem(context));
        }

        private void AddHeader(RectTransform column, string text)
        {
            TMP_Text header = Instantiate(headerTemplate, column);
            header.name = $"Header_{text}";
            header.text = text;
            header.gameObject.SetActive(true);
        }

        private void AddRow(RectTransform column, ShopItem item)
        {
            ShopItemRow row = Instantiate(rowTemplate, column);
            row.name = $"Row_{item.Title}";
            row.gameObject.SetActive(true);
            row.Bind(item, HandleRowAction);
            rows.Add(row);
        }

        private void Subscribe()
        {
            Wallet.OnCoinsChanged += HandleCoinsChanged;
            director.OnWaveStarted += HandleWaveStarted;
            director.OnStatusChanged += HandleStatusChanged;
            playerHealth.OnDied += Close;

            // Esc는 UI 입력 모듈의 Cancel 액션으로 받는다 (버튼은 Cancel을 받지 않아서).
            if (EventSystem.current != null && EventSystem.current.currentInputModule is InputSystemUIInputModule module &&
                module.cancel != null)
            {
                cancelAction = module.cancel.action;
                if (cancelAction != null) { cancelAction.performed += HandleCancel; }
            }
        }

        private void OnDestroy()
        {
            if (closeButton != null) { closeButton.onClick.RemoveListener(Close); }
            if (readyButton != null) { readyButton.onClick.RemoveListener(HandleReadyClicked); }
            if (!isReady) { return; }

            Wallet.OnCoinsChanged -= HandleCoinsChanged;
            if (director != null)
            {
                director.OnWaveStarted -= HandleWaveStarted;
                director.OnStatusChanged -= HandleStatusChanged;
            }
            if (playerHealth != null) { playerHealth.OnDied -= Close; }
            if (cancelAction != null) { cancelAction.performed -= HandleCancel; }
        }

        private void Update()
        {
            if (!isReady || !input.WasShopPressedThisFrame) { return; }

            if (IsOpen) { Close(); }
            else { TryOpen(); }
        }

        /// <summary>웨이브 사이에 살아 있으면 연다. 아니면 알림만.</summary>
        public void TryOpen()
        {
            if (!isReady || IsOpen) { return; }

            if (!playerHealth.IsAlive) { return; }
            if (!director.IsBetweenWaves)
            {
                GameMessage.Post("SHOP OPENS BETWEEN WAVES", GameMessage.Tone.Warning);
                return;
            }

            panel.SetActive(true);
            view.SetUiOpen(true);
            RefreshAll();
        }

        public void Close()
        {
            if (!IsOpen) { return; }

            panel.SetActive(false);
            view.SetUiOpen(false);
            if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(null); }
        }

        private void HandleRowAction(ShopItemRow row)
        {
            bool bought = row.Item.TryBuy();
            GameMessage.Post(bought ? $"BOUGHT {row.Item.Title}" : "CAN'T BUY", bought ? GameMessage.Tone.Good : GameMessage.Tone.Warning);
            RefreshAll();
        }

        private void HandleReadyClicked() => director.ToggleLocalReady();

        private void HandleCancel(InputAction.CallbackContext context) => Close();

        private void HandleWaveStarted(int wave) => Close();

        private void HandleCoinsChanged(int coins)
        {
            if (IsOpen) { RefreshAll(); }
        }

        private void HandleStatusChanged()
        {
            if (IsOpen) { RefreshHeader(); }
        }

        private void RefreshAll()
        {
            foreach (ShopItemRow row in rows) { row.Refresh(); }
            RefreshHeader();
        }

        private void RefreshHeader()
        {
            if (titleLabel != null)
            {
                titleLabel.text = $"SHOP  -  NEXT: WAVE {director.NextWave} / {director.TotalWaves}     <color=#FFDB59>COINS {Wallet.Coins}</color>";
            }

            if (readyButtonLabel != null)
            {
                string state = director.IsLocalPlayerReady
                    ? (director.CountdownSeconds > 0 ? $"STARTING {director.CountdownSeconds}... [F] CANCEL" : "READY! [F] CANCEL")
                    : "READY [F]";
                readyButtonLabel.text = $"{state}  ({director.ReadyCount}/{director.RequiredReady})";
            }
        }
    }
}
