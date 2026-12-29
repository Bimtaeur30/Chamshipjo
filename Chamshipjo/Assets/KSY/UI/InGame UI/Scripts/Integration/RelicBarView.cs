using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    public sealed class RelicBarView : MonoBehaviour
    {
        [SerializeField] Image[] icons = System.Array.Empty<Image>();
        [Tooltip("유물 번호 순서대로 01~15")]
        [SerializeField] Sprite[] sprites = System.Array.Empty<Sprite>();
        [SerializeField] Color emptyTint = new(.68f, .68f, .68f, 1f);
        Image[] cards;
        Color[] cardColors;
        KTJ.PlayerRelics source;
        readonly System.Collections.Generic.List<PickupFlight> flights = new();

        void Awake() => Refresh();

        void CacheCards()
        {
            cards = new Image[icons.Length];
            cardColors = new Color[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                cards[i] = icons[i].transform.parent.GetComponent<Image>();
                cardColors[i] = cards[i].color;
            }
        }

        public void Bind(KTJ.PlayerRelics inventory)
        {
            Unbind();
            source = inventory;
            source.Changed += Refresh;
            source.PickedUp += Launch;
            Refresh();
        }

        public void ShowPreview() => Draw(true);

        void Refresh()
        {
            if (source?.Count == 0) ClearFlights();
            Draw(false);
        }

        void Draw(bool preview)
        {
            if (cards == null) CacheCards();
            int count = source?.Count ?? 0;
            for (int i = 0; i < icons.Length; i++)
            {
                bool filled = preview || i < count;
                if (!preview && filled)
                {
                    icons[i].sprite = sprites[(int)source[i] - 1];
                    foreach (var flight in flights)
                        if (flight.FlyingTo(icons[i])) filled = false;
                }
                icons[i].enabled = filled;
                cards[i].color = filled ? cardColors[i] : cardColors[i] * emptyTint;
            }
        }

        void Launch(int slot, Vector2 worldPoint)
        {
            if (!isActiveAndEnabled || slot >= icons.Length) return;
            var flight = PickupFlight.Launch(icons[slot], cards[slot].transform, worldPoint, .85f, .28f);
            if (flight == null) return;
            flights.Add(flight);
            Draw(false);
        }

        void LateUpdate()
        {
            if (flights.Count == 0) return;
            for (int i = flights.Count - 1; i >= 0; i--)
                if (flights[i].Advance(Time.deltaTime)) flights.RemoveAt(i);
            Draw(false);
        }

        void ClearFlights()
        {
            foreach (var flight in flights) flight.Cancel();
            flights.Clear();
        }

        void OnDisable()
        {
            ClearFlights();
            if (source != null) Draw(false);
        }

        void Unbind()
        {
            ClearFlights();
            if (source != null)
            {
                source.Changed -= Refresh;
                source.PickedUp -= Launch;
            }
            source = null;
        }

        void OnDestroy() => Unbind();
    }
}
