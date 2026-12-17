using UnityEngine;
using UnityEngine.UI;

// Font-independent pastel star icon. This avoids missing-glyph fallbacks and
// supports full, half, and empty stars with one reusable UI component.
public sealed class StarRatingGraphic : MaskableGraphic
{
    [Range(0f, 1f)] public float fill = 1f;
    public Color filledColor = new Color(1f, .78f, .35f, 1f);
    public Color emptyColor = new Color(.42f, .48f, .58f, .6f);

    public void SetFill(float value)
    {
        fill = Mathf.Clamp01(value);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Rect rect = rectTransform.rect;
        Vector2 center = rect.center;
        float outer = Mathf.Min(rect.width, rect.height) * .48f;
        float inner = outer * .43f;

        Vector2[] points = new Vector2[10];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = (90f + i * 36f) * Mathf.Deg2Rad;
            float radius = i % 2 == 0 ? outer : inner;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        for (int i = 0; i < points.Length; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[(i + 1) % points.Length];
            float averageX = (center.x + a.x + b.x) / 3f;
            Color triangleColor = fill >= .99f
                ? filledColor
                : fill <= .01f
                    ? emptyColor
                    : averageX <= center.x ? filledColor : emptyColor;

            int start = vertexHelper.currentVertCount;
            vertexHelper.AddVert(center, triangleColor, new Vector2(.5f, .5f));
            vertexHelper.AddVert(a, triangleColor, Vector2.zero);
            vertexHelper.AddVert(b, triangleColor, Vector2.one);
            vertexHelper.AddTriangle(start, start + 1, start + 2);
        }
    }
}
