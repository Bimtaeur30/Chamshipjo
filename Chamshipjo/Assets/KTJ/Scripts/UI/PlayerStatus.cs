using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    public sealed class PlayerStatus : MonoBehaviour
    {
        [SerializeField] Player player;
        [SerializeField] AnswerSession session;
        [SerializeField] Text phase, weapon, item, notice, controls;
        PlayerWeaponController weapons;
        ExamItems items;

        void Start()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 32);
            foreach (var text in GetComponentsInChildren<Text>()) text.font = font;
            weapons = player.GetComponent<PlayerWeaponController>();
            items = player.GetComponent<ExamItems>();
        }

        void LateUpdate()
        {
            var w = weapons.Current;
            var grip = player.Grip;
            string state = !session.Choosing || grip.Holding ? "잠김" : w is TransportWeapon drive && drive.Connected ? "연결 중" :
                w.Busy ? "사용 중" : w.Cooldown > 0 ? $"{w.Cooldown:F1}초" : "준비";
            phase.text = $"체력 {player.Health.Current}    |    {session.Progress}    {session.Phase}";
            weapon.text = $"[Tab]   {w.Label}   ·   {state}";
            item.text = $"[Q]   {items.Selected}     [E] 사용";
            var fx = session.Effects;
            string effect = (fx.Frozen ? $"  고정 {fx.FreezeSeconds}초" : "")
                + (fx.Slowed ? $"  감속 {fx.GlueSeconds}초" : "")
                + (fx.ZoneActive ? $"  차단 영역 {fx.ZoneSeconds}초" : "");
            string hold = session.Holding > 0 ? $"   {session.Holding}번   {session.Held:F1} / {session.ConfirmTime:g}초" : "";
            notice.text = (items.Notice.Length > 0 ? items.Notice : session.Result) + effect + hold;
            string space = grip.Holding ? $"연필촉 잡는 중  ·  Space 연타  {grip.SecondsLeft:F2}초" :
                grip.Waiting ? "Space 한 번 더 눌러 붙잡기" :
                grip.InReach ? "Space 연타로 연필촉 잡기" : "연필촉에 겹쳐서 Space 연타";
            controls.text = $"WASD 이동     Shift 대시     {space}     좌클릭 무기     R 다시 시작";
            controls.color = grip.Holding || grip.InReach ? Color.yellow : new Color(.77f, .83f, .9f);
        }
    }
}
