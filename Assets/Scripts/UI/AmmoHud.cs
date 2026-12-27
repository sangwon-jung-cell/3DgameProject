using Allike.Combat;
using Allike.Player;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>
    /// 화면 구석에 지금 든 총의 이름과 남은 탄약을 "탄창 / 예비" 형태로 보여준다.
    /// PlayerGunner의 이벤트에만 반응하므로 매 프레임 갱신하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class AmmoHud : MonoBehaviour
    {
        private static readonly Color NormalColor = new Color(0.95f, 0.95f, 0.92f);
        private static readonly Color LowColor = new Color(1f, 0.78f, 0.25f);
        private static readonly Color EmptyColor = new Color(1f, 0.35f, 0.3f);

        [SerializeField] private PlayerGunner gunner;
        [SerializeField] private TMP_Text label;

        [Tooltip("지금 든 총 이름 (예: 1 RIFLE). 비워두면 이름은 보여주지 않는다")]
        [SerializeField] private TMP_Text weaponLabel;

        [Tooltip("탄창에 이 수 이하로 남으면 색이 바뀐다")]
        [Min(0)]
        [SerializeField] private int lowAmmoThreshold = 2;

        private void Awake()
        {
            if (label == null) { label = GetComponent<TMP_Text>(); }

            if (gunner == null)
            {
                gunner = FindAnyObjectByType<PlayerGunner>();
            }

            if (gunner == null || label == null)
            {
                Debug.LogError($"[{nameof(AmmoHud)}] {name}: PlayerGunner 또는 텍스트가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            gunner.OnAmmoChanged += Refresh;
            gunner.OnWeaponChanged += HandleWeaponChanged;
            Refresh();
        }

        /// <summary>
        /// Awake 순서는 보장되지 않아서 OnEnable 시점엔 PlayerGunner가 아직 탄약을 채우기 전일 수 있다.
        /// Start는 모든 Awake 이후에 돌기 때문에 여기서 한 번 더 맞춘다.
        /// </summary>
        private void Start()
        {
            Refresh();
            HandleWeaponChanged(gunner.CurrentGun);
        }

        private void OnDisable()
        {
            gunner.OnAmmoChanged -= Refresh;
            gunner.OnWeaponChanged -= HandleWeaponChanged;
        }

        private void HandleWeaponChanged(GunData gun)
        {
            if (weaponLabel == null) { return; }

            // 칸 번호 + 이름. TMP 기본 폰트에 한글이 없어 GunData 이름은 영어로 둔다.
            weaponLabel.text = gun != null ? $"{(int)gun.Slot + 1}  {gun.DisplayName.ToUpperInvariant()}" : string.Empty;
        }

        private void Refresh()
        {
            bool countsUpWhileReloading = gunner.IsReloading && gunner.CurrentGun.LoadsOneByOne;
            if (gunner.IsReloading && !countsUpWhileReloading)
            {
                // TMP 기본 폰트에 한글이 없어 영어로 표시한다.
                label.text = "RELOADING";
                label.color = LowColor;
                return;
            }

            label.text = $"{gunner.AmmoInMagazine} / {gunner.ReserveAmmo}";

            // 한 발씩 넣는 총은 재장전 중에도 늘어나는 수를 그대로 보여 준다 (색으로만 재장전 중임을 알린다).
            if (countsUpWhileReloading) { label.color = LowColor; }
            else if (gunner.IsOutOfAmmo) { label.color = EmptyColor; }
            else if (gunner.AmmoInMagazine <= lowAmmoThreshold) { label.color = LowColor; }
            else { label.color = NormalColor; }
        }
    }
}
