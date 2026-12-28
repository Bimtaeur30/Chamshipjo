using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public sealed class GloveWeapon : WeaponBase
    {
        protected override void Pose(float extension)
        {
            shape.localPosition = Vector3.right * Mathf.Lerp(.55f, Data.reach, extension);
        }

        protected override void Query(ContactFilter2D filter, List<Collider2D> results)
        {
            Physics2D.OverlapCircle(shape.position, shape.lossyScale.x * .5f, filter, results);
        }
    }
}
