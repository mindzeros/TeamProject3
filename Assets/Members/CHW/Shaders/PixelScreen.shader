// 화면을 같은 크기의 도트로 나누고, 색을 팔레트에서 가장 가까운 색으로 바꾼다.
Shader "CellGame/PixelScreen"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_Lut);
            float _Dot, _Dither;

            float Bayer(uint2 p)
            {
                const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
                return (m[(p.x & 3) + (p.y & 3) * 4] + 0.5) / 16.0 - 0.5;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 size = _BlitTexture_TexelSize.zw;
                float2 cell = floor(i.texcoord * size / _Dot);
                float2 px = min(cell * _Dot + floor(_Dot * 0.5), size - 1);
                float3 c = max(0, LOAD_TEXTURE2D_X_LOD(_BlitTexture, uint2(px), 0).rgb);

                // 너무 밝은 빛은 색을 유지하다가 흰색 쪽으로 넘어간다
                float m = max(c.r, max(c.g, c.b));
                if (m > 1) c = lerp(c / m, 1, saturate((m - 1) * 0.3));

                float3 g = saturate(LinearToSRGB(c) + Bayer(uint2(cell)) * _Dither);
                uint3 k = uint3(round(g * 31));
                return half4(LOAD_TEXTURE2D_LOD(_Lut, uint2(k.r + k.b * 32, k.g), 0).rgb, 1);
            }
            ENDHLSL
        }
    }
}
