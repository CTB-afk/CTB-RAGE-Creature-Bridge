
Texture2DMS<float4> SourceTex : register(t0);

cbuffer DeferredDebugVars : register(b0)
{
    uint SampleCount;//TODO: use all subsamples for debug display
    float SampleMult;
    uint DepthDisplay;
    uint AlphaDisplay;
}

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint2 ssloc = (DepthDisplay == 2) ? uint2(pos.xy / (float)AlphaDisplay) : uint2(pos.xy);//use AlphaDisplay to rescale if DepthDisplay==2, for eg SSAO map display
    float4 source = 0;
    int sc = min(SampleCount, 8);

    [unroll]
    for (int i = 0; i < sc; i++)
    {
        source += SourceTex.Load(ssloc, i);
    }
    source *= SampleMult;
    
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
