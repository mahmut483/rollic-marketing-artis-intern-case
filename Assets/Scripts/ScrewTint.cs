using UnityEngine;

/// <summary>Recolors screw sprites through the ScrewJam/Screw Tint shader (Resources/ScrewTint).</summary>
internal static class ScrewTint
{
    /// <summary>The turquoise the screw art is drawn in; tinting to it leaves the art unchanged.</summary>
    internal static readonly Color OriginalColor = new Color32(84, 236, 212, 255);

    private static readonly int ColorId = Shader.PropertyToID("_ScrewColor");
    private static readonly int OriginalId = Shader.PropertyToID("_OriginalColor");
    private static Material material;
    private static MaterialPropertyBlock properties;

    internal static void Apply(SpriteRenderer renderer, Color color)
    {
        if (material == null)
            material = Resources.Load<Material>("ScrewTint");
        if (material == null)
            return;

        properties ??= new MaterialPropertyBlock();
        renderer.sharedMaterial = material;
        renderer.GetPropertyBlock(properties);
        properties.SetColor(ColorId, color);
        properties.SetColor(OriginalId, OriginalColor);
        renderer.SetPropertyBlock(properties);
    }
}
