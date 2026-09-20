#include "Light.hlsli"

cbuffer LightShaderSceneVars : register(b0)
{
    GeneralLightParams GeneralParams;
}
cbuffer LightShaderInstVars : register(b1)
{
    EntityLightParams Light;
}

LIGHTVS_OUTPUT main(float4 ipos : POSITION)
{
    float arads = Light.Angle2;
    float3 tpos = (ipos.xyz * sin(arads)) + float3(0, 0, ipos.w * cos(arads));
    float3 cpos = ((ipos.w > 0) ? normalize(tpos) : tpos) * Light.Range;
    float3 opos = (cpos.x * Light.TangentX) + (cpos.y * Light.TangentY) + (cpos.z * Light.Direction) + Light.Position;
    float4 spos = mul(float4(opos, 1), GeneralParams.ViewProj);
    
    LIGHTVS_OUTPUT output;
    output.Pos = spos;
    output.Screen = spos;
	return output;
}