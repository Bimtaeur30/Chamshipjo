using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    public sealed class CloneWeapon : WeaponBase
    {
        [SerializeField] Transform twin;

        protected override void Pose(float extension)
        {
            float x = Mathf.Lerp(.32f, Data.reach, extension);
            shape.localPosition = new Vector3(x, .28f);
            twin.localPosition = new Vector3(x, -.28f);
            shape.gameObject.SetActive(Busy);
            twin.gameObject.SetActive(Busy);
        }

        protected override void Query(ContactFilter2D filter, List<Collider2D> results)
        {
            Physics2D.OverlapBox((shape.position + twin.position) * .5f, new Vector2(.48f, 1.04f),
                transform.eulerAngles.z, filter, results);
        }
    }
}
