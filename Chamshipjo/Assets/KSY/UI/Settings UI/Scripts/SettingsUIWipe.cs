using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 같은 오브젝트의 글씨나 그림을 왼쪽부터 써 나가고, 지우개가 지나간 자리를 도려낸다.
/// 글자를 움직이는 UILetters가 있으면 그 아래에 둔다.
/// </summary>
public class SettingsUIWipe : BaseMeshEffect
{
    [Tooltip("막대나 자처럼 붙어 있는 것. 초기화할 때는 지워지지 않는다.")]
    [SerializeField] bool fixture;

    const int QuadVertices = 4;

    static readonly UIVertex[] Quad = new UIVertex[QuadVertices];

    RectTransform board;
    SettingsUIErasedArea erase;
    float pixelSize;
    float writtenTo;

    public void Setup(RectTransform boardRect, SettingsUIErasedArea eraseMarks, float dotSize)
    {
        board = boardRect;
        erase = eraseMarks;
        pixelSize = dotSize;
    }

    /// <summary>칠판의 왼쪽에서 edge(도트)까지만 보인다. 지운 자리가 바뀌었을 때도 다시 부른다.</summary>
    public void Show(float edge)
    {
        writtenTo = edge;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || erase == null) return;

        int count = mesh.currentVertCount;
        UIVertex[] vertices = new UIVertex[count];
        for (int i = 0; i < count; i++) mesh.PopulateUIVertex(ref vertices[i], i);
        mesh.Clear();

        Vector2 origin = board.InverseTransformPoint(transform.position);
        if (graphic is Text && count > 0) SnapToDots(vertices, origin.x);
        for (int i = 0; i + QuadVertices <= count; i += QuadVertices) Cut(mesh, vertices, i, origin);
    }

    // 폭이 홀수인 글자를 가운데 정렬하면 도트 반 칸이 어긋나므로 왼쪽 칸에 맞춘다.
    void SnapToDots(UIVertex[] vertices, float originX)
    {
        float left = float.PositiveInfinity;
        for (int i = 0; i < QuadVertices; i++) left = Mathf.Min(left, vertices[i].position.x);
        float dots = (left + originX) / pixelSize;
        float shift = (Mathf.Floor(dots + 0.01f) - dots) * pixelSize;
        for (int i = 0; i < vertices.Length; i++) vertices[i].position.x += shift;
    }

    void Cut(VertexHelper mesh, UIVertex[] vertices, int first, Vector2 origin)
    {
        Piece piece = new Piece(vertices, first);
        if (piece.Max.x <= piece.Min.x || piece.Max.y <= piece.Min.y) return;

        float left = piece.Min.x;
        float right = Mathf.Min(piece.Max.x, writtenTo * pixelSize - origin.x);
        float rubTop = -SettingsUIErasedArea.Top * pixelSize - origin.y;
        float rubBottom = -SettingsUIErasedArea.Bottom * pixelSize - origin.y;
        piece.AddTo(mesh, left, right, Mathf.Max(piece.Min.y, rubTop), piece.Max.y);
        piece.AddTo(mesh, left, right, piece.Min.y, Mathf.Min(piece.Max.y, rubBottom));

        for (int band = 0; band < SettingsUIErasedArea.BandCount; band++)
        {
            float top = Mathf.Min(piece.Max.y, -SettingsUIErasedArea.BandTop(band) * pixelSize - origin.y);
            float bottom = Mathf.Max(piece.Min.y, -SettingsUIErasedArea.BandBottom(band) * pixelSize - origin.y);
            Vector2 erased = fixture && !erase.Everything ? Vector2.zero : erase.Range(band);
            if (erased.x == erased.y)
            {
                piece.AddTo(mesh, left, right, bottom, top);
                continue;
            }
            piece.AddTo(mesh, left, Mathf.Min(right, erased.x * pixelSize - origin.x), bottom, top);
            piece.AddTo(mesh, Mathf.Max(left, erased.y * pixelSize - origin.x), right, bottom, top);
        }
    }

    /// <summary>잘라 낼 네모 하나.</summary>
    struct Piece
    {
        public Vector2 Min, Max;

        UIVertex sample;
        Vector4 bottomLeft, topLeft, topRight, bottomRight;

        public Piece(UIVertex[] vertices, int first)
        {
            sample = vertices[first];
            Min = Max = sample.position;
            for (int i = 1; i < QuadVertices; i++)
            {
                Min = Vector2.Min(Min, vertices[first + i].position);
                Max = Vector2.Max(Max, vertices[first + i].position);
            }

            // 글꼴 그림은 돌려서 담기기도 하므로 네 모서리의 uv를 따로 찾아 둔다.
            bottomLeft = topLeft = topRight = bottomRight = sample.uv0;
            Vector2 center = (Min + Max) * 0.5f;
            for (int i = 0; i < QuadVertices; i++)
            {
                UIVertex vertex = vertices[first + i];
                bool isRight = vertex.position.x > center.x;
                if (vertex.position.y > center.y)
                {
                    if (isRight) topRight = vertex.uv0;
                    else topLeft = vertex.uv0;
                }
                else if (isRight) bottomRight = vertex.uv0;
                else bottomLeft = vertex.uv0;
            }
        }

        public void AddTo(VertexHelper mesh, float left, float right, float bottom, float top)
        {
            if (right <= left || top <= bottom) return;
            Quad[0] = Corner(left, bottom);
            Quad[1] = Corner(left, top);
            Quad[2] = Corner(right, top);
            Quad[3] = Corner(right, bottom);
            mesh.AddUIVertexQuad(Quad);
        }

        UIVertex Corner(float x, float y)
        {
            float u = Mathf.InverseLerp(Min.x, Max.x, x), v = Mathf.InverseLerp(Min.y, Max.y, y);
            UIVertex vertex = sample;
            vertex.position = new Vector3(x, y, sample.position.z);
            vertex.uv0 = Vector4.Lerp(Vector4.Lerp(bottomLeft, bottomRight, u), Vector4.Lerp(topLeft, topRight, u), v);
            return vertex;
        }
    }
}
