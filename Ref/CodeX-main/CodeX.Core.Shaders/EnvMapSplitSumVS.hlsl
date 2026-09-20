#include "EnvMap.hlsli"

ENVMAPVS_OUTPUT main(float4 pos : POSITION, uint iid : SV_InstanceID)
{
    ENVMAPVS_OUTPUT output;
    output.Pos = pos;
    output.Dir = float4(mul(pos.xyw, (float3x3) View), iid);
    return output;
}

