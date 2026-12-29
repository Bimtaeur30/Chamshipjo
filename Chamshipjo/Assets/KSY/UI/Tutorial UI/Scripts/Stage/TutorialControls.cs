using System.Collections.Generic;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>단계마다 쓸 수 있는 조작. 이동과 대시는 언제나 된다.</summary>
    public enum TutorialAbility { None, Attack }

    /// <summary>요정이 할 수 있는 것을 열고 닫고, 연습하는 동안에는 쓰러지지 않게 체력을 채워 준다.</summary>
    public sealed class TutorialControls : MonoBehaviour
    {
        [SerializeField] KTJ.Player player;
        [Tooltip("맞은 뒤 하트를 다시 채우기까지의 시간. 하트가 깨지는 모습을 볼 수 있을 만큼 둔다.")]
        [SerializeField, Min(0f)] float healDelay = 0.8f;

        int fullHealth, lastHealth;
        float healAt;
        bool hurt, frozen;
        TutorialAbility allowed;

        /// <summary>켜 두면 맞아도 하트가 다시 찬다.</summary>
        public bool Protected { get; set; } = true;
        public bool Dead => player.State == KTJ.PlayerState.Dead;
        public bool Dashing => player.State == KTJ.PlayerState.Dash;

        // 체력은 Player의 Awake에서 만들어진다.
        void Start()
        {
            fullHealth = lastHealth = player.Health.Current;
            player.Health.Changed += OnHealthChanged;
        }

        void OnDestroy()
        {
            if (player != null && player.Health != null) player.Health.Changed -= OnHealthChanged;
        }

        void OnHealthChanged(int current)
        {
            if (current < lastHealth)
            {
                hurt = true;
                healAt = Time.time + healDelay;
            }
            lastHealth = current;
        }

        void Update()
        {
            if (Protected && !Dead && player.Health.Current < fullHealth && Time.time >= healAt) player.Health.Reset();
        }

        public void Allow(TutorialAbility abilities)
        {
            allowed = abilities;
            Apply();
        }

        /// <summary>이야기를 듣거나 설명을 읽는 동안 요정을 잡아 둔다. 풀면 열어 둔 조작이 그대로 돌아온다.</summary>
        public void Freeze(bool freeze)
        {
            frozen = freeze;
            Apply();
        }

        void Apply()
        {
            player.SetMovementEnabled(!frozen);
            player.SetAttackEnabled(!frozen && allowed == TutorialAbility.Attack);
        }

        /// <summary>마지막 확인 뒤로 맞은 적이 있는지.</summary>
        public bool TakeHurt()
        {
            bool taken = hurt;
            hurt = false;
            return taken;
        }

        /// <summary>쓰러진 요정을 일으킨다. 얻은 무기와 유물은 남는다.</summary>
        public void Revive()
        {
            var relics = new List<KTJ.Relic>();
            for (int i = 0; i < player.Relics.Count; i++) relics.Add(player.Relics[i]);
            player.ResetPlayer();
            foreach (KTJ.Relic relic in relics) player.Relics.Acquire(relic);
        }
    }
}
