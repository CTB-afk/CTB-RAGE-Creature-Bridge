#include "Ring.hlsli"

VS_OUTPUT main(uint id : SV_VertexID)
{
    static const float twopi = 6.283185307179586476925286766559;
    uint io = id & 1; //0:inner, 1:outer
    uint seg = id / 2; //segment id
    float innerRad = RingVertRadSegCountT.x;
    float outerRad = RingVertRadSegCountT.y;
    float segcount = RingVertRadSegCountT.z;
    float currentT = RingVertRadSegCountT.w;
    float t = (twopi * ((float) seg) / segcount) + currentT;
    float ct = cos(t);
    float st = sin(t);
    float r = (io == 0) ? innerRad : outerRad;
    float3 o = float3(ct * r, 0, st * r);
    float3 f = mulvq(o, RingOrientation) + RingPosition.xyz;
    VS_OUTPUT output;
    output.Position = mul(float4(f, 1), ViewProj);
    output.Position.z = max(output.Position.z, 0);
    output.RingPos = o;
    output.CamRel = f;
    return output;
}
