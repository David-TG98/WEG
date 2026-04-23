Shader "Hidden/FMConvertFromTexture2DArray"
{
    Properties
    {
        _MainTexArray ("Texture Array", 2DArray) = "" {}
        _LayerIndex ("Layer Index", Range(0, 10)) = 0
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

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

            // Texture and layer index
            uniform UNITY_DECLARE_TEX2DARRAY(_MainTexArray);
            uniform float _LayerIndex;

            v2f vert (appdata v)
            {
                v2f o;

                //o.vertex = UnityObjectToClipPos(v.vertex); //not necessary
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
                float2 uv = i.uv;
                fixed4 col = UNITY_SAMPLE_TEX2DARRAY_LOD(_MainTexArray, float3(uv, _LayerIndex), 0);
                return col;
            }
            ENDCG
        }
    }
}