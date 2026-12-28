using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KTJ
{
    [RequireComponent(typeof(PlayerItemController))]
    public sealed class ExamItems : MonoBehaviour
    {
        sealed class Item : IConsumable
        {
            readonly Func<bool> use;
            public Item(Func<bool> use) => this.use = use;
            public bool TryUse(Transform owner) => use();
        }

        [SerializeField] AnswerSession session;
        readonly string[] names = { "브레인", "포스트잇", "풀", "웹슈터", "어디로든 문", "지우개" };
        PlayerItemController bag;
        string message;
        float until;
        public string Selected => names[bag.Index] + (bag.Held == null ? "  ·  소진" : "  ·  1개");
        public string Notice => Time.time < until ? message : "";

        public void Refill()
        {
            bag = GetComponent<PlayerItemController>();
            until = 0;
            Func<bool>[] actions = { Reveal, Block, Slow, Freeze, Warp, session.Undo };
            for (int i = 0; i < actions.Length; i++)
            {
                int slot = i;
                bag.TryAcquire(new Item(() => Use(names[slot], actions[slot])));
                bag.Next();
            }
        }

        void Update()
        {
            if (Keyboard.current?.qKey.wasPressedThisFrame == true) bag.Next();
        }

        bool Use(string label, Func<bool> action)
        {
            if (!session.Choosing) return false;
            bool success = action();
            message = success ? label + " 사용" : "취소할 답안이 없습니다";
            if (success && action == Reveal) message = $"브레인  ·  정답은 {session.Correct}번";
            until = Time.time + 3;
            return success;
        }

        bool Reveal() => true;
        bool Block()
        {
            session.Effects.Block(transform.position);
            return true;
        }

        bool Slow()
        {
            session.Effects.Slow();
            return true;
        }

        bool Freeze()
        {
            session.Effects.Freeze();
            return true;
        }

        bool Warp()
        {
            session.Warp();
            return true;
        }
    }
}
