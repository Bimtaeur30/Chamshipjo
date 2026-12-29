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

        void Start()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 32);
            foreach (var text in GetComponentsInChildren<Text>()) text.font = font;
            weapons = player.GetComponent<PlayerWeaponController>();
        }

        void LateUpdate()
        {
            var w = weapons.Current;
            string state = !session.Choosing ? "잠김" : w is TransportWeapon drive && drive.Connected ? "연결 중" :
                w.Busy ? "사용 중" : w.Cooldown > 0 ? $"{w.Cooldown:F1}초" : "준비";
            phase.text = $"체력 {player.Health.Current}    |    {session.Progress}    {session.Phase}";
            weapon.text = $"[Tab]   {w.Label}   ·   {state}";
            item.text = $"보유 유물  {player.Relics.Count}개";
            var fx = session.Effects;
            string effect = (fx.Frozen ? $"  고정 {fx.FreezeSeconds}초" : "")
                + (fx.Slowed ? $"  감속 {fx.GlueSeconds}초" : "")
                + (fx.ZoneActive ? $"  차단 영역 {fx.ZoneSeconds}초" : "");
            string hold = session.Holding > 0 ? $"   {session.Holding}번   {session.Held:F1} / {session.ConfirmTime:g}초" : "";
            notice.text = session.Result + effect + hold;
            controls.text = "WASD 이동     Shift 대시     Space 뽑기     좌클릭 무기     R 다시 시작";
            controls.color = new Color(.77f, .83f, .9f);
        }
    }
}
