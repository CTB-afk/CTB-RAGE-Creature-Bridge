#include "UI.hlsli"

struct GSOutput
{
	float4 pos : SV_POSITION;
};

[maxvertexcount(4)]
void main(in point UIChar input[1], inout TriangleStream<TEXTGS_OUTPUT> output)
{
    const static float2 p[4] = { float2(1, 1), float2(1, 0), float2(0, 1), float2(0, 0), };

    TEXTGS_OUTPUT element;

    float2 pxy = input[0].PosXY;
    float2 puv = input[0].PosUV;
    float2 sxy = input[0].SizeXY;
    float2 suv = input[0].SizeUV;
    
    
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float2 pos = pxy + sxy * p[i];
        float2 uvs = puv + suv * p[i];
        float4 rpos = ControlPosition + float4(pos + TextOffset, 0, 0);
        element.Position = mul(rpos, WorldViewProj);
        element.Texcoord0 = uvs;
        element.Texcoord1 = pos;
        output.Append(element);
    }
    output.RestartStrip();
}
