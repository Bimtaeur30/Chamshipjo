using System;
using Chamshipjo.Boss;
using Exam;
using KTJ;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 다음 문제로 넘어가는 연출. 왼손이 왼쪽 아래를 짚어 위로 쭉 밀어 올리고, 요정은 다음 문제의 같은 자리까지 뛰어간다.
/// 화면이 움직이기 시작할 때 보스의 활동 범위를 먼저 옮겨 두므로, 도착했을 때 BossExamFlow가 요정을 순간이동시키지 않는다.
/// </summary>
public class QuestionTransition : MonoBehaviour
{
    enum Step { None, Reaching, Moving }

    [SerializeField] ExamSheet sheet;
    [SerializeField] BossController boss;
    [SerializeField] Player player;

    [Header("왼손")]
    [Tooltip("종이를 짚는 자리 (문제 가운데 기준)")]
    [SerializeField] Vector2 pressPoint = new(-6.4f, -6.9f);
    [Tooltip("종이를 짚으러 가는 시간(초). 시험지의 Next Question Delay보다 짧아야 한다.")]
    [SerializeField, Min(0.01f)] float reachTime = 0.5f;
    [Tooltip("종이가 움직이는 시간 중 손이 종이를 밀고 있는 비율")]
    [SerializeField, Range(0f, 0.95f)] float pushPart = 0.66f;
    [Tooltip("종이를 짚으러 갈 때 손을 드는 높이")]
    [SerializeField, Min(0f)] float reachLift = 0.35f;
    [Tooltip("다 밀고 제자리로 돌아올 때 손을 드는 높이")]
    [SerializeField, Min(0f)] float handLift = 0.7f;

    [Header("요정")]
    [Tooltip("종이에 실려 올라갈 때 화면 위쪽 끝에 남겨 두는 여백")]
    [SerializeField, Min(0f)] float topMargin = 0.8f;

    /// <summary>요정이 뛰어가느라 조작을 막으면 true, 다 풀면 false.</summary>
    public event Action<bool> PlayerHeld;

    CinemachineCamera rig;
    Rigidbody2D body;
    PlayerVisual visual;
    PlayerWeaponController weapons;

    Step step;
    float elapsed, moveTime;
    // 손의 위치는 화면 가운데를 기준으로 한다.
    Vector2 leftRest, rightRest;
    Vector2 pressed, runFrom, runTo;
    bool running;

    void Awake()
    {
        rig = sheet.GetComponentInChildren<CinemachineCamera>(true);
        body = player.GetComponent<Rigidbody2D>();
        visual = player.GetComponent<PlayerVisual>();
        weapons = player.GetComponent<PlayerWeaponController>();
    }

    void OnEnable()
    {
        sheet.ExamStarted += Stop;
        sheet.TransitionReady += OnTransitionReady;
        sheet.QuestionMoveStarted += OnMoveStarted;
        sheet.QuestionShown += OnQuestionShown;
    }

    void OnDisable()
    {
        sheet.ExamStarted -= Stop;
        sheet.TransitionReady -= OnTransitionReady;
        sheet.QuestionMoveStarted -= OnMoveStarted;
        sheet.QuestionShown -= OnQuestionShown;
        Stop();
    }

    void OnTransitionReady()
    {
        // 마지막 문제 뒤에는 시험이 끝나므로 종이를 밀지 않는다.
        if (sheet.QuestionIndex + 1 >= sheet.QuestionCount || player.State == PlayerState.Dead) return;
        leftRest = boss.LeftHand.HomePosition - boss.Offset;
        rightRest = boss.RightHand.HomePosition - boss.Offset;
        boss.LeftHand.SetPose(HandPose.Back);
        elapsed = 0f;
        step = Step.Reaching;
    }

    void OnMoveStarted(int index, float duration)
    {
        if (step != Step.Reaching) return;
        if (player.State == PlayerState.Dead)
        {
            Stop();
            return;
        }

        pressed = boss.LeftHand.Position;
        Vector2 center = sheet.QuestionArea.center;
        runFrom = body.position;
        runTo = runFrom + center - boss.Offset;
        boss.MoveArea(center);
        HoldPlayer();
        elapsed = 0f;
        moveTime = duration;
        step = Step.Moving;
        Move();
    }

    void OnQuestionShown(int index)
    {
        if (step != Step.Moving) return;
        PlacePlayer(runTo);
        Stop();
    }

    // 시험지가 카메라를 옮긴 뒤에 손과 요정을 맞춘다.
    void LateUpdate()
    {
        if (step == Step.None) return;
        elapsed += Time.deltaTime;
        if (step == Step.Reaching) Reach();
        else Move();
    }

    void Reach()
    {
        float t = Mathf.Clamp01(elapsed / reachTime);
        Vector2 target = Vector2.Lerp(leftRest, pressPoint, Mathf.SmoothStep(0f, 1f, t));
        boss.LeftHand.Place(boss.Offset + target, Lift(t, reachLift));
    }

    void Move()
    {
        float t = Mathf.Clamp01(elapsed / moveTime);
        Vector2 screen = rig.transform.position;

        // 짚은 자리에 그대로 두면 종이와 함께 올라간다. 다 밀면 손을 떼고 제자리로 돌아온다.
        float back = Mathf.InverseLerp(pushPart, 1f, t);
        Vector2 left = Vector2.Lerp(pressed, screen + leftRest, Mathf.SmoothStep(0f, 1f, back));
        boss.LeftHand.Place(left, Lift(back, handLift));
        boss.RightHand.Place(screen + rightRest, 0f);

        Vector2 spot = Vector2.Lerp(runFrom, runTo, t);
        spot.y = Mathf.Min(spot.y, screen.y + sheet.QuestionArea.height * 0.5f - topMargin);
        Vector2 moved = spot - body.position;
        PlacePlayer(spot);
        visual.StepWalk(PlayerState.Move, moved, Time.deltaTime);
    }

    static float Lift(float t, float height) => Mathf.Sin(t * Mathf.PI) * height;

    void PlacePlayer(Vector2 position)
    {
        body.position = position;
        player.transform.position = position;
    }

    /// <summary>달리는 동안 조작을 막는다. Player가 켜져 있으면 서 있는 그림으로 되돌리므로 잠시 끈다.</summary>
    void HoldPlayer()
    {
        running = true;
        player.SetMovementEnabled(false);
        player.SetAttackEnabled(false);
        weapons.ShowRange(false);
        visual.Show(PlayerState.Move, false);
        player.enabled = false;
        PlayerHeld?.Invoke(true);
    }

    void Stop()
    {
        step = Step.None;
        if (!running) return;
        running = false;
        if (!player) return;
        player.enabled = true;
        player.SetMovementEnabled(true);
        player.SetAttackEnabled(true);
        PlayerHeld?.Invoke(false);
    }
}
