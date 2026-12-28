using System;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>예고 장판의 픽셀 그림. 비어 있으면 코드가 그린 원·네모를 쓴다.</summary>
    [Serializable]
    public class TelegraphSkin
    {
        public const float PixelsPerUnit = 18f;
        public const int MinDiameter = 16;

        [Tooltip("지름 16px 부터 1px 씩 큰 테두리")] public Sprite[] circles;
        public Sprite[] circleFills;
        [Tooltip("9분할(Border 5px)")] public Sprite rect;
        public Sprite rectFill;

        public bool HasCircles => circles != null && circles.Length > 0 && circleFills != null && circleFills.Length == circles.Length;
        public bool HasRect => rect && rectFill;
    }
}
