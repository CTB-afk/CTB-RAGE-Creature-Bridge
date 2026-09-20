//VERTICAL FILTER ONLY
//--------------------------------------------------------------------------------------
// File: FilterCS.hlsl
//
// The CSs for doing vertical and horizontal blur, used in CS path of 
// HDRToneMappingCS11 sample
// 
// Copyright (c) Microsoft Corporation. All rights reserved.
//--------------------------------------------------------------------------------------
StructuredBuffer<float4> InputBuf : register(t0);
Texture2D InputTex : register(t1);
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
    int offsety = GI - kernelhalf + (groupthreads - kernelhalf * 2) * Gid.y;
    offsety = clamp(offsety, 0, VInputSize.y - 1);
    int offset = Gid.x + offsety * VInputSize.x;
    temp[GI] = InputBuf[offset];

    GroupMemoryBarrierWithGroupSync();

    // Vertical blur
    if (GI >= kernelhalf &&
        GI < (groupthreads - kernelhalf) &&
        ((GI - kernelhalf + (groupthreads - kernelhalf * 2) * Gid.y) < (uint) VOutputSize.y))
    {
        float4 vOut = 0;

        [unroll]
        for (int i = -kernelhalf; i <= kernelhalf; ++i)
            vOut += temp[GI + i] * SampleWeights[i + kernelhalf];

        Result[Gid.x + (GI - kernelhalf + (groupthreads - kernelhalf * 2) * Gid.y) * VOutputSize.x] = float4(vOut.rgb, 1.0f);
    }
}
