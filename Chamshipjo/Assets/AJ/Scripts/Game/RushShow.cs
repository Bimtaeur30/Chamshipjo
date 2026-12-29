using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;
using UnityEngine.UI;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 2페이즈의 화면과 소리: 연필 체력바, 맞는 순간 당겨지는 카메라, 타격음, 단계마다 빨라지는 배경음.
    /// 판정에는 관여하지 않는다. BossExamFlow 가 시험지를 치운 뒤에 붙인다.
    /// </summary>
    public class RushShow : MonoBehaviour
    {
        const float Pixel = 3f;            // 1080p 기준 도트 하나의 크기
        const float BodyLength = 180f;     // 체력이 가득할 때 연필 몸통 길이 (도트)
        const float TopMargin = 8f;

        BossController boss;
        BossRush rush;
        DeskPerspective perspective;

        float punch, roll, rollSpeed;
        bool moving;

        RectTransform bar, body, tip, shaving;
        Canvas canvas;
        float shown, lost, lostWait, shake, slide = 1f, tipFall;
        Vector2 tipVelocity;
        readonly List<Image> pencilParts = new();
        readonly List<Image> strikes = new();
        float strikePop;
        float flash;

        AudioSource sound, music;
        float musicPitch = 1f;

        public void Setup(BossController owner)
        {
            boss = owner;
            rush = boss.Rush;
            perspective = GetComponent<DeskPerspective>();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            music = FindMusic();
            if (music) musicPitch = music.pitch;
            BuildBar();
            shown = lost = boss.Health / boss.MaxHealth;

            boss.Damaged += OnDamaged;
            boss.Impact += OnImpact;
            rush.StageChanged += OnStageChanged;
            rush.Struck += OnStruck;
            rush.ComboHit += OnComboHit;
            rush.Fell += OnFell;
        }

        void OnDestroy()
        {
            if (boss)
            {
                boss.Damaged -= OnDamaged;
                boss.Impact -= OnImpact;
            }
            if (rush)
            {
                rush.StageChanged -= OnStageChanged;
                rush.Struck -= OnStruck;
                rush.ComboHit -= OnComboHit;
                rush.Fell -= OnFell;
            }
            if (music) music.pitch = musicPitch;
            if (canvas) Destroy(canvas.gameObject);
        }

        // ───────── 순간 ─────────

        void OnDamaged(float amount)
        {
            // 센 반격일수록 더 당겨지고 더 기운다.
            float power = Mathf.InverseLerp(0f, 10f, amount);
            Kick(Mathf.Lerp(0.01f, 0.05f, power), Mathf.Lerp(0.3f, 1.4f, power));
            shake = Mathf.Lerp(3f, 9f, power);
            flash = 0.1f;
            lostWait = 0.35f;
            Play(rush.Skin.hurt, Mathf.Lerp(0.5f, 1f, power), Random.Range(0.92f, 1.08f));
            if (boss.Defeated)
            {
                Kick(0.1f, 2.4f);
                tipVelocity = new Vector2(40f, 60f);
            }
        }

        void OnImpact(float force)
        {
            if (!rush.Running || force < 0.7f) return;
            Play(rush.Skin.slam, Mathf.Clamp01(force / 2.6f), Mathf.Lerp(1.15f, 0.85f, force / 4f));
        }

        void OnStageChanged(int stage)
        {
            Kick(0.07f, 1.8f);
        }

        void OnStruck() => strikePop = 1f;

        // 때릴수록 소리가 올라간다.
        void OnComboHit(int combo) => Play(rush.Skin.hurt, 0.8f, Mathf.Min(1.7f, 0.95f + combo * 0.05f));

        void OnFell()
        {
            Kick(0.05f, 1.2f);
            Play(rush.Skin.fall, 1f, 0.9f);
        }

        void Kick(float zoom, float tilt)
        {
            punch = Mathf.Max(punch, zoom);
            rollSpeed += (Random.value < 0.5f ? -1f : 1f) * tilt * 22f;
            moving = true;
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (!clip) return;
            sound.pitch = pitch;
            sound.PlayOneShot(clip, volume * rush.Skin.volume);
        }

        static AudioSource FindMusic()
        {
            foreach (var source in FindObjectsByType<AudioSource>())
                if (source.loop && source.isPlaying && source.clip && source.clip.length > 10f) return source;
            return null;
        }

        // ───────── 매 프레임 ─────────

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.03f);
            MoveCamera(dt);
            // 단계마다 조금씩 빨라지고, 학생이 쓰러지면 축 처진다.
            if (music) music.pitch = Mathf.MoveTowards(music.pitch,
                musicPitch * (boss.Defeated ? 0.55f : 1f + 0.06f * rush.StageIndex), dt * 0.5f);
            if (bar) MoveBar(dt);
        }

        // 멈칫하는 동안에도 카메라는 움직여야 타격이 세게 느껴진다.
        void MoveCamera(float dt)
        {
            if (!moving || !perspective) return;
            punch *= Mathf.Exp(-7f * dt);
            rollSpeed += (-420f * roll - 16f * rollSpeed) * dt;
            roll += rollSpeed * dt;
            if (punch < 0.0005f && Mathf.Abs(roll) < 0.01f && Mathf.Abs(rollSpeed) < 0.1f)
            {
                punch = roll = rollSpeed = 0f;
                moving = false;
            }
            perspective.Punch = punch;
            perspective.Roll = roll;
        }

        void MoveBar(float dt)
        {
            float target = boss.Health / boss.MaxHealth;
            if (target > shown)
            {
                // 다시 시작: 연필이 새로 자란다.
                shown = lost = Mathf.MoveTowards(shown, target, dt * 1.6f);
                tipFall = 0f;
                tipVelocity = Vector2.zero;
            }
            else shown = target;

            lostWait -= dt;
            if (lostWait <= 0f) lost = Mathf.MoveTowards(lost, shown, dt * 0.5f);
            lost = Mathf.Max(lost, shown);

            slide = Mathf.MoveTowards(slide, 0f, dt * 2.5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 26f);
            flash -= dt;

            // 게임 화면(카메라가 그리는 곳)의 위쪽 가운데
            var view = Camera.main ? Camera.main.rect : new Rect(0f, 0f, 1f, 1f);
            var anchor = new Vector2(view.center.x, view.yMax);
            bar.anchorMin = bar.anchorMax = anchor;
            var jolt = Random.insideUnitCircle * shake;
            bar.anchoredPosition = new Vector2(Mathf.Round(jolt.x), Mathf.Round(jolt.y - TopMargin + slide * slide * 60f)) * Pixel;

            float end = rush.Skin.pencilEnd ? rush.Skin.pencilEnd.rect.width : 0f;
            float length = Mathf.Round(BodyLength * shown), before = Mathf.Round(BodyLength * lost);
            body.sizeDelta = new Vector2(length, body.sizeDelta.y);
            shaving.anchoredPosition = new Vector2(end + length, shaving.anchoredPosition.y);
            shaving.sizeDelta = new Vector2(before - length, shaving.sizeDelta.y);

            // 체력이 다 떨어지면 연필심이 부러져 떨어진다.
            var tipAt = new Vector2(end + length, 0f);
            if (target <= 0f)
            {
                tipFall += dt;
                tipVelocity += Vector2.down * (420f * dt);
                tip.anchoredPosition += tipVelocity * dt;
                tip.localRotation = Quaternion.Euler(0f, 0f, -300f * tipFall);
            }
            else
            {
                tip.anchoredPosition = tipAt;
                tip.localRotation = Quaternion.identity;
            }

            var color = flash > 0f ? new Color(1f, 0.45f, 0.4f) : Color.white;
            foreach (var part in pencilParts) part.color = color;
            MoveStrikes(dt);
        }

        // 반격할 때마다 X가 하나씩 쾅 찍힌다. 쓰러져 있는 동안에는 하나씩 지워지며 남은 시간을 알려 준다.
        void MoveStrikes(float dt)
        {
            strikePop = Mathf.MoveTowards(strikePop, 0f, dt * 4f);
            bool groggy = rush.GroggyLeft > 0f;
            int filled = groggy ? Mathf.CeilToInt(rush.GroggyLeft * strikes.Count) : rush.Counters;
            bool blink = !groggy && !boss.Defeated && filled >= strikes.Count && Mathf.Repeat(Time.unscaledTime * 10f, 1f) < 0.5f;
            for (int i = 0; i < strikes.Count; i++)
            {
                strikes[i].sprite = i < filled ? rush.Skin.strike : rush.Skin.strikeEmpty;
                strikes[i].color = blink ? new Color(1f, 0.85f, 0.3f) : Color.white;
                bool newest = !groggy && i == filled - 1;
                strikes[i].rectTransform.localScale = Vector3.one * (newest ? 1f + strikePop : 1f);
            }
        }

        // ───────── 만들기 ─────────

        void BuildBar()
        {
            var skin = rush.Skin;
            if (!skin.pencilEnd || !skin.pencilBody || !skin.pencilTip) return;

            canvas = new GameObject("RushHealthBar").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            float end = skin.pencilEnd.rect.width, point = skin.pencilTip.rect.width, height = skin.pencilBody.rect.height;
            float total = end + BodyLength + point;

            bar = new GameObject("Pencil", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(canvas.transform, false);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(total, height);
            bar.localScale = Vector3.one * Pixel;

            // 자는 연필 밑으로 삐져나와 처음 길이를 알려 준다.
            if (skin.ruler)
            {
                float below = height * 0.5f;
                var ruler = Part("Ruler", skin.ruler, 0f, -below, total, skin.ruler.rect.height);
                ruler.type = Image.Type.Sliced;
                foreach (float at in rush.Thresholds)
                    Part("Mark", null, Mathf.Round(end + BodyLength * at), -below, 2f, skin.ruler.rect.height - 2f).color = new Color32(214, 44, 48, 255);
            }

            var shavingImage = Part("Shaving", null, end, 3f - height * 0.5f, 0f, 6f);   // 심 굵기의 띠. 뾰족한 끝 뒤로 남는다
            shavingImage.color = new Color32(255, 246, 226, 255);
            shaving = shavingImage.rectTransform;
            var bodyImage = Part("Body", skin.pencilBody, end, 0f, BodyLength, height);
            bodyImage.type = Image.Type.Tiled;
            body = bodyImage.rectTransform;
            var endImage = Part("End", skin.pencilEnd, 0f, 0f, end, height);
            var tipImage = Part("Tip", skin.pencilTip, end + BodyLength, 0f, point, height);
            tip = tipImage.rectTransform;
            if (skin.strike && skin.strikeEmpty)
            {
                float size = skin.strike.rect.width, step = size + 3f;
                float left = (total - step * rush.CountersToBreak + 3f) * 0.5f;
                for (int i = 0; i < rush.CountersToBreak; i++)
                {
                    var mark = Part("Strike", skin.strikeEmpty, 0f, 0f, size, size);
                    mark.rectTransform.pivot = Vector2.one * 0.5f;
                    mark.rectTransform.anchoredPosition = new Vector2(Mathf.Round(left + step * i) + size * 0.5f, -height * 0.5f - 19f - size * 0.5f);
                    strikes.Add(mark);
                }
            }
            pencilParts.AddRange(new[] { bodyImage, endImage, tipImage });
        }

        Image Part(string name, Sprite sprite, float x, float y, float width, float height)
        {
            var image = new GameObject(name).AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.pixelsPerUnitMultiplier = 1f;
            var rect = image.rectTransform;
            rect.SetParent(bar, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return image;
        }
    }
}
