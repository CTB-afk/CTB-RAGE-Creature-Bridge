#include "Light.hlsli"

cbuffer LightShaderSceneVars : register(b0)
{
    GeneralLightParams GeneralParams;
}
cbuffer LightShaderInstVars : register(b1)
{
    EntityLightParams Light;
}


LIGHTVS_OUTPUT main(float4 pos : POSITION)
{
    float3 cpos = pos.xyz * Light.Range;
    float3 opos = cpos + Light.Position;
    float4 spos = mul(float4(opos, 1), GeneralParams.ViewProj);
    
    LIGHTVS_OUTPUT output;
    output.Pos = spos;
    output.Screen = spos;
    return output;
}