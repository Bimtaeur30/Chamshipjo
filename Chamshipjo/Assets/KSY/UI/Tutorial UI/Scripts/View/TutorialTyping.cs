using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>같은 오브젝트의 Text를 왼쪽부터 한 글자씩 톡톡 띄운다. 다 나타난 뒤에는 움직이지 않는다.</summary>
    [RequireComponent(typeof(Text))]
    public class TutorialTyping : BaseMeshEffect
    {
        const int LetterVertices = 4;

        [Tooltip("다음 글자가 나타나기까지의 시간.")]
        [SerializeField] float delay = 0.035f;
        [Tooltip("글자 하나가 튀어 올랐다가 내려앉는 시간.")]
        [SerializeField] float hopTime = 0.16f;
        [Tooltip("튀어 오르는 높이. 도트 단위다.")]
        [SerializeField] float hopHeight = 4f;
        [Tooltip("도트 한 칸의 크기.")]
        [SerializeField] float pixelSize = 4f;

        float time = float.MaxValue;
        int letters;

        Text Label => (Text)graphic;

        public float Delay => delay;

        /// <summary>글자가 다 나타나 자리 잡았는지.</summary>
        public bool Finished => time > letters * delay + hopTime;

        /// <summary>남은 글자를 한꺼번에 보여 준다.</summary>
        public void Finish()
        {
            time = float.MaxValue;
            graphic.SetVerticesDirty();
        }

        /// <param name="startDelay">첫 글자가 나타나기까지의 시간. 앞줄이 끝난 뒤에 이어지게 할 때 쓴다.</param>
        public void Play(string text, float startDelay = 0f)
        {
            Label.text = text;
            letters = CountLetters(text);
            time = -startDelay;
            graphic.SetVerticesDirty();
        }

        public void Tick(float deltaTime)
        {
            if (Finished) return;
            time += deltaTime;
            if (Finished) Finish();
            else graphic.SetVerticesDirty();
        }

        // 색을 바꾸는 꺾쇠 안의 글자는 보이지 않으므로 세지 않는다.
        static int CountLetters(string text)
        {
            int count = 0;
            bool tag = false;
            foreach (char letter in text)
            {
                if (letter == '<') tag = true;
                else if (letter == '>') tag = false;
                else if (!tag) count++;
            }
            return count;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                float age = time - i / LetterVertices * delay;
                mesh.PopulateUIVertex(ref vertex, i);
                if (age < 0f) vertex.color.a = 0;
                else vertex.position.y += Mathf.Round(hopHeight * PixelUIEase.Arc(age / hopTime)) * pixelSize;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
