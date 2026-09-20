Texture2D Source : register(t0);

static const float Weights[7] = { 0.001f, 0.028f, 0.233f, 0.474f, 0.233f, 0.028f, 0.001f };
static const int2 Offsets[7] = { { 0, -3 }, { 0, -2 }, { 0, -1 }, { 0, 0 }, { 0, 1 }, { 0, 2 }, { 0, 3 } };

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    //source is horizontally blurred already, and is the same size as this target
    
    int3 sp = int3(pos.xy, 0);

    float4 result = 0;
    [unroll]
    for (uint i = 0; i < 7; i++)
    {
        result += Source.Load(sp, Offsets[i]) * Weights[i];
    }
    
    return float4(result.rgb, 1);
}