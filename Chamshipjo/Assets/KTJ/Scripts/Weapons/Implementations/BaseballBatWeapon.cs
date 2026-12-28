using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public sealed class BaseballBatWeapon : WeaponBase
    {
        protected override float Travel => Data.reach * Data.arc * Mathf.Deg2Rad;

        protected override void Pose(float extension)
        {
            transform.localRotation = Quaternion.Euler(0, 0, Data.arc * (.5f - extension));
            shape.localPosition = Vector3.right * (Data.reach * .5f);
            shape.localScale = new Vector3(Data.reach, .18f, 1);
        }

        protected override void Query(ContactFilter2D filter, List<Collider2D> results)
        {
            Physics2D.OverlapBox(shape.position, shape.lossyScale, shape.eulerAngles.z, filter, results);
        }
    }
}
