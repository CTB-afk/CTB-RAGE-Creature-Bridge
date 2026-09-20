#include "UI.hlsli"

float4 main(VS_OUTPUT input) : SV_TARGET
{
    float4 c = saturate(BackColour + (GradColourX * input.Texcoord.x) + (GradColourY * input.Texcoord.y));
    if (TextureMode > 0)
    {
        float2 tc = input.Texcoord * TextureUVOffsetScale.zw + TextureUVOffsetScale.xy;
        float4 t = TextureMap.SampleLevel(TextureSS, tc, 0);
        if (TextureMode == 1)//RGBA
        {
            c = t;
        }
        else if (TextureMode == 2)//RGBA tint
        {
            c = c * t;
        }
        else if (TextureMode == 3)//distance field
        {
            float d = t.a;
            float a = smoothstep(TextureThreshMinMax.x, TextureThreshMinMax.y, d);
            c.a = c.a * a;
        }
    }
    c.a = saturate(c.a * FinalAlpha);
	return c;
}
