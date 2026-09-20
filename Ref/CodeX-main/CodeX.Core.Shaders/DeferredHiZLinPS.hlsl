Texture2DMS<float> DepthTex : register(t0);

cbuffer HiZLinVars : register(b0)
{
    row_major float4x4 ProjInv;
    uint SampleCount;
    uint SceneUnused1;
    float SceneWidthInv;
    float SceneHeightInv;
}

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    uint2 ssloc = uint2(pos.xy);
    float depth = DepthTex.Load(ssloc, 0);//TODO: use all depth samples!
    float2 pp = (pos.xy * float2(SceneWidthInv, SceneHeightInv)) * 2 - 1;
    float4 posvsh = mul(float4(pp, depth, 1), ProjInv);
    float3 posvs = posvsh.xyz / posvsh.w;
    float z = posvs.z; //TODO: should be able to optimise most of this away, since ProjInv is a specific form, and xy not used
	return float4(z, z, z, 1.0f);
}
