using UnityEngine;
using UnityEngine.UI;

namespace KIJ.Classroom
{
    // Poses live in the mesh. Scrubbing the Timeline never moves a prefab or writes
    // offsets back to the scene. Coordinates are measured from the upper-left.
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClassroomLayer : MaskableGraphic
    {
        public Texture2D still;
        Texture2D current;
        Rect placement, uv;
        Color32 tint;
        bool active;
        public override Texture mainTexture => current ? current : still;
        internal void Draw(Texture2D image, float x, float y, float w, float h, float alpha=1f,
                           Rect? source=null)
        {
            if (alpha < .002f || x > 320 || y > 180 || x+w < 0 || y+h < 0) { Hide(); return; }
            if (!image) image=still;
            if (current != image) { current=image; SetMaterialDirty(); }
            var next=new Rect(6*x,-6*(y+h),w*6,h*6);
            var nextUV=source ?? new Rect(0,0,1,1);
            Color32 nextTint=new Color(1,1,1,Mathf.Clamp01(alpha));
            if (active && placement==next && uv==nextUV && tint.a==nextTint.a) return;
            placement=next;
            uv=nextUV;
            tint=nextTint;
            active=true;
            SetVerticesDirty();
        }
        internal void Hide()
        {
            if (!active) return;
            active=false;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!active || !mainTexture) return;
            Rect r=placement;
            vh.AddVert(new Vector3(r.xMin,r.yMin),tint,uv.min);
            vh.AddVert(new Vector3(r.xMin,r.yMax),tint,new Vector2(uv.xMin,uv.yMax));
            vh.AddVert(new Vector3(r.xMax,r.yMax),tint,uv.max);
            vh.AddVert(new Vector3(r.xMax,r.yMin),tint,new Vector2(uv.xMax,uv.yMin));
            vh.AddTriangle(0,1,2);
            vh.AddTriangle(2,3,0);
        }
    }
}
