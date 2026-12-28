using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>연필 쥔 손의 동작. 칸으로 날아가 체크를 긋고, 지우개로 지우고, 쉬는 자리로 돌아온다.</summary>
public class TitleUIPenWork
{
    // 아래 거리는 도트 단위다. 네모 칸의 왼쪽 위 모서리에서 잰 체크의 세 점이고, 체크 그림과 같은 모양이다.
    static readonly Vector2 CheckStart = new Vector2(1.5f, -5f);
    static readonly Vector2 CheckCorner = new Vector2(6.5f, -10f);
    static readonly Vector2 CheckEnd = new Vector2(15.5f, 0.5f);
    static readonly Vector2 CheckCenter = new Vector2(6f, -6f);

    // 지우개가 지나가는 길. 칸의 가운데를 짧고 묵직하게 오가며 내려온다.
    const float RubCenter = 7.5f;
    const float RubReach = 4.5f;
    const float RubHeight = 12f;
    const int RubStrokes = 3;

    static readonly Color32 Ink = new Color32(0xdc, 0x0a, 0x1e, 0xff);
    static readonly Color32 InkLight = new Color32(0xff, 0x5a, 0x5f, 0xff);
    static readonly Color32 Lead = new Color32(0x2a, 0x28, 0x38, 0xff);
    static readonly Color32 Dust = new Color32(0xe8, 0xb8, 0x7e, 0xff);
    static readonly Color32[] Crumbs =
    {
        new Color32(0xe2, 0x52, 0x7a, 0xff), new Color32(0xf5, 0x8b, 0xa7, 0xff), new Color32(0xa9, 0x2e, 0x56, 0xff)
    };

    readonly TitleUIHand hand;
    readonly TitleUIPaper paper;
    readonly TitleUITrail trail;
    readonly PixelUISpecks specks;
    readonly TitleUISound sound;
    readonly PixelUITimeline timeline;
    readonly Vector2 home;

    /// <param name="home">손이 쉬는 자리.</param>
    public TitleUIPenWork(TitleUIHand hand, TitleUIPaper paper, TitleUITrail trail, PixelUISpecks specks, TitleUISound sound,
        PixelUITimeline timeline, Vector2 home)
    {
        this.hand = hand;
        this.paper = paper;
        this.trail = trail;
        this.specks = specks;
        this.sound = sound;
        this.timeline = timeline;
        this.home = home;
    }

    public bool IsHome => hand.Grip == home;

    /// <summary>쉬는 자리에 바로 내려놓는다.</summary>
    public void Rest() => Rest(Vector2.zero, 0f);

    /// <summary>쉬는 자리에서 offset만큼 다가가 lift만큼 든 채로 있는다.</summary>
    public void Rest(Vector2 offset, float lift)
    {
        hand.Grip = home + offset;
        hand.Angle = TitleUIHand.WriteAngle;
        hand.Lift = lift;
    }

    /// <summary>쉬는 자리에서 item의 체크를 긋기 시작할 곳까지.</summary>
    public Vector2 WayTo(TitleUIItem item) =>
        item.Corner + CheckStart - TitleUIHand.ToTip(TitleUIHand.WriteAngle) - home;

    /// <summary>item의 칸으로 날아가 체크를 긋는다. 칸에 닿기 전에 canceled가 참이 되면 그만둔다.</summary>
    /// <param name="onMarked">체크가 다 그어진 순간.</param>
    public IEnumerator Mark(TitleUIItem item, Func<bool> canceled, Action onMarked)
    {
        Vector2 corner = item.Corner;
        float write = NextTurn(TitleUIHand.WriteAngle, false);

        yield return Fly(corner + CheckStart - TitleUIHand.ToTip(write), write, 0.24f, 17f, sound.Fly, canceled);
        if (canceled()) yield break;

        // 콕.
        sound.Tap();
        item.Press();
        hand.Bump(3f);
        paper.Kick(0f, -3.4f);
        specks.Burst(corner + CheckStart, 7, 150f, 80f, 95f, 0.18f, 2, Lead);
        yield return timeline.Wait(0.07f);

        // 짧게 내리긋고, 모서리에서 꾹 멈췄다가,
        sound.DrawDown();
        yield return timeline.Animate(0.07f, t => Draw(item, corner, Vector2.Lerp(CheckStart, CheckCorner, t * t), write));
        yield return timeline.Wait(0.07f);

        // 휙 올려 긋는다.
        sound.DrawUp();
        yield return timeline.Animate(0.075f, t => Draw(item, corner, Vector2.Lerp(CheckCorner, CheckEnd, t * t), write + 5f * t));
        onMarked();
        sound.CheckPop();
        item.ShowDrawn(1f);
        item.Swell();
        item.Press();
        item.Hop(7f);
        paper.Kick(1.2f, 3.6f);
        specks.Burst(corner + CheckCenter, 12, 0f, 180f, 125f, 0.24f, 3, Ink);
        specks.Burst(corner + CheckEnd, 11, 52f, 30f, 230f, 0.36f, 2, Ink, 420f);
        specks.Burst(corner + CheckEnd, 6, 60f, 50f, 150f, 0.3f, 1, InkLight, 420f);

        // 긋던 힘으로 손목이 넘어간다.
        Vector2 from = hand.Grip;
        yield return timeline.Animate(0.17f, t =>
        {
            float eased = PixelUIEase.Out(t);
            hand.Grip = from + new Vector2(16f, 18f) * eased;
            hand.Angle = write + 5f + 10f * eased;
            hand.Lift = 11f * eased;
        });
    }

    void Draw(TitleUIItem item, Vector2 corner, Vector2 tip, float angle)
    {
        hand.Angle = angle;
        hand.Grip = corner + tip - TitleUIHand.ToTip(angle);
        item.ShowDrawn(Mathf.InverseLerp(CheckStart.x, CheckEnd.x, tip.x));
    }

    /// <summary>item의 칸으로 날아가 체크를 지운다. 칸에 닿기 전에 canceled가 참이 되면 그만둔다.</summary>
    /// <param name="onErased">체크가 다 지워진 순간.</param>
    public IEnumerator Erase(TitleUIItem item, Func<bool> canceled, Action onErased)
    {
        Vector2 corner = item.Corner;
        float erase = NextTurn(TitleUIHand.EraseAngle, true);

        yield return Fly(corner + RubPoint(0f) - TitleUIHand.ToEraser(erase), erase, 0.32f, 15f, sound.Fly, canceled);
        if (canceled()) yield break;

        // 꾹.
        sound.RubPress();
        item.Hold(true);
        hand.Bump(4f);
        paper.Kick(0f, -3f);
        yield return timeline.Wait(0.05f);

        // 연필 각도는 그대로 두고, 갈수록 빠르게 세 번 문지른다. 종이가 손에 끌려 들썩인다.
        int stroke = 0;
        sound.Rub();
        yield return timeline.Animate(0.36f, t =>
        {
            float amount = Mathf.Lerp(t, t * t, 0.4f);
            float drag = Mathf.Sin(amount * RubStrokes * Mathf.PI);
            hand.Angle = erase;
            hand.Grip = corner + RubPoint(amount) - TitleUIHand.ToEraser(hand.Angle);
            item.ShowRubbed(amount);
            paper.Pull = new Vector2(-1.2f * drag, 0f);
            for (; stroke < Mathf.FloorToInt(amount * RubStrokes); stroke++)
            {
                ScatterCrumbs(corner + RubPoint((stroke + 1f) / RubStrokes), stroke % 2 == 0 ? -1f : 1f, corner.y);
                if (stroke + 1 < RubStrokes) sound.Rub();
            }
        });
        onErased();
        paper.Pull = Vector2.zero;
        item.Hold(false);
        item.Press();
        item.Hop(3f);

        // 가루를 탁 털어 낸다.
        sound.Sweep();
        specks.Sweep(new Vector2(150f, -35f), 0.26f);
        Vector2 from = hand.Grip;
        yield return timeline.Animate(0.09f, t =>
        {
            float eased = PixelUIEase.Out(t);
            hand.Grip = from + new Vector2(11f, 6f) * eased;
            hand.Angle = erase + 5f * eased;
            hand.Lift = 6f * eased;
        });
    }

    void ScatterCrumbs(Vector2 position, float side, float boxTop)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 velocity = new Vector2(side * Random.Range(15f, 60f), Random.Range(25f, 70f));
            specks.Crumb(position, velocity, boxTop - Random.Range(15f, 20f), 2f, Crumbs[Random.Range(0, Crumbs.Length)]);
        }
    }

    /// <summary>쉬는 자리로 돌아간다. flourish면 연필을 한 바퀴 돌린다. 도착하기 전에 canceled가 참이 되면 그만둔다.</summary>
    public IEnumerator GoHome(bool flourish, Func<bool> canceled)
    {
        // 체크하고 돌아올 때는 연필을 한 바퀴 핑그르르 돌린다.
        float write = NextTurn(TitleUIHand.WriteAngle, flourish);
        Action launchSound = sound.Fly;
        if (flourish) launchSound = sound.Spin;
        yield return Fly(home, write, flourish ? 0.38f : 0.26f, flourish ? 20f : 10f, launchSound, canceled);
        if (canceled()) yield break;

        // 책상에 탁, 한 번에 멈춘다.
        hand.Angle = TitleUIHand.WriteAngle;
        trail.ForgetTurn();
        sound.Land();
        TapDesk(4f);
        yield return timeline.Animate(0.1f, t => hand.Lift = 12f * t * (1f - t));
    }

    void TapDesk(float strength)
    {
        hand.Bump(strength);
        specks.Burst(home + TitleUIHand.ToTip(TitleUIHand.WriteAngle), Mathf.CeilToInt(strength), 90f, 85f, 45f, 0.18f, 2, Dust);
    }

    /// <summary>
    /// 뒤로 쭉 당겼다가 휘어진 길로 빠르게 날아가, 지나치지 않고 바로 내려찍는다.
    /// stop이 참이 되면 그 자리에서 멈춘다.
    /// </summary>
    IEnumerator Fly(Vector2 target, float angle, float seconds, float height, Action launchSound, Func<bool> stop)
    {
        Vector2 from = hand.Grip;
        float fromAngle = hand.Angle;
        float fromLift = hand.Lift;
        Vector2 way = target - from;
        float distance = way.magnitude;

        if (fromLift < 4f && distance > 30f)
        {
            Vector2 back = way * (-10f / distance) + new Vector2(0f, -2f);
            for (float time = 0f; time < 0.09f; time += timeline.Delta)
            {
                if (stop()) yield break;
                float eased = PixelUIEase.Out(time / 0.09f);
                hand.Grip = from + back * eased;
                hand.Angle = fromAngle - 5f * eased;
                hand.Lift = Mathf.Lerp(fromLift, 4f, eased);
                yield return null;
            }
            from = hand.Grip;
            fromAngle = hand.Angle;
            fromLift = hand.Lift;
        }

        launchSound();
        Vector2 bend = (from + target) * 0.5f + new Vector2(0f, distance * 0.24f);
        for (float time = 0f; time < seconds; time += timeline.Delta)
        {
            if (stop()) yield break;
            float t = time / seconds;
            hand.Grip = Curve(from, bend, target, PixelUIEase.Out(t));
            hand.Angle = Mathf.Lerp(fromAngle, angle, PixelUIEase.Out(t * 1.1f));
            // 다 와서 한 번에 내려온다.
            float drop = Mathf.InverseLerp(0.8f, 1f, t);
            hand.Lift = Mathf.Lerp(fromLift, height, PixelUIEase.Out(t / 0.4f)) * (1f - drop * drop);
            yield return null;
        }
        hand.Grip = target;
        hand.Angle = angle;
        hand.Lift = 0f;
    }

    /// <summary>지금 각도에서 이어지는 target 각도. forward면 항상 같은 방향으로 돌고, 아니면 가까운 쪽으로 돈다.</summary>
    float NextTurn(float target, bool forward)
    {
        float turn = Mathf.Repeat(target - hand.Angle, 360f);
        if (!forward && turn > 180f) turn -= 360f;
        return hand.Angle + turn;
    }

    static Vector2 RubPoint(float t) =>
        new Vector2(RubCenter + RubReach * Mathf.Cos(t * RubStrokes * Mathf.PI), -RubHeight * t);

    static Vector2 Curve(Vector2 from, Vector2 bend, Vector2 to, float t) =>
        from * ((1f - t) * (1f - t)) + bend * (2f * (1f - t) * t) + to * (t * t);
}
