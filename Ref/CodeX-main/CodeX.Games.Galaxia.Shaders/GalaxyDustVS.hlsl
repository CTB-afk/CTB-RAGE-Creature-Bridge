#include "Galaxy.hlsli"

VS_OUTPUT_MAIN main(VS_INPUT_PNT input)
{
    Particle particle = Particles[CacheIndexDust + input.IID];
    float size = particle.Size.x * DustData1.x; // (/255)
    uint xfi = particle.Transform;
    DustTransform xfr = DustTransforms[xfi];
    float3x3 vxf = float3x3(xfr.V0.xyz, xfr.V1.xyz, xfr.V2.xyz);
    float3x3 nxf = float3x3(xfr.N0.xyz, xfr.N1.xyz, xfr.N2.xyz);

    float4 ori = particle.Orientation;
    float3 tpos = input.Position.xyz - input.Normal * 0.8;
    float3 xpos = mul(tpos, vxf);//tpos;//
    float3 ipos = mulvq(xpos, ori);
    float3 re = ipos * size;
    float3 fpos = particle.Position + re;
    float3 cpos = Position.xyz + mulvq(fpos, Orientation);
    float3 dir = mulvq(cpos, OrientationInv);
    float3 xnorm = normalize(mul(input.Normal, nxf));//input.Normal;//
    float3 norm = mulvq(xnorm, ori);
    float3 rnd = Hash31(input.IID);

    VS_OUTPUT_MAIN output;
    output.Position = mul(float4(fpos, 1.0), WorldViewProj);
    output.Position.z = 0; // output.Position.z*output.Position.w*0.0000000000001;
    output.Normal = norm;
    output.Colour0 = particle.Colour;
    output.Texcoord0 = input.Texcoord0;
    output.Direction = dir;
	output.RayEnd = fpos;
    output.RelPos = cpos;
    output.Data = float4(size, rnd); // particle.Position.xyz / GalaxySize.x, fade, shine);
    //output.TexCoord = (faceid > 2) ? texc.yxzw : texc;
    //output.TexCoord.w = particle.Orientation.x;
    //output.Data = Hash41(input.IID);
    return output;
}

