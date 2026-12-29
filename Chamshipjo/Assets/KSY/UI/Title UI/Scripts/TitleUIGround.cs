using UnityEngine;

/// <summary>타이틀의 배경에 붙인다. 메뉴가 아닌 맨 땅을 눌렀을 때 소리를 낸다.</summary>
public class TitleUIGround : PixelUIGround
{
    [SerializeField] TitleUISound sound;

    protected override IGroundSound Sound => sound;
}
