#include "Flare.hlsli"

float4 main(VS_OUTPUT input) : SV_TARGET
{
    float fade = input.TexCoord.w * input.CullVal.x;
    float tc1 = saturate(1 - length(input.TexCoord.xy * 2 - 1));
    //float2 tc = saturate(1 - length(input.RawPos.xy * 0.2));
    float primary = pow(tc1, 2);
    float secondary = pow(tc1, 30) * 200 * saturate(length(FlareColour.rgb));
    float4 final = FlareColour * saturate(fade * primary) + secondary * saturate(fade);
    final.rgb = min(final.rgb, (float3)20);
    final.a = 1;
    return final;
}
