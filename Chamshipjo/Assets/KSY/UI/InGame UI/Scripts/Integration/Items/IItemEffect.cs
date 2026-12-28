using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 게임 안에서 아이템 하나가 하는 일. 새 아이템은 이것을 구현해 GameHudInstaller의 목록에 넣고,
    /// Items 표의 같은 순서에 이름과 그림을 추가한다.
    /// </summary>
    public interface IItemEffect
    {
        /// <returns>쓰고 나서 요정이 할 말</returns>
        string Apply(Transform user);
    }
}
