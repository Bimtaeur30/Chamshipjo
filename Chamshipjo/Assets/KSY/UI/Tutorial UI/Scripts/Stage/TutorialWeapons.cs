using System.Collections.Generic;
using System.Reflection;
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
        // 이만큼 남으면 새것으로 돌려놓는다. 부서지면 이번 문제에서 다시 뽑을 수 없어 단계를 끝낼 수 없다.
        const int SpareUses = 2;
        // 뽑은 무기의 목록과 글자를 놓는 일은 글자 뽑기 스크립트 안에만 있어서 이름으로 찾는다.
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Unlocked = typeof(QuestionHookPickup).GetField("unlocked", Hidden);
        static readonly MethodInfo PlaceLetter = typeof(QuestionHookPickup).GetMethod("Place", Hidden, null, new[] { typeof(int) }, null);

        [SerializeField] ExamSheet sheet;
        [SerializeField] QuestionHookPickup pickup;
        [SerializeField] PlayerWeaponController weapons;

        string passage;

        /// <summary>글자를 뽑거나 무기를 얻는 연출 중인지.</summary>
        public bool Pulling => pickup.Active;
        public bool Attacking => weapons.Current.Busy;

        public bool Has(char letter) => weapons.CanEquip(weapons.FindWeapon(letter));
        public bool Holding(char letter) => weapons.Current.Symbol == letter;

        // 연습하는 동안에는 무기가 부서지지 않는다.
        void Update()
        {
            WeaponBase weapon = weapons.Current;
            bool worn = weapon.Durability < weapon.MaxDurability && weapon.Durability <= SpareUses;
            if (worn && !weapon.Busy) weapon.ResetWeapon();
        }

        /// <summary>
        /// 이번 문제에서 반짝이는 글자를 숨긴다. 뽑는 연출 중이었다면 그만두고 멈춘 시간도 되돌린다.
        /// 계속 꺼 두면 Tab으로 모든 무기를 쓸 수 있게 되므로 바로 다시 켠다.
        /// </summary>
        public void HideLetter()
        {
            pickup.enabled = false;
            pickup.enabled = true;
        }

        /// <summary>글자가 부서지기 전의 지문을 기억해 둔다.</summary>
        public void RememberLetter() => passage = sheet.CurrentBlock.Passage.text;

        /// <summary>놓쳐서 부서진 글자를 다시 찍는다. RememberLetter를 먼저 불러 두어야 한다.</summary>
        /// <returns>다시 뽑을 수 있게 되었는지.</returns>
        public bool RestoreLetter()
        {
            if (PlaceLetter == null) return false;
            sheet.CurrentBlock.Passage.text = passage;
            PlaceLetter.Invoke(pickup, new object[] { sheet.QuestionIndex });
            return true;
        }

        /// <summary>글자를 뽑지 못했어도 그 무기를 손에 쥐여 준다. 반짝이던 글자는 숨긴다.</summary>
        public void Give(char letter)
        {
            HideLetter();
            WeaponBase weapon = weapons.FindWeapon(letter);
            if (Unlocked?.GetValue(pickup) is HashSet<WeaponBase> owned) owned.Add(weapon);
            // 목록의 이름이 바뀌어 찾지 못하면, 글자 뽑기를 꺼 두어 모든 무기를 쓸 수 있게 한다.
            else pickup.enabled = false;
            weapons.EquipReward(weapon);
            if (weapons.Sounds) weapons.Sounds.Reward();
        }

        /// <summary>반짝이는 글자와 그 위에 떠 있는 무기 표시까지 담는 자리.</summary>
        public TutorialSpot LetterSpot(char letter) => TutorialSpot.At(LetterPosition(letter) + new Vector2(0f, 0.7f), 1.45f);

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
