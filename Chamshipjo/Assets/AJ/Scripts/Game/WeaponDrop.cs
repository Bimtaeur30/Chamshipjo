using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 책상에 떨어진 무기 아이콘. 요정이 닿으면 그 무기로 바꿔 든다.
    /// 시험지가 없는 곳에서는 지문에서 무기를 얻을 수 없어서 패턴이 직접 떨어뜨린다.
    /// </summary>
    public class WeaponDrop : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;
        const float Reach = 0.9f;

        char symbol;
        KTJ.PlayerWeaponController weapons;
        SpriteRenderer view;
        Vector3 home;

        /// <param name="symbol">'?' 입체기동장치, '⊥' 뚫어뻥, '=' 분신</param>
        public static WeaponDrop Create(char symbol, Vector2 position)
        {
            var drop = new GameObject("WeaponDrop").AddComponent<WeaponDrop>();
            drop.symbol = symbol;
            drop.transform.position = drop.home = position;
            var view = drop.gameObject.AddComponent<SpriteRenderer>();
            view.sortingOrder = 24;
            drop.weapons = FindAnyObjectByType<KTJ.PlayerWeaponController>();
            drop.view = view;
            // 무기마다 게임에 있는 아이템 아이콘을 그대로 쓴다.
            var reward = drop.weapons ? drop.weapons.FindWeapon(symbol) : null;
            if (reward) view.sprite = reward.PrizeSprite;
            view.enabled = !drop.Holding;
            return drop;
        }

        bool Holding => weapons && weapons.Current.Symbol == symbol;

        void Update()
        {
            // 이미 그 무기를 들고 있으면 안 보이고 먹히지도 않는다. 다른 무기로 바꾸면 다시 나타난다.
            view.enabled = !Holding;
            if (!view.enabled) return;
            transform.position = home + Vector3.up * (Mathf.Round(Mathf.Sin(Time.time * 5f) * 2f) / PixelsPerUnit);
            if (!weapons || weapons.Current.Busy) return;
            if (Vector2.Distance(weapons.transform.position, home) > Reach) return;

            var weapon = weapons.FindWeapon(symbol);
            if (weapon) weapons.EquipReward(weapon);
            Destroy(gameObject);
        }
    }
}
