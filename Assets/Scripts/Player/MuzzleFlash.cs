using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 쏘는 순간 총구가 번쩍한다: 둘레를 비추는 빛 + 총구의 불꽃 그림. 어두운 산에서는 한순간 주변이 드러나 보인다.
    /// 손에 든 총의 총구(WeaponHolder.Muzzle)에 붙어 다닌다.
    /// 쏠 때마다 켜고 끄므로 SetActive가 아니라 컴포넌트의 enabled로 한다. SetActive는 에디터의 Hierarchy 창을 다시 그리게 해 쏠 때마다 끊긴다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerGunner))]
    [RequireComponent(typeof(WeaponHolder))]
    public class MuzzleFlash : MonoBehaviour
    {
        [Tooltip("둘레를 비추는 빛 (평소 꺼 둠)")]
        [SerializeField] private Light flashLight;

        [Tooltip("총구 불꽃 그림 (Weapon 레이어의 네모판, 평소 꺼 둠)")]
        [SerializeField] private Transform flame;

        [Tooltip("번쩍이는 시간 (초)")]
        [Min(0.01f)]
        [SerializeField] private float duration = 0.05f;

        [Tooltip("불꽃 크기 (m, 최소~최대)")]
        [SerializeField] private Vector2 flameSize = new Vector2(0.09f, 0.16f);

        private PlayerGunner gunner;
        private WeaponHolder holder;
        private Renderer flameRenderer;
        private float baseIntensity;
        private float remaining;

        private void Awake()
        {
            gunner = GetComponent<PlayerGunner>();
            holder = GetComponent<WeaponHolder>();
            if (flame != null) { flameRenderer = flame.GetComponent<Renderer>(); }
            if (flashLight == null || flameRenderer == null)
            {
                Debug.LogWarning($"[{nameof(MuzzleFlash)}] {name}: 빛 또는 불꽃 그림이 없어 총구 불빛을 끕니다.", this);
                enabled = false;
                return;
            }

            baseIntensity = flashLight.intensity;
            Hide();

            // 프리팹에는 꺼진 채로 들어 있다. 여기서 한 번만 켜고, 그 뒤로는 그리기만 켜고 끈다.
            flame.gameObject.SetActive(true);
        }

        private void OnEnable() => gunner.OnFired += HandleFired;

        private void OnDisable() => gunner.OnFired -= HandleFired;

        private void HandleFired()
        {
            if (holder.Muzzle == null) { return; }

            remaining = duration;
            flashLight.enabled = true;

            // 조준경으로 볼 땐 총이 숨어 있으므로 불꽃 그림도 그리지 않는다.
            flameRenderer.enabled = !gunner.IsZoomed;
            flame.localScale = Vector3.one * Random.Range(flameSize.x, flameSize.y) * (gunner.CurrentGun.PelletsPerShot > 1 ? 1.6f : 1f);
            flame.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        private void LateUpdate()
        {
            if (remaining <= 0f) { return; }

            remaining -= Time.deltaTime;
            if (remaining <= 0f || holder.Muzzle == null)
            {
                Hide();
                return;
            }

            flashLight.transform.position = flame.position = holder.Muzzle.position;
            flashLight.intensity = baseIntensity * Mathf.Clamp01(remaining / duration);
        }

        private void Hide()
        {
            remaining = 0f;
            flashLight.enabled = false;
            flameRenderer.enabled = false;
        }
    }
}
