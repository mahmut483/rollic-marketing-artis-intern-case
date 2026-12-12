Shader "ScrewJam/Pride Board"
{
    Properties
    {
        [PerRendererData] _MainTex ("Wood Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment PrideFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile_local _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 PrideFragment(v2f input) : SV_Target
            {
                fixed4 wood = SampleSpriteTexture(input.texcoord);
                float y = saturate((0.939 - input.texcoord.y) / 0.902);
                float3 pigment = float3(0.92, 0.32, 0.40);
                pigment = lerp(pigment, float3(0.97, 0.58, 0.28), smoothstep(0.164, 0.170, y));
                pigment = lerp(pigment, float3(1.00, 0.81, 0.33), smoothstep(0.330, 0.336, y));
                pigment = lerp(pigment, float3(0.30, 0.75, 0.49), smoothstep(0.497, 0.503, y));
                pigment = lerp(pigment, float3(0.35, 0.49, 0.89), smoothstep(0.664, 0.670, y));
                pigment = lerp(pigment, float3(0.66, 0.38, 0.79), smoothstep(0.830, 0.836, y));
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment = GammaToLinearSpace(pigment);
                #endif
                float grain = saturate(0.56 + 0.64 * wood.r);
                fixed4 result = fixed4(pigment * grain, wood.a) * input.color;
                result.rgb *= result.a;
                return result;
            }
            ENDCG
        }
    }
}
