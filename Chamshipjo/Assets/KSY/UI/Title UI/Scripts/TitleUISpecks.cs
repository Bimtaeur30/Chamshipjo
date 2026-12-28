using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>튀는 잉크, 지우개 가루, 연필이 돌 때의 잔상처럼 작은 도트를 한꺼번에 그린다.</summary>
public class TitleUISpecks : MaskableGraphic
{
    struct Speck
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Gravity;
        public float Floor;
        public float Life;
        public float Age;
        public int Size;
        public Color32 Color;
    }

    const float NoFloor = float.NegativeInfinity;

    readonly List<Speck> specks = new List<Speck>();
    float pixelSize = 1f;

    public void Setup(float dotSize) => pixelSize = dotSize;

    /// <summary>한 점에서 direction 쪽으로 spread(도)만큼 퍼지며 튄다. 거리는 모두 도트 단위다.</summary>
    public void Burst(Vector2 position, int count, float direction, float spread, float speed, float life, int size, Color32 speckColor, float gravity = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (direction + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
            Add(new Speck
            {
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * Random.Range(0.55f, 1f)),
                Gravity = gravity,
                Floor = NoFloor,
                Life = life * Random.Range(0.7f, 1f),
                Size = size,
                Color = speckColor
            });
        }
    }

    /// <summary>포물선으로 튀어 나가 floor 높이에 떨어진 뒤 그 자리에 남는 가루.</summary>
    public void Crumb(Vector2 position, Vector2 velocity, float floor, float life, Color32 speckColor) =>
        Add(new Speck { Position = position, Velocity = velocity, Gravity = 260f, Floor = floor, Life = life, Size = Random.Range(1, 3), Color = speckColor });

    /// <summary>움직이지 않고 금방 사라지는 잔상 한 칸.</summary>
    public void Trail(Vector2 position, float life, int size, Color32 speckColor) =>
        Add(new Speck { Position = position, Floor = NoFloor, Life = life, Size = size, Color = speckColor });

    /// <summary>남아 있는 가루를 한쪽으로 쓸어 낸다.</summary>
    public void Sweep(Vector2 velocity, float life)
    {
        for (int i = 0; i < specks.Count; i++)
        {
            Speck speck = specks[i];
            speck.Velocity = velocity * Random.Range(0.6f, 1.2f);
            speck.Gravity = 0f;
            speck.Floor = NoFloor;
            speck.Age = 0f;
            speck.Life = life * Random.Range(0.6f, 1f);
            specks[i] = speck;
        }
    }

    public void Clear()
    {
        if (specks.Count == 0) return;
        specks.Clear();
        SetVerticesDirty();
    }

    public void Tick(float deltaTime)
    {
        if (specks.Count == 0) return;
        for (int i = specks.Count - 1; i >= 0; i--)
        {
            Speck speck = specks[i];
            speck.Age += deltaTime;
            if (speck.Age >= speck.Life)
            {
                specks.RemoveAt(i);
                continue;
            }
            speck.Velocity.y -= speck.Gravity * deltaTime;
            speck.Position += speck.Velocity * deltaTime;
            if (speck.Position.y <= speck.Floor)
            {
                speck.Position.y = speck.Floor;
                speck.Velocity = Vector2.zero;
                speck.Gravity = 0f;
            }
            specks[i] = speck;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (Speck speck in specks)
        {
            // 사라질 때가 되면 흐려지는 대신 한 칸씩 작아진다.
            int size = Mathf.CeilToInt(speck.Size * (1f - speck.Age / speck.Life));
            float left = Mathf.Floor(speck.Position.x - (size - 1) * 0.5f) * pixelSize;
            float bottom = Mathf.Floor(speck.Position.y - (size - 1) * 0.5f) * pixelSize;
            float side = size * pixelSize;

            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), speck.Color, Vector2.zero);
            mesh.AddVert(new Vector3(left, bottom + side), speck.Color, Vector2.zero);
            mesh.AddVert(new Vector3(left + side, bottom + side), speck.Color, Vector2.zero);
            mesh.AddVert(new Vector3(left + side, bottom), speck.Color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }

    void Add(Speck speck)
    {
        specks.Add(speck);
        SetVerticesDirty();
    }
}
