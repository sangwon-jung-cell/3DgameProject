namespace Allike.Core
{
    /// <summary>
    /// 발자국 소리(FootstepEmitter)가 읽는 이동 상태. 플레이어(PlayerMover)와 몬스터(EnemyBrain)가 각자 알려 준다.
    /// Core에 두어 발자국 코드가 Player·Enemy를 몰라도 되게 한다.
    /// </summary>
    public interface IFootstepMotion
    {
        /// <summary>발이 땅에 닿아 있는지. 공중(점프)이거나 죽었으면 false → 발소리가 나지 않는다.</summary>
        bool IsGrounded { get; }

        /// <summary>땅 위 수평 속력 (m/s). 이만큼 걸은 거리를 보폭으로 나눠 한 걸음씩 소리를 낸다.</summary>
        float GroundSpeed { get; }

        /// <summary>지금 속도 ÷ 최고 속도 (0~1). 느리게 걸을 때 소리를 끄는 기준 (FootstepData.MinNormalizedSpeed).</summary>
        float NormalizedSpeed { get; }
    }
}
