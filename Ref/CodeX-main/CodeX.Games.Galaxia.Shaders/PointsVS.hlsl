#include "Points.hlsli"

StructuredBuffer<PointsInstance> Instances : register(t0);


VS_OUTPUT main(VS_INPUT input, uint iid : SV_InstanceID)
{
    PointsInstance inst = Instances[iid];
    
    float3 ipos = mul(float4(inst.Position.xyz, 1), World).xyz;
    float3 idir = normalize(ipos);
    float3 ivup = normalize(mul(float3(0, 1, 0), (float3x3) ViewInv));
    float3 isid = normalize(cross(idir, ivup));//create a basis facing towards the camera at this point,
    float3 idup = normalize(cross(idir, isid));//needed so that backgroundbox renders match the screen
    float3 offs = float3(input.Position.xy * inst.Extents.xy + inst.Extents.zw, 0);
    float3 tpos = offs.x * isid + offs.y * idup;
    //float3 tpos = mul(offs, (float3x3) ViewInv);//this version will align the quad with the screen plane
    float irad = inst.Extents.x; //length(inst.Extents.xy);
    float idst = length(ipos);
    float adst = idst / irad;
    float fadenear = smoothstep(inst.Fades.x, inst.Fades.y, adst);
    float fadefar = 1 - smoothstep(inst.Fades.z, inst.Fades.w, adst);
    float fade = fadenear * fadefar;
    float3 vpos = ipos + ((adst < inst.Fades.x) ? float3(0, 0, 0) : tpos);
    float4 opos = mul(float4(vpos, 1), ViewProj);
    
    opos.z = (PushToBack == 1) ? 0 : opos.z;
    
    VS_OUTPUT output;
    output.Position = opos;
    output.Texcoord = input.Texcoord;
    output.Params = float2(fade, irad);
    output.RelPos = vpos;
    output.RawPos = opos;
    output.Colour = inst.Colour;
    
    return output;
}
