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
    float3 ext = float3(0, Light.Extent.y, 0);
    float3 cpos = pos.xyz * Light.Range + ext * (pos.w * 2 - 1);
    float3 opos = (cpos.x * Light.TangentX) + (cpos.z * Light.TangentY) + (cpos.y * Light.Direction) + Light.Position;
    float4 spos = mul(float4(opos, 1), GeneralParams.ViewProj);
    
    LIGHTVS_OUTPUT output;
    output.Pos = spos;
    output.Screen = spos;
    return output;
}