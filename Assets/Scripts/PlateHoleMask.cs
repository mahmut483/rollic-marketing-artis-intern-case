using UnityEngine;

internal static class PlateHoleMask
{
    private static readonly int MaskId = Shader.PropertyToID("_HoleMask");
    private static readonly int UvRectId = Shader.PropertyToID("_HoleUVRect");

    internal static Texture2D Apply(SpriteRenderer surface, Material material, Vector2[] offsets, float radius)
    {
        var sprite = surface.sprite;
        Bounds bounds = sprite.bounds;
        int width = Mathf.Clamp(Mathf.CeilToInt(bounds.size.x * 96f), 8, 512);
        int height = Mathf.Clamp(Mathf.CeilToInt(bounds.size.y * 96f), 8, 512);
        Vector2 pixelSize = new Vector2(bounds.size.x / width, bounds.size.y / height);
        var coverage = new byte[width * height];
        float feather = Mathf.Max(pixelSize.x, pixelSize.y);

        foreach (Vector2 center in offsets)
        {
            Vector2 uv = center - (Vector2)bounds.min;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((uv.x - radius - feather) / pixelSize.x));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((uv.y - radius - feather) / pixelSize.y));
            int x1 = Mathf.Min(width - 1, Mathf.CeilToInt((uv.x + radius + feather) / pixelSize.x));
            int y1 = Mathf.Min(height - 1, Mathf.CeilToInt((uv.y + radius + feather) / pixelSize.y));

            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 delta = new Vector2((x + 0.5f) * pixelSize.x - uv.x, (y + 0.5f) * pixelSize.y - uv.y);
                byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.5f + (radius - delta.magnitude) / feather));
                int pixel = y * width + x;
                if (alpha > coverage[pixel])
                    coverage[pixel] = alpha;
            }
        }

        var mask = new Texture2D(width, height, TextureFormat.R8, false, true)
        {
            name = sprite.name + " Hole Mask",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        mask.SetPixelData(coverage, 0);
        mask.Apply(false, true);

        Rect rect = sprite.rect;
        float textureWidth = sprite.texture.width;
        float textureHeight = sprite.texture.height;
        var properties = new MaterialPropertyBlock();
        surface.GetPropertyBlock(properties);
        properties.SetTexture(MaskId, mask);
        properties.SetVector(UvRectId, new Vector4(
            rect.x / textureWidth, rect.y / textureHeight,
            textureWidth / rect.width, textureHeight / rect.height));
        surface.sharedMaterial = material;
        surface.SetPropertyBlock(properties);
        return mask;
    }
}
