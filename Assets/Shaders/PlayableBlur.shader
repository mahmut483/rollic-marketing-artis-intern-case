// One pass of a separable gaussian blur, along _Direction (in texels). The playable's end card blurs the
// board behind it by running it a few times each way on a small copy of the frame.
Shader "Hidden/PlayableBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        ZTest Always Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float2 _Direction;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 o = _Direction * _MainTex_TexelSize.xy;
                fixed4 c = tex2D(_MainTex, i.uv) * 0.227027;
                c += (tex2D(_MainTex, i.uv + o * 1.384615) + tex2D(_MainTex, i.uv - o * 1.384615)) * 0.316216;
                c += (tex2D(_MainTex, i.uv + o * 3.230769) + tex2D(_MainTex, i.uv - o * 3.230769)) * 0.070270;
                return c;
            }
            ENDCG
        }
    }
}
