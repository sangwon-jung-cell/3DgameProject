namespace Allike.Combat
{
    /// <summary>
    /// 한 번의 공격(총 한 발·산탄 한 발의 탄알 전부·근접 한 번)이 살아 있는 대상을 맞혔는지와 그 결과.
    /// 히트마커·맞힌 소리(PlayerHitFeedback)가 읽는다.
    /// </summary>
    public readonly struct HitConfirm
    {
        public HitConfirm(bool hit, bool headshot, bool killed)
        {
            Hit = hit;
            Headshot = headshot;
            Killed = killed;
        }

        /// <summary>살아 있는 대상에 데미지를 줬는지.</summary>
        public bool Hit { get; }

        /// <summary>머리를 맞혔는지 (산탄이면 탄알 하나라도).</summary>
        public bool Headshot { get; }

        /// <summary>이 공격으로 대상이 죽었는지 (여럿 중 하나라도).</summary>
        public bool Killed { get; }

        /// <summary>둘을 합친다. 탄알 여러 개·근접에 맞은 여러 대상을 한 번의 공격으로 묶을 때 쓴다.</summary>
        public HitConfirm Merge(HitConfirm other)
        {
            return new HitConfirm(Hit || other.Hit, Headshot || other.Headshot, Killed || other.Killed);
        }
    }
}
