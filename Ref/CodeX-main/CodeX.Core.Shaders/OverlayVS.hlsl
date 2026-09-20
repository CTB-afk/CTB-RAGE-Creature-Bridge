#include "Overlay.hlsli"

VS_OUTPUT main(VS_INPUT_PNCTX input, uint iid : SV_InstanceID)
{
    float3 p = InstanceTransformPos(input.Position, iid);
    float3 n = InstanceTransformNorm(input.Normal, iid);
    float3 t = InstanceTransformNorm(input.Tangent.xyz, iid);
    float3 r = InstanceParams(PBRParams, iid);
    
    VS_OUTPUT output;
    output.Position = (TransformMode == 0) ? mul(float4(p, 1), WorldViewProj) : float4(p, 1);
    output.Normal = (TransformMode == 0) ? mul(n, (float3x3) World) : n;
    output.Tangent = float4((TransformMode == 0) ? mul(t, (float3x3) World) : t, input.Tangent.w);
    output.Bitangent = cross(output.Tangent.xyz, output.Normal) * input.Tangent.w;
    output.Texcoord0 = input.Texcoord0;
    output.Colour0 = input.Colour0;
    output.CamRel = (TransformMode == 0) ? mul(float4(p, 1), World).xyz : p.xyz;
    output.Params = r;
	return output;
}