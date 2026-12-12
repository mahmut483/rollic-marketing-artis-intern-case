Shader "ScrewJam/Plate Cutout"
{
    Properties
    {
        [PerRendererData] _MainTex ("Plate Sprite", 2D) = "white" {}
        [PerRendererData] _HoleMask ("Hole Mask", 2D) = "black" {}
        [PerRendererData] _HoleUVRect ("Hole UV Origin and Scale", Vector) = (0,0,1,1)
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
            #pragma fragment PlateFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile_local _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            sampler2D _HoleMask;
            float4 _HoleUVRect;

            fixed4 PlateFragment(v2f input) : SV_Target
            {
                fixed4 color = SampleSpriteTexture(input.texcoord) * input.color;
                float2 maskUV = (input.texcoord - _HoleUVRect.xy) * _HoleUVRect.zw;
                color.a *= 1.0 - tex2D(_HoleMask, maskUV).r;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
