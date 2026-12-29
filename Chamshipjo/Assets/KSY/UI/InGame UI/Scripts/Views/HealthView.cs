using UnityEngine;

namespace KSY.InGame
{
    /// <summary>체력. 최대 체력만큼 하트를 만든다.</summary>
    public sealed class HealthView : HudView<IHealth>
    {
        [Tooltip("복제해서 쓰는 하트. 꺼 둔 채로 둔다.")]
        [SerializeField] HeartView heartTemplate;

        TemplateList<HeartView> hearts;

        protected override void Show(IHealth health, bool instant)
        {
            hearts ??= new TemplateList<HeartView>(heartTemplate);
            hearts.SetCount(health.Max);
            for (int i = 0; i < health.Max; i++) hearts[i].SetAlive(i < health.Current, instant);
        }
    }
}
