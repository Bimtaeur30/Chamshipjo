/// <summary>방금 끝난 게임의 기록. 게임 씬에서 적고 결과 씬에서 읽는다.</summary>
public static class GameRecord
{
    public static int Solved { get; private set; }
    public static int Parried { get; private set; }
    public static int Seconds { get; private set; }

    public static void Save(int solved, int parried, float seconds)
    {
        Solved = solved;
        Parried = parried;
        Seconds = (int)seconds;
    }
}
