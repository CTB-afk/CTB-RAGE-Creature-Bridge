#include "Background.hlsli"

VS_OUTPUT main(VS_INPUT input)
{
    float3 pos = input.Position.xyz;
    float4 opos = mul(float4(pos, 1), ViewProj);
    
    opos.z = 0;
    
    VS_OUTPUT output;
    output.Position = opos;
    output.Texcoord = pos * float3(1,1,-1);
    
    return output;
}
