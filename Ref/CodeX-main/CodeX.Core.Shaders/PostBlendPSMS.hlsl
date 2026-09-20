
Texture2DMS<float4> SourceTex : register(t0);

cbuffer PostBlendMSVars : register(b0)
{
    uint SampleCount;
    float SampleMult;
    float Padding1;
    float Padding2;
}

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    float4 result = 0;
    uint2 ssloc = uint2(pos.xy); //pixel location
    int sc = min(SampleCount, 16);
    
    [unroll]
    for (int i = 0; i < sc; i++)
    {
        float4 source = SourceTex.Load(ssloc, i);
        result += source;
    }
    
    result *= SampleMult;
    
    return result;
}
