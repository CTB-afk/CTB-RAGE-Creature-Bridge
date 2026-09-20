#include "Flare.hlsli"

VS_OUTPUT main(VS_INPUT input)
{
    float4 pos = input.Position;
    float2 dpos = (pos.xy * (OutputFadeRad.y * 0.2)) + OutputScaleAndOffset.zw;
    float2 dcoord = saturate(dpos * SceneBufScaleAndOffset.xy + SceneBufScaleAndOffset.zw);
    float depthval = SceneDepth.SampleLevel(SceneDepthSS, dcoord, 0);//.Load(int3(dcoord, 0));
    float cullval = (depthval == 0) ? 1 : 0;
    VS_OUTPUT output;
    output.Position = pos;
    output.Position.xy *= OutputScaleAndOffset.xy;
    output.Position.xy += OutputScaleAndOffset.zw;
    output.Position.z = 0;
    output.RawPos = float4(pos.xy * (OutputScaleAndOffset.xy / OutputFadeRad.y), 0, 0);
    output.TexCoord.x = (pos.x * 0.5) + 0.5;
    output.TexCoord.y = (pos.y * -0.5) + 0.5;
    output.TexCoord.z = 0;
    output.TexCoord.w = OutputFadeRad.x;
    output.CullVal = float4(cullval, depthval, 0, 0);
	return output;
}
