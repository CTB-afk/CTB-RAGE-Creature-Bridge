#include "Impostors.hlsli"

[maxvertexcount(4)]
void main(in point VS_OUTPUT input[1], inout TriangleStream<GS_OUTPUT> output)
{
    const static float3 positions[4] = { float3(1, 1, 0), float3(1, -1, 0), float3(-1, 1, 0), float3(-1, -1, 0), };
    const static float2 texcoords[4] = { float2(1, 0), float2(1, 1), float2(0, 0), float2(0, 1), };

    GS_OUTPUT element;

    float3 pos = input[0].Position.xyz;
    float2 texo = input[0].Texcoord.xy;
    float2 texs = input[0].Texcoord.zw;
    float size = input[0].Data.x;
    float fade = input[0].Data.y;
    float texi = input[0].Data.z;
    float4 vi = input[0].ViewInv;

	[unroll]
    for (int i = 0; i < 4; i++)
    {
        float4 rpos = float4(mulvq(positions[i] * size, vi) + pos, 1.0);
        float4 spos = mul(rpos, ViewProj);
        element.Position = spos;
        element.Position.xy += (OutputScaleAndOffset.zw * element.Position.w);
        element.Position.xy *= OutputScaleAndOffset.xy;
        element.Position.z = 0; // element.Position.z*element.Position.w*0.0000000000001;
		//element.Texcoord = float4(texcoords[i], texi, fade);//##debug show full impostor texture
        element.Texcoord = float4(texo + (texcoords[i] * texs), texi, fade);
        element.RawPosDist = float4(spos.xyw, length(rpos.xyz));
        output.Append(element);
    }
    output.RestartStrip();
}