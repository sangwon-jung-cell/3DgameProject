namespace Allike.Stage
{
    /// <summary>
    /// 빌드 설정의 씬 순서 약속. 0번은 타이틀 화면이고 스테이지는 1번부터 끝까지 이어진다.
    /// 타이틀(시작 씬)과 StageDirector(스테이지 번호·다음 스테이지)가 같은 기준을 쓰도록 한곳에 둔다.
    /// </summary>
    public static class StageOrder
    {
        /// <summary>타이틀 화면 씬의 buildIndex.</summary>
        public const int TitleBuildIndex = 0;

        /// <summary>1스테이지 씬의 buildIndex. 이후 스테이지는 빌드 설정에서 이 뒤로 차례대로 둔다.</summary>
        public const int FirstStageBuildIndex = 1;
    }
}
