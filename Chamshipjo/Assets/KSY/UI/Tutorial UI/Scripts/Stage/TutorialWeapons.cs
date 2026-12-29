using Exam;
using KTJ;
using TMPro;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>시험지의 글자를 뽑아 무기를 얻는 과정과, 지금 든 무기를 알려 준다.</summary>
    public sealed class TutorialWeapons : MonoBehaviour
    {
        /// <summary>입체기동장치로 바뀌는 글자.</summary>
        public const char Grapple = '?';

        [SerializeField] ExamSheet sheet;
        [SerializeField] QuestionHookPickup pickup;
        [SerializeField] PlayerWeaponController weapons;

        /// <summary>글자를 뽑거나 무기를 얻는 연출 중인지.</summary>
        public bool Pulling => pickup.Active;
        public bool Attacking => weapons.Current.Busy;

        public bool Has(char letter) => pickup.Available(weapons.FindWeapon(letter));
        public bool Holding(char letter) => weapons.Current.Symbol == letter;

        /// <summary>
        /// 이번 문제에서 반짝이는 글자를 숨긴다. 뽑는 연출 중이었다면 그만두고 멈춘 시간도 되돌린다.
        /// 계속 꺼 두면 Tab으로 모든 무기를 쓸 수 있게 되므로 바로 다시 켠다.
        /// </summary>
        public void HideLetter()
        {
            pickup.enabled = false;
            pickup.enabled = true;
        }

        /// <summary>지금 문제의 지문에서 letter가 찍힌 자리. 없으면 지문의 가운데.</summary>
        public Vector2 LetterPosition(char letter)
        {
            TMP_Text passage = sheet.CurrentBlock.Passage;
            TMP_TextInfo info = passage.textInfo;
            for (int i = info.characterCount - 1; i >= 0; i--)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (character.isVisible && character.character == letter)
                    return passage.transform.TransformPoint((character.bottomLeft + character.topRight) * 0.5f);
            }
            return passage.transform.position;
        }
    }
}
