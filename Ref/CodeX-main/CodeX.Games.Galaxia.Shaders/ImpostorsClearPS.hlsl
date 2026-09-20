cbuffer ClearVars : register(b0)
{
    float4 ClearColour;
};

float4 main() : SV_TARGET
{
    return ClearColour;
}