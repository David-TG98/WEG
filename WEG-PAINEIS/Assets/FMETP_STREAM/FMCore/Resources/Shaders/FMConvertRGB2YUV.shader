Shader "Hidden/FMConvertRGB2YUV"
{
    Properties
    {
        _MainTex ("Base (RGB24) Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "FMMediaYUV.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            uniform sampler2D _MainTex;

            v2f vert (appdata v)
            {
                v2f o;

                o.vertex = float4(v.vertex.xy * 2.0 - 1.0, 0.0, 1.0);  // Fullscreen conversion
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y *= -1.0;// Flip the UV Vertex vertically
                #else
                #endif

                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return EncodeYUV(i.uv, _TextureWidth, _TextureHeight, _MainTex, _YUVLayout);
            }
            ENDCG
        }
    }
}
