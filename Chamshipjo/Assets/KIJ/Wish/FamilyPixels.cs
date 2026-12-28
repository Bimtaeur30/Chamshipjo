using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    // Mom-Plus has eight columns. Row zero contains the eight neutral directions.
    internal enum MomPose
    {
        Read = 8, Raise, Lift, Glance, Present, Show, Emphasize, Stern,
        Speak = 16, Stress, Blink, Hold, Retort, Pause, Frown, Check,
        Drop = 24, Lower, Swing, Gather, Snap, Cut, Stare, Dismiss,
        Prepare = 32, Extend, Point, Argue, Accuse, Insist, Retract, Recover,
        Wait = 40, Cross, Fold, Turn, Back, LookAway, Call, SpeakAside
    }

    public partial class WishStage
    {
        const int LivingX = 228, BedroomX = 176, EntryX = -26;
        // Eight columns of 32px frames in RedCap-Plus. Each pose has the same foot anchor.
        const int Shy = 6, Bow = 7, Walk = 16;
        const int Left = 30, Right = 31;
        const int Listen = 32, ListenBlink = 33, Reply = 34, LookDown = 35;
        const int Turn = 36, TurnBlink = 37, CallOut = 38;
        const int Lift = 40, Clasp = 41, EyesClosed = 42, Wish = 43;
        const int HoldStraps = 44, Flinch = 45, Regret = 46, Apology = 47;

        static int SonFrame(Beat pose, float t, float u, float steps)
        {
            // The director can seek to any time. No pose depends on the preceding frame.
            switch (pose)
            {
                case Beat.Paper:
                    if (t > 1.04f && t < 1.16f) return ListenBlink;
                    if (u > .78f) return HoldStraps;
                    return u > .65f ? LookDown : Listen;
                case Beat.Explain:
                    // He tries to finish his sentence right up to the interruption.
                    if (t < .26f) return HoldStraps;
                    if (t < .53f) return LookDown;
                    if (t > 1.24f && t < 1.36f) return ListenBlink;
                    if (t > 1.36f && t < 1.64f) return Listen;
                    return (int)(t * 7) % 2 == 0 || u > .94f ? Reply : Listen;
                case Beat.Scold:
                    if (t < .07f) return Reply;
                    if (t < .32f) return Flinch;
                    if (t < .87f) return Listen;
                    return t < 1.01f ? ListenBlink : LookDown;
                case Beat.Compare:
                    if (t < .18f) return LookDown;
                    if (t < .36f) return Flinch;
                    if (t < .85f) return LookDown;
                    return HoldStraps;
                case Beat.Sorry:
                    if (t < .28f) return HoldStraps;
                    if (t < .49f) return Shy;
                    if (t < .76f) return Apology;
                    if (t < 1.53f) return Bow;
                    if (t < 1.75f) return Regret;
                    // He looks up for a response, but she's already turned away.
                    if (t < 2.15f) return Listen;
                    if (t < 2.27f) return ListenBlink;
                    return LookDown;
                case Beat.Leave:
                    if (t < .14f) return LookDown;
                    if (t < .29f) return Turn;
                    if (t < .41f || steps >= 6) return Right;
                    return Walk + FloorToInt(steps * 4) % 8;
                case Beat.Enter:
                    if (steps >= 8) return Right;
                    return Walk + FloorToInt(steps * 4) % 8;
                case Beat.Call:
                    if (t < .26f) return Right;
                    if (t > .81f && t < .94f) return TurnBlink;
                    if (u > .84f) return Right;
                    return u < .62f && (int)(t * 7) % 2 == 0 ? CallOut : Turn;
                case Beat.Pray:
                    if (t < .18f) return Turn;
                    if (t < .40f) return Lift;
                    if (t < 1.04f) return Clasp;
                    if (t < 2.36f) return EyesClosed;
                    if (t < 3.46f) return Wish;
                    return t < 3.81f ? EyesClosed : Clasp;
                case Beat.End:
                    return t < .25f ? Clasp : EyesClosed;
                default:
                    return Left;
            }
        }

        // Local clip time makes each gesture repeatable when scrubbing the director.
        static MomPose MotherFrame(Beat pose, float t)
        {
            switch (pose)
            {
                case Beat.Paper:
                    if (t < .24f) return MomPose.Read;
                    if (t < .54f) return (MomPose)((int)MomPose.Raise + FloorToInt((t-.24f)*13));
                    if (t < .68f) return MomPose.Show;
                    if (t < .80f) return MomPose.Blink;
                    if (t < 1.56f) return (int)(t*8)%2 == 0 ? MomPose.Speak : MomPose.Stern;
                    if (t < 1.85f) return MomPose.Emphasize;
                    if (t < 2.01f || (t > 2.38f && t < 2.54f)) return MomPose.Stress;
                    if (t < 2.87f && (int)(t*7)%2 == 0) return MomPose.Speak;
                    return MomPose.Stern;
                case Beat.Explain:
                    if (t < .36f) return MomPose.Stern;
                    if (t > .76f && t < .89f) return MomPose.Pause;
                    if (t > 1.21f && t < 1.95f) return MomPose.Check;
                    if (t > 2.63f && t < 2.78f) return MomPose.Pause;
                    return t > 2.28f ? MomPose.Frown : MomPose.Hold;
                case Beat.Scold:
                    // Cut off his sentence and snap the paper down against her hip.
                    if (t < .06f) return MomPose.Retort;
                    if (t < .38f) return (MomPose)((int)MomPose.Drop + FloorToInt((t-.06f)*12));
                    if (t < .49f) return MomPose.Snap;
                    if (t < .72f || (t > .92f && t < 1.08f)) return MomPose.Cut;
                    if (t > 1.21f && t < 1.39f) return MomPose.Dismiss;
                    return MomPose.Stare;
                case Beat.Compare:
                    if (t < .12f) return MomPose.Prepare;
                    if (t < .19f) return MomPose.Extend;
                    if (t < .33f || (t > .79f && t < .92f)) return MomPose.Point;
                    if (t < .45f) return MomPose.Insist;
                    if (t < 1.35f) return (int)(t*7)%2 == 0 ? MomPose.Argue : MomPose.Accuse;
                    if (t < 1.45f) return MomPose.Retract;
                    if (t < 1.60f) return MomPose.Recover;
                    if (t < 1.80f) return MomPose.Wait;
                    if (t < 1.96f) return MomPose.SpeakAside;
                    return MomPose.Fold;
                case Beat.Sorry:
                    if (t < .48f) return MomPose.Fold;
                    if (t < 1.01f) return MomPose.Cross;
                    if (t < 1.17f) return MomPose.Fold;
                    return t < 1.34f ? MomPose.Turn : MomPose.Back;
                case Beat.Leave:
                    if (t < .11f) return MomPose.Back;
                    if (t < .26f) return MomPose.Turn;
                    if (t < .44f || (t > .86f && t < 1.02f)) return MomPose.Call;
                    if (t < 1.27f) return (int)(t*7)%2 == 0 ? MomPose.SpeakAside : MomPose.Fold;
                    if (t < 1.43f) return MomPose.Turn;
                    return t < 1.60f ? MomPose.Back : MomPose.LookAway;
                default:
                    return MomPose.Read;
            }
        }

        void PoseFamily(Beat pose, float t, float u, float clock, bool room, float fade)
        {
            // The animation samples the same clock as the Foley track, including after a seek.
            float steps = 0;
            float x = room ? BedroomX : LivingX;
            if (pose == Beat.Leave)
            {
                steps = Clamp((t - .41f) / .34f, 0, 6);
                x = Lerp(LivingX, 354, steps / 6);
            }
            if (pose == Beat.Enter)
            {
                steps = Clamp((t - .07f) / .34f, 0, 8);
                x = Lerp(EntryX, BedroomX, steps / 8);
            }

            if (mother && mother.isActiveAndEnabled)
            {
                if (room) mother.Hide();
                else
                {
                    int breath = Sin(3.2f * clock) > .3f && pose != Beat.Sorry ? 1 : 0;
                    mother.Act(lens, (int)MotherFrame(pose,t), 0, false, fade, breath);
                }
            }

            if (son && son.isActiveAndEnabled)
            {
                bool walking = pose == Beat.Leave || pose == Beat.Enter;
                int breath = walking ? 0 : Sin(3.7f * clock + 1.2f) > .45f ? 1 : 0;
                bool flinch = pose == Beat.Scold && t >= .07f && t < .32f;
                if (pose == Beat.Sorry && (t > .65f && t < 1.66f || t > 2.27f)) breath = -1;
                son.Act(lens, SonFrame(pose,t,u,steps), x-LivingX, room, fade, breath,
                    lean: flinch ? 2 : 0, startle: flinch);
            }
        }
    }
}
