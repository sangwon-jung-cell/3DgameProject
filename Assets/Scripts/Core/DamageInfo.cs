using UnityEngine;

namespace Allike.Core
{
    /// <summary>맞은 부위. 총 데미지(GunData.GetDamage)와 처치 보상(머리 처치 = 동전 2개)이 부위마다 다르다.</summary>
    public enum BodyPart
    {
        Head,
        Body,
        Legs
    }

    /// <summary>공격 방식. 처치 보상은 근접·폭발이면 부위와 상관없이 몸통과 같다.</summary>
    public enum DamageKind
    {
        Gun,
        Melee,
        /// <summary>지뢰 폭발. 부위를 가리지 않는다.</summary>
        Explosion
    }

    /// <summary>
    /// 한 번의 공격이 대상에게 주는 것. IDamageable.TakeDamage로 전달한다.
    /// 부위를 같이 싣는 이유: 데미지는 이미 부위로 정해졌지만, 받는 쪽도 '어디를 맞아 죽었나'를 알아야 처치 보상을 정할 수 있다.
    /// </summary>
    public readonly struct DamageInfo
    {
        /// <summary>적용할 데미지량.</summary>
        public readonly float Amount;

        /// <summary>맞은 부위. 근접처럼 부위를 가리지 않는 공격은 몸통으로 친다.</summary>
        public readonly BodyPart Part;

        /// <summary>총인지 근접인지.</summary>
        public readonly DamageKind Kind;

        /// <summary>맞은 대상의 이동을 잠깐 줄이는 비율 (0~1, 발로란트의 태깅). 0이면 느려지지 않는다. 지금은 총에 맞은 몬스터만 쓴다.</summary>
        public readonly float Slow;

        /// <summary>감속이 원래 속도로 돌아오기까지 걸리는 시간 (초).</summary>
        public readonly float SlowDuration;

        /// <summary>공격이 온 자리. 모르면 null. 맞은 방향 표시와 쓰러지는 방향에 쓴다.</summary>
        public readonly Vector3? Source;

        public DamageInfo(float amount, BodyPart part, DamageKind kind, Vector3? source = null)
            : this(amount, part, kind, 0f, 0f, source)
        {
        }

        public DamageInfo(float amount, BodyPart part, DamageKind kind, float slow, float slowDuration, Vector3? source = null)
        {
            Source = source;
            Amount = amount;
            Part = part;
            Kind = kind;
            Slow = slow;
            SlowDuration = slowDuration;
        }

        /// <summary>어떻게 맞았는지 한 단어로: Head / Body / Legs / Melee / Explosion. 로그·연출용 (데미지량은 넣지 않는다).</summary>
        public string HitLabel => Kind == DamageKind.Gun ? Part.ToString() : Kind.ToString();

        public override string ToString() => HitLabel;
    }
}
