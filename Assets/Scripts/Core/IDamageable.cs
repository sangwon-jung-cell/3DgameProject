namespace Allike.Core
{
    /// <summary>
    /// 데미지를 받을 수 있는 대상.
    /// 공격하는 쪽은 상대의 구체 타입(플레이어/몬스터)을 몰라도 이 인터페이스로만 데미지를 전달한다.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>살아 있는지 여부. 죽은 대상은 공격 판정에서 제외한다.</summary>
        bool IsAlive { get; }

        /// <summary>데미지를 적용한다. 0 이하이거나 이미 죽은 대상이면 무시된다.</summary>
        /// <param name="damage">데미지량과 맞은 부위</param>
        void TakeDamage(DamageInfo damage);
    }
}
