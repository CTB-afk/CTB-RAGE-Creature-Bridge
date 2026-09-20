#include "Impostors.hlsli"

VS_OUTPUT main(VS_INPUT input)
{
    VS_OUTPUT output;
    output.Position = input.Position;
    output.Texcoord = input.Texcoord;
    output.Data = input.Data;
    output.ViewInv = input.ViewInv;
    return output;
}