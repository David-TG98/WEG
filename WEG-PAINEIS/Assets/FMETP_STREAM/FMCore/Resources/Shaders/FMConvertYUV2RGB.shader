
Shader "Hidden/FMConvertYUV2RGB"
{
    Properties
    {
        _MainTex ("Base (YUV_R8) Texture", 2D) = "white" {}
        _VerticalFlip("VerticalFlip", float) = 0

        _Mono ("Mono", float) = 0
        _DeNoise ("DeNoise", float) = 0
        _Sharpen ("Sharpen", float) = 0
        _Dither("Dither", float) = 0
        _DitherTimeScale("DitherTimeScale", float) = 1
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

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            uniform sampler2D _MainTex;
            uniform float _VerticalFlip;

            uniform float _Mono;
            uniform float _DeNoise;
            uniform float _Sharpen;
            uniform float _Dither;
            uniform float _DitherTimeScale;

            v2f vert (appdata v)
            {
                v2f o;
                //o.vertex = UnityObjectToClipPos(v.vertex);

                o.vertex = float4(v.vertex.xy * 2.0 - 1.0, 0.0, 1.0);  // Fullscreen conversion
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y *= -1.0;// Flip the UV Vertex vertically
                #else
                #endif

                o.uv = v.uv;

                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) o.uv.y = 1.0 - o.uv.y; 
                #endif

/*
                #if UNITY_UV_STARTS_AT_TOP
                if(_ProjectionParams.x>0){ }
                #else
                if(_ProjectionParams.x<0){ o.uv.y = 1-o.uv.y; }
                #endif

                if(o.uv.x<0){
                    o.uv.x = 1-o.uv.x;
                }
                if(o.uv.y<0){
                    o.uv.y = 1-o.uv.y;
                }
*/

                return o;
            }


            float3 SampleRGB(float2 uv)
            {
                if (_YUVLayout == 0)
                {
                    //should be raw RGB?
                    if (_VerticalFlip > 0) uv.y = 1.0 - uv.y;
                    return tex2D(_MainTex, uv);
                }
                float3 _yuv = DecodeYUV(uv, _TextureWidth, _TextureHeight, _MainTex, _YUVLayout);
                return YUVtoRGB(_yuv.r, _yuv.g, _yuv.b);
            }

            #define INV_SQRT_OF_2PI 0.39894228040143267793994605993439  // 1.0/SQRT_OF_2PI
            #define INV_PI 0.31830988618379067153776752674503
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float2 EdgeUV(float2 uv, half OffX, half OffY) { return uv + float2(_MainTex_TexelSize.x * OffX, _MainTex_TexelSize.y * OffY); }
            float ApplySharpness(float c, float2 uv)
            {
                float sum_col = c;
                sum_col += SampleRGB(EdgeUV(uv, -1,0)).rgb;
                sum_col += SampleRGB(EdgeUV(uv, 1,0)).rgb;
                sum_col += SampleRGB(EdgeUV(uv, 0,-1)).rgb;
                sum_col += SampleRGB(EdgeUV(uv, 0,1)).rgb;
                return saturate((c * 2) - (sum_col/5));
            }

            // Modified Hash21 with time-based variation
            float Hash21(float2 p, float timeMod)
            {
                p = frac(p * float2(123.34, 456.21) + timeMod); // Add time-modulated offset
                p += dot(p, p + 34.45); 
                return frac(p.x * p.y);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float3 rgb = SampleRGB(uv);
                float4 col = float4(rgb, 1);

                if (_DeNoise > 0)
                {
                    float sigma = 5;
                    float kSigma = 2;
                    //float threshold = 0.1;
                    float threshold = _DeNoise;

                    //------------------------
                    float radius = round(kSigma*sigma);
                    float radQ = radius * radius;
    
                    float invSigmaQx2 = 0.5 / (sigma * sigma);// 1.0 / (sigma^2 * 2.0)
                    float invSigmaQx2PI = INV_PI * invSigmaQx2;// 1.0 / (sqrt(PI) * sigma)
    
                    float invThresholdSqx2 = .5 / (threshold * threshold);// 1.0 / (sigma^2 * 2.0)
                    float invThresholdSqrt2PI = INV_SQRT_OF_2PI / threshold;// 1.0 / (sqrt(2*PI) * sigma)

                    float3 centerPixel = col.rgb;
    
                    float zBuff = 0.0;
                    float3 aBuff = float3(0, 0, 0);
                    float2 size = float2(_MainTex_TexelSize.z, _MainTex_TexelSize.w);

                    for(float x = -radius; x <= radius; x++)
                    {
                        float pt = sqrt(radQ - (x * x));  // pt = yRadius: have circular trend
                        for(float y=-pt; y <= pt; y++)
                        {
                            float2 d = float2(x,y);
                            float blurFactor = exp( -dot(d , d) * invSigmaQx2 ) * invSigmaQx2PI; 
                            float3 walkPixel =  SampleRGB(uv + (d/size));

                            float3 dC = walkPixel - centerPixel;
                            float deltaFactor = exp( -dot(dC, dC) * invThresholdSqx2) * invThresholdSqrt2PI * blurFactor;
                                 
                            zBuff += deltaFactor;
                            aBuff += deltaFactor * walkPixel;
                        }
                    }
                    col.rgb = (aBuff / zBuff).rgb;
                }
                if (_Sharpen > 0) col.rgb = lerp(col.rgb, ApplySharpness(col.rgb, uv), _Sharpen);

                // Dithering
                float2 ditchUV = i.uv + float2(1,1); //try offset far from zero value, as the hash result behaves weird
                float ditherStrength = _Dither;
                if (_UseLimitedRangeYUV) ditherStrength *= 220.0 / 255.0;
                //float ditherValue = Hash21(float2(ditchUV.x * _TextureWidth, ditchUV.y * _TextureHeight), _Time.y * 0.1);
                //float ditherValue = Hash21(ditchUV, _Time.y * _DitherTimeScale);
                float ditherValue = Hash21(ditchUV, _Time.y * (0.001) * _DitherTimeScale);
                col.rgb += ditherStrength * (ditherValue - 0.5);
                col.rgb = saturate(col.rgb);

                #ifdef UNITY_COLORSPACE_GAMMA
                #else
                col.rgb = pow(col.rgb, 2.2);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
