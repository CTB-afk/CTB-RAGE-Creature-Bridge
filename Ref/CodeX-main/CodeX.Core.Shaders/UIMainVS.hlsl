#include "UI.hlsli"

VS_OUTPUT main(VS_INPUT input)
{
    float4 pos = input.Position * ControlSize + ControlPosition;
    VS_OUTPUT output;
    output.Position = mul(pos, WorldViewProj);
    output.Colour = input.Colour;
    output.Texcoord = input.Texcoord;
	return output;
}
