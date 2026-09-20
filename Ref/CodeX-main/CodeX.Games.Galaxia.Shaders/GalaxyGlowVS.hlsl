#include "Galaxy.hlsli"

VS_OUTPUT_MAIN main(VS_INPUT_PNT input)
{
    Particle particle = Particles[CacheIndexGlow + input.IID];
    float size = particle.Size.x;
    float fade = 1.0;
    float shine = 2.0;

    float3 re = input.Position.xyz * size;
    float3 fpos = particle.Position + re;
    float3 cpos = Position.xyz + mulvq(fpos, Orientation);
    float3 dir = mulvq(cpos, OrientationInv);

    VS_OUTPUT_MAIN output;
    output.Position = mul(float4(fpos, 1.0), WorldViewProj);
    output.Position.z = 0; // output.Position.z*output.Position.w*0.0000000000001;
    output.Normal = input.Normal;
    output.Colour0 = particle.Colour;
    output.Texcoord0 = input.Texcoord0;
    output.Direction = dir;
    output.RayEnd = re;
    output.RelPos = fpos;
    output.Data = float4(size, 0, fade, shine);
    return output;
}

