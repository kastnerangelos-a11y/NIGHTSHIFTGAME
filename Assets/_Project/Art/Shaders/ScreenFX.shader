// Full-screen film look for the built-in pipeline (OnRenderImage): exposure/brightness, cold night grade,
// lifted blacks, vignette, animated film grain, and chromatic aberration + desaturation that grow with fear.
Shader "NightShift/ScreenFX"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Brightness;   // 1 = neutral
            float _Grain;        // 0..1
            float _Vignette;     // 0..1
            float _Fear;         // 0..1
            float _Aberration;   // extra aberration (scares)
            float _Time01;
            float4 _Tint;        // multiplied in the shadows

            float hash(float2 p) { p = frac(p * float2(443.897, 441.423)); p += dot(p, p.yx + 19.19); return frac((p.x + p.y) * p.x); }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 d = uv - 0.5;
                float r2 = dot(d, d);

                // chromatic aberration toward the edges, stronger with fear
                float ab = (0.0015 + _Fear * 0.006 + _Aberration) * r2 * 4.0;
                float3 col;
                col.r = tex2D(_MainTex, uv - d * ab).r;
                col.g = tex2D(_MainTex, uv).g;
                col.b = tex2D(_MainTex, uv + d * ab).b;

                // exposure (tonemapping is done by the ACES grade in the post stack before this pass)
                col *= _Brightness;

                // grade: cold, slightly green shadows, warm highlights kept; lifted blacks
                float luma = dot(col, float3(0.299, 0.587, 0.114));
                float shadow = saturate(1.0 - luma * 2.5);
                col = lerp(col, col * _Tint.rgb, shadow * 0.6);
                col = lerp(col, luma.xxx, 0.12 + _Fear * 0.35);       // desaturate, more when afraid
                col = col * 0.97 + 0.012;

                // vignette
                float v = smoothstep(0.85, 0.2, r2 * (1.6 + _Vignette * 1.4));
                col *= lerp(1.0, v, 0.55 + _Fear * 0.3);

                // grain: luminance-weighted, animated
                float n = hash(uv * _MainTex_TexelSize.zw + _Time01 * 1000.0) - 0.5;
                col += n * _Grain * (0.07 + 0.08 * (1.0 - luma));

                return fixed4(max(col, 0.0), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
