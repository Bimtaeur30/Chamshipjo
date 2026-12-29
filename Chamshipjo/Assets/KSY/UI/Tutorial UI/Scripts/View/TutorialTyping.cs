using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 같은 오브젝트의 Text를 왼쪽부터 한 글자씩 톡톡 띄운다. 다 나타난 뒤에는 움직이지 않는다.
    /// 강조한 말만 한 글자씩 쾅쾅 찍히고, 떠 있는 동안 가끔 왼쪽부터 통통 튄다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class TutorialTyping : BaseMeshEffect
    {
        struct Letter
        {
            public float Appears;
            public bool Strong;
        }

        const int LetterVertices = 4;
        // 강조한 말을 찍기 전에 쉬는 시간과, 다음 글자를 찍기까지의 시간
        const float AccentPause = 0.12f, AccentDelay = 0.08f;
        // 다 나타난 뒤 처음 튀기까지의 시간, 다시 튀기까지의 시간, 옆 글자가 따라 튀기까지의 시간
        const float BounceWait = 0.7f, BouncePeriod = 1.9f, BounceDelay = 0.06f;

        [Tooltip("다음 글자가 나타나기까지의 시간.")]
        [SerializeField] float delay = 0.035f;
        [Tooltip("글자 하나가 튀어 올랐다가 내려앉는 시간.")]
        [SerializeField] float hopTime = 0.16f;
        [Tooltip("튀어 오르는 높이. 도트 단위다.")]
        [SerializeField] float hopHeight = 4f;
        [Tooltip("도트 한 칸의 크기.")]
        [SerializeField] float pixelSize = 4f;

        float time = float.MaxValue;
        // 남은 글자를 한꺼번에 보여 달라고 한 시간. 그런 적이 없으면 MaxValue다.
        float rushed = float.MaxValue;
        // 보이는 글자가 나타나는 때. Text는 빈칸의 그림을 만들지 않을 때가 있어서, 빈칸을 뺀 것도 함께 둔다.
        readonly List<Letter> letters = new List<Letter>(), inked = new List<Letter>();
        bool accented;
        // 꺾쇠를 뺀 글. letters와 순서가 같다.
        string spoken = string.Empty;

        Text Label => (Text)graphic;

        /// <summary>첫 글자부터 마지막 글자까지 나타나는 데 걸리는 시간.</summary>
        public float Length { get; private set; }

        /// <summary>글자가 다 나타나 자리 잡았는지.</summary>
        public bool Finished => time >= rushed || time > Length + hopTime;

        /// <summary>글자가 나타날 때 말소리를 낼 사람. 정하지 않으면 소리가 없다.</summary>
        public TalkSpeaker Speaker { get; set; }

        /// <summary>강조한 글자가 움직이는 순간에 반짝이는 색.</summary>
        public Color32 AccentFlash { get; set; }

        /// <summary>남은 글자를 한꺼번에 보여 준다. 강조한 말은 그 순간 다 같이 찍힌다.</summary>
        public void Finish()
        {
            if (Finished) return;
            rushed = time;
            TalkVoice.Stop(this);
            graphic.SetVerticesDirty();
        }

        /// <param name="startDelay">첫 글자가 나타나기까지의 시간. 앞줄이 끝난 뒤에 이어지게 할 때 쓴다.</param>
        public void Play(string text, float startDelay = 0f)
        {
            TalkVoice.Stop(this);
            Label.text = text;
            Measure(text);
            time = -startDelay;
            rushed = float.MaxValue;
            graphic.SetVerticesDirty();
        }

        /// <returns>그사이에 강조한 글자가 찍혔는지.</returns>
        public bool Tick(float deltaTime)
        {
            if (Finished && !accented) return false;
            int landed = CountLanded();
            float before = time;
            time += deltaTime;
            Speak(before);
            graphic.SetVerticesDirty();
            return CountLanded() > landed;
        }

        // 강조한 글자는 찍히는 소리가 따로 나므로 말하지 않는다.
        void Speak(float before)
        {
            if (rushed < float.MaxValue) return;
            for (int i = 0; i < letters.Count; i++)
                if (!letters[i].Strong && letters[i].Appears >= before && letters[i].Appears < time)
                    TalkVoice.Say(this, Speaker, spoken, i);
        }

        protected override void OnDisable()
        {
            TalkVoice.Stop(this);
            base.OnDisable();
        }

        int CountLanded()
        {
            int count = 0;
            foreach (Letter letter in inked)
                if (letter.Strong && time >= Mathf.Min(letter.Appears, rushed) + TutorialAccentPose.DropTime) count++;
            return count;
        }

        // 꺾쇠는 보이지 않으므로 세지 않는다. 색을 바꾸는 꺾쇠 안에 있는 글자가 강조한 말이다.
        void Measure(string text)
        {
            Length = 0f;
            accented = false;
            letters.Clear();
            inked.Clear();
            var plain = new System.Text.StringBuilder();
            bool tag = false, strong = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '<')
                {
                    tag = true;
                    strong = text[i + 1] != '/';
                    if (strong) Length += AccentPause;
                    accented |= strong;
                }
                else if (text[i] == '>') tag = false;
                else if (!tag)
                {
                    var letter = new Letter { Appears = Length, Strong = strong };
                    letters.Add(letter);
                    plain.Append(text[i]);
                    if (!char.IsWhiteSpace(text[i])) inked.Add(letter);
                    Length += strong ? AccentDelay : delay;
                }
            }
            spoken = plain.ToString();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            int count = mesh.currentVertCount / LetterVertices;
            List<Letter> drawn = count == inked.Count ? inked : letters;
            int accents = 0;
            for (int i = 0; i < Mathf.Min(count, drawn.Count); i++)
            {
                Letter letter = drawn[i];
                int first = i * LetterVertices;
                float age = time - Mathf.Min(letter.Appears, rushed);
                if (age < 0f) Hide(mesh, first);
                else if (letter.Strong) Pose(mesh, first, age < TutorialAccentPose.StampTime ? TutorialAccentPose.Stamp(age) : Bounce(accents));
                else Lift(mesh, first, Mathf.Round(hopHeight * PixelUIEase.Arc(age / hopTime)) * pixelSize);
                if (letter.Strong) accents++;
            }
        }

        // 왼쪽 글자부터 차례로 튀고, 한 바퀴 돌면 잠시 쉬었다가 다시 튄다.
        TutorialAccentPose Bounce(int index)
        {
            float since = time - Mathf.Min(Length, rushed) - BounceWait - index * BounceDelay;
            return since < 0f ? TutorialAccentPose.Rest : TutorialAccentPose.Bounce(since % BouncePeriod);
        }

        static void Hide(VertexHelper mesh, int first)
        {
            UIVertex vertex = default;
            for (int i = first; i < first + LetterVertices; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.color.a = 0;
                mesh.SetUIVertex(vertex, i);
            }
        }

        static void Lift(VertexHelper mesh, int first, float height)
        {
            if (height == 0f) return;
            UIVertex vertex = default;
            for (int i = first; i < first + LetterVertices; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.position.y += height;
                mesh.SetUIVertex(vertex, i);
            }
        }

        // 글자의 아래쪽 가운데를 붙잡고 늘이거나 줄인다. 크기와 자리를 도트 칸에 맞춰 도트가 어긋나 보이지 않게 한다.
        void Pose(VertexHelper mesh, int first, TutorialAccentPose pose)
        {
            UIVertex vertex = default;
            mesh.PopulateUIVertex(ref vertex, first);
            Vector2 low = vertex.position, high = vertex.position;
            for (int i = first + 1; i < first + LetterVertices; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                low = Vector2.Min(low, vertex.position);
                high = Vector2.Max(high, vertex.position);
            }
            Vector2 size = high - low;
            if (size.x <= 0f || size.y <= 0f) return;

            var scale = new Vector2(Dots(size.x * pose.Width) / size.x, Dots(size.y * pose.Height) / size.y);
            if (pose.Width == 1f && pose.Height == 1f) scale = Vector2.one;
            var corner = new Vector2(low.x + Dots(size.x * (1f - scale.x) * 0.5f), low.y + Mathf.Round(pose.Lift) * pixelSize);
            for (int i = first; i < first + LetterVertices; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.position.x = corner.x + (vertex.position.x - low.x) * scale.x;
                vertex.position.y = corner.y + (vertex.position.y - low.y) * scale.y;
                vertex.color = Color32.Lerp(vertex.color, AccentFlash, pose.Flash);
                mesh.SetUIVertex(vertex, i);
            }
        }

        float Dots(float length) => Mathf.Round(length / pixelSize) * pixelSize;
    }
}
