// 개발용 패널. 필요 없어지면 이 폴더(Assets/AJ/Scripts/Debug)만 지우면 된다. 다른 코드는 이 파일을 모른다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Linq;
using Chamshipjo.Boss;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chamshipjo.DebugTools
{
    /// <summary>F1: 패널 열기/닫기. 패턴을 골라 바로 실행하거나 반복하고, 요정을 무적으로 만든다.</summary>
    public class BossDebugPanel : MonoBehaviour
    {
        BossController boss;
        KTJ.Player player;
        BossContext context;
        BossPattern pinned;
        Coroutine running;
        bool open, repeat = true, invincible, done = true;
        Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("BossDebugPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<BossDebugPanel>();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) open = !open;
            if (!boss)
            {
                boss = FindAnyObjectByType<BossController>();
                player = FindAnyObjectByType<KTJ.Player>();
                if (boss) context = new BossContext(boss);
                return;
            }

            if (player && invincible) player.SetDamageEnabled(false);
            if (!pinned) return;
            // 게임 흐름이 새 페이즈를 시작했거나(boss.IsRunning) 반복 중 한 번이 끝났으면 다시 실행한다.
            if (boss.IsRunning || (done && repeat)) Run(pinned);
        }

        void Run(BossPattern pattern)
        {
            Stop();
            if (!pattern.CanRun(context)) return;
            done = false;
            running = boss.StartCoroutine(Once(pattern));
        }

        System.Collections.IEnumerator Once(BossPattern pattern)
        {
            yield return pattern.Run(context);
            yield return new WaitForSeconds(0.8f);
            done = true;
            if (!repeat) pinned = null;
        }

        void Stop()
        {
            boss.StopPhase();
            context.ClearTelegraphs();
            running = null;
            done = true;
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (!open)
            {
                GUI.Label(new Rect(8, 4, 200, 20), "F1: 보스 디버그");
                return;
            }
            if (!boss) return;

            GUILayout.BeginArea(new Rect(8, 8, 260, Screen.height / scale - 16), GUI.skin.box);
            GUILayout.Label(pinned ? $"고정: {pinned.DisplayName}" : "원래 진행 중");
            GUILayout.Label($"학생 체력 {boss.Health:0} / {boss.MaxHealth:0}");
            if (GUILayout.Button("학생 체력 회복")) boss.ResetHealth();
            if (GUILayout.Button("학생 체력 -30")) boss.TakeDamage(30f);
            if (boss.Rush && boss.Rush.Running && GUILayout.Button("그로기 시키기")) boss.Rush.BreakNow();
            repeat = GUILayout.Toggle(repeat, "고른 패턴 반복");
            bool before = invincible;
            invincible = GUILayout.Toggle(invincible, "요정 무적");
            if (before && !invincible && player) player.SetDamageEnabled(true);

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var pattern in boss.GetComponentsInChildren<BossPattern>(true).Where(p => p.enabled))
                if (GUILayout.Button(pattern.DisplayName))
                {
                    pinned = pattern;
                    Run(pattern);
                }
            GUILayout.EndScrollView();

            if (GUILayout.Button("시험지 찢기 → 2페이즈"))
            {
                pinned = null;
                Stop();
                var rip = FindAnyObjectByType<Chamshipjo.Game.PaperRip>();
                if (rip) rip.Play();
            }
            if (GUILayout.Button("멈추기"))
            {
                pinned = null;
                Stop();
            }
            if (GUILayout.Button("원래 진행으로"))
            {
                pinned = null;
                Stop();
                boss.StartPhase(1);
            }
            GUILayout.EndArea();
        }
    }
}
#endif
