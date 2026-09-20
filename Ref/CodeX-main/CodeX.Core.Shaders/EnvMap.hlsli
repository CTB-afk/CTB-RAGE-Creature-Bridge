

cbuffer EnvMapVars : register(b0)
{
    row_major float4x4 View;
    float4 SampleCountMult;
}


struct ENVMAPVS_OUTPUT
{
    float4 Pos : SV_POSITION;
    float4 Dir : TEXCOORD0;
};


