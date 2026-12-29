using System.Collections;
using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KTJ
{
    // Test-scene coordinator. AJ owns the attacks and the hand. This scene owns the answer history.
    public sealed class AnswerSession : MonoBehaviour
    {
        [SerializeField] BossController boss;
        [SerializeField] Player player;
        [SerializeField] AnswerChoice[] choices;
        [SerializeField] int[] answers = { 3, 1, 4, 2 };
        [SerializeField, Min(.1f)] float studentSpeed = 1;
        [SerializeField, Min(.1f)] float confirmTime = 3;
        readonly Stack<int> streaks = new();
        readonly List<int> history = new();
        PencilTip tip;
        PlayerWeaponController weapons;
        Vector2 spawn;
        bool retry;
        public PencilEffects Effects { get; private set; }
        public bool Choosing => tip && tip.Movable;
        public int Correct => answers[history.Count];
        public bool CanUndo => history.Count > 0;
        public string Phase { get; private set; }
        public string Result { get; private set; }
        public float Held { get; private set; }
        public float ConfirmTime => player.Relics.Duration(history.Count >= answers.Length || Holding == Correct, confirmTime);
        public int Holding { get; private set; }
        public string Progress => $"{Mathf.Min(history.Count + 1, answers.Length)} / {answers.Length}";

        void Start()
        {
            spawn = player.transform.position;
            weapons = player.GetComponent<PlayerWeaponController>();
            boss.Player = player.transform;
            player.GetComponent<PlayerMovement>().SetBounds(boss.Arena);
            tip = boss.RightHand.GetComponent<PencilTip>();
            Effects = tip.GetComponent<PencilEffects>();
            tip.Bind(player);
            Restart();
        }

        void Update()
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true) Restart();
            if (player.State != PlayerState.Dead || Phase == "사망") return;
            StopAllCoroutines();
            boss.StopPhase();
            EndChoice();
            Phase = "사망";
        }

        void Restart()
        {
            StopAllCoroutines();
            boss.StopPhase();
            EndChoice();
            boss.Mood.Reset();
            player.ResetPlayer();
            player.GetComponent<Rigidbody2D>().position = spawn;
            player.GetComponent<ExamItems>().Refill();
            history.Clear();
            streaks.Clear();
            Result = "";
            retry = false;
            StartCoroutine(Rounds());
        }

        void EndChoice()
        {
            player.Grip.SetTarget(null);
            tip.SetMovable(false);
            Effects.Clear();
            player.SetAttackEnabled(false);
            player.SetItemEnabled(false);
            player.SetDamageEnabled(false);
            Held = 0;
            Holding = 0;
            foreach (var c in choices) c.ResetVisual();
        }

        IEnumerator Rounds()
        {
            while (history.Count < answers.Length)
            {
                if (history.Count > 0 && !retry)
                {
                    Phase = "공격 회피";
                    player.SetDamageEnabled(true);
                    boss.StartPhase(history.Count);
                    while (boss.IsRunning) yield return null;
                    player.SetDamageEnabled(false);
                }
                retry = false;
                Phase = "답안 준비";
                foreach (var choice in choices) choice.Correct = choice.Number == Correct;
                boss.RightHand.SetPose(HandPose.Pencil);
                yield return boss.RightHand.MoveTo(boss.Arena.center, 0, .55f);
                Phase = "답안 선택";
                tip.SetMovable(true);
                player.Grip.SetTarget(tip.GetComponent<CircleCollider2D>());
                player.SetAttackEnabled(true);
                player.SetItemEnabled(true);
                yield return Choose();
                EndChoice();
                yield return boss.RightHand.ReturnHome(.45f);
            }
            int score = 0;
            for (int i = 0; i < history.Count; i++)
                if (history[i] == answers[i]) score++;
            Phase = $"시험 종료  {score} / {answers.Length} 정답";
        }

        IEnumerator Choose()
        {
            var wrong = choices[Correct % choices.Length];
            while (!retry)
            {
                float dt = Time.deltaTime;
                var from = tip.TipPosition;
                float motionDt = weapons.Current.InHitStop ? 0 : dt;
                var student = Vector2.MoveTowards(from, wrong.Position, studentSpeed * tip.StudentControl * motionDt) - from;
                // Advance both impulse and drag faster without speeding up the student or the timer.
                Vector2 impact = Vector2.zero;
                for (int i = 0; i < WeaponBase.SpeedMultiplier; i++)
                    impact += tip.Step(motionDt);
                var next = Effects.Resolve(from, student, impact);
                // Keep draining residual motion while pinned. The answer timer still runs.
                if (player.Grip.Holding) next = from;
                var arena = boss.Arena;
                next = Vector2.Max(arena.min, Vector2.Min(arena.max, next));
                boss.RightHand.Place(next, 0);
                player.Grip.CheckRelease();
                if (tip.ConsumePushed()) boss.AddAnnoyance(15);
                int inside = 0;
                foreach (var c in choices)
                    if (c.Contains(next)) inside = c.Number;
                Held = inside == 0 ? 0 : (Holding == inside ? Held : 0) + dt;
                Holding = inside;
                foreach (var c in choices)
                {
                    c.SetProgress(c.Number == inside ? Held / ConfirmTime : 0);
                    if (c.Number != inside || Held < ConfirmTime) continue;
                    streaks.Push(player.Relics.Streak);
                    player.Relics.Answer(c.Correct);
                    history.Add(inside);
                    Result = $"{history.Count}번 문제  ·  {inside}번 {(c.Correct ? "정답" : "오답")}";
                    boss.NotifyAnswerConfirmed(c);
                    yield break;
                }
                yield return null;
            }
        }

        public bool Undo()
        {
            if (!Choosing || !CanUndo || retry) return false;
            player.Relics.RestoreStreak(streaks.Pop());
            history.RemoveAt(history.Count - 1);
            retry = true;
            Result = "직전 답안 취소";
            return true;
        }

        public void Warp()
        {
            // Clear the previous weapon's momentum before relocating the pencil.
            tip.SetMovable(true);
            boss.RightHand.Place(choices[Correct - 1].Position, 0);
            player.Grip.CheckRelease();
        }
    }
}
