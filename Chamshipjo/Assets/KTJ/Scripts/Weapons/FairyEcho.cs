using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    // Replay the original sweeps against the pencil's new position, including missed attacks.
    internal sealed class FairyEcho
    {
        struct Sample
        {
            public float due, angle, impulse, power;
            public Vector2 center, size, direction;
            public int strike, mask;
            public WeaponBase weapon;
            public Sprite sprite;
        }

        readonly Queue<Sample> pending = new();
        readonly HashSet<int> strikes = new();
        readonly List<Collider2D> hits = new();
        readonly PlayerWeaponController owner;
        readonly PlayerVisual visual;
        SpriteRenderer ghost;
        float until;
        int generation;
        static readonly Color Tint = new(.45f, .92f, 1, .68f);

        public FairyEcho(PlayerWeaponController owner, PlayerVisual visual)
        {
            this.owner = owner;
            this.visual = visual;
        }

        public void Clear()
        {
            generation++;
            pending.Clear();
            strikes.Clear();
            if (ghost) ghost.enabled = false;
        }

        public void Begin(Vector2 origin, Vector2 direction)
        {
            pending.Enqueue(new Sample { due = Time.time + .5f, center = origin,
                direction = direction, sprite = visual.Body.sprite });
        }

        public void Record(WeaponBase weapon, int strike, Vector2 center, Vector2 size,
            float angle, int mask, Vector2 direction, float impulse, float power)
        {
            pending.Enqueue(new Sample { due = Time.time + .5f, weapon = weapon, strike = strike,
                center = center, size = size, angle = angle, mask = mask,
                direction = direction, impulse = impulse, power = power * .4f });
        }

        public void Step()
        {
            if (owner.GetComponent<Player>().State == PlayerState.Dead)
            {
                Clear();
                return;
            }
            while (pending.Count > 0 && pending.Peek().due <= Time.time)
            {
                var s = pending.Dequeue();
                if (!s.weapon)
                {
                    strikes.Clear();
                    if (!ghost)
                    {
                        ghost = new GameObject("Second fairy").AddComponent<SpriteRenderer>();
                        ghost.transform.SetParent(owner.transform, false);
                        ghost.sharedMaterial = visual.Body.sharedMaterial;
                        ghost.sortingOrder = visual.Body.sortingOrder + 1;
                        ghost.color = Tint;
                    }
                    ghost.enabled = true;
                    owner.Relics.Signal(Relic.Fairy);
                    ghost.sprite = s.sprite;
                    ghost.transform.localScale = visual.Body.transform.localScale;
                    ghost.transform.position = s.center;
                    until = Time.time + .55f;
                    owner.Feedback.Burst(s.center, s.direction, Tint, .45f);
                    continue;
                }

                until = Time.time + .14f;
                owner.Feedback.Mark(s.center, Quaternion.Euler(0, 0, s.angle) * Vector3.right,
                    new Vector2(s.size.x, Mathf.Min(.16f, s.size.y)), Tint, .07f);
                if (strikes.Contains(s.strike)) continue;
                var filter = new ContactFilter2D { useTriggers = true };
                filter.SetLayerMask(s.mask);
                Physics2D.OverlapBox(s.center, s.size, s.angle, filter, hits);
                foreach (var hit in hits)
                {
                    var tip = hit.GetComponentInParent<PencilTip>();
                    if (!tip || !tip.Movable) continue;
                    strikes.Add(s.strike);
                    tip.Push(s.direction * (s.impulse * s.power), s.power);
                    if (s.weapon is TransportWeapon drive)
                        owner.StartCoroutine(Drive(tip, s.direction, drive.BaseDistance * s.power, drive.IsPull));
                    owner.Feedback.Burst(tip.TipPosition, s.direction, Tint, .65f);
                    break;
                }
            }
            if (ghost && ghost.enabled && Time.time >= until) ghost.enabled = false;
        }

        System.Collections.IEnumerator Drive(PencilTip tip, Vector2 direction, float distance, bool pull)
        {
            int run = generation;
            Vector2 origin = ghost.transform.position;
            var effects = tip.GetComponent<PencilEffects>();
            while (run == generation && tip && tip.Movable && distance > 0 && owner.Relics.Has(Relic.Fairy))
            {
                float step = Mathf.Min(distance, 6f * Time.fixedDeltaTime);
                if (pull)
                {
                    Vector2 delta = origin - tip.TipPosition;
                    if (delta.magnitude < .65f) yield break;
                    direction = delta.normalized;
                }
                if (effects && effects.isActiveAndEnabled) effects.Drive(direction * step);
                else tip.Push(direction * (step * 5));
                distance -= step;
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
