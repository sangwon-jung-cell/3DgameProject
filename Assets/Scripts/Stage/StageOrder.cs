namespace Allike.Stage
{
    /// <summary>
    /// 빌드 설정의 씬 순서 약속. 0번은 타이틀 화면, 1번은 웨이브 생존을 하는 숲 맵이다 (스테이지는 2026-12-09에 없앴다).
    /// 타이틀(START)과 WaveDirector(끝나면 타이틀로)가 같은 기준을 쓰도록 한곳에 둔다.
    /// </summary>
    public static class StageOrder
    {
        /// <summary>타이틀 화면 씬의 buildIndex.</summary>
        public const int TitleBuildIndex = 0;

        /// <summary>게임(숲 맵) 씬의 buildIndex. START를 누르면 여기로 간다.</summary>
        public const int GameBuildIndex = 1;
    }
}
