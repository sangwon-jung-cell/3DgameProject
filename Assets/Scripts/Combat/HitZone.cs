using UnityEngine;

namespace Allike.Combat
{
    /// <summary>맞은 부위. 총 데미지가 부위마다 다르다 (GunData.GetDamage).</summary>
    public enum BodyPart
    {
        Head,
        Body,
        Legs
    }

    /// <summary>
    /// 이 콜라이더가 몸의 어느 부위인지 표시한다. 판정은 HitscanShooter가 맞은 콜라이더에서 읽는다.
    /// 붙어 있지 않은 콜라이더(예: 부위를 나누지 않은 플레이어 캡슐)는 몸통으로 친다.
    /// 데미지를 받는 Health는 부모(본체)에 있다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class HitZone : MonoBehaviour
    {
        [SerializeField] private BodyPart part = BodyPart.Body;

        public BodyPart Part => part;

        /// <summary>콜라이더가 어느 부위인지. HitZone이 없으면 몸통.</summary>
        public static BodyPart Resolve(Collider collider)
        {
            if (collider != null && collider.TryGetComponent(out HitZone zone)) { return zone.Part; }
            return BodyPart.Body;
        }
    }
}
