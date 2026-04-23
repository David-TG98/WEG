//// Upgrade NOTE: excluded shader from DX11, OpenGL ES 2.0 because it uses unsized arrays
//#pragma exclude_renderers d3d11 gles

//======================================= Settings & Variables =======================================
uniform float _TextureWidth;
uniform float _TextureHeight;
uniform float _YUVLayout;

uniform float _UseLimitedRangeYUV = 0;
uniform float _ChromaSubsampling = 0;

//======================================= Settings & Variables =======================================

//======================================= RGB / YUV Conversion =======================================
fixed3 RGBtoYUVFullRange(fixed3 rgb)
{
    // Rec.601 coefficients for full-range YUV
    float y = 0.299 * rgb.r + 0.587 * rgb.g + 0.114 * rgb.b;
    float u = -0.168736 * rgb.r - 0.331264 * rgb.g + 0.5 * rgb.b;
    float v = 0.5 * rgb.r - 0.418688 * rgb.g - 0.081312 * rgb.b;

    // Scale Y to [0, 1] and shift U/V to [0, 1]
    y = saturate(y); // Ensure Y is in range
    u = saturate(u + 0.5); // Shift U to [0, 1]
    v = saturate(v + 0.5); // Shift V to [0, 1]

    return fixed3(y, u, v);
}
fixed3 RGBtoYUVLimitedRange(fixed3 rgb)
{
    // Rec.601 coefficients for limited-range YUV
    float y = 0.299 * rgb.r + 0.587 * rgb.g + 0.114 * rgb.b;
    float u = -0.168736 * rgb.r - 0.331264 * rgb.g + 0.5 * rgb.b;
    float v = 0.5 * rgb.r - 0.418688 * rgb.g - 0.081312 * rgb.b;

    // Scale Y, U, and V to limited range
    y = saturate(y * (219.0 / 255.0) + (16.0 / 255.0)); // Y in [16/255, 235/255]
    u = saturate(u * ((240.0 - 16.0) / 255.0) + 0.5);// U in [16/255, 240/255]
    v = saturate(v * ((240.0 - 16.0) / 255.0) + 0.5);// V in [16/255, 240/255]

    return fixed3(y, u, v);
}

fixed3 RGBtoYUV(fixed3 rgb)
{
# ifdef UNITY_COLORSPACE_GAMMA
#else
    rgb = pow(rgb, 1.0 / 2.2);
#endif

    if (_UseLimitedRangeYUV > 0) return RGBtoYUVLimitedRange(rgb);
    return RGBtoYUVFullRange(rgb);
}

float3 YUVtoRGBFullRange(float y, float u, float v)
{
    // Adjust U and V for full-range chroma
    u = u - 0.5; // Center chroma components around 0
    v = v - 0.5;

    // Perform YUV to RGB conversion
    float3 rgb = fixed3(0, 0, 0);
    rgb.r = y + 1.402 * v;
    rgb.g = y - 0.344136 * u - 0.714136 * v;
    rgb.b = y + 1.772 * u;
    rgb = saturate(rgb);

    return rgb;
}

float3 YUVtoRGBLimitedRange(float y, float u, float v)
{
    // Map [0, 1] to limited Y range [16/255, 235/255]
    y = (y * (235.0 - 16.0) / 255.0) + (16.0 / 255.0);

    // Map [0, 1] to limited U and V range [16/255, 240/255]
    u = (u * (240.0 - 16.0) / 255.0) + (16.0 / 255.0);
    v = (v * (240.0 - 16.0) / 255.0) + (16.0 / 255.0);

    u = u - 0.5; // Center chroma components around 0
    v = v - 0.5;

    // Perform YUV to RGB conversion
    float3 rgb = float3(0, 0, 0);
    rgb.r = y + 1.402 * (v);
    rgb.g = y - 0.344136 * (u) - 0.714136 * (v);
    rgb.b = y + 1.772 * (u);

    return rgb;
}



fixed3 YUVtoRGB(float y, float u, float v)
{
    fixed3 rgb = fixed3(0, 0, 0);

    //color range bug, it should be limited range but the result is not correct
    //the theory not work yet... let's fallback to full range again, for now...
    if (_UseLimitedRangeYUV > 0)
    {
        rgb = YUVtoRGBLimitedRange(y, u, v);
    }
    else
    {
        rgb = YUVtoRGBFullRange(y,u,v);
    }

    /*
    // we can apply gamma at the end~
                    #ifdef UNITY_COLORSPACE_GAMMA
                    #else
                    rgb = pow(rgb, 2.2);
                    #endif
    // we can apply gamma at the end~
    */

    return rgb;
}
//======================================= RGB / YUV Conversion =======================================

//======================================= Decode YUV =======================================

float ReadByteYUV(uint byteIndex, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint pixelIndex = uint(byteIndex / 3);
    uint channel = uint(byteIndex % 3);

    uint px = uint(pixelIndex % texWidth);
    uint py = uint(pixelIndex / texWidth);


    float2 pixelCenterOffset = float2(0.5/(float)texWidth, 0.5/(float)texHeight);
    float2 texUV = float2((float)px / (float)texWidth, (float)py / (float)texHeight);
    texUV += pixelCenterOffset;

    float3 pixel = tex2D(bufferTex, texUV).rgb;

    if (channel == 0) return pixel.r;
    if (channel == 1) return pixel.g;
    return pixel.b;
}

/*
float ReadByteYUV(uint byteIndex, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint pixelIndex = uint(byteIndex / 3);
    uint channel = uint(byteIndex % 3);

    uint px = uint(pixelIndex % texWidth);
    uint py = uint(pixelIndex / texWidth);


    float2 pixelCenterOffset = float2(0.5/(float)texWidth, 0.5/(float)texHeight);
    float2 texUV = float2((float)px / (float)texWidth, (float)py / (float)texHeight);
    texUV += pixelCenterOffset;

    float3 pixel = tex2D(bufferTex, texUV).rgb;
    if (channel == 0) return pixel.r;
    if (channel == 1) return pixel.g;
    return pixel.b;
}
*/

float3 DecodeYUV444(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint totalPixels = uint(texWidth * texHeight);

    uint x = uint(uv.x * texWidth);
    uint y = uint(uv.y * texHeight);
    uint pixelIndex = uint(y * texWidth + x);

    uint yIndex = uint(pixelIndex);
    uint uIndex = uint(totalPixels + pixelIndex);
    uint vIndex = uint(2 * totalPixels + pixelIndex);
    float Y = ReadByteYUV(yIndex, texWidth, texHeight, bufferTex);
    float U = ReadByteYUV(uIndex, texWidth, texHeight, bufferTex);
    float V = ReadByteYUV(vIndex, texWidth, texHeight, bufferTex);

    return float3(Y, U, V);
}

/*
float3 DecodeYUV420(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint x = uint(uv.x * texWidth);
    uint y = uint(uv.y * texHeight);
    uint pixelIndex = uint(y * texWidth + x);

    uint totalY = uint(texWidth * texHeight);
    uint totalUV = uint((texWidth / 2) * (texHeight / 2));

    uint uvX = uint(x / 2);
    uint uvY = uint(y / 2);
    uint uvIndex = uint(uvY * (texWidth / 2) + uvX);
    float Y = ReadByteYUV(pixelIndex, texWidth, texHeight, bufferTex);
    float U = ReadByteYUV(uint(totalY + uvIndex), texWidth, texHeight, bufferTex);
    float V = ReadByteYUV(uint(totalY + totalUV + uvIndex), texWidth, texHeight, bufferTex);
    return float3(Y, U, V);
}
*/
float3 DecodeYUV420(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex, uint bitDepth = 8)
{
    uint byteCount = bitDepth / 8;

    uint x = uint(uv.x * texWidth);
    uint y = uint(uv.y * texHeight);
    uint pixelIndex = uint(y * texWidth + x) * byteCount;

    uint totalY = uint(texWidth * texHeight) * byteCount;
    uint totalUV = uint((texWidth / 2) * (texHeight / 2)) * byteCount;

    uint uvX = uint(x / 2);
    uint uvY = uint(y / 2);
    uint uvIndex = uint(uvY * (texWidth / 2) + uvX) * byteCount;
    float Y = ReadByteYUV(pixelIndex, texWidth, texHeight, bufferTex);
    float U = ReadByteYUV(uint(totalY + uvIndex), texWidth, texHeight, bufferTex);
    float V = ReadByteYUV(uint(totalY + totalUV + uvIndex), texWidth, texHeight, bufferTex);
    return float3(Y, U, V);
}

float3 DecodeNV12(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint x = uint(uv.x * texWidth);
    uint y = uint(uv.y * texHeight);
    uint pixelIndex = y * texWidth + x;

    uint totalY = texWidth * texHeight;

    uint uvX = uint(x / 2);
    uint uvY = uint(y / 2);
    uint uvPairIndex = uvY * (texWidth / 2) + uvX;
    uint uvByteOffset = totalY + uvPairIndex * 2;
    float Y = ReadByteYUV(pixelIndex, texWidth, texHeight, bufferTex);
    float U = ReadByteYUV(uint(uvByteOffset + 0), texWidth, texHeight, bufferTex);
    float V = ReadByteYUV(uint(uvByteOffset + 1), texWidth, texHeight, bufferTex);
    return float3(Y, U, V);
}

float3 DecodeGRAY(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint x = uint(uv.x * texWidth);
    uint y = uint(uv.y * texHeight);
    uint pixelIndex = y * texWidth + x;
    float Y = ReadByteYUV(pixelIndex, texWidth, texHeight, bufferTex);
    return float3(Y, 0.5, 0.5);
}

float3 DecodeYUV(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex, int yuvLayout)
{
    if (_ChromaSubsampling == 0) return DecodeYUV444(uv, texWidth, texHeight, bufferTex);
    if (_ChromaSubsampling == 3) return DecodeGRAY(uv, texWidth, texHeight, bufferTex);
    if (_ChromaSubsampling == 2)
    {
        if (yuvLayout == 1) return DecodeYUV420(uv, texWidth, texHeight, bufferTex, 8);
        if (yuvLayout == 2) return DecodeNV12(uv, texWidth, texHeight, bufferTex);
    }
    if (_ChromaSubsampling == 12)
    {
        if (yuvLayout == 1) return DecodeYUV420(uv, texWidth, texHeight, bufferTex, 16);
    }
    return float3(0,0,0);
}
//======================================= Decode YUV =======================================

//======================================= Encode YUV =======================================
float4 EncodeYUVBlock(uint baseIndex, uint texWidth, uint texHeight, int index1, int index2, int index3, int index4, sampler2D bufferTex, int chromaLevel)
{
    float2 invRes = 1.0 / float2(texWidth, texHeight);

    // Convert baseIndex to texel coord
    uint x = uint(baseIndex % texWidth);
    uint y = uint(texHeight - (baseIndex / texWidth)); //Sampling Unity3D's bottom-left UV space (texHeight - y)

    float2 pixelCenterOffset = float2(0.5/(float)texWidth, 0.5/(float)texHeight);
    if (chromaLevel == 2)
    {
        // Average a 2x2 block of samples for each channel component
        float3 accum0 = float3(0, 0, 0);
        float3 accum1 = float3(0, 0, 0);
        float3 accum2 = float3(0, 0, 0);
        float3 accum3 = float3(0, 0, 0);


        for (int dy = 0; dy < 2; ++dy)
        {
            for (int dx = 0; dx < 2; ++dx)
            {
                float2 uv = float2((x + dx) % texWidth, (y + dy) % texHeight) * invRes;

                uv += pixelCenterOffset;
// #if UNITY_UV_STARTS_AT_TOP
                uv.y = 1.0 - uv.y;
// #endif
                float3 yuv = RGBtoYUV(tex2D(bufferTex, uv).rgb);

                accum0[index1] += yuv[index1];
                accum1[index2] += yuv[index2];
                accum2[index3] += yuv[index3];
                accum3[index4] += yuv[index4];
            }
        }
        return float4(accum0[index1], accum1[index2], accum2[index3], accum3[index4]) * 0.25;
    }
    else
    {
        // Single pixel mode (existing behavior)
        float2 uv0 = float2(x, y) * invRes;
        float2 uv1 = float2(uint(baseIndex + 1) % texWidth, uint(texHeight - (baseIndex + 1) / texWidth)) * invRes; //Sampling Unity3D's bottom-left UV space (texHeight - y)
        float2 uv2 = float2(uint(baseIndex + 2) % texWidth, uint(texHeight - (baseIndex + 2) / texWidth)) * invRes; //Sampling Unity3D's bottom-left UV space (texHeight - y)
        float2 uv3 = float2(uint(baseIndex + 3) % texWidth, uint(texHeight - (baseIndex + 3) / texWidth)) * invRes; //Sampling Unity3D's bottom-left UV space (texHeight - y)

        uv0 += pixelCenterOffset;
        uv1 += pixelCenterOffset;
        uv2 += pixelCenterOffset;
        uv3 += pixelCenterOffset;

// #if UNITY_UV_STARTS_AT_TOP
        uv0.y = 1.0 - uv0.y;
        uv1.y = 1.0 - uv1.y;
        uv2.y = 1.0 - uv2.y;
        uv3.y = 1.0 - uv3.y;
// #endif

        float3 yuv0 = RGBtoYUV(tex2D(bufferTex, uv0).rgb);
        float3 yuv1 = RGBtoYUV(tex2D(bufferTex, uv1).rgb);
        float3 yuv2 = RGBtoYUV(tex2D(bufferTex, uv2).rgb);
        float3 yuv3 = RGBtoYUV(tex2D(bufferTex, uv3).rgb);

        return float4(yuv0[index1], yuv1[index2], yuv2[index3], yuv3[index4]);
    }
}

float4 EncodeYUV444(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    // Get total number of texels in each plane (Y/U/V)
    uint totalPixels = texWidth * texHeight * 3;

    // Map UV to linear index into the 3H render target
    float2 fullRes = float2(texWidth, texHeight * 3.0);
    uint linearIndex = uint(uv.y * fullRes.y) * texWidth + uint(uv.x * texWidth);

    // Each output pixel holds 3 values (R,G,B), so compute which 3 indices this one covers
    uint baseIndex = linearIndex * 4;


    // Determine which plane we're in: Y, U, or V
    if (baseIndex < totalPixels) return EncodeYUVBlock(baseIndex, texWidth, texHeight * 3, 0, 0, 0, 0, bufferTex, 1);

    if (baseIndex < totalPixels * 2) return EncodeYUVBlock(baseIndex - totalPixels, texWidth, texHeight * 3, 1, 1, 1, 1, bufferTex, 1);
    return EncodeYUVBlock(baseIndex - totalPixels * 2, texWidth, texHeight * 3, 2, 2, 2, 2, bufferTex, 1);
}

float4 EncodeYUV420(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint halfW = texWidth / 2;
    uint halfH = texHeight / 2;
    uint totalY = texWidth * texHeight;
    uint totalUV = halfW * halfH;

    // 3 planes stacked vertically: Y (H), U (H/2), V (H/2) = total height = H + H/2 + H/2 = H*2
    uint linearIndex = (uint(uv.y * texHeight) * texWidth) + uint(uv.x * texWidth);
    uint baseIndex = linearIndex * 4;

    if (baseIndex < totalY) return EncodeYUVBlock(baseIndex, texWidth, texHeight, 0, 0, 0, 0, bufferTex, 1);
    if (baseIndex < totalY + totalUV) return EncodeYUVBlock(baseIndex - totalY, halfW, halfH, 1, 1, 1, 1, bufferTex, 2);
    if (baseIndex < totalY + totalUV + totalUV)return EncodeYUVBlock(baseIndex - totalY - totalUV, halfW, halfH, 2, 2, 2, 2, bufferTex, 2);
    return float4(0.5,0.5,0.5,0.5);
}

float4 EncodeNV12(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint halfW = texWidth / 2;
    uint halfH = texHeight / 2;
    uint totalY = texWidth * texHeight;
    uint totalUV = halfW * halfH;

    // 3 planes stacked vertically: Y (H), U (H/2), V (H/2) = total height = H + H/2 + H/2 = H*2
    uint linearIndex = uint(uv.y * texHeight) * texWidth + uint(uv.x * texWidth);
    uint baseIndex = linearIndex * 4;

    if (baseIndex < totalY) return EncodeYUVBlock(baseIndex, texWidth, texHeight, 0, 0, 0, 0, bufferTex, 1);
    if (baseIndex < totalY + totalUV + totalUV)
    {
        baseIndex -= totalY;
        if (baseIndex % 2 == 0)
        {
            return EncodeYUVBlock(baseIndex, texWidth, halfH, 1, 2, 1, 2, bufferTex, 2);
        }
        else
        {
            return EncodeYUVBlock(baseIndex-1, texWidth, halfH, 2, 1, 2, 1, bufferTex, 2);
        }
    }
    return float4(0,0,0,0);
}

float4 EncodeGRAY(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex)
{
    uint totalY = texWidth * texHeight;
    uint linearIndex = (uint(uv.y * texHeight) * texWidth) + uint(uv.x * texWidth);
    uint baseIndex = uint(linearIndex * 3);
    if (baseIndex > totalY) return float4(0.5, 0.5, 0.5, 0.5);
    return EncodeYUVBlock(baseIndex, texWidth, texHeight, 0, 0, 0, 0, bufferTex, 1);
}


float4 EncodeYUV(float2 uv, uint texWidth, uint texHeight, sampler2D bufferTex, int yuvLayout)
{
    //YUV444
    if (_ChromaSubsampling == 0) return EncodeYUV444(uv, texWidth, texHeight, bufferTex);
    if (_ChromaSubsampling == 3) return EncodeGRAY(uv, texWidth, texHeight, bufferTex);
    //YUV420, NV12...etc
    if (yuvLayout == 1) return EncodeYUV420(uv, texWidth, texHeight, bufferTex);
    if (yuvLayout == 2) return EncodeNV12(uv, texWidth, texHeight, bufferTex);
    
    return float4(0.5, 0.5, 0.5, 0.5);
}
//======================================= Encode YUV =======================================
