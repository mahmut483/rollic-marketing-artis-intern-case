// Sprite shader that moves the screw art's turquoise to _ScrewColor, keeping each pixel's light and shade:
// hue is rotated by the difference, saturation and value are scaled by the ratio. At the original turquoise
// (84, 236, 212) the art is unchanged.
Shader "ScrewJam/Screw Tint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _ScrewColor ("Screw Color", Color) = (0.329, 0.925, 0.831, 1)
        [PerRendererData] _OriginalColor ("Original Color", Color) = (0.329, 0.925, 0.831, 1)
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment TintFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile_local _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 _ScrewColor;
            fixed4 _OriginalColor; // set with _ScrewColor, so both go through the same color-space conversion

            float3 RgbToHsv(float3 c)
            {
                float4 k = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, k.wz), float4(c.gb, k.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-5)), d / (q.x + 1e-5), q.x);
            }

            float3 HsvToRgb(float3 c)
            {
                float3 p = abs(frac(c.xxx + float3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
                return c.z * lerp(float3(1, 1, 1), saturate(p - 1.0), c.y);
            }

            fixed4 TintFragment(v2f input) : SV_Target
            {
                fixed4 texel = SampleSpriteTexture(input.texcoord);
                float3 hsv = RgbToHsv(texel.rgb);
                float3 target = RgbToHsv(_ScrewColor.rgb);
                float3 original = RgbToHsv(_OriginalColor.rgb);
                hsv.x = frac(hsv.x + target.x - original.x);
                hsv.y = saturate(hsv.y * target.y / original.y);
                hsv.z = saturate(hsv.z * target.z / original.z);
                fixed4 color = fixed4(HsvToRgb(hsv), texel.a) * input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
