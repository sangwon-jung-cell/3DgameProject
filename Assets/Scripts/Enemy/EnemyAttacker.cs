using System;
using Allike.Combat;
using Allike.Core;
using UnityEngine;

namespace Allike.Enemy
{
    /// <summary>
    /// EnemyBrain이 Attack 상태일 때 주기적으로 공격한다. AttackBase 상태면 지킬 집을 할퀸다.
    /// 사거리 판정은 이미 Brain이 했으므로 여기서는 '언제 때릴지'(쿨다운)만 본다.
    /// 히트 판정은 플레이어와 같은 SkillExecutor를 재사용한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyAttacker : MonoBehaviour
    {
        [Tooltip("몬스터의 공격 정의. 데미지·반경·쿨다운이 여기 들어 있다")]
        [SerializeField] private SkillData attackSkill;

        private EnemyBrain brain;
        private SkillExecutor executor;
        private float cooldownRemaining;

        /// <summary>남은 공격 대기시간 (초).</summary>
        public float CooldownRemaining => cooldownRemaining;

        /// <summary>한 번 휘둘렀다 (플레이어를 할퀴든 집을 두드리든, 맞았든 빗나갔든). 공격 모션(EnemyAttackMotion)이 구독한다.</summary>
        public event Action OnAttacked;

        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();

            if (attackSkill == null)
            {
                Debug.LogError($"[{nameof(EnemyAttacker)}] {name}: 공격 SkillData가 비어 있습니다. 공격하지 않습니다.", this);
                enabled = false;
                return;
            }

            executor = new SkillExecutor(attackSkill.MaxTargets);

            // 첫 공격을 바로 때리지 않도록 한 박자 둔다. 여러 마리가 동시에 붙어도 타격이 겹쳐 쏟아지지 않는다.
            cooldownRemaining = attackSkill.Cooldown;
        }

        private void Update()
        {
            // 상태와 무관하게 쿨다운은 흐른다. 사거리를 들락날락해도 타이밍이 예측 가능해진다.
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }

            if (cooldownRemaining > 0f) { return; }

            // 집 벽을 두드리는 중이면 집을 할퀸다. 집은 콜라이더 판정 없이 바로 깎는다
            // (벽은 Default 레이어라 플레이어 근접 대상 레이어에 넣을 수 없다).
            if (brain.State == EnemyState.AttackBase)
            {
                AttackBase();
                return;
            }

            // Patrol/Chase/MoveToBase는 아직 사거리 밖, Dead는 이미 죽은 상태다.
            if (brain.State != EnemyState.Attack) { return; }

            Attack();
        }

        private void Attack()
        {
            cooldownRemaining = attackSkill.Cooldown;

            int hitCount = executor.Execute(attackSkill, transform.position, gameObject);
            OnAttacked?.Invoke();

            if (hitCount > 0)
            {
                Debug.Log($"[{nameof(EnemyAttacker)}] {name}의 {attackSkill.DisplayName} — 데미지 {attackSkill.Damage}", this);
            }
        }

        private void AttackBase()
        {
            cooldownRemaining = attackSkill.Cooldown;

            Health baseHealth = brain.BaseTarget;
            if (baseHealth == null || !baseHealth.IsAlive) { return; }

            baseHealth.TakeDamage(new DamageInfo(attackSkill.Damage, BodyPart.Body, DamageKind.Melee));
            OnAttacked?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            if (attackSkill == null) { return; }

            // 자홍 = 실제 타격이 닿는 범위. EnemyBrain의 빨강(멈추는 거리)과 구분한다.
            Gizmos.color = new Color(1f, 0.2f, 0.8f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, attackSkill.Radius);
        }
    }
}
