
Texture2D SceneColourTex : register(t0);
Texture2D CloudEmissionTex : register(t1);
Texture2D CloudAbsorbtionTex : register(t2);

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint3 ssloc = uint3(pos.xy, 0); //pixel location
    float4 colour = SceneColourTex.Load(ssloc);
    float4 emission = CloudEmissionTex.Load(ssloc);
    float4 absorbtion = CloudAbsorbtionTex.Load(ssloc);
    colour.rgb = colour.rgb * saturate(1 - absorbtion.rgb) + emission.rgb;
    return colour;
}
