Texture2D Source : register(t0);

static const float Weights[7] = { 0.001f, 0.028f, 0.233f, 0.474f, 0.233f, 0.028f, 0.001f };
static const int2 Offsets[7] = { { -6, 0 }, { -4, 0 }, { -2, 0 }, { 0, 0 }, { 2, 0 }, { 4, 0 }, { 6, 0 } };

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    //source is the previous mip, so center at every other pixel
    //this means this first step needs to cover the whole 2x2.
    //so the downsampling is performed here as well as the blur.
    int3 sp0 = int3(pos.xy * 2, 0);
    int3 sp1 = sp0 + int3(1, 0, 0);
    int3 sp2 = sp0 + int3(1, 1, 0);
    int3 sp3 = sp0 + int3(0, 1, 0);
    
    uint i;
    float4 result = 0;
    [unroll]
    for(i = 0; i < 7;i++)
    {
        result += Source.Load(sp0, Offsets[i]) * Weights[i];
        result += Source.Load(sp1, Offsets[i]) * Weights[i];
        result += Source.Load(sp2, Offsets[i]) * Weights[i];
        result += Source.Load(sp3, Offsets[i]) * Weights[i];
    }
    
    return float4(result.rgb * 0.25, 1);
}