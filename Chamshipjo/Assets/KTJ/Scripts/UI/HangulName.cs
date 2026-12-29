namespace KTJ
{
    // 두벌식 키 순서와 유니코드 한글 음절의 초성, 중성, 종성 순서를 대응한다.
    internal static class HangulName
    {
        const string Keys = "rRseEfaqQtTdwWczxvgkoiOjpuPhynbml";
        const string Jamo = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎㅏㅐㅑㅒㅓㅔㅕㅖㅗㅛㅜㅠㅡㅣ";
        internal const string Initial = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        internal const string Vowel = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        internal const string Final = " ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
        const string First = "ㅗㅗㅗㅜㅜㅜㅡㄱㄴㄴㄹㄹㄹㄹㄹㄹㄹㅂ";
        const string Second = "ㅏㅐㅣㅓㅔㅣㅣㅅㅈㅎㄱㅁㅂㅅㅌㅍㅎㅅ";
        const string Combined = "ㅘㅙㅚㅝㅞㅟㅢㄳㄵㄶㄺㄻㄼㄽㄾㄿㅀㅄ";

        static char Syllable(int initial, int vowel, int final = 0) =>
            (char)('가' + (initial * 21 + vowel) * 28 + final);

        public static bool TryAppend(string text, char key, out string result)
        {
            result = text;
            int index = Keys.IndexOf(key);
            if (index < 0) index = Keys.IndexOf(char.ToLowerInvariant(key));
            if (index < 0) return false;
            char next = Jamo[index];
            result = text + next;
            if (text.Length == 0) return true;

            string prefix = text.Substring(0, text.Length - 1);
            char last = text[text.Length - 1];
            int vowel = Vowel.IndexOf(next);
            int initial = Initial.IndexOf(last);
            if (initial >= 0 && vowel >= 0)
                result = prefix + Syllable(initial, vowel);
            if (last < '가' || last > '힣') return true;

            int code = last - '가';
            int head = code / 588, middle = code / 28 % 21, tail = code % 28;
            if (tail == 0 && vowel < 0)
            {
                int final = Final.IndexOf(next);
                if (final > 0) result = prefix + Syllable(head, middle, final);
            }
            else if (tail != 0 && vowel >= 0)
            {
                // 다음 모음이 들어오면 받침의 마지막 자음을 다음 음절로 넘긴다.
                int pair = Combined.IndexOf(Final[tail]);
                int remaining = pair < 0 ? 0 : Final.IndexOf(First[pair]);
                char moved = pair < 0 ? Final[tail] : Second[pair];
                result = prefix + Syllable(head, middle, remaining) + Syllable(Initial.IndexOf(moved), vowel);
            }
            else
            {
                char previous = tail == 0 ? Vowel[middle] : Final[tail];
                for (int i = 0; i < Combined.Length; i++)
                {
                    if (previous != First[i] || next != Second[i]) continue;
                    result = prefix + (tail == 0
                        ? Syllable(head, Vowel.IndexOf(Combined[i]))
                        : Syllable(head, middle, Final.IndexOf(Combined[i])));
                    break;
                }
            }
            return true;
        }
    }
}
