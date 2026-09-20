Texture2D<float> PrevTex : register(t0);

float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    int3 p = int3(pos.xy * 2, 0);
    float z0 = PrevTex.Load(p);
    float z1 = PrevTex.Load(p + int3(1, 0, 0));
    float z2 = PrevTex.Load(p + int3(0, 1, 0));
    float z3 = PrevTex.Load(p + int3(1, 1, 0));
    z0 = (z0 == 0) ? -1e10 : z0;
    z1 = (z1 == 0) ? -1e10 : z1;
    z2 = (z2 == 0) ? -1e10 : z2;
    z3 = (z3 == 0) ? -1e10 : z3;
    float z = max(max(max(z0, z1), z2), z3);
	return float4(z, z, z, 1.0f);
}
