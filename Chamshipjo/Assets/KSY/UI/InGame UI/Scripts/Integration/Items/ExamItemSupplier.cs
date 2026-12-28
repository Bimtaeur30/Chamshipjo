using System;
using System.Collections.Generic;
using Exam;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 시험이 시작될 때마다 플레이어의 가방을 아이템으로 채운다.
    /// 아이템이 무슨 일을 하는지는 IItemEffect가 정한다.
    /// </summary>
    public sealed class ExamItemSupplier : IDisposable
    {
        readonly ExamSheet sheet;
        readonly KTJ.PlayerItemController bag;
        readonly PencilControl pencil;
        readonly Notice notice;
        readonly IReadOnlyList<IItemEffect> effects;

        bool CanUse => sheet.IsQuestionReady && pencil.CanUse;

        public ExamItemSupplier(ExamSheet sheet, KTJ.PlayerItemController bag, PencilControl pencil,
            Notice notice, IReadOnlyList<IItemEffect> effects)
        {
            this.sheet = sheet;
            this.bag = bag;
            this.pencil = pencil;
            this.notice = notice;
            this.effects = effects;
            sheet.ExamStarted += OnExamStarted;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            if (sheet.IsRunning) Refill();
        }

        /// <summary>비어 있는 칸만 채운다. 고른 칸은 그대로 둔다.</summary>
        public void Refill()
        {
            int start = bag.Index;
            do
            {
                if (bag.Index < effects.Count) bag.TryAcquire(new Item(this, effects[bag.Index]));
                bag.Next();
            }
            while (bag.Index != start);
        }

        void OnExamStarted()
        {
            pencil.Clear();
            Refill();
        }

        void OnAnswerConfirmed(AnswerResult result) => pencil.Clear();

        bool TryUse(IItemEffect effect, Transform user)
        {
            if (!CanUse)
            {
                notice.Say("지금은 안 돼!");
                return false;
            }
            notice.Say(effect.Apply(user));
            return true;
        }

        public void Dispose()
        {
            sheet.ExamStarted -= OnExamStarted;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
        }

        sealed class Item : KTJ.IConsumable
        {
            readonly ExamItemSupplier supplier;
            readonly IItemEffect effect;

            public Item(ExamItemSupplier supplier, IItemEffect effect)
            {
                this.supplier = supplier;
                this.effect = effect;
            }

            public bool TryUse(Transform owner) => supplier.TryUse(effect, owner);
        }
    }
}
