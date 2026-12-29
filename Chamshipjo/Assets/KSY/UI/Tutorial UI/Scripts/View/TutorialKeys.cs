using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>안내에 나오는 조작의 종류.</summary>
    public enum TutorialKey { None, Move, Dash, Attack, Pull, SwitchWeapon, Items, Web, Retry, Next }

    /// <summary>종이 오른쪽 아래의 키 그림. 지금 배우는 조작 한 가지만 보여 준다.</summary>
    public class TutorialKeys : MonoBehaviour
    {
        [SerializeField] TutorialKeyGroup[] groups = new TutorialKeyGroup[0];

        public void Show(TutorialKey key)
        {
            foreach (TutorialKeyGroup group in groups) group.Show(group.Key == key);
        }
    }
}
