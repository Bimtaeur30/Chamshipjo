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
            [Tooltip("손에 든 연필. 없으면 비운다")] public Sprite pencil;
            [Tooltip("연필을 덮는 부분(손등). 없으면 비운다")] public Sprite over;
        }

        [SerializeField] SpriteRenderer visual;
        [SerializeField] SpriteRenderer shadow;
        [SerializeField] PoseSprite[] poses;
        [Tooltip("손 아래에 그리는 연필 (오른손만)")]
        [SerializeField] SpriteRenderer pencil;
        [SerializeField] SpriteRenderer pencilShadow;
        [Tooltip("연필 위에 겹치는 손등")]
        [SerializeField] SpriteRenderer overlay;
        [SerializeField] Vector2 homePosition;
        [SerializeField] float liftOffset = 1.2f;
        [SerializeField] float liftScale = 0.25f;

        float height;
        Color? normalColor;

        public Vector2 Position => transform.position;
        /// <summary>그림만 떠는 정도. 책상 위 지점(판정)은 움직이지 않는다.</summary>
        public Vector2 Jitter { get; set; }
        public Sprite Sprite => visual.sprite;
        public bool Flipped => visual.flipX;
        public Vector2 HomePosition => homePosition + Offset + Park;
        /// <summary>쉬는 자리를 더 옮긴다. 2페이즈에서는 화면 아래로 내려 싸움을 가리지 않게 한다.</summary>
        public Vector2 Park { get; set; }

        Sprite shortArm, longArm;

        /// <summary>손목에서 끊긴 그림 대신 팔이 이어진 그림을 쓴다. 피벗이 같아야 한다. null 이면 원래대로.</summary>
        public void UseLongArm(HandPose pose, Sprite sprite)
        {
            if (longArm) Swap(longArm, shortArm);
            shortArm = longArm = null;
            if (!sprite) return;
            foreach (var p in poses)
                if (p.pose == pose) shortArm = p.sprite;
            if (!shortArm) return;
            longArm = sprite;
            Swap(shortArm, longArm);
        }

        void Swap(Sprite from, Sprite to)
        {
            if (savedSprite == from) savedSprite = to;
            if (visual.sprite == from) visual.sprite = shadow.sprite = to;
        }

        /// <summary>그림자가 책상보다 위에 그려지게.</summary>
        public int ShadowOrder { get => shadow.sortingOrder; set => shadow.sortingOrder = value; }
        public Vector2 Offset { get; set; }

        void Awake() => ResetToHome();

        bool custom, savedFlip;
        Sprite savedSprite, savedPencil, savedOver;
        Quaternion savedRotation, savedShadowRotation;

        /// <summary>포즈 목록에 없는 그림을 잠깐 끼운다. SetPose / ResetToHome / Restore 로 되돌아간다.</summary>
        public void SetSprite(Sprite sprite, bool flip = false, float angle = 0f)
        {
            if (!custom)
            {
                custom = true;
                savedSprite = visual.sprite;
                savedFlip = visual.flipX;
                savedRotation = visual.transform.localRotation;
                savedShadowRotation = shadow.transform.localRotation;
                savedPencil = pencil ? pencil.sprite : null;
                savedOver = overlay ? overlay.sprite : null;
            }
            visual.sprite = shadow.sprite = sprite;
            visual.flipX = shadow.flipX = flip;
            visual.transform.localRotation = shadow.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (pencil) pencil.sprite = null;
            if (pencilShadow) pencilShadow.sprite = null;
            if (overlay) overlay.sprite = null;
        }

        /// <summary>손 그림에 색을 입힌다 (아플 때 번쩍임). ResetToHome 에서 원래대로.</summary>
        public void Tint(Color color)
        {
            normalColor ??= visual.color;
            visual.color = color * skin;
        }

        public void ClearTint()
        {
            if (normalColor.HasValue) visual.color = normalColor.Value * skin;
        }

        /// <summary>손의 바탕색. 화가 날수록 붉게 한다. Tint 는 이 위에 겹친다.</summary>
        public Color Skin
        {
            get => skin;
            set
            {
                normalColor ??= visual.color;
                skin = value;
                visual.color = normalColor.Value * skin;
                if (overlay) overlay.color = skin;
            }
        }
        Color skin = Color.white;

        /// <summary>팔이 뻗은 방향. 0 = 아래, 90 = 오른쪽, -90 = 왼쪽.</summary>
        public float Angle => Mathf.DeltaAngle(0f, visual.transform.localEulerAngles.z);

        /// <summary>SetSprite 로 다른 그림을 끼운 상태인지.</summary>
        public bool Custom => custom;

        public void Restore()
        {
            if (!custom) return;
            custom = false;
            visual.sprite = shadow.sprite = savedSprite;
            visual.flipX = shadow.flipX = savedFlip;
            visual.transform.localRotation = savedRotation;
            shadow.transform.localRotation = savedShadowRotation;
            if (pencil) pencil.sprite = savedPencil;
            if (pencilShadow) pencilShadow.sprite = savedPencil;
            if (overlay) overlay.sprite = savedOver;
        }

        /// <summary>손 그림 위에 한 겹 덧그린다 (번쩍임). 손 그림과 크기, 피벗이 같아야 한다. null 이면 지운다. SetPose 가 되돌린다.</summary>
        public void Cover(Sprite sprite)
        {
            if (overlay) overlay.sprite = sprite;
        }

        public void SetPose(HandPose pose)
        {
            Restore();
            foreach (var p in poses)
            {
                if (p.pose != pose) continue;
                visual.sprite = shadow.sprite = longArm && p.sprite == shortArm ? longArm : p.sprite;
                if (pencil) pencil.sprite = p.pencil;
                if (pencilShadow) pencilShadow.sprite = p.pencil;
                if (overlay) overlay.sprite = p.over;
                return;
            }
            Debug.LogWarning($"{name}: {pose} 포즈 스프라이트가 없습니다.", this);
        }

        public void Place(Vector2 position, float newHeight)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            height = newHeight;
            visual.transform.localPosition = Vector3.up * (height * liftOffset) + (Vector3)Jitter;
            visual.transform.localScale = Vector3.one * (1f + height * liftScale);
            shadow.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.4f, 0.2f, height));
            if (pencilShadow) pencilShadow.color = shadow.color;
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

        public IEnumerator ReturnHome(float duration) => MoveTo(HomePosition, 0f, duration);

        /// <summary>Jitter 를 바꾼 뒤 그림에 반영한다.</summary>
        public void Refresh() => Place(Position, height);

        public void ResetToHome()
        {
            Restore();
            ClearTint();
            Jitter = Vector2.zero;
            Place(HomePosition, 0f);
        }
    }
}
