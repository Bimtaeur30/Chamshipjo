using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    // 유물과 무기의 획득 연출. 실제 슬롯은 그대로 두고 복사한 그림만 이동한다.
    sealed class PickupFlight
    {
        const float Travel = .46f, Settle = .19f;
        readonly Image icon;
        readonly Transform card;
        readonly Vector3 start, cardScale;
        readonly float growth, punch, lift;
        float launchScale;
        Image copy;
        float elapsed;

        public bool FlyingTo(Image target) => copy && icon == target;

        public static PickupFlight Launch(Image icon, Transform card, Vector3 origin, float growth, float punch, bool toss = false)
        {
            var camera = Camera.main;
            if (!camera || !icon.sprite || !icon.canvas) return null;
            var point = camera.WorldToScreenPoint(origin);
            if (point.z <= 0) return null;
            point.z = icon.transform.position.z;
            var flight = new PickupFlight(icon, card, point, growth, punch);
            if (toss)
                flight.launchScale = (camera.WorldToScreenPoint(origin+Vector3.right*.87f).x-point.x)
                    / Mathf.Max(1,icon.rectTransform.rect.width*icon.transform.lossyScale.x);
            return flight;
        }

        PickupFlight(Image icon, Transform card, Vector3 start, float growth, float punch)
        {
            this.icon = icon;
            this.card = card;
            this.start = start;
            this.growth = growth;
            this.punch = punch;
            cardScale = card.localScale;
            var canvas = icon.canvas.rootCanvas;
            lift = Mathf.Clamp((Screen.height - start.y) * .8f, 0, 155 * canvas.scaleFactor);
            copy = new GameObject("Flying Pickup", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            copy.transform.SetParent(canvas.transform, false);
            copy.raycastTarget = false;
            copy.sprite = icon.sprite;
            copy.color = icon.color;
            copy.preserveAspect = icon.preserveAspect;
            copy.rectTransform.sizeDelta = icon.rectTransform.rect.size;
            copy.transform.position = start;
            icon.enabled = false;
        }

        public bool Advance(float delta)
        {
            elapsed += delta;
            if (elapsed < Travel)
            {
                float t = elapsed / Travel;
                float arc = 4 * t * (1 - t);
                bool toss = launchScale > 0;
                float travel = toss ? t*(.68f+.32f*t) : t*t;
                var pos = Vector3.Lerp(start, icon.transform.position, travel);
                copy.transform.position = pos + Vector3.up * (arc * lift);
                float scale = icon.transform.lossyScale.x / copy.transform.parent.lossyScale.x;
                float size = (toss ? Mathf.Lerp(launchScale,1,travel) : 1) + growth*arc;
                copy.transform.localScale = Vector3.one * (scale * size);
                copy.transform.localRotation = Quaternion.Euler(0, 0, toss ? -25-335*travel : -18*arc);
                return false;
            }

            Land();
            float u = Mathf.Clamp01((elapsed - Travel) / Settle);
            float bounce = Mathf.Cos(u * Mathf.PI * 2) * (1 - u) * (1 - u);
            card.localScale = launchScale > 0
                ? Vector3.Scale(cardScale,new Vector3(1+punch*bounce,1-.65f*punch*bounce,1))
                : cardScale * (1 + punch * bounce);
            return u >= 1;
        }

        void Land()
        {
            if (!copy) return;
            Object.Destroy(copy.gameObject);
            copy = null;
            icon.enabled = true;
        }

        public void Cancel()
        {
            Land();
            card.localScale = cardScale;
        }
    }
}
