
Texture2D SourceTex : register(t0);

cbuffer DeferredDebugVars : register(b0)
{
    uint SampleCount;
    float SampleMult;
    uint DepthDisplay;
    uint AlphaDisplay;
}

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint3 ssloc = (DepthDisplay == 2) ? uint3(pos.xy / (float) AlphaDisplay, 0) : uint3(pos.xy, 0);
    float4 source = SourceTex.Load(ssloc);
    
    if (DepthDisplay == 1)
    {
        float d = frac(log(max(source.r, 1e-30)));
        source = float4(d, d, d, 1);
    }
    if (DepthDisplay == 2)
    {
        float v = source.r;
        source = float4(v, v, v, v);
    }
    if (AlphaDisplay == 1)
    {
        float a = source.a;
        source = float4(a, a, a, 1);
    }

    return source;
}
