namespace KSY.InGame
{
    public interface IExamProgress : IHudSource
    {
        /// <summary>지금 풀고 있는 문제 번호. 1부터 센다.</summary>
        int CurrentNumber { get; }
        int SolvedCount { get; }
        int TotalCount { get; }
    }
}
