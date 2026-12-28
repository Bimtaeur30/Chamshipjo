using System;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연출에 쓰는 Particle System 프리팹 모음. 모양·크기·개수는 프리팹에서 바꾼다.
    /// 코드가 위치·방향·색을 정해 Emit 하므로 프리팹의 Emission 과 Shape 은 꺼 둔다.
    /// </summary>
    [Serializable]
    public class FxPrefabs
    {
        public ParticleSystem scraps;
        public ParticleSystem crumbs;
        public ParticleSystem sparkles;
        [Tooltip("한 점으로 모여드는 빛. 감속 없이 직선으로 간다")] public ParticleSystem gather;
        public ParticleSystem shockwave;
        public ParticleSystem smoke;
    }
}
