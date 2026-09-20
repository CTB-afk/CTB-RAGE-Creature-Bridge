
Texture2D SourceTex : register(t0);

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint3 ssloc = uint3(pos.xy, 0); //pixel location
    float4 source = SourceTex.Load(ssloc);
    return source;
}
