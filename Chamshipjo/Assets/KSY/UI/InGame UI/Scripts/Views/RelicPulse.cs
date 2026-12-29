using KTJ;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace KSY.InGame
{
    // Animate the card, leaving the icon's hover transform to RelicTooltip.
    public sealed class RelicPulse : MaskableGraphic
    {
        PlayerRelics inventory;
        Transform card;
        Vector3 rest;
        Color32 accent;
        float start, phase, remaining;
        bool notebook;

        internal void Play(Relic relic, PlayerRelics source)
        {
            if (card && Time.time - start < .5f) return;
            if (!card)
            {
                card = transform.parent;
                rest = card.localScale;
            }
            inventory = source;
            notebook = relic == Relic.Notebook;
            accent = relic switch
            {
                Relic.Carbon or Relic.Fairy or Relic.Static => new Color32(99,225,255,255),
                Relic.Bag or Relic.Calculator or Relic.Marker or Relic.Oil => new Color32(255,103,120,255),
                Relic.Watch or Relic.Badge => new Color32(255,200,68,255),
                _ => new Color32(113,255,190,255)
            };
            start = Time.time;
            enabled = true;
            Update();
        }

        void Update()
        {
            if (!card) return;
            float age = Time.time - start;
            phase = Clamp01(age / .36f);
            remaining = notebook ? inventory.BoostRemaining : 0;
            if (phase >= 1 && remaining <= 0) { Stop(); return; }
            float kick = .33f * Sin(phase * PI * 2) * (1-phase) * (1-phase);
            card.localScale = Vector3.Scale(rest, new Vector3(1+kick, 1+kick*1.35f, 1));
            SetVerticesDirty();
        }

        internal void Stop()
        {
            if (card) card.localScale = rest;
            card = null;
            inventory = null;
            enabled = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            void Box(float x, float y, float w, float h, Color32 tint)
            {
                int n = vh.currentVertCount;
                vh.AddVert(new Vector3(x,y),tint,Vector2.zero);
                vh.AddVert(new Vector3(x,y+h),tint,Vector2.zero);
                vh.AddVert(new Vector3(x+w,y+h),tint,Vector2.zero);
                vh.AddVert(new Vector3(x+w,y),tint,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
                vh.AddTriangle(n,n+2,n+3);
            }
            if (phase < 1)
            {
                float r = 18 + 2 * Round(7 * (1 - Pow(1-phase, 3)));
                var tint = accent;
                tint.a = (byte)(255 * (1-phase*phase));
                for (int i = 0; i < 4; i++)
                {
                    float x = (i%2 == 0 ? -1 : 1), y = i < 2 ? -1 : 1;
                    Box(x*r-2, y*r-6, 4, 12, tint);
                    Box(x*r-6, y*r-2, 12, 4, tint);
                    Box(x*r-2, y*r-2, 4, 4, new Color32(255,255,255,tint.a));
                }
            }
            if (remaining > 0)
            {
                Box(-22,-26,44,8,new Color32(39,23,34,255));
                Box(-20,-24,4*Ceil(10*remaining),4,accent);
            }
        }
    }
}
