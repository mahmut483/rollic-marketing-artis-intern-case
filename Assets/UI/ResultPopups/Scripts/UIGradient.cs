using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A vertical two-colour ramp over a Graphic's mesh.
/// <para>
/// This is where a button's colour actually comes from in this project's art. It rewrites vertex colour
/// outright, so <c>Graphic.color</c> has no effect on an element that has one — which is why the theme system
/// has to drive it rather than paint around it.
/// </para>
/// <para>
/// Moved here from the art folder for one hard reason: an assembly definition cannot reference the predefined
/// <c>Assembly-CSharp</c>, so while this lived beside the sprites nothing in <c>Brew.GameKit.Ui</c> could see
/// it, and every themed button layer was being painted a colour the gradient then discarded. Re-indented on
/// the way over: the original used non-breaking spaces, which are invisible and defeat text tooling. The
/// behaviour is unchanged.
/// </para>
/// <para>
/// Left in the global namespace on purpose. Twenty-six prefab components already point at this script, and a
/// namespace is one more thing that has to agree for them to keep resolving.
/// </para>
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class UIGradient : BaseMeshEffect
{
    [Header("Colors")]
    [SerializeField] Color topColor = Color.white;
    [SerializeField] Color bottomColor = Color.white;

    [Header("Gradient")]
    [Tooltip("Where the transition finishes, measured up from the bottom. Authored per element.")]
    [Range(0f, 1f)]
    [SerializeField] float blendPoint = 0.5f;

    readonly List<UIVertex> _vertices = new List<UIVertex>();

    public Color TopColor
    {
        get => topColor;
        set
        {
            topColor = value;
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }

    public Color BottomColor
    {
        get => bottomColor;
        set
        {
            bottomColor = value;
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }

    public float BlendPoint
    {
        get => blendPoint;
        set
        {
            blendPoint = Mathf.Clamp01(value);
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }

    /// <summary>
    /// Both ends at once, and one rebuild instead of two.
    /// <para>
    /// The blend point is deliberately not a parameter: where the transition lands is authored per element —
    /// measured at 0.7 on a button's face and 0.9 or 1.0 on its base — the same way a sliced border's
    /// proportion stays with the element while its colour comes from the palette.
    /// </para>
    /// </summary>
    public void SetColors(Color top, Color bottom)
    {
        if (topColor == top && bottomColor == bottom) return;

        topColor = top;
        bottomColor = bottom;

        if (graphic != null) graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;

        _vertices.Clear();
        vh.GetUIVertexStream(_vertices);

        if (_vertices.Count == 0) return;

        var minY = float.MaxValue;
        var maxY = float.MinValue;

        // The mesh's own extent rather than the rect's: a sliced sprite's geometry is what the ramp has to
        // span, and it does not always fill the rect.
        for (var i = 0; i < _vertices.Count; i++)
        {
            var y = _vertices[i].position.y;
            minY = Mathf.Min(minY, y);
            maxY = Mathf.Max(maxY, y);
        }

        if (maxY - minY <= 0.001f) return;

        for (var i = 0; i < _vertices.Count; i++)
        {
            var vertex = _vertices[i];

            // 0 at the bottom, 1 at the top.
            var position = Mathf.InverseLerp(minY, maxY, vertex.position.y);

            float t;

            if (blendPoint <= 0.001f) t = 1f;
            else if (blendPoint >= 0.999f) t = position;
            else t = Mathf.InverseLerp(0f, blendPoint, position);

            var color = Color.Lerp(bottomColor, topColor, t);

            // The sprite's own alpha is kept: this effect is about hue, and a graphic faded out by a
            // CanvasGroup or a tween has to stay faded.
            color.a *= vertex.color.a;

            vertex.color = color;
            _vertices[i] = vertex;
        }

        vh.Clear();
        vh.AddUIVertexTriangleStream(_vertices);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        blendPoint = Mathf.Clamp01(blendPoint);

        if (graphic != null) graphic.SetVerticesDirty();
    }
#endif
}
