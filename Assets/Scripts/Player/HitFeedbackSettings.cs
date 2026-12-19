using System.Collections.Generic;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 적을 맞혔을 때의 손맛 설정: 맞힌 소리(PlayerHitFeedback)와 조준점 둘레 X 표시(HitMarkerHud).
    /// 소리는 맞힐 때마다 몸통 또는 머리 소리 하나, 그 공격에 죽었으면 처치 소리를 겹쳐 낸다.
    /// 표시는 처치 &gt; 머리 &gt; 몸통 순으로 강하고, 강한 표시가 떠 있는 동안 약한 표시는 색을 덮지 않는다.
    /// 머리와 처치는 같은 빨강이고, 처치는 더 크고 조금 더 오래 떠서 구분된다.
    /// </summary>
    [CreateAssetMenu(fileName = "HitFeedbackSettings", menuName = "Allike/Hit Feedback Settings")]
    public class HitFeedbackSettings : ScriptableObject
    {
        [Header("소리")]
        [Tooltip("몸통·다리·근접으로 맞혔을 때. 연사에도 뭉개지지 않게 짧은 소리")]
        [SerializeField] private AudioClip[] bodyHitSounds;

        [Range(0f, 1f)]
        [SerializeField] private float bodyHitVolume = 0.5f;

        [Tooltip("머리를 맞혔을 때 (몸통 소리 대신)")]
        [SerializeField] private AudioClip[] headHitSounds;

        [Range(0f, 1f)]
        [SerializeField] private float headHitVolume = 0.5f;

        [Tooltip("그 공격에 적이 죽었을 때 몸통·머리 소리 위에 겹쳐 낸다")]
        [SerializeField] private AudioClip[] killSounds;

        [Range(0f, 1f)]
        [SerializeField] private float killVolume = 0.6f;

        [Tooltip("소리마다 음높이가 ± 이 비율 안에서 흔들린다")]
        [Range(0f, 0.3f)]
        [SerializeField] private float pitchVariation = 0.05f;

        [Header("표시 (조준점 둘레의 X)")]
        [SerializeField] private Color bodyHitColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private Color headHitColor = new Color(1f, 0.25f, 0.2f, 1f);
        [SerializeField] private Color killColor = new Color(1f, 0.25f, 0.2f, 1f);

        [Tooltip("맞힌 표시가 보이는 시간 (초). 마지막 절반 동안 옅어진다")]
        [Min(0.02f)]
        [SerializeField] private float hitDuration = 0.22f;

        [Tooltip("처치 표시가 보이는 시간 (초)")]
        [Min(0.02f)]
        [SerializeField] private float killDuration = 0.4f;

        [Tooltip("처치 표시 크기 (몸통·머리 표시 = 1)")]
        [Min(0.5f)]
        [SerializeField] private float killScale = 1.35f;

        [Tooltip("표시가 처음 이 배율로 커졌다가 popDuration 동안 제 크기로 줄어든다 (탁 튀는 느낌)")]
        [Min(1f)]
        [SerializeField] private float popScale = 1.4f;

        [Min(0.01f)]
        [SerializeField] private float popDuration = 0.06f;

        public IReadOnlyList<AudioClip> BodyHitSounds => bodyHitSounds;
        public float BodyHitVolume => bodyHitVolume;
        public IReadOnlyList<AudioClip> HeadHitSounds => headHitSounds;
        public float HeadHitVolume => headHitVolume;
        public IReadOnlyList<AudioClip> KillSounds => killSounds;
        public float KillVolume => killVolume;
        public float PitchVariation => pitchVariation;
        public Color BodyHitColor => bodyHitColor;
        public Color HeadHitColor => headHitColor;
        public Color KillColor => killColor;
        public float HitDuration => hitDuration;
        public float KillDuration => killDuration;
        public float KillScale => killScale;
        public float PopScale => popScale;
        public float PopDuration => popDuration;
    }
}
