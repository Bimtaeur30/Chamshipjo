using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KTJ
{
    public sealed class RelicPickup : MonoBehaviour
    {
        static readonly (string name, string effect)[] Info =
        {
            ("", ""),
            ("실내화", "이동속도 +15%"),
            ("전자시계", "대시 쿨타임 -20%"),
            ("양호실 출입증", "즉시 체력 1 회복 (최대 3)"),
            ("30cm 자", "무기 사거리 +20%"),
            ("고무 골무", "잡기 유지 연타 -30%"),
            ("스프링 노트", "대시 후 1초간 위력 +50%"),
            ("먹지", "적중 시 15% 확률로 한 번 더 타격"),
            ("수정테이프", "오답 게이지 충전 속도 -30%"),
            ("모범생 배지", "연속 정답마다 위력 +10%\n오답 확정 시 초기화"),
            ("정전기", "주변 연필을 계속 밀어냄"),
            ("두 번째 요정", "0.5초 뒤 위력 40%로 공격 복제"),
            ("무거운 책가방", "위력 +100% / 이동속도 -25%"),
            ("기름 먹은 시험지", "학생 저항 -50% / 연필 관성 +100%"),
            ("고장 난 계산기", "무기 쿨타임 -50%\n공격 후 무작위 무기 교체"),
            ("양날의 사인펜", "정답과 오답 모두 1.5초에 확정")
        };

        Player player;
        PlayerWeaponController weapons;
        TextMeshPro label;
        LineRenderer star;
        Relic offered;
        Vector2 point, caption;
        float collectedUntil;
        bool near;
        string title;
        readonly System.Random random = new();

        public void Place(Player owner, Rect area, TMP_FontAsset font, int question)
        {
            Hide();
            player = owner;
            weapons = owner.GetComponent<PlayerWeaponController>();
            int total = 0;
            for (int i = 1; i < Info.Length; i++)
            {
                if (owner.Relics.Has((Relic)i)) continue;
                int weight = i <= 5 ? 10 : i <= 9 ? 6 : i <= 11 ? 3 : 5;
                total += weight;
                if (random.Next(total) < weight) offered = (Relic)i;
            }
            if (total == 0) return;
            if (!star)
            {
                star = WeaponRangeView.Line(transform, "Relic doodle",
                    owner.GetComponent<PlayerVisual>().Body.sharedMaterial, .065f, 25, Color.white);
                star.positionCount = 5;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * .8f + 1.35f;
                    star.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * .38f);
                }
                label = new GameObject("Relic hint").AddComponent<TextMeshPro>();
                label.transform.SetParent(transform, false);
                label.font = font;
                label.alignment = TextAlignmentOptions.Center;
                label.sortingOrder = 55;
                label.fontSize = 4.8f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            int id = (int)offered;
            var (grade, color) = id <= 5 ? ("일반", "324761") : id <= 9 ? ("희귀", "1961BD")
                : id <= 11 ? ("전설", "AF6100") : ("저주", "B6223D");
            ColorUtility.TryParseHtmlString("#" + color, out Color ink);
            star.startColor = star.endColor = label.color = ink;
            float side = question % 2 == 0 ? 1 : -1;
            point = area.center + new Vector2(side * (area.width * .5f - 2.4f), -area.height * .5f + .85f);
            caption = new Vector2(area.center.x, point.y);
            star.transform.position = point;
            star.enabled = true;
            title = $"[{grade}] {Info[id].name}";
            collectedUntil = 0;
            ShowHint(false);
        }

        void ShowHint(bool close)
        {
            near = close;
            label.enabled = true;
            label.transform.position = close ? caption : point + Vector2.left * (Mathf.Sign(point.x - caption.x) * 1.05f);
            label.fontSize = close ? 4.8f : 4f;
            label.text = !close ? "낙서" : player.Relics.Full
                ? $"유물 보유 한도 도달 ({PlayerRelics.Capacity}개)"
                : $"{title}   [F] 획득\n{Info[(int)offered].effect}";
        }

        public void Hide()
        {
            if (star) star.enabled = false;
            if (label) label.enabled = false;
            collectedUntil = 0;
        }

        void Update()
        {
            if (!star || !player) return;
            if (!star.enabled)
            {
                if (Time.time >= collectedUntil) label.enabled = false;
                return;
            }
            star.transform.localScale = Vector3.one * (1 + .09f * Mathf.Sin(5 * Time.time));
            bool close = Vector2.Distance(player.transform.position, point) < 1.45f;
            if (near != close) ShowHint(close);
            if (!close || Time.timeScale == 0 || player.State is not (PlayerState.Move or PlayerState.Idle)
                || weapons.Current.Busy || player.Grip.Holding || (weapons.HookPickup && weapons.HookPickup.Active)
                || Keyboard.current?.fKey.wasPressedThisFrame != true || !player.Relics.AcquireAt(offered, point)) return;
            if (weapons.Sounds) weapons.Sounds.Doodle();
            star.enabled = false;
            label.text = title + " 획득!";
            collectedUntil = Time.time + 1.2f;
        }
    }
}
