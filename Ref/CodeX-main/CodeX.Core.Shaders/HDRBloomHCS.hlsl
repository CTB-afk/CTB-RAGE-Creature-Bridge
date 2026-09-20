//BRIGHTPASS and HORIZONTAL
//--------------------------------------------------------------------------------------
// File: BrightPassAndHorizFilterCS.hlsl
//
// The CS for bright pass and horizontal blur, used in CS path of 
// HDRToneMappingCS11 sample
// 
// Copyright (c) Microsoft Corporation. All rights reserved.
//--------------------------------------------------------------------------------------
Texture2D Input : register(t0);
StructuredBuffer<float> lum : register(t1);
RWStructuredBuffer<float4> Result : register(u0);

cbuffer cb0
{
    float4 SampleWeights[15];
    float BrightThreshold;
    uint HOutputWidth;
    int2 HInputSize;
    int2 VOutputSize;
    int2 VInputSize;
}

#define kernelhalf 7
#define groupthreads 128
groupshared float4 temp[groupthreads];

[numthreads(groupthreads, 1, 1)]
void main(uint3 Gid : SV_GroupID, uint GI : SV_GroupIndex)
{
    int2 coord = int2(GI - kernelhalf + (groupthreads - kernelhalf * 2) * Gid.x, Gid.y);
    coord = coord.xy * 8 + int2(4, 3);
    coord = clamp(coord, int2(0, 0), int2(HInputSize.x - 1, HInputSize.y - 1));
    float4 vColor = Input.Load(int3(coord, 0));

    // Bright pass
    vColor = max(0.0f, vColor - BrightThreshold);
    vColor.a = 1;
    
    temp[GI] = vColor;

    GroupMemoryBarrierWithGroupSync();

    // Horizontal blur
    if (GI >= kernelhalf &&
        GI < (groupthreads - kernelhalf) &&
        ((Gid.x * (groupthreads - 2 * kernelhalf) + GI - kernelhalf) < HOutputWidth))
    {
        float4 vOut = 0;

        [unroll]
        for (int i = -kernelhalf; i <= kernelhalf; ++i)
            vOut += temp[GI + i] * SampleWeights[i + kernelhalf];

        Result[GI - kernelhalf + (groupthreads - kernelhalf * 2) * Gid.x + Gid.y * HOutputWidth] = float4(vOut.rgb, 1.0f);
    }
}
