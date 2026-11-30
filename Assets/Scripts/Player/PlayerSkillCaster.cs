using Allike.Combat;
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
        private float cooldownRemaining;

        /// <summary>남은 재사용 대기시간 (초). UI 표시용.</summary>
        public float CooldownRemaining => cooldownRemaining;

        /// <summary>0~1 쿨다운 진행률. 1이면 사용 가능.</summary>
        public float CooldownProgress =>
            skill == null || skill.Cooldown <= 0f ? 1f : 1f - (cooldownRemaining / skill.Cooldown);

        public bool IsReady => cooldownRemaining <= 0f;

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
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }

            if (!inputReader.WasCastSkillPressedThisFrame) { return; }

            if (!IsReady)
            {
                return;
            }

            Cast();
        }

        private void Cast()
        {
            cooldownRemaining = skill.Cooldown;

            int hitCount = executor.Execute(skill, transform.position, gameObject);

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
