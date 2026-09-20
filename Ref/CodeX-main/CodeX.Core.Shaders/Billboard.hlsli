#include "Light.hlsli"
#include "Weather.hlsli"


Texture2D<float4> AlbedoMap : register(t0);
Texture2D<float4> NormalMap : register(t1);
Texture2D<float4> ParamsMap : register(t2);
Texture2D<float4> NoiseMap : register(t3);
Texture2D Shadowmap : register(t4);
Texture2DArray AlbedoArray : register(t5);
Texture2DArray NormalArray : register(t6);
Texture2DArray Params1Array : register(t7);
Texture2DArray Params2Array : register(t8);

SamplerState AlbedoSS : register(s0);
SamplerState NormalSS : register(s1);
SamplerState ParamsSS : register(s2);
SamplerState NoiseSS : register(s3);
SamplerComparisonState ShadowmapSampler : register(s4);
SamplerState AlbedoArraySS : register(s5);
SamplerState NormalArraySS : register(s6);
SamplerState Params1ArraySS : register(s7);
SamplerState Params2ArraySS : register(s8);


cbuffer BillboardShaderInstVars : register(b0)
{
    row_major float4x4 World;
    row_major float4x4 WorldView;
    row_major float4x4 WorldViewProj;
    row_major float4x4 ViewProj;
    row_major float4x4 ViewInv;
    float4 InstanceBatchMin; //w: instance normal alignment
    float4 InstanceBatchSize; //w: use instance id for rotation
    float4 InstanceScaleParams; //x:min, y:max, w:use instance normals
    uint InstanceMode;
    uint Unused1;
    uint Unused2;
    uint Unused3;
};
cbuffer BillboardShaderMeshVars : register(b1)
{
    float2 BillboardSize;
    float2 BillboardCenter;
    float2 BillboardUVMin;
    float2 BillboardUVMax;
    float BillboardCount;
    float BillboardSlice;
    uint BillboardMode;
    uint TextureStatus;
};
cbuffer BillboardShaderSceneVars : register(b2)
{
    GlobalWeatherParams GlobalWeather;
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint RenderMode;
    uint RenderModeIndex;
    uint RenderTexCoord;
};
cbuffer BillboardShaderShadowVars : register(b3)
{
    CSMParams ShadowParams;
};


struct VS_INPUT_PCT
{
    float4 Position : POSITION;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
};
struct VS_OUTPUT_FORWARD
{
    float4 Position : SV_POSITION;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 CamRelPos : TEXCOORD3;
    float4 LightShadow : TEXCOORD4;
    float4 InstParams1 : TEXCOORD5;
    float4 InstParams2 : TEXCOORD6;
};
struct VS_OUTPUT_DEFERRED
{
    float4 Position : SV_POSITION;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 CamRelPos : TEXCOORD3;
    float4 InstParams1 : TEXCOORD4;
    float4 InstParams2 : TEXCOORD5;
};
struct VS_OUTPUT_SHADOW
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
    float4 InstParams1 : TEXCOORD1;
};
struct PS_OUTPUT_FORWARD
{
    float4 Colour : SV_Target0;
};
struct PS_OUTPUT_DEFERRED
{
    float4 Albedo : SV_Target0;
    float4 Normal : SV_Target1;
    float4 Params : SV_Target2;
    float4 Irradiance : SV_Target3;
};
struct PS_OUTPUT_SHADOW
{
    float4 Colour : SV_Target0;
};


struct InstanceData1
{
    row_major float3x4 Transform;
    float ParamX;
    float ParamY;
    float ParamZ;
    uint ParamW;
};
struct InstanceData2
{
    uint PosXY;
    uint PosZ_NormXY;
    uint ColorRGB_Scale;
    uint Ao_ID_Pad2;
};
struct InstanceData3
{
    float4 Position;
    float4 Extents; //xy=size, zw=offset
    float4 Colour;
    float4 Params;
};
StructuredBuffer<InstanceData1> Instances1 : register(t0);
StructuredBuffer<InstanceData2> Instances2 : register(t1);
StructuredBuffer<InstanceData3> Instances3 : register(t2);


float4 InstanceParams1(float4 pos, float4 vc0, uint iid)
{
    float4 prm = 0;
    if (InstanceMode == 1)
    {
        InstanceData1 inst = Instances1[iid];
        float3 ipos = inst.Transform._14_24_34;
        float3 opos =  mul(float4(ipos, 1), (float4x3) World);
        float3 odir = mul((float3x3) inst.Transform, opos);
        float angle = frac(atan2(-odir.x, odir.y) * 0.159154943); //(1/2pi)        
        prm = float4(normalize(inst.Transform._11_21_31), angle);
    }
    return prm;
}
float4 InstanceParams2(float4 pos, float4 vc0, uint iid)
{
    float4 prm = 0;
    if (InstanceMode == 1)
    {
        InstanceData1 inst = Instances1[iid];
        prm = float4(normalize(inst.Transform._12_22_32), 0);
    }
    return prm;
}
float3 InstanceTransform(float4 pos, float4 vc0, uint iid, float translation, float isnormal)
{
    
    if (InstanceMode == 1)
    {
        InstanceData1 inst = Instances1[iid];
        float3 ipos = inst.Transform._14_24_34;
        
        if(translation==1)
        {
            float3 vfwd = mul(float3(0, 0, 1), (float3x3) ViewInv);
            float3 ofwd = mul((float3x3) inst.Transform, vfwd);
            float3 osid = normalize(cross(ofwd, float3(0, 0, 1)));
            float2 opos = pos.xy * BillboardSize - BillboardCenter;
            pos.xyz = osid * opos.x + float3(0, 0, opos.y);
        }
        
        
        pos.xyz = mul(pos.xyz, (float3x3) inst.Transform);
        float3 updir = mul(float3(0, 0, 1), (float3x3) inst.Transform);
        float3 nxyz = pos.xyz;
        pos.xyz += ipos * translation;
        pos.xyz = (isnormal == 1) ? nxyz : pos.xyz;
    }
    else if (InstanceMode == 2)
    {
        InstanceData2 inst = Instances2[iid];
    }
    else if (InstanceMode == 3)
    {
        InstanceData3 inst = Instances3[iid];
    }
    return pos.xyz;
}

float3 WorldTransform(float4 pos, float4 vc0, uint iid)
{
    pos.xyz = InstanceTransform(pos, vc0, iid, 1, 0);
    return mul(float4(pos.xyz, 1), (float4x3) World);
}
float4 ScreenTransform(float4 pos, float4 vc0, uint iid)
{
    pos.xyz = InstanceTransform(pos, vc0, iid, 1, 0);
    return mul(float4(pos.xyz, 1), WorldViewProj);
}


float4 GetAlbedo(float2 tc, float4 vc, float4 prm1, float4 prm2, float isshadow)
{
    float4 c = vc;
    if ((TextureStatus & 16) != 0)
    {
        float a = (prm1.a * BillboardCount) + BillboardSlice;
        float4 t0 = AlbedoArray.Sample(AlbedoArraySS, float3(tc, a));
        float4 t2 = Params1Array.Sample(Params1ArraySS, float3(tc, a));
        float4 t3 = Params2Array.Sample(Params2ArraySS, float3(tc, a));
        
        //this colour conversion is very wrong.
        //t2.rg has a chromaticity value, but hard to guess how to map that back to RGB! 
        c.b = smoothstep(0, 1, t2.r);//smoothstep here is an attempt to increase saturation
        c.r = smoothstep(0, 1, t2.g);
        c.g = (1.5 - (c.b + c.r));
        c.rgb *= c.rgb * c.rgb;//also an attempt to increase saturation
        c.rgb *= t3.g * 0.666666;
        
        c.a = saturate(t0.g * (isshadow ? 1 : 2));//the usual alpha isn't enough with this alpha to coverage setup

    }
    
    
    return c;
}
float4 GetNormal(float2 tc, float4 vc, float4 prm1, float4 prm2, float3 camrel)
{
    float4 n = float4(0, 0, 1, 0);
    if ((TextureStatus & 32) != 0)
    {
        float a = (prm1.a * BillboardCount) + BillboardSlice;
        float4 t1 = NormalArray.Sample(NormalArraySS, float3(tc, a));
        float4 t3 = Params2Array.Sample(Params2ArraySS, float3(tc, a));

        float3 nv = t1.rgb * 2 - 1;
        float3 bx = prm1.xyz;
        float3 by = prm2.xyz;
        float3 bz = normalize(cross(bx, by));
        n.xyz = ((bx * nv.y) + (by * nv.x) + (bz * nv.z)).yxz;
        
        //n.xyz = normalize(lerp(n.xyz, bz, t3.b * 0.25));//point foliage normals upwards..?
    }
    return n;
}
float4 GetParams(float2 tc, float4 vc, float4 norm)
{
    //output: smoothness, metallicity, AO
    return float4(0.1, 0.0, 1.0, 1.0);
}
float4 GetIrradiance(float2 tc, float4 vc, float4 spec)
{
    //ambient 1, ambient 2, emissive
    return float4(1, 0, 0, 1);
    
}
