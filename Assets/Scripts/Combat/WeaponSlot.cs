namespace Allike.Combat
{
    /// <summary>
    /// 총이 들어가는 칸. 1번 = 주무기(소총·저격총 등), 2번 = 보조무기(권총류).
    /// 3번 칼은 만들지 않는다 (스페이스 근접이 그 역할).
    /// </summary>
    public enum WeaponSlot
    {
        Primary = 0,
        Secondary = 1
    }
}
