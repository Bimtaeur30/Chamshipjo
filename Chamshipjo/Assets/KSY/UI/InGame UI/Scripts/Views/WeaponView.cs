using System.Collections;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>가운데에 지금 든 무기, 양옆에 이전 무기와 다음 무기를 보여 준다.</summary>
    public sealed class WeaponView : HudView<IWeaponRack>
    {
        [SerializeField] EntryView current;
        [SerializeField] EntryView previous;
        [SerializeField] EntryView next;

        [Header("바꿀 때 톡 커지는 효과")]
        [SerializeField, Min(1f)] float popScale = 1.15f;
        [SerializeField, Min(0.01f)] float popTime = 0.14f;

        int shownIndex;

        protected override void Show(IWeaponRack weapons, bool instant)
        {
            if (weapons.Count == 0)
            {
                current.Clear();
                previous.Clear();
                next.Clear();
                return;
            }

            int index = weapons.CurrentIndex;
            current.Show(weapons.GetWeapon(index));
            ShowNeighbor(previous, weapons, index - 1);
            ShowNeighbor(next, weapons, index + 1);

            if (!instant && index != shownIndex && isActiveAndEnabled)
            {
                StopAllCoroutines();
                StartCoroutine(Pop());
            }
            shownIndex = index;
        }

        static void ShowNeighbor(EntryView view, IWeaponRack weapons, int index)
        {
            if (weapons.Count > 1) view.Show(weapons.GetWeapon((index + weapons.Count) % weapons.Count));
            else view.Clear();
        }

        IEnumerator Pop()
        {
            for (float time = 0f; time < popTime; time += Time.unscaledDeltaTime)
            {
                current.transform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, time / popTime);
                yield return null;
            }
            current.transform.localScale = Vector3.one;
        }
    }
}
