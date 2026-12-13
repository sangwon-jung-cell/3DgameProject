using Allike.Player;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 들고 있는 지뢰·포탑 수와 놓는 키를 보여준다 (예: "[G] MINE x2   [T] TURRET x1"). 둘 다 없으면 숨긴다.
    /// PlayerDeployer.OnInventoryChanged에만 반응한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class InventoryHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        [SerializeField] private TMP_Text label;

        private PlayerDeployer deployer;

        private void Awake()
        {
            if (label == null) { label = GetComponent<TMP_Text>(); }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            deployer = player != null ? player.GetComponent<PlayerDeployer>() : null;

            if (label == null || deployer == null)
            {
                Debug.LogError($"[{nameof(InventoryHud)}] {name}: 텍스트 또는 PlayerDeployer를 찾지 못했습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (deployer != null) { deployer.OnInventoryChanged += Refresh; }
        }

        private void OnDisable()
        {
            if (deployer != null) { deployer.OnInventoryChanged -= Refresh; }
        }

        private void Start() => Refresh();

        private void Refresh()
        {
            if (deployer == null) { return; }

            int mines = deployer.MinesCarried;
            int turrets = deployer.TurretsCarried;
            label.enabled = mines > 0 || turrets > 0;

            string text = string.Empty;
            if (mines > 0) { text += $"[G] MINE x{mines}"; }
            if (turrets > 0) { text += (text.Length > 0 ? "     " : string.Empty) + $"[T] TURRET x{turrets}"; }
            label.text = text;
        }
    }
}
