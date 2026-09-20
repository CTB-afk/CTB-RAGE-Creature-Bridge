#include "EnvMap.hlsli"

TextureCube EnvironmentMap : register(t0);
SamplerState EnvironmentSmp : register(s0);

float4 main(ENVMAPVS_OUTPUT input) : SV_TARGET
{
    //based off https://learnopengl.com/PBR/IBL/Diffuse-irradiance
    //and https://cdn2.unrealengine.com/Resources/files/2013SiggraphPresentationsNotes-26915738.pdf

    float3 dir = normalize(input.Dir.xyz);
    float3 right = normalize(cross(View[2].xyz, dir));
    float3 up = normalize(cross(dir, right));
    float scinv = SampleCountMult.y;
    float phimul = 3.14159265359 * 2.0 * scinv;
    float theta = 3.14159265359 * 0.5 * scinv * input.Dir.w;// * 0.5; //this *0.5 helps a lot with performance, presumably because of texture cache cohesion - but it's not correct
    float sc = min(SampleCountMult.x, 128);
    float3 col = 0;
    for (float i = 0; i < sc; i++)
    {
        float phi = phimul * i;
        float3 tangentSample = float3(sin(theta) * cos(phi), sin(theta) * sin(phi), cos(theta));
        float3 sampleVec = tangentSample.x * right + tangentSample.y * up + tangentSample.z * dir;
        col += EnvironmentMap.Sample(EnvironmentSmp, sampleVec).rgb * cos(theta) * sin(theta);
    }
    col *= 3.14159265359 * scinv;
    return float4(col, scinv);
}

