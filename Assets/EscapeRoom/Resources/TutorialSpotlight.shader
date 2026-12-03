// Tutorial overlay: shows a blurred, darkened copy of the room everywhere except a clear, soft-edged
// circle (the spot where the players should put a token). Used on a full-screen RawImage.
Shader "EscapeRoom/TutorialSpotlight"
{
    Properties
    {
        _MainTex ("Blurred room (low-res)", 2D) = "black" {}
        _Hole ("Hole: centre xy (screen 0..1), radius, softness (fraction of screen height)", Vector) = (0.5, 0.5, 0.1, 0.03)
        _Aspect ("Screen aspect", Float) = 1.7778
        _Dim ("Brightness outside the hole", Float) = 0.55
        _Opacity ("Overall opacity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Hole;
            float _Aspect, _Dim, _Opacity;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Small blur on top of the low-res copy (which is already soft from the downscaling).
                float2 t = _MainTex_TexelSize.xy * 1.5;
                fixed3 c = tex2D(_MainTex, i.uv).rgb * 0.25;
                c += tex2D(_MainTex, i.uv + float2( t.x, 0)).rgb * 0.125;
                c += tex2D(_MainTex, i.uv + float2(-t.x, 0)).rgb * 0.125;
                c += tex2D(_MainTex, i.uv + float2(0,  t.y)).rgb * 0.125;
                c += tex2D(_MainTex, i.uv + float2(0, -t.y)).rgb * 0.125;
                c += tex2D(_MainTex, i.uv + t).rgb * 0.0625;
                c += tex2D(_MainTex, i.uv - t).rgb * 0.0625;
                c += tex2D(_MainTex, i.uv + float2(t.x, -t.y)).rgb * 0.0625;
                c += tex2D(_MainTex, i.uv + float2(-t.x, t.y)).rgb * 0.0625;

                float2 d = (i.uv - _Hole.xy) * float2(_Aspect, 1);
                float a = smoothstep(_Hole.z, _Hole.z + max(_Hole.w, 0.001), length(d));
                return fixed4(c * _Dim, a * _Opacity * i.color.a);
            }
            ENDCG
        }
    }
}
