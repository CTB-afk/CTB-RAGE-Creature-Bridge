#include "UI.hlsli"

float4 main(TEXTGS_OUTPUT input) : SV_TARGET
{
    float4 c = TextColour;
    float4 t = TextureMap.SampleLevel(TextureSS, input.Texcoord0, 0);
    float d = t.a;
    float a = smoothstep(TextThreshMinMax.x, TextThreshMinMax.y, d);
    c.a = saturate(c.a * a * FinalAlpha);
    return c;
}
