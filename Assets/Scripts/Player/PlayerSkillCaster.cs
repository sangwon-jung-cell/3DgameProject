using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 입력을 받아 쿨다운을 관리하고 스킬을 시전한다.
    /// 실제 히트 판정은 SkillExecutor가 하고, 이 컴포넌트는 '언제 쏠지'만 결정한다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerSkillCaster : MonoBehaviour
    {
        [SerializeField] private SkillData skill;
        [SerializeField] private PlayerInputReader inputReader;

        private SkillExecutor executor;
        private Health health;
        private float cooldownRemaining;

        /// <summary>남은 재사용 대기시간 (초). UI 표시용.</summary>
        public float CooldownRemaining => cooldownRemaining;

        /// <summary>0~1 쿨다운 진행률. 1이면 사용 가능.</summary>
        public float CooldownProgress =>
            skill == null || skill.Cooldown <= 0f ? 1f : 1f - (cooldownRemaining / skill.Cooldown);

        public bool IsReady => cooldownRemaining <= 0f;

        /// <summary>근접 공격이 살아 있는 적을 하나라도 맞혔을 때 한 번. 히트마커·맞힌 소리용.</summary>
        public event Action<HitConfirm> OnHitConfirmed;

        /// <summary>휘둘렀다 (맞았든 빗나갔든). 총 모델을 내지르는 모션·소리.</summary>
        public event Action OnCast;

        private void Awake()
        {
            if (skill == null)
            {
                Debug.LogError($"[{nameof(PlayerSkillCaster)}] {name}: SkillData가 비어 있습니다. 스킬을 쓸 수 없습니다.", this);
                enabled = false;
                return;
            }

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (inputReader == null)
            {
                Debug.LogError($"[{nameof(PlayerSkillCaster)}] {name}: PlayerInputReader를 찾을 수 없습니다.", this);
                enabled = false;
                return;
            }

            executor = new SkillExecutor(skill.MaxTargets);
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (health != null) { health.OnDied += HandleDied; }
        }

        private void OnDisable()
        {
            if (health != null) { health.OnDied -= HandleDied; }
        }

        /// <summary>죽은 플레이어는 스킬을 쓰지 못한다. 각 컴포넌트가 자기 몫의 사망 처리를 한다.</summary>
        private void HandleDied()
        {
            enabled = false;
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }

            if (!inputReader.WasMeleeAttackPressedThisFrame) { return; }

            if (!IsReady)
            {
                return;
            }

            Cast();
        }

        private void Cast()
        {
            cooldownRemaining = skill.Cooldown;
            OnCast?.Invoke();

            int hitCount = executor.Execute(skill, transform.position, gameObject, out HitConfirm confirm);
            if (confirm.Hit) { OnHitConfirmed?.Invoke(confirm); }

            Debug.Log($"[{nameof(PlayerSkillCaster)}] {skill.DisplayName} 시전 — {hitCount}명 적중 (데미지 {skill.Damage})", this);
        }

        private void OnDrawGizmosSelected()
        {
            if (skill == null) { return; }

            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, skill.Radius);
        }
    }
}
