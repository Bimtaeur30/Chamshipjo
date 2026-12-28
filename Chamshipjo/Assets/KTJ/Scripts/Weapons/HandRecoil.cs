using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    // Rotate only the visual layers around the tip, leaving its gameplay transform untouched.
    internal sealed class HandRecoil
    {
        PencilTip tip;
        Transform hand, shadow;
        Quaternion restHand, restShadow;
        float started, amplitude;

        public void Strike(PencilTip target, Vector2 direction, float strength)
        {
            Reset();
            tip = target;
            hand = target.transform.Find("Visual");
            shadow = target.transform.Find("Shadow");
            if (hand) restHand = hand.localRotation;
            if (shadow) restShadow = shadow.localRotation;
            started = Time.time;
            amplitude = Mathf.Sign(direction.x + direction.y) * 7.5f * strength;
        }

        public void Tick()
        {
            if (!hand && !shadow) return;
            float t = Mathf.Clamp01((Time.time - started) / .26f);
            if (!tip || !tip.Movable || t >= 1)
            {
                Reset();
                return;
            }
            float angle = amplitude * Mathf.Sin(t * 11) * (1 - t) * (1 - t);
            var turn = Quaternion.Euler(0, 0, angle);
            if (hand) hand.localRotation = restHand * turn;
            if (shadow) shadow.localRotation = restShadow * turn;
        }

        public void Reset()
        {
            if (hand) hand.localRotation = restHand;
            if (shadow) shadow.localRotation = restShadow;
            hand = shadow = null;
            tip = null;
        }
    }
}
