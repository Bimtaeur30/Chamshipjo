using UnityEngine;

namespace KTJ
{
    // A new play session or a scene opened directly uses the authored name.
    internal static class ExamStudent
    {
        public static string FullName { get; private set; } = "김태준";
        public static string GivenName { get; private set; } = "태준";
        static bool hasFinal = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => SetName("김태준");

        public static void SetName(string name)
        {
            FullName = name;
            bool korean = IsSyllable(name[0]) && IsSyllable(name[1]) && IsSyllable(name[2]);
            GivenName = korean ? name.Substring(1) : name;
            hasFinal = IsSyllable(name[2]) && (name[2] - '가') % 28 != 0;
        }

        static bool IsSyllable(char c) => c >= '가' && c <= '힣';

        public static string Dialogue(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("태준")) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, "김?태준[아이]?", match =>
            {
                string name = match.Value.StartsWith("김") ? FullName : GivenName;
                return match.Value[^1] switch
                {
                    '아' => name + (hasFinal ? "아" : "야"),
                    '이' => name + (hasFinal ? "이" : ""),
                    _ => name
                };
            });
        }
    }
}
