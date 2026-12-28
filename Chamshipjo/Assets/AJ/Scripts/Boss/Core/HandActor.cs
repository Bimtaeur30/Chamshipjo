using System;
using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 학생의 손. 이 오브젝트의 위치 = 책상 위 타격 지점(스프라이트 피벗).
    /// 탑다운이라 높이는 그림을 위로 띄우고 키우는 것 + 그림자로 표현한다.
    /// </summary>
    public class HandActor : MonoBehaviour
    {
        [Serializable]
        struct PoseSprite
        {
            public HandPose pose;
            public Sprite sprite;
        }

        [SerializeField] SpriteRenderer visual;
        [SerializeField] SpriteRenderer shadow;
        [SerializeField] PoseSprite[] poses;
        [SerializeField] Vector2 homePosition;
        [SerializeField] float liftOffset = 1.2f;
        [SerializeField] float liftScale = 0.25f;

        float height;

        public Vector2 Position => transform.position;
        public Vector2 HomePosition => homePosition;

        void Awake() => ResetToHome();

        public void SetPose(HandPose pose)
        {
            foreach (var p in poses)
            {
                if (p.pose != pose) continue;
                visual.sprite = shadow.sprite = p.sprite;
                return;
            }
            Debug.LogWarning($"{name}: {pose} 포즈 스프라이트가 없습니다.", this);
        }

        public void Place(Vector2 position, float newHeight)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            height = newHeight;
            visual.transform.localPosition = Vector3.up * (height * liftOffset);
            visual.transform.localScale = Vector3.one * (1f + height * liftScale);
            shadow.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.4f, 0.2f, height));
        }

        public IEnumerator MoveTo(Vector2 target, float targetHeight, float duration)
        {
            Vector2 from = Position;
            float fromHeight = height;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                Place(Vector2.Lerp(from, target, k), Mathf.Lerp(fromHeight, targetHeight, k));
                yield return null;
            }
            Place(target, targetHeight);
        }

        public IEnumerator ReturnHome(float duration) => MoveTo(homePosition, 0f, duration);

        public void ResetToHome() => Place(homePosition, 0f);
    }
}
