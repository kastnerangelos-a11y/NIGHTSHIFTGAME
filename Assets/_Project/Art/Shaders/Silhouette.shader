// Flat unlit colour that ignores fog: distant mountains and far-shore lights stay visible
// as dark shapes against the night sky while the near village fades into fog.
Shader "NightShift/Silhouette"
{
    Properties
    {
        _Color ("Color", Color) = (0.03, 0.035, 0.045, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Fog { Mode Off }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
            fixed4 frag (v2f i) : SV_Target { return _Color; }
            ENDCG
        }
    }
}
