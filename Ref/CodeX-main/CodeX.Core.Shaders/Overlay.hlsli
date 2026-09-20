
cbuffer OverlayInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float4x4 WorldView;
    row_major float4x4 World;
    float4 LightDir;
    float4 LightAmb;
    uint InstanceMode;//0=none, 1=use instance buffer
    uint TextureMode;//0=none, 1=use texture
    float InstPad1;
    float InstPad2;
}

cbuffer OverlayMeshVars : register(b1)
{
    uint ShadingMode;//0=none, 1=phongish, 2=pbrish
    float ShadingMult;
    float ShadingAdd;
    float AlphaMult;
    float3 PBRParams;
    uint TransformMode;//0=default, 1=screen space
}


struct VS_INPUT_PNCTX
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TANGENT;
};

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
    float3 Bitangent : TEXCOORD2;
    float3 CamRel : TEXCOORD3;
    float3 Params : TEXCOORD4;
};


struct InstanceData1
{
    row_major float3x4 Transform;
    float ParamX;
    float ParamY;
    float ParamZ;
    uint ParamW;
};
StructuredBuffer<InstanceData1> Instances1 : register(t0);

float3 InstanceTransform(float3 pos, uint iid, float translation, float posw)
{
    if (InstanceMode == 1)
    {
        InstanceData1 inst = Instances1[iid];
        pos = mul(pos, (float3x3) inst.Transform) + inst.Transform._14_24_34 * translation;
    }
    return pos;
}
float3 InstanceTransformPos(float4 vp, uint iid)
{
    return InstanceTransform(vp.xyz, iid, 1, vp.w);
}
float3 InstanceTransformNorm(float3 vn, uint iid)
{
    return InstanceTransform(vn, iid, 0, 0);
}

float3 InstanceParams(float3 p, uint iid)
{
    if(InstanceMode == 1)
    {
    }
    return p;
}


