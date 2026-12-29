using Chamshipjo.Boss;
using Exam;
using KSY.Tutorial;
using KTJ;
using UnityEngine;

/// <summary>
/// 태준이가 시험을 보면서 말풍선으로 말한다.
/// 패턴이 시키는 말(껌 뱉기 등)은 바로 하고, 요정이 연필을 자꾸 치면 이따금 투덜댄다.
/// </summary>
public class StudentTalk : MonoBehaviour
{
    [SerializeField] BossController boss;
    [SerializeField] Player player;
    [SerializeField] ExamSheet sheet;
    [SerializeField] TutorialBubble bubble;
    [SerializeField] TutorialSound sound;

    [Header("투덜대기")]
    [SerializeField] string[] grumbles =
    {
        "왜 이렇게 귀찮게 하는거야!",
        "아까부터 뭐가 자꾸 걸려!",
        "연필이 왜 이래?!",
        "집중 좀 하자, 집중!",
    };
    [Tooltip("마지막으로 말한 뒤 연필을 이만큼 맞아야 투덜댄다.")]
    [SerializeField, Min(1)] int hitsToGrumble = 4;
    [Tooltip("마지막으로 말한 뒤 적어도 이만큼은 투덜대지 않는다(초).")]
    [SerializeField, Min(0f)] float grumbleInterval = 15f;

    PlayerWeaponController weapons;
    float lastTime;
    int hits, lastGrumble = -1;

    void Awake() => weapons = player.GetComponent<PlayerWeaponController>();

    void Start() => lastTime = Time.time;

    void OnEnable()
    {
        boss.Spoke += Say;
        weapons.Contact += OnWeaponContact;
        sheet.AnswerConfirmed += OnAnswerConfirmed;
        bubble.Popped += sound.Bubble;
    }

    void OnDisable()
    {
        if (boss) boss.Spoke -= Say;
        if (weapons) weapons.Contact -= OnWeaponContact;
        if (sheet) sheet.AnswerConfirmed -= OnAnswerConfirmed;
        if (bubble) bubble.Popped -= sound.Bubble;
    }

    void Update()
    {
        // 요정이 설명하거나 메뉴를 열어 게임이 멈추면, 그리고 게임이 끝나면 가리지 않게 치운다.
        if (bubble.Busy && (Time.timeScale == 0f || player.State == PlayerState.Dead)) bubble.Hide();
    }

    void Say(string line)
    {
        if (player.State == PlayerState.Dead) return;
        bubble.Hide();   // 투덜대던 중이면 끊고 지금 할 말을 한다
        bubble.Say(line);
        lastTime = Time.time;
        hits = 0;
    }

    void OnWeaponContact(Collider2D hit)
    {
        var tip = hit.GetComponentInParent<PencilTip>();
        if (!tip || !tip.Movable || tip.gameObject != boss.RightHand.gameObject) return;
        hits++;
        if (hits < hitsToGrumble || Time.time - lastTime < grumbleInterval || grumbles.Length == 0) return;

        // 같은 말을 잇달아 하지 않는다.
        int pick = Random.Range(0, grumbles.Length);
        if (pick == lastGrumble) pick = (pick + 1) % grumbles.Length;
        lastGrumble = pick;
        Say(grumbles[pick]);
    }

    // 오답이면 시험지를 찢는 장면이 나오므로 말풍선을 치운다.
    void OnAnswerConfirmed(AnswerResult result)
    {
        if (!result.IsCorrect) bubble.Hide();
    }
}
