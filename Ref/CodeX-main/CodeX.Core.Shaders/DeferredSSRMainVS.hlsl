
struct VS_OUTPUT
{
    float4 Pos : SV_POSITION;
    float2 Screen : TEXCOORD0;
};

VS_OUTPUT main(float4 pos : POSITION)
{
    VS_OUTPUT output;
    output.Pos = pos;
    output.Screen = pos.xy;
    return output;
}
