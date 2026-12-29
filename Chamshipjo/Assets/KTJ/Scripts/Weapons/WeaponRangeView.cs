using UnityEngine;

namespace KTJ
{
    public sealed class WeaponRangeView : MonoBehaviour
    {
        const int Segments = 36;
        LineRenderer outline, shadow;
        SuitPushArrow arrow;
        SuitWeapon suit;
        PlayerMovement movement;
        MeshRenderer fill;
        Mesh mesh;
        WeaponBase shown;
        float shownReach;

        public void Init(Transform pivot, SpriteRenderer body)
        {
            var node = new GameObject("Weapon Range");
            node.transform.SetParent(pivot, false);
            movement = GetComponent<PlayerMovement>();
            shadow = Line(node.transform, "Contrast", body.sharedMaterial, .095f, 28, new Color(0,0,0,.35f));
            outline = Line(node.transform, "Outline", body.sharedMaterial, .05f, 29, Color.white);
            arrow = new SuitPushArrow(node.transform, body.sharedMaterial);

            var interior = new GameObject("Fill");
            interior.transform.SetParent(node.transform, false);
            mesh = new Mesh { name = "Weapon Range Fill" };
            interior.AddComponent<MeshFilter>().sharedMesh = mesh;
            fill = interior.AddComponent<MeshRenderer>();
            fill.sharedMaterial = body.sharedMaterial;
            fill.sortingOrder = outline.sortingOrder - 1;
        }

        internal static LineRenderer Line(Transform parent, string label, Material material,
            float width, int order, Color color, bool world = false)
        {
            var child = new GameObject(label);
            child.transform.SetParent(parent, false);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = world;
            line.sharedMaterial = material;
            line.sortingOrder = order;
            line.loop = !world;
            line.widthMultiplier = width;
            line.numCornerVertices = 3;
            line.startColor = line.endColor = color;
            line.enabled = false;
            return line;
        }

        void LateUpdate()
        {
            if (!outline) return;

            // A script reload can keep the renderers but drop the managed arrow helper.
            arrow ??= new SuitPushArrow(outline.transform.parent, outline.sharedMaterial);
            if (!movement && !TryGetComponent(out movement))
            {
                arrow.Show(null, default);
                return;
            }
            arrow.Show(suit, movement.Area);
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }

        public void Show(WeaponBase weapon, bool visible)
        {
            suit = visible ? weapon as SuitWeapon : null;
            outline.enabled = shadow.enabled = fill.enabled = visible && !weapon.Busy;
            if (!outline.enabled || (shown == weapon && shownReach == weapon.Reach)) return;
            shown = weapon;
            shownReach = weapon.Reach;

            Vector3[] points;
            if (weapon.Arc > 0)
            {
                points = new Vector3[Segments + 2];
                for (int i = 0; i <= Segments; i++)
                {
                    float angle = (.5f - i / (float)Segments) * weapon.Arc * Mathf.Deg2Rad;
                    points[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * weapon.Reach;
                }
            }
            else
            {
                float y = weapon.Width * .5f;
                points = new[] { new Vector3(0, y), new Vector3(weapon.Reach, y),
                    new Vector3(weapon.Reach, -y), new Vector3(0, -y) };
            }

            // Both shapes are convex. Share the clockwise boundary with the outline.
            outline.positionCount = shadow.positionCount = points.Length;
            outline.SetPositions(points);
            shadow.SetPositions(points);
            var triangles = new int[(points.Length - 2) * 3];
            for (int i = 0; i < points.Length - 2; i++)
            {
                triangles[3 * i] = 0;
                triangles[3 * i + 1] = i + 1;
                triangles[3 * i + 2] = i + 2;
            }
            var colors = new Color[points.Length];
            System.Array.Fill(colors, new Color(1, 1, 1, .35f));
            mesh.Clear();
            mesh.vertices = points;
            mesh.colors = colors;
            mesh.triangles = triangles;
        }
    }
}
