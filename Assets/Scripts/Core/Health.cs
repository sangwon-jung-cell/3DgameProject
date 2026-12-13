using System;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 현재 HP를 보관하고 변화를 이벤트로 알리기만 한다.
    /// 사망 시 오브젝트를 어떻게 처리할지(제거, 연출, 리스폰 등)는 구독자가 결정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class Health : MonoBehaviour, IDamageable
    {
        private const float MinHealth = 0f;
        private const float DefaultMaxHealth = 100f;

        [Tooltip("Initialize()를 호출하지 않는 경우에 사용할 최대 HP. 보통은 ScriptableObject 스탯이 덮어쓴다.")]
        [SerializeField] private float fallbackMaxHealth = DefaultMaxHealth;

        private bool isInitialized;

        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }

        public bool IsAlive => CurrentHealth > MinHealth;

        /// <summary>
        /// 마지막으로 실제 적용된 공격 (데미지량은 깎이기 전 원래 값). OnDied를 받는 시점엔 막타가 들어 있다
        /// → 처치 부위로 보상을 정할 때 읽는다. 아직 맞은 적이 없으면 기본값(데미지 0, 머리, 총)이라 IsAlive와 함께 본다.
        /// </summary>
        public DamageInfo LastHit { get; private set; }

        /// <summary>0~1 범위의 HP 비율. HP 바 등 표시용.</summary>
        public float NormalizedHealth => MaxHealth > MinHealth ? CurrentHealth / MaxHealth : MinHealth;

        /// <summary>데미지가 실제로 적용됐을 때 발행. 인자는 적용된 데미지량(남은 HP를 넘지 않도록 깎인 값).</summary>
        public event Action<float> OnDamaged;

        /// <summary>HP가 0이 됐을 때 한 번만 발행. 막타는 LastHit에서 읽는다.</summary>
        public event Action OnDied;

        /// <summary>회복(Heal)이 실제로 적용됐을 때 발행. 인자는 실제로 오른 HP (최대를 넘지 않도록 깎인 값).</summary>
        public event Action<float> OnHealed;

        private void Awake()
        {
            // 다른 컴포넌트가 Awake에서 먼저 Initialize 했다면 그 값을 유지한다.
            if (!isInitialized)
            {
                Initialize(fallbackMaxHealth);
            }
        }

        /// <summary>최대 HP를 설정하고 현재 HP를 가득 채운다. 스탯 SO를 가진 컴포넌트가 호출한다.</summary>
        public void Initialize(float newMaxHealth)
        {
            if (newMaxHealth <= MinHealth)
            {
                Debug.LogWarning(
                    $"[{nameof(Health)}] {name}: 최대 HP가 {newMaxHealth}로 지정되어 기본값 {DefaultMaxHealth}을 사용합니다.",
                    this);
                newMaxHealth = DefaultMaxHealth;
            }

            MaxHealth = newMaxHealth;
            CurrentHealth = MaxHealth;
            isInitialized = true;
        }

        public void TakeDamage(DamageInfo damage)
        {
            float amount = damage.Amount;
            if (!IsAlive || amount <= MinHealth)
            {
                return;
            }

            // 남은 HP보다 큰 데미지는 깎아서 적용한다. HP가 음수로 내려가지 않고,
            // OnDamaged가 실제로 들어간 데미지량을 전달한다.
            float appliedDamage = Mathf.Min(amount, CurrentHealth);
            CurrentHealth -= appliedDamage;
            LastHit = damage;

            OnDamaged?.Invoke(appliedDamage);

            // IsAlive가 false가 된 뒤에는 TakeDamage가 바로 반환되므로 OnDied는 한 번만 발행된다.
            if (!IsAlive)
            {
                OnDied?.Invoke();
            }
        }

        /// <summary>
        /// 살아 있으면 amount만큼 HP를 올린다 (최대 HP를 넘지 않음). 실제로 오른 양을 돌려준다.
        /// 죽은 대상은 살리지 않는다. 상점의 HP 회복·집 수리가 쓴다.
        /// </summary>
        public float Heal(float amount)
        {
            if (!IsAlive || amount <= MinHealth) { return MinHealth; }

            float applied = Mathf.Min(amount, MaxHealth - CurrentHealth);
            if (applied <= MinHealth) { return MinHealth; }

            CurrentHealth += applied;
            OnHealed?.Invoke(applied);
            return applied;
        }

        /// <summary>가득 차 있는지. 회복을 팔 수 있는지 볼 때 쓴다.</summary>
        public bool IsFull => CurrentHealth >= MaxHealth;

        private void OnValidate()
        {
            if (fallbackMaxHealth <= MinHealth)
            {
                fallbackMaxHealth = DefaultMaxHealth;
            }
        }
    }
}
