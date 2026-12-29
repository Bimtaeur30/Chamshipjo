using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼을 끝냈거나 건너뛴 적이 있는지 컴퓨터에 남긴다.</summary>
    public static class TutorialRecord
    {
        const string Key = "Tutorial.Done";

        public static bool Done
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
