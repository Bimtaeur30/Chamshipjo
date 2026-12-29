using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace KSY.Tutorial
{
    /// <summary>
    /// 화면 위에 걸린 안내 종이. 처음에는 툭 떨어지고, 단계가 바뀌면 앞장이 말려 올라가 넘어간다.
    /// 새 장이 펴지면 번호, 제목, 글, 목표, 키가 차례로 톡톡 나타난다.
    /// </summary>
    public sealed class TutorialNote : MonoBehaviour
    {
        [SerializeField] TutorialSlide slide;
        [SerializeField] TutorialPageFlip flip;
        [SerializeField] TutorialSound sound;

        [Tooltip("종이 전체. 닿거나 맞으면 출렁인다.")]
        [SerializeField] JellyPart sheet;

        [Header("내용")]
        [SerializeField] TutorialCenteredText number;
        [SerializeField] TutorialPop numberPop;
        [Tooltip("이야기 장면에서 번호 대신 나오는 별.")]
        [SerializeField] GameObject star;
        [SerializeField] TutorialFace face;
        [SerializeField] Text title;
        [SerializeField] TutorialHop titleHop;
        [SerializeField] TutorialMessage message;
        [SerializeField] TutorialGoal goal;
        [SerializeField] TutorialKeys keys;
        [SerializeField] TutorialShine shine;

        [Header("연출")]
        [Tooltip("떨어질 때 종이 끝에서 튀는 부스러기.")]
        [SerializeField] PixelUISpecks crumbs;
        [SerializeField] Color32 crumbColor = new Color32(248, 249, 244, 255);
        [Tooltip("부스러기가 튀는 폭. 도트 단위다.")]
        [SerializeField] float crumbWidth = 270f;
        [SerializeField, Min(0)] int crumbCount = 14;
        [Tooltip("종이가 닿은 뒤 목표 수가 나타나기까지의 시간.")]
        [SerializeField, Min(0f)] float goalDelay = 0.12f;
        [Tooltip("다시 해 보라고 할 때 좌우로 흔들리는 세기.")]
        [SerializeField] float shake = 190f;
        [SerializeField] float pixelSize = 4f;

        [Header("읽는 시간")]
        [Tooltip("글이 다 나온 뒤 적어도 이만큼은 다음 글로 바꾸지 않는다.")]
        [SerializeField, Min(0f)] float readTime = 0.9f;
        [Tooltip("한 글자마다 더하는 시간.")]
        [SerializeField, Min(0f)] float readTimePerLetter = 0.05f;
        [Tooltip("급한 설명이 끼어들 때도 적어도 이만큼은 보여 준다.")]
        [SerializeField, Min(0f)] float glanceTime = 0.7f;

        // 새 장이 펴진 뒤에 할 일. 떨어지거나 넘어가는 동안 바뀐 글과 키는 다 펴지는 순간 나타난다.
        readonly Queue<Action> afterHit = new Queue<Action>();
        Action nextPage;
        // 앞의 글을 다 읽기 전에 온 글. 여러 개가 오면 마지막 것만 남는다.
        Action nextText;
        string said;
        float readLeft, writtenFor;

        void Awake()
        {
            crumbs.Setup(pixelSize);
            slide.Hit += OnHit;
            slide.Gone += OnGone;
            flip.Turned += OnTurned;
        }

        /// <summary>새 단계의 종이로 바꾼다.</summary>
        public void Open(int step, string stepTitle, int goalCount)
        {
            afterHit.Clear();
            afterHit.Enqueue(() => Reveal(goalCount));
            nextPage = () => Fill(step, stepTitle);
            Change();
        }

        /// <summary>요정이 말하는 종이로 바꾼다.</summary>
        public void OpenStory(string speaker)
        {
            afterHit.Clear();
            afterHit.Enqueue(() => Reveal(0));
            nextPage = () => FillStory(speaker);
            Change();
        }

        /// <summary>자리에 닿았고 넘어가는 중도 아니어서 글을 바로 쓸 수 있는지.</summary>
        public bool Ready => slide.Landed && !flip.Playing;

        /// <summary>글이 다 나왔는지. 종이가 떨어지는 동안에는 아직이다.</summary>
        public bool Finished => Ready && message.Finished;

        /// <summary>아직 읽을 시간이 남았거나, 이어서 나올 글이 있는지.</summary>
        public bool Reading => slide.Shown && (readLeft > 0f || nextText != null);

        /// <summary>급한 설명이 끼어들어도 될 만큼, 글이 다 나오고 훑어볼 시간이 지났는지.</summary>
        public bool Glanced => Finished && writtenFor >= glanceTime;

        public void FinishText() => message.Finish();

        public void Show(bool show)
        {
            if (show == slide.Shown) return;
            if (show) Enter();
            else Leave();
        }

        public void Hide()
        {
            afterHit.Clear();
            nextPage = null;
            Forget();
            keys.Show(TutorialKey.None);
            crumbs.Clear();
            shine.Hide();
            sheet.Rest();
            flip.Stop();
            slide.Hide();
        }

        /// <summary>안내 글을 바꾼다. 앞의 글을 읽는 중이면 다 읽은 뒤에 바뀌고, 이미 나와 있는 글이면 그대로 둔다.</summary>
        public void Say(string text) => AfterHit(() =>
        {
            if (said == text) nextText = null;
            else AfterRead(() => Nod(text));
        });

        /// <summary>다시 해 보라는 글. 종이가 고개를 젓듯 흔들린다.</summary>
        public void SayRetry(string text) => AfterHit(() => AfterRead(() =>
        {
            Write(text);
            face.Wince();
            slide.Kick(new Vector2(shake, 0f));
            sound.Retry();
        }));

        /// <summary>눌러서 넘기는 설명. 기다리던 글은 버리고 바로 바꾼다.</summary>
        public void Explain(string text)
        {
            Forget();
            Nod(text);
        }

        /// <summary>플레이어가 다 읽고 넘겼다. 다음 글은 기다리지 않는다.</summary>
        public void MarkRead() => readLeft = 0f;

        public void ShowKeys(TutorialKey key) => AfterHit(() => keys.Show(key));

        public void RaiseGoal(int current, int goalCount) => AfterHit(() =>
        {
            face.Cheer();
            goal.Raise(current, current >= goalCount, sound.RollTick, () =>
            {
                sound.Goal(current);
                slide.Kick(new Vector2(0f, 46f));
            });
        });

        /// <summary>무거운 것이 옆에 떨어진 듯 튄다.</summary>
        public void Jolt()
        {
            slide.Kick(new Vector2(0f, 110f));
            sheet.Kick(tilt: 1.2f);
        }

        public void Cheer() => face.Cheer();

        public void Tick(float deltaTime)
        {
            slide.Tick(deltaTime);
            flip.Tick(deltaTime);
            message.Tick(deltaTime);
            TickRead(deltaTime);
            goal.Tick(deltaTime);
            face.Tick(deltaTime);
            shine.Tick(deltaTime);
            crumbs.Tick(deltaTime);
        }

        void AfterHit(Action action)
        {
            if (Ready) action();
            else afterHit.Enqueue(action);
        }

        void AfterRead(Action action)
        {
            if (readLeft > 0f) nextText = action;
            else action();
        }

        // 글이 다 나온 뒤부터 읽는 시간을 잰다.
        void TickRead(float deltaTime)
        {
            if (!Finished) return;
            writtenFor += deltaTime;
            if (readLeft <= 0f) return;
            readLeft -= deltaTime;
            if (readLeft > 0f || nextText == null) return;
            Action action = nextText;
            nextText = null;
            action();
        }

        void Forget()
        {
            readLeft = 0f;
            nextText = null;
        }

        void Nod(string text)
        {
            Write(text);
            face.Nod();
            slide.Kick(new Vector2(0f, -34f));
        }

        void Write(string text)
        {
            said = text;
            writtenFor = 0f;
            readLeft = readTime + readTimePerLetter * text.Length;
            message.Play(text);
        }

        // 자리에 있으면 종이를 넘기고, 움직이는 중이면 나갔다가 새로 들어온다.
        void Change()
        {
            if (slide.Landed) TurnPage();
            else if (slide.Shown) Leave();
            else Enter();
        }

        void TurnPage()
        {
            keys.Show(TutorialKey.None);
            sound.Note();
            flip.Play();
        }

        void Enter()
        {
            Turn();
            slide.Enter();
        }

        void Leave()
        {
            flip.Stop();
            sound.Note();
            slide.Leave();
        }

        // 다음 종이가 있으면 안 보이는 동안 내용을 갈아 끼운다.
        void Turn()
        {
            nextPage?.Invoke();
            nextPage = null;
        }

        void Fill(int step, string stepTitle)
        {
            number.Set((step + 1).ToString());
            Clean(stepTitle, false);
        }

        void FillStory(string speaker) => Clean(speaker, true);

        void Clean(string newTitle, bool story)
        {
            star.SetActive(story);
            number.gameObject.SetActive(!story);
            face.Calm();
            title.text = newTitle;
            message.Clear();
            Forget();
            said = null;
            keys.Show(TutorialKey.None);
            // 번호와 목표는 종이가 닿은 뒤에 나타난다.
            numberPop.Play(float.MaxValue);
            goal.Show(0, 0f);
        }

        void Reveal(int goalCount)
        {
            numberPop.Play();
            titleHop.Play();
            shine.Play(0.1f);
            goal.Show(goalCount, goalDelay);
        }

        void OnGone()
        {
            if (nextPage != null) Enter();
        }

        // 종이가 넘어간 힘에 종이가 위로 살짝 딸려 올라갔다 온다.
        void OnTurned()
        {
            Turn();
            slide.Kick(new Vector2(0f, 60f));
            sheet.Kick(squash: 0.035f);
            Flush();
        }

        void OnHit()
        {
            sound.Land();
            sheet.Kick(squash: -0.06f, tilt: 0.9f);
            for (int i = 0; i < crumbCount; i++)
            {
                float x = ((i + Random.value) / crumbCount - 0.5f) * crumbWidth;
                crumbs.Burst(new Vector2(x, 0f), 1, -90f, 60f, 70f, 0.45f, 2, crumbColor, 240f);
            }
            Flush();
        }

        void Flush()
        {
            while (afterHit.Count > 0) afterHit.Dequeue()();
        }
    }
}
