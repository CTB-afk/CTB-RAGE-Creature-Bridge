#include "EnvMap.hlsli"

ENVMAPVS_OUTPUT main(float4 pos : POSITION)
{
    ENVMAPVS_OUTPUT output;
    output.Pos = pos;
    output.Dir = pos * float4(0.5, -0.5, 0, 0) + float4(0.5, 0.5, 0, 0);
	return output;
}