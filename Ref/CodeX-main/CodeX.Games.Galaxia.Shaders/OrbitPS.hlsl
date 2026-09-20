#include "Orbit.hlsli"

float4 main(VS_OUTPUT input) : SV_TARGET
{
    return OrbitColour * input.Data.x * saturate(1 - abs(input.Data.y));
}
