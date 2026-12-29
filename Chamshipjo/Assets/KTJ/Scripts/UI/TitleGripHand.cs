using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    // A mirrored pair of pixel hands, with Taejun's blue jacket cuffs.
    public sealed class TitleGripHand : MaskableGraphic
    {
        static readonly string[] Rows =
        {
            "      ####  ",
            "     #hhhs# ",
            "   ##hhsss# ",
            "  #hhsdd### ",
            "  #hsd#hhhs#",
            " ##ssdsddd# ",
            "#bb#ss#hhhs#",
            "#lb#ssdsss# ",
            "#nbb#dd###  ",
            " #nbb###    ",
            "  ###       "
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width / Rows[0].Length, h = r.height / Rows.Length;
            for (int y = 0; y < Rows.Length; y++)
            for (int x = 0; x < Rows[y].Length; x++)
            {
                char pixel = Rows[y][x];
                if (pixel == ' ') continue;
                Color32 ink = pixel switch
                {
                    'h' => new Color32(255,228,176,255),
                    's' => new Color32(255,205,146,255),
                    'd' => new Color32(220,129,97,255),
                    'l' => new Color32(139,161,194,255),
                    'b' => new Color32(78,101,147,255),
                    'n' => new Color32(43,52,79,255),
                    _ => new Color32(32,23,36,255)
                };
                float left = r.xMin + x*w, top = r.yMax - y*h;
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, top), ink, Vector2.zero);
                mesh.AddVert(new Vector3(left+w, top), ink, Vector2.zero);
                mesh.AddVert(new Vector3(left+w, top-h), ink, Vector2.zero);
                mesh.AddVert(new Vector3(left, top-h), ink, Vector2.zero);
                mesh.AddTriangle(i, i+1, i+2);
                mesh.AddTriangle(i, i+2, i+3);
            }
        }
    }
}
