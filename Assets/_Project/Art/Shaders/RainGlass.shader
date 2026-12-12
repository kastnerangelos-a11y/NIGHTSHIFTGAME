// Rain on a window pane: drops that gather, run down in wavering tracks and leave a trail of small beads, over a mist of
// fine droplets. A thin film in front of the real glass, visible from both sides. All procedural (no textures); the
// pattern is laid out in metres from the world position, so one material fits every pane. How wet the glass is follows
// the weather through the global _NSRain (set by RainFollower); _MinRain is for places with their own fixed rain.
Shader "NightShift/RainGlass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.78, 0.86, 0.95, 1)
        _Strength ("Strength", Range(0, 1)) = 0.5
        _Density ("Cells per metre", Float) = 2.6
        _MinRain ("Rain when the weather says nothing", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            float _Strength, _Density, _MinRain;
            float _NSRain;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_tan v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 right = normalize(UnityObjectToWorldDir(v.tangent.xyz));   // along the pane (survives static batching)
                o.uv = float2(dot(w, right), w.y);          // metres along the pane, metres up
                return o;
            }

            float N21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // one layer of running drops; cells are twice as tall as wide, each holds one drop that speeds up and stalls
            float Layer(float2 uv, float t)
            {
                float2 aspect = float2(2, 1);
                float2 st = uv * aspect;
                st.y += t * 0.22;                           // everything creeps downwards
                float2 id = floor(st);
                float2 gv = frac(st) - 0.5;
                float n = N21(id);
                t += n * 6.2831;
                float w = uv.y * 10;
                float x = (n - 0.5) * 0.8;
                x += (0.4 - abs(x)) * sin(3 * w) * pow(sin(w), 6) * 0.45;      // the track wavers
                float y = -sin(t + sin(t + sin(t) * 0.5)) * 0.45;              // runs, stalls, runs
                y -= (gv.x - x) * (gv.x - x);
                float2 dp = (gv - float2(x, y)) / aspect;
                float drop = smoothstep(0.05, 0.03, length(dp));
                float2 tp = (gv - float2(x, t * 0.22)) / aspect;
                tp.y = (frac(tp.y * 8) - 0.5) / 8;
                float above = smoothstep(-0.05, 0.05, dp.y) * smoothstep(0.5, y, gv.y);
                float beads = smoothstep(0.03, 0.01, length(tp)) * above;
                float track = above * smoothstep(0.035, 0.0, abs(dp.x)) * 0.3; // the wet line the drop leaves
                return drop + beads * 0.8 + track;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float rain = max(_NSRain, _MinRain);
                float2 uv = i.uv * _Density;
                float t = _Time.y * (0.7 + 0.3 * saturate(rain));
                float m = Layer(uv, t) + Layer(uv * 1.37 + 7.54, t * 1.25) * 0.7;
                // mist of small still droplets
                float2 g = uv * 9.0;
                float2 gi = floor(g);
                float2 jitter = (float2(N21(gi), N21(gi + 3.1)) - 0.5) * 0.6;
                float tiny = smoothstep(0.22, 0.08, length(frac(g) - 0.5 - jitter)) * step(0.7, N21(gi + 9.7));
                float a = saturate(m + tiny * 0.3) * _Strength * saturate(rain);
                return fixed4(_Tint.rgb, a * _Tint.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
