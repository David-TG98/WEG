Shader "Hidden/FMConvertRGBComposition"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _MainTexArray ("Texture Array", 2DArray) = "" {} // Bug Fixed: Android multiview with splash screen
        _UseTextureArray("UseTextureArray", float) = 0 // Bug Fixed: Android multiview with splash screen

        _CropFlipX("CropFlipX", float) = 0
		_CropFlipY("CropFlipY", float) = 0
        _CropScaleX ("CropScaleX", float) = 1
        _CropScaleY ("CropScaleY", float) = 1
        _CropRangeX ("CropRangeX", float) = 1
        _CropRangeY ("CropRangeY", float) = 1
        _CropOffsetX ("CropOffsetX", float) = 0
        _CropOffsetY ("CropOffsetY", float) = 0

        _EnabledWebcam ("EnabledWebcam", float) = 0
        _WebcamTex ("Webcam", 2D) = "white" {}
        _WebFlipX("WebFlipX", float) = 0
		_WebFlipY("WebFlipY", float) = 0
        _WebScaleX ("WebScaleX", float) = 1
        _WebScaleY ("WebScaleY", float) = 1
        _WebOffsetX ("WebOffsetX", float) = 0
        _WebOffsetY ("WebOffsetY", float) = 0

        _FlipX("FlipX", float) = 0
		_FlipY("FlipY", float) = 0
        _ScaleX ("ScaleX", float) = 1
        _ScaleY ("ScaleY", float) = 1
        _OffsetX ("OffsetX", float) = 0
        _OffsetY ("OffsetY", float) = 0

        _FMMediaCaptureMode("FMMediaCaptureMode", float) = 0
        _RangeX("RangeX", float) = 1
		_RangeY("RangeY", float) = 1
		_RotationAngle("Rotation(Angle)", float) = 1
        _CursorTex ("Cursor", 2D) = "white" {}
        _FrameWidth ("FrameWidth", float) = 1
        _FrameHeight ("FrameHeight", float) = 1
        _CursorWidth ("CursorWidth", float) = 1
        _CursorHeight ("CursorHeight", float) = 1
        _MonitorScaling ("MonitorScaling", float) = 1
        _CursorPointX ("CursorPointX", float) = 1
        _CursorPointY ("CursorPointY", float) = 1
        _ShowCursor("ShowCursor", float) = 0
        _FMDesktopGamma("FMDesktopGamma", float) = 2.2
    }
    SubShader
    {
        // No culling or depth
        //Cull Off ZWrite Off ZTest Always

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
                float eyeIndex : TEXCOORD1; // Bug Fixed: Android multiview with splash screen

                UNITY_VERTEX_INPUT_INSTANCE_ID //for single pass vr
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float eyeIndex : TEXCOORD1; // Bug Fixed: Android multiview with splash screen

                UNITY_VERTEX_OUTPUT_STEREO //for single pass vr
            };



            v2f vert (appdata v)
            {
                v2f o;

                UNITY_SETUP_INSTANCE_ID(v); //for single pass vr
                UNITY_INITIALIZE_OUTPUT(v2f, o); //for single pass vr
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); //for single pass vr

                //o.vertex = UnityObjectToClipPos(v.vertex); //not necessary
                o.vertex = float4(v.vertex.xy * 2.0 - 1.0, 0.0, 1.0);  // Fullscreen conversion
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y *= -1.0;// Flip the UV Vertex vertically
                #else
                #endif

                o.uv = v.uv;

                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) o.uv.y = 1.0 - o.uv.y; 
                #endif

                // Bug Fixed: Android multiview with splash screen
                // Set eye index for VR rendering (0 = left, 1 = right)
                #if defined(UNITY_SINGLE_PASS_STEREO)
                    o.eyeIndex = unity_StereoEyeIndex;
                #else
                    o.eyeIndex = 0; // Default to 0 if not in single-pass stereo
                #endif

/*
                #if UNITY_UV_STARTS_AT_TOP
                if(_ProjectionParams.x>0){ }
                #else
                if(_ProjectionParams.x<0){ o.uv.y = 1-o.uv.y; }
                #endif
*/

                return o;
            }


            uniform float _FMMediaCaptureMode;
            //sampler2D _MainTex;
            uniform UNITY_DECLARE_SCREENSPACE_TEXTURE(_MainTex); //for single pass vr
            uniform UNITY_DECLARE_TEX2DARRAY(_MainTexArray); // Bug Fixed: Android multiview with splash screen
            uniform float _UseTextureArray; // Bug Fixed: Android multiview with splash screen

            uniform sampler2D _WebcamTex;
            uniform float _EnabledWebcam;
            uniform float _WebFlipX;
			uniform float _WebFlipY;
            uniform float _WebScaleX;
            uniform float _WebScaleY;
            uniform float _WebOffsetX;
            uniform float _WebOffsetY;

//CropRange General
            uniform float _CropFlipX;
			uniform float _CropFlipY;
//            uniform float _CropScaleX;
//            uniform float _CropScaleY;

            uniform float _CropRangeX;
			uniform float _CropRangeY;
            uniform float _CropOffsetX;
            uniform float _CropOffsetY;
            float2 CropOffsetUV(float2 uv)
            {
                if (_CropFlipX > 0) uv.x = 1.0 - uv.x;
                if (_CropFlipY > 0) uv.y = 1.0 - uv.y;
                uv.x = uv.x * _CropRangeX;
				uv.y = uv.y * _CropRangeY;
				uv.x += (1.0 - _CropRangeX) * 0.5 + (_CropOffsetX);
				uv.y += (1.0 - _CropRangeY) * 0.5 + (_CropOffsetY);

				uv.x = uv.x % 1;
				uv.y = uv.y % 1;
				if (uv.x < 0) uv.x = 1.0 + uv.x;
				if (uv.y < 0) uv.y = 1.0 + uv.y;
                return uv;
            }
//CropRange General

//FMDesktop
            #define IF(a, b, c) lerp(b, c, step((float) (a), 0))
			#define PI 3.14159
            uniform float _FMDesktopFlipX;
			uniform float _FMDesktopFlipY;
            uniform float _FMDesktopScaleX;
            uniform float _FMDesktopScaleY;
            uniform float _FMDesktopOffsetX;
            uniform float _FMDesktopOffsetY;
            uniform float _FMDesktopRangeX;
			uniform float _FMDesktopRangeY;
			uniform float _RotationAngle;
            uniform sampler2D _CursorTex;

            uniform float _FrameWidth;
            uniform float _FrameHeight;
            uniform float _CursorWidth;
            uniform float _CursorHeight;
            uniform float _MonitorScaling;
            uniform float _CursorPointX;
            uniform float _CursorPointY;
            uniform float _ShowCursor;
            uniform float _FMDesktopGamma;

            float2 FMDesktopRotateUV(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                uv.y = IF(_ProjectionParams.x < 0, 1.0 - uv.y, uv.y);
                #else
                uv.y = IF(_ProjectionParams.x > 0, 1.0 - uv.y, uv.y);
				#endif


				if (_FMDesktopFlipX > 0) uv.x = 1.0 - uv.x;
				if (_FMDesktopFlipY > 0) uv.y = 1.0 - uv.y;

                //correct orientation
				uv -= 0.5;
				float angle = (_RotationAngle / 180) * PI;

				float s = sin(angle);
				float c = cos(angle);
				float2x2 rotationMatrix = float2x2(c, -s, s, c);
				rotationMatrix *= 0.5;
				rotationMatrix += 0.5;
				rotationMatrix = rotationMatrix * 2.0 - 1.0;
				uv = mul(uv, rotationMatrix);
				uv += 0.5;
                return uv;
            }
            float2 FMDesktopOffsetUV(float2 uv)
            {
                uv.x = uv.x * _FMDesktopRangeX;
				uv.y = uv.y * _FMDesktopRangeY;
				uv.x += (1.0 - _FMDesktopRangeX) * 0.5 + (_FMDesktopOffsetX);
				uv.y += (1.0 - _FMDesktopRangeY) * 0.5 + (_FMDesktopOffsetY);

				uv.x = uv.x % 1;
				uv.y = uv.y % 1;
				if (uv.x < 0) uv.x = 1.0 + uv.x;
				if (uv.y < 0) uv.y = 1.0 + uv.y;
                return uv;
            }
            fixed3 FMDesktopSampleScreen(float2 uv)
            {
                fixed4 screenColor = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_MainTex, uv);
                screenColor.rgb = pow(screenColor.rgb, _FMDesktopGamma);
                if (_ShowCursor > 0)
                {
                    float screenWidth = _FrameWidth;
                    float screenHeight = _FrameHeight;

                    float monitorScaling = _MonitorScaling;
                    float cursorWidth = _CursorWidth;
                    float cursorHeight = _CursorHeight;

                    float cursorPointX = _CursorPointX;
                    float cursorPointY = _CursorPointY;

                    float2 uvCursor = uv;
                    uvCursor.x *= monitorScaling * screenWidth / cursorWidth;
                    uvCursor.y *= monitorScaling * screenHeight / cursorHeight;

                    float2 pointUV = float2(cursorPointX / screenWidth, cursorPointY / screenHeight);
                    float2 cursorScreenRatio = float2(cursorWidth / screenWidth, cursorHeight / screenHeight);

                    float boundleft = pointUV.x;
                    float boundright = pointUV.x + (cursorScreenRatio.x / monitorScaling);

                    float boundbottom = pointUV.y;
                    float boundtop = pointUV.y + (cursorScreenRatio.y / monitorScaling);

                    if (uv.x > boundleft && uv.x < boundright && uv.y > boundbottom && uv.y < boundtop)
                    {
                        float uvCursorOffX = (cursorPointX / cursorWidth) * monitorScaling;
                        float uvCursorOffY = (cursorPointY / cursorHeight) * monitorScaling;

                        uvCursor.x -= uvCursorOffX;
                        uvCursor.y -= uvCursorOffY;

                        fixed4 cursorColor = tex2D(_CursorTex, uvCursor);
                        if(cursorColor.a > 0) screenColor.rgb = cursorColor.rgb;
                    }
                }
                return screenColor;
            }
//FMDesktop


            fixed3 FMWebcamSample (fixed4 col, float2 uv)
            {
                float2 mrUV= uv;
                if(_WebFlipX > 0) mrUV.x = 1.0 - mrUV.x;
                if(_WebFlipY > 0) mrUV.y = 1.0 - mrUV.y;

                if(_WebScaleX > 1.0)
                {
                    mrUV.x += (_WebScaleX - 1.0) * 0.5;
                }
                else
                {
                    mrUV.x -= (1.0 - _WebScaleX) * 0.5;
                }
                if(_WebScaleY > 1.0)
                {
                    mrUV.y += (_WebScaleY - 1.0) * 0.5;
                }
                else
                {
                    mrUV.y -= (1.0 - _WebScaleY) * 0.5;
                }

                mrUV.x /= _WebScaleX;
                mrUV.y /= _WebScaleY;
                mrUV.x += _WebOffsetX;
                mrUV.y += _WebOffsetY;

                fixed4 webcam = tex2D(_WebcamTex, mrUV);
                return lerp(webcam.rgb, col.rgb, col.a);
            }

            fixed3 SampleTexture (float2 uv, float eyeIndex)
            {
                fixed4 col = fixed4(0,0,0,1);
                if (_FMMediaCaptureMode == 3)
                {
                    uv = FMDesktopRotateUV(uv);
                    uv = FMDesktopOffsetUV(uv);
                    col = fixed4(FMDesktopSampleScreen(uv).rgb, 1);
                }
                else
                {
                    float2 croppedUV = CropOffsetUV(uv);

                    if (_UseTextureArray == 0)
                    {
                        col = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_MainTex, croppedUV);
                    }
                    else
                    {
                        //col = UNITY_SAMPLE_TEX2DARRAY(_MainTexArray, float3(croppedUV, eyeIndex));
                        col = UNITY_SAMPLE_TEX2DARRAY_LOD(_MainTexArray, float3(croppedUV, eyeIndex), 0);
                    }
                
                    if (_EnabledWebcam > 0) col.rgb = FMWebcamSample(col, uv);
                }
                return col;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); //for single pass vr
                return fixed4(SampleTexture(i.uv, i.eyeIndex), 1);
            }
            ENDCG
        }
    }
}
