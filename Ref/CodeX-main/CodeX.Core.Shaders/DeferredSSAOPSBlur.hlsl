#include "DeferredSSAO.hlsli"

Texture2D<float> DepthTex : register(t0);
Texture2D<float> SSAOTex : register(t1);
//SamplerState SSLinear : register(s0);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    int3 ssloc = int3(input.Pos.xy, 0);
    float depth = DepthTex.Load(ssloc * Downscale).r; //TODO: depth-aware blur
    
    float result = 0;
    int2 start = int2(-1, -1);
    int2 finish = start + 3;
    [unroll]
    for (int x = start.x; x < finish.x; x++)
    {
        [unroll]
        for (int y = start.y; y < finish.y; y++)
        {
            result += SSAOTex.Load(int3(x, y, 0) + ssloc);
        }
    }
    result /= 9;
    
    return float4(result, 1.0f, 1.0f, 1.0f);
}

