using System.Collections;
using System.Linq;
using Chamshipjo.Boss;
using Chamshipjo.Game;
using Exam;
using KTJ;
using UnityEngine;

/// <summary>게임이 끝나면 기록을 남기고 결과 씬으로 넘어간다. 요정이 쓰러지면 게임 오버, 시험을 다 풀면 클리어다. 걸린 시간과 쳐낸 횟수도 여기서 센다.</summary>
public class GameOverExit : MonoBehaviour
{
    [SerializeField] ExamSheet sheet;
    [SerializeField] BossExamFlow flow;
    [SerializeField] Player player;
    [SerializeField] string gameOverScene = "Game Over UI Scene";
    [Tooltip("쓰러진 뒤 화면을 넘기기까지의 시간(초). 맞은 순간을 보여 준다.")]
    [SerializeField, Min(0f)] float delay = 1.2f;
    [SerializeField] string clearScene = "Game Clear UI Scene";
    [Tooltip("마지막 문제까지 채점한 뒤 화면을 넘기기까지의 시간(초). 마지막 동그라미를 보여 준다.")]
    [SerializeField, Min(0f)] float clearDelay = 0.8f;

    PlayerWeaponController weapons;
    float seconds;
    int parried;
    bool leaving;

    void Awake() => weapons = player.GetComponent<PlayerWeaponController>();

    void OnEnable()
    {
        flow.CanRetry = false;
        weapons.Contact += OnWeaponContact;
        sheet.ExamFinished += OnExamFinished;
    }

    void OnDisable()
    {
        if (flow) flow.CanRetry = true;
        if (weapons) weapons.Contact -= OnWeaponContact;
        if (sheet) sheet.ExamFinished -= OnExamFinished;
    }

    // 연필과 껌은 밀 수 있을 때, 날아오는 물건은 언제나 쳐낸 것으로 센다.
    void OnWeaponContact(Collider2D hit)
    {
        var tip = hit.GetComponentInParent<PencilTip>();
        if (tip ? tip.Movable : hit.GetComponentInParent<Parryable>()) parried++;
    }

    void Update()
    {
        if (leaving) return;
        if (player.State == PlayerState.Dead)
        {
            leaving = true;
            StartCoroutine(Leave(gameOverScene, delay));
        }
        // 오답으로 시험지가 찢기는 동안에는 시험지가 꺼져 있다. 그 시간은 세지 않는다. 시작 컷신도 뺀다.
        else if (sheet.isActiveAndEnabled && !sheet.IntroHeld) seconds += Time.deltaTime;
    }

    void OnExamFinished(int score)
    {
        if (leaving || player.State == PlayerState.Dead) return;
        leaving = true;
        StartCoroutine(Leave(clearScene, clearDelay));
    }

    IEnumerator Leave(string scene, float wait)
    {
        GameRecord.Save(sheet.Score.Results.Count(result => result.IsCorrect), parried, seconds);
        yield return new WaitForSeconds(wait);
        // 킬러문항에서 지면 시험지를 찢는 장면이 나올 수 있다.
        var rip = flow.GetComponent<PaperRip>();
        while (rip.Playing) yield return null;
        SceneLoader.Load(scene);
    }
}
