using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>키를 누르면 연결된 대상에게 전하는 입력의 바탕. 어떤 키인지와 눌렀을 때 할 일만 정하면 된다.</summary>
    public abstract class HudInput<TTarget> : MonoBehaviour where TTarget : class
    {
        TTarget target;

        protected abstract IReadOnlyList<InputAction> Actions { get; }

        /// <summary>Actions의 index번째 키를 눌렀을 때. 연결된 대상이 없으면 불리지 않는다.</summary>
        protected abstract void OnPressed(TTarget target, int index);

        public void Bind(TTarget newTarget) => target = newTarget;

        void Awake()
        {
            for (int i = 0; i < Actions.Count; i++)
            {
                int index = i;
                Actions[i].performed += _ =>
                {
                    if (target != null) OnPressed(target, index);
                };
            }
        }

        void OnEnable()
        {
            foreach (InputAction action in Actions) action.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction action in Actions) action.Disable();
        }
    }
}
