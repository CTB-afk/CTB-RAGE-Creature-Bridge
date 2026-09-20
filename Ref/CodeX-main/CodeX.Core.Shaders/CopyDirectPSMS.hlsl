
Texture2DMS<float4> SourceTex : register(t0);

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint2 ssloc = uint2(pos.xy);
    float4 source = SourceTex.Load(ssloc, 0);
    return source;
    
    //uint dimx, dimy, samples;
    //SourceTex.GetDimensions(dimx, dimy, samples);
    //float4 v = 0;
    //for(uint i=0;i<samples;i++)
    //{
    //    v += SourceTex.Load(ssloc, i);
    //}
    //return v / samples;
}
