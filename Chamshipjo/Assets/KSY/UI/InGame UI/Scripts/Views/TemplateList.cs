using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KSY.InGame
{
    /// <summary>틀 하나를 복제해 필요한 수만큼 보여 준다. 남는 것은 지우지 않고 꺼 둔다.</summary>
    public sealed class TemplateList<T> where T : Component
    {
        readonly T template;
        readonly Action<T, int> onCreated;
        readonly List<T> copies = new();

        /// <param name="onCreated">새로 복제했을 때 그것과 순서(0부터)를 받는다.</param>
        public TemplateList(T template, Action<T, int> onCreated = null)
        {
            this.template = template;
            this.onCreated = onCreated;
        }

        public T this[int index] => copies[index];

        public void SetCount(int count)
        {
            while (copies.Count < count)
            {
                T copy = Object.Instantiate(template, template.transform.parent);
                onCreated?.Invoke(copy, copies.Count);
                copies.Add(copy);
            }
            for (int i = 0; i < copies.Count; i++) copies[i].gameObject.SetActive(i < count);
        }
    }
}
