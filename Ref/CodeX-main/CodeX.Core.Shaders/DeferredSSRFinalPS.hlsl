Texture2D<float4> SSRMainTex : register(t0);
Texture2D<float4> SSRBlurTex : register(t1);
SamplerState SSLinear : register(s0);


float4 main(float4 pos : SV_POSITION) : SV_TARGET
{
    float4 ssrmain = SSRMainTex.Load(int3(pos.xy, 0));

    float a = ssrmain.a;
    float b = ssrmain.b;
    
    float4 ssrblur = SSRBlurTex.SampleLevel(SSLinear, ssrmain.rg, 0);
    
	return float4(ssrblur.rgb, b);
}
