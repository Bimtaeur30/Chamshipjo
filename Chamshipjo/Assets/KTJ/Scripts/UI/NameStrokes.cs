using System;
using UnityEngine;

namespace KTJ
{
    internal static class NameStrokes
    {
        // Divide one handwritten syllable into initial, medial and optional final.
        public static bool Write(char c, Rect box, Action<Rect,string> stroke)
        {
            if (c < '가' || c > '힣') return false;
            int code = c - '가';
            char initial = HangulName.Initial[code / 588];
            char medial = HangulName.Vowel[code / 28 % 21];
            int final = code % 28;
            if (final != 0)
            {
                WriteBody(initial, medial, Part(box,0,.41f,1,.59f), stroke);
                Draw(HangulName.Final[final], Part(box,.14f,0,.76f,.28f), stroke);
            }
            else WriteBody(initial, medial, box, stroke);
            return true;
        }

        static Rect Part(Rect box, float x, float y, float w, float h) =>
            new Rect(box.x + box.width*x, box.y + box.height*y, box.width*w, box.height*h);

        static void WriteBody(char initial, char vowel, Rect box, Action<Rect,string> stroke)
        {
            const string compounds = "ㅘㅙㅚㅝㅞㅟㅢ";
            int pair = compounds.IndexOf(vowel);
            bool horizontal = "ㅗㅛㅜㅠㅡ".IndexOf(vowel) >= 0 || pair >= 0;
            bool vertical = !horizontal || pair >= 0;
            char side = pair >= 0 ? "ㅏㅐㅣㅓㅔㅣㅣ"[pair] : vowel;
            float width = !vertical ? 1 : side == 'ㅣ' ? .67f : .48f;
            if (horizontal)
            {
                Draw(initial, Part(box,width*.12f,.47f,width*.76f,.5f), stroke);
                Draw(pair >= 0 ? "ㅗㅗㅗㅜㅜㅜㅡ"[pair] : vowel, Part(box,0,0,width,.34f), stroke);
            }
            else Draw(initial, Part(box,0,.1f,width,.8f), stroke);
            if (vertical) Draw(side, Part(box,width+.13f,0,.87f-width,1), stroke);
        }

        static void Draw(char c, Rect box, Action<Rect,string> stroke)
        {
            int pair = "ㄲㄸㅃㅆㅉㄳㄵㄶㄺㄻㄼㄽㄾㄿㅀㅄ".IndexOf(c);
            if (pair >= 0)
            {
                Draw("ㄱㄷㅂㅅㅈㄱㄴㄴㄹㄹㄹㄹㄹㄹㄹㅂ"[pair],Part(box,0,0,.39f,1),stroke);
                Draw("ㄱㄷㅂㅅㅈㅅㅈㅎㄱㅁㅂㅅㅌㅍㅎㅅ"[pair],Part(box,.61f,0,.39f,1),stroke);
                return;
            }
            void S(string path) => stroke(box,path);
            switch (c)
            {
                case 'ㄱ': S("099980"); break;
                case 'ㄴ': S("090091"); break;
                case 'ㄷ': S("0999"); S("090091"); break;
                case 'ㄹ': S("09999505"); S("050091"); break;
                case 'ㅁ': S("0900"); S("099990"); S("0090"); break;
                case 'ㅂ': S("0900"); S("9990"); S("0595"); S("0090"); break;
                case 'ㅅ': S("593400"); S("4590"); break;
                case 'ㅇ': S("49180603207093967849"); break;
                case 'ㅈ': S("09996300"); S("5490"); break;
                case 'ㅊ': S("2979"); S("06966300"); S("5390"); break;
                case 'ㅋ': S("099980"); S("0595"); break;
                case 'ㅌ': S("0999"); S("0595"); S("090091"); break;
                case 'ㅍ': S("0999"); S("2920"); S("7970"); S("0090"); break;
                case 'ㅎ': S("2979"); S("0696"); S("4413122070827344"); break;
                case 'ㅏ': S("0900"); S("0595"); break;
                case 'ㅐ': S("0900"); S("0595"); S("9990"); break;
                case 'ㅑ': S("0900"); S("0797"); S("0393"); break;
                case 'ㅒ': S("0900"); S("0797"); S("0393"); S("9990"); break;
                case 'ㅓ': S("0595"); S("9990"); break;
                case 'ㅔ': S("0545"); S("4940"); S("9990"); break;
                case 'ㅕ': S("0797"); S("0393"); S("9990"); break;
                case 'ㅖ': S("0747"); S("0343"); S("4940"); S("9990"); break;
                case 'ㅗ': S("4941"); S("0191"); break;
                case 'ㅛ': S("2921"); S("7971"); S("0191"); break;
                case 'ㅜ': S("0898"); S("4840"); break;
                case 'ㅠ': S("0898"); S("2820"); S("7870"); break;
                case 'ㅡ': S("0595"); break;
                case 'ㅣ': S("5950"); break;
            }
        }
    }
}
