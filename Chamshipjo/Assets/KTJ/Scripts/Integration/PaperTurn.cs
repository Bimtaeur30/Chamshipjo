using System.Collections.Generic;
using Chamshipjo.Boss;
using Exam;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KTJ
{
    // 한 번만 양면을 캡처해 돌아올 때에도 같은 필기와 테이프를 사용한다.
    sealed class PaperTurn
    {
        readonly ExamSheet sheet;
        readonly List<GameObject> marks = new();
        readonly GameObject surface;
        readonly Mesh mesh;
        readonly Material material;
        readonly RenderTexture front, back;

        public PaperTurn(ExamSheet sheet, BossController boss)
        {
            this.sheet = sheet;
            if (boss.Vfx)
                foreach (var mark in boss.Vfx.PaperMarks)
                    if (mark && mark.activeSelf) marks.Add(mark);

            float extent = Mathf.Max(sheet.Page.Area.width + 1.5f, sheet.QuestionArea.height * 1.8f);
            Vector3 center = boss.Offset;
            surface = new GameObject("Turning exam paper");
            surface.transform.position = center;
            surface.SetActive(false);
            mesh = Grid(extent);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(Resources.Load<Shader>("ExamPaperCurl"));
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 1;

            var camera = new GameObject("Paper imprint").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = extent*.5f;
            camera.aspect = 1;
            camera.transform.position = center + Vector3.back*20;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            // 캡처하는 동안에만 시험지와 그 위 자국을 별도 레이어로 격리한다.
            const int captureLayer = 31;
            camera.cullingMask = 1 << captureLayer;
            var layers = new Dictionary<GameObject,int>();
            void Include(GameObject root)
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    var go = r.gameObject;
                    if (layers.TryAdd(go,go.layer)) go.layer = captureLayer;
                }
            }
            try
            {
                // Sprite-Lit 종이가 검게 나오지 않게 전역 조명도 함께 캡처한다.
                foreach (var light in Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>())
                {
                    if (light.lightType != UnityEngine.Rendering.Universal.Light2D.LightType.Global) continue;
                    var go = light.gameObject;
                    if (layers.TryAdd(go,go.layer)) go.layer = captureLayer;
                }
                Include(sheet.Page.gameObject);
                foreach (var mark in marks) Include(mark);
                front = Capture(camera);
                ShowFront(false);
                back = Capture(camera);
                material.SetTexture("_Front", front);
                material.SetTexture("_Back", back);
            }
            finally
            {
                camera.targetTexture = null;
                Object.Destroy(camera.gameObject);
                foreach (var pair in layers) if (pair.Key) pair.Key.layer = pair.Value;
                ShowFront(true);
            }
        }

        static RenderTexture Capture(Camera camera)
        {
            var image = new RenderTexture(1024,1024,24,RenderTextureFormat.ARGB32);
            camera.targetTexture = image;
            camera.Render();
            return image;
        }

        void ShowFront(bool show)
        {
            foreach (var mark in marks) if (mark) mark.SetActive(show);
            if (!sheet) return;
            for (int i=0; i<sheet.QuestionCount; i++)
                sheet.Blocks[i].gameObject.SetActive(show);
        }

        public void StartTurn()
        {
            ShowFront(false);
            sheet.Page.gameObject.SetActive(false);
            surface.SetActive(true);
        }

        public void Animate(float t) => material.SetFloat("_Turn", t);

        public void Finish(bool onBack)
        {
            surface.SetActive(false);
            sheet.Page.gameObject.SetActive(true);
            ShowFront(!onBack);
        }

        public void Dispose()
        {
            if (sheet) Finish(false);
            Object.Destroy(surface);
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(front);
            Object.Destroy(back);
        }

        static Mesh Grid(float size)
        {
            const int n = 64, row = n+1;
            var vertices = new Vector3[row*row];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[n*n*6];
            int k = 0;
            for (int y=0; y<=n; y++)
            for (int x=0; x<=n; x++)
            {
                int i = y*row+x;
                uv[i] = new Vector2(x,y)/n;
                vertices[i] = (uv[i]-Vector2.one*.5f)*size;
                if (x==n || y==n) continue;
                triangles[k++] = i; triangles[k++] = i+row; triangles[k++] = i+1;
                triangles[k++] = i+1; triangles[k++] = i+row; triangles[k++] = i+row+1;
            }
            return new Mesh { name="Flexible paper", vertices=vertices, uv=uv, triangles=triangles,
                bounds=new Bounds(Vector3.zero,Vector3.one*size*2) };
        }
    }
}
