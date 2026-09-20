#include "Light.hlsli"

LIGHTVS_OUTPUT main(float4 pos : POSITION)
{
    LIGHTVS_OUTPUT output;
    output.Pos = pos;
    output.Screen = pos;
    return output;
}
