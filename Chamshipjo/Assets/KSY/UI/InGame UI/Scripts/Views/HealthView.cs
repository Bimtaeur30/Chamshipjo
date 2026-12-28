using System.Collections.Generic;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>체력. 최대 체력만큼 하트를 만든다.</summary>
    public sealed class HealthView : HudView<IHealth>
    {
        [Tooltip("복제해서 쓰는 하트. 꺼 둔 채로 둔다.")]
        [SerializeField] HeartView heartTemplate;

        readonly List<HeartView> hearts = new();

        protected override void Show(IHealth health, bool instant)
        {
            while (hearts.Count < health.Max) hearts.Add(CreateHeart());
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].gameObject.SetActive(i < health.Max);
                hearts[i].SetAlive(i < health.Current, instant);
            }
        }

        HeartView CreateHeart()
        {
            HeartView heart = Instantiate(heartTemplate, heartTemplate.transform.parent);
            heart.gameObject.SetActive(true);
            return heart;
        }
    }
}
