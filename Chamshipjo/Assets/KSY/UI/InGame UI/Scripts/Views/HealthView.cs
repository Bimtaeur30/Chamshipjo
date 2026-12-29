using UnityEngine;

namespace KSY.InGame
{
    /// <summary>체력. 최대 체력만큼 하트를 만든다.</summary>
    public sealed class HealthView : HudView<IHealth>
    {
        [Tooltip("복제해서 쓰는 하트. 꺼 둔 채로 둔다.")]
        [SerializeField] HeartView heartTemplate;

        [SerializeField] HeartView[] hearts = System.Array.Empty<HeartView>();
        internal Transform DamageTarget { get; set; }
        int previous;
        HeartBurst burst;

        internal void FlyHeart(Vector3 origin)
        {
            if (previous > 0 && previous <= hearts.Length && hearts[previous-1].isActiveAndEnabled)
                hearts[previous-1].FlyFrom(origin);
        }

        protected override void Show(IHealth health, bool instant)
        {
            if (hearts.Length < health.Max) System.Array.Resize(ref hearts, health.Max);
            for (int i = 0; i < hearts.Length; i++)
            {
                if (!hearts[i]) hearts[i] = Instantiate(heartTemplate, heartTemplate.transform.parent);
                hearts[i].gameObject.SetActive(i < health.Max);
                if (i < health.Max) hearts[i].SetAlive(i < health.Current, instant);
            }

            int lost = previous - health.Current;
            previous = health.Current;
            if (instant || lost < 0)
            {
                if (burst) burst.gameObject.SetActive(false);
            }
            else if (lost > 0 && DamageTarget && isActiveAndEnabled)
            {
                var view = Camera.main;
                if (!view) return;
                var canvas = GetComponentInParent<Canvas>().rootCanvas;
                if (!burst)
                {
                    burst = new GameObject("Heart Burst", typeof(RectTransform), typeof(CanvasRenderer), typeof(HeartBurst))
                        .GetComponent<HeartBurst>();
                    burst.transform.SetParent(canvas.transform, false);
                }
                burst.Play(view, DamageTarget.position, hearts[health.Current].CrackedSprite, lost);
            }
        }

        void OnDisable()
        {
            if (burst) burst.gameObject.SetActive(false);
        }
    }
}
