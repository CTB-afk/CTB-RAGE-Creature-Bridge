#include "Light.hlsli"
#include "Weather.hlsli"

Texture2D<float4> AlbedoMap : register(t0);
Texture2D<float4> NormalMap : register(t1);
Texture2D<float4> ParamsMap : register(t2);
Texture2D<float4> NoiseMap : register(t3);
Texture2D Shadowmap : register(t4);
Texture2D<float4> TintMap : register(t5);
Texture2D<float4> ExtraMap1 : register(t6);
Texture2D<float4> ExtraMap2 : register(t7);
Texture2D<float4> ExtraMap3 : register(t8);
Texture2D<float4> ExtraMap4 : register(t9);
Texture2D<float4> ExtraMap5 : register(t10);
Texture2D<float4> ExtraMap6 : register(t11);
Texture2D<float4> ExtraMap7 : register(t12);
Texture2D<float4> ExtraMap8 : register(t13);
//TextureCube EnvironmentMap : register(t14);//TODO

SamplerState AlbedoSS : register(s0);
SamplerState NormalSS : register(s1);
SamplerState ParamsSS : register(s2);
SamplerState NoiseSS : register(s3);
SamplerComparisonState ShadowmapSampler : register(s4);
SamplerState TintSS : register(s5);
SamplerState ExtraSS1 : register(s6);
SamplerState ExtraSS2 : register(s7);
SamplerState ExtraSS3 : register(s8);
SamplerState ExtraSS4 : register(s9);
SamplerState ExtraSS5 : register(s10);
SamplerState ExtraSS6 : register(s11);
SamplerState ExtraSS7 : register(s12);
SamplerState ExtraSS8 : register(s13);
//SamplerState EnvironmentSmp : register(s14);//TODO



cbuffer DefaultShaderInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float4x4 WorldView;
    row_major float4x4 World;
    row_major float4x4 RelInv;//entity absolute position in translation component
    row_major float3x4 UVWTransform;
    uint UseSkeleton;
    uint UseBone;
    uint UseInstanceBuffer;
    float InstColourTint;
    float4 InstanceBatchMin;//w: instance normal alignment
    float4 InstanceBatchSize;//w: use instance id for rotation
    float4 InstanceScaleParams;//x:min, y:max, w:use instance normals
}
cbuffer DefaultShaderBoneVars : register(b1)
{
    row_major float3x4 BoneMatrices[256];
}
cbuffer DefaultShaderClothVars : register(b2)
{
    float4 ClothVertices[1024];
}
cbuffer DefaultShaderSceneVars : register(b3)
{
    GlobalWeatherParams GlobalWeather;
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint RenderMode;
    uint RenderModeIndex;
    uint RenderTexCoord;
}
cbuffer DefaultShaderMeshVars : register(b4)
{
    uint TextureStatus;
    uint TextureMode;
    uint MeshUVMode;
    uint MeshSkinMode;
    uint RescaleNormals;
    uint ParamsMapConfig;
    uint NormalMapConfig;
    uint NormalDoubleSided;
    uint DecalMode;
    uint ColourTintMode;
    float EmissiveMult;
    float BumpScale;
    float AlphaScale;
    float MeshSmoothness;
    float MeshMetallicity;
    float MeshParamsMult;
    float4 NoiseSettings;
    float4 TintSettings;
    float4 DecalMasks;
    float4 ParamsMasks;
    float4 MeshUVScaleOffset;
    row_major float3x4 MeshTransform;
    uint MeshTransformMode;
    uint MeshWindMode;
    float MeshWindHeight;
    float MeshWindAmount;
    uint MeshFoliageMode;
    uint MeshPadding1;
    uint MeshPadding2;
    uint MeshPadding3;
}
cbuffer DefaultShaderShadowmapVars : register(b5)
{
    CSMParams ShadowParams;
}


struct VS_INPUT_PCCT
{
    float4 Position : POSITION;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float2 Texcoord0 : TEXCOORD0;
};
struct VS_INPUT_PNCTX
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TANGENT;
};
struct VS_INPUT_PNCCCTTTX
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent : TANGENT;
};
struct VS_INPUT_PWWIIT
{
    float4 Position : POSITION;
    float4 BlendWeights0 : BLENDWEIGHTS0;
    float4 BlendWeights1 : BLENDWEIGHTS1;
    float4 BlendIndices0 : BLENDINDICES0;
    float4 BlendIndices1 : BLENDINDICES1;
    float2 Texcoord0 : TEXCOORD0;
};
struct VS_INPUT_PWWIINCTX
{
    float4 Position : POSITION;
    float4 BlendWeights0 : BLENDWEIGHTS0;
    float4 BlendWeights1 : BLENDWEIGHTS1;
    float4 BlendIndices0 : BLENDINDICES0;
    float4 BlendIndices1 : BLENDINDICES1;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TANGENT;
};
struct VS_INPUT_PWWIINCCCTTTX
{
    float4 Position : POSITION;
    float4 BlendWeights0 : BLENDWEIGHTS0;
    float4 BlendWeights1 : BLENDWEIGHTS1;
    float4 BlendIndices0 : BLENDINDICES0;
    float4 BlendIndices1 : BLENDINDICES1;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent : TANGENT;
};

struct VS_OUTPUT_FORWARD
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
    float3 Bitangent : TEXCOORD2;
    float4 CamRelPos : TEXCOORD3;
    float4 LightShadow : TEXCOORD4;
};
struct VS_OUTPUT_FORWARD_EX
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent : TEXCOORD3;
    float3 Bitangent : TEXCOORD4;
    float4 CamRelPos : TEXCOORD5;
    float4 LightShadow : TEXCOORD6;
};
struct VS_OUTPUT_DEFERRED
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
    float3 Bitangent : TEXCOORD2;
    float4 CamRelPos : TEXCOORD3;
};
struct VS_OUTPUT_DEFERRED_EX
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent : TEXCOORD3;
    float3 Bitangent : TEXCOORD4;
    float4 CamRelPos : TEXCOORD5;
};
struct VS_OUTPUT_SHADOW
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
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
struct InstanceRotation
{
    row_major float3x4 Rotation;
};
StructuredBuffer<InstanceData1> Instances1 : register(t0);
StructuredBuffer<InstanceData2> Instances2 : register(t1);
StructuredBuffer<InstanceRotation> InstanceRotations : register(t2);


float3 InstanceTransform(float4 pos, float4 vc0, float4 vc1, uint iid, float translation, float isnormal)
{
    if (MeshTransformMode > 0)
    {
        pos.xyz = mul(MeshTransform, float4(pos.xyz, translation));
    }
    if (UseSkeleton == 1)
    {
        float3x4 bm = BoneMatrices[UseBone % 255];
        pos.xyz = mul(bm, float4(pos.xyz, translation));
    }
    if (UseInstanceBuffer > 0)
    {
        if (UseInstanceBuffer == 1)//for EntityBatchInstance1
        {
            InstanceData1 inst = Instances1[iid];
            float3 ipos = inst.Transform._14_24_34;
            pos.xyz = mul(pos.xyz, (float3x3) inst.Transform);
            float3 updir = mul(float3(0, 0, 1), (float3x3) inst.Transform);
            float3 nxyz = (MeshFoliageMode == 1) ? updir : pos.xyz;
            if ((MeshWindMode != 0) && (GlobalWeather.WindEnabled == 1))
            {
                float sca = length(updir);
                float meshHeight = MeshWindHeight * sca;
                float3 windOffset = WindBendingMotion(ipos, pos.xyz, meshHeight, nxyz, GlobalWeather, NoiseMap, NoiseSS);
                pos.xyz += (translation == 0) ? 0 : windOffset * MeshWindAmount;
            }
            pos.xyz += ipos * translation;
            pos.xyz = (isnormal == 1) ? nxyz : pos.xyz;
        }
        else if (UseInstanceBuffer == 2)//for EntityBatchInstance2
        {
            InstanceData2 inst = Instances2[iid];
            float3 ixyz = (float3((inst.PosXY & 0xFFFF), (inst.PosXY >> 16) & 0xFFFF, (inst.PosZ_NormXY & 0xFFFF)) / 65535.0);
            float3 nxyz = (float3((inst.PosZ_NormXY >> 16) & 0xFF, (inst.PosZ_NormXY >> 24) & 0xFF, 0) / 255.0) * 2.0 - 1.0;
            nxyz.z = sqrt(saturate(1 - dot(nxyz.xy, nxyz.xy)));
            float sca = ((inst.ColorRGB_Scale >> 24) & 0xFF) / 255.0;
            sca = InstanceScaleParams.x + (InstanceScaleParams.y - InstanceScaleParams.x) * sca;
            uint id = (InstanceBatchSize.w == 1) ? (iid % 72) : (((inst.Ao_ID_Pad2 >> 8) & 0xFF) % 72);
            float3x3 rm = (float3x3) (InstanceRotations[id].Rotation);
            pos.xyz = mul(pos.xyz, rm);
            float3 vpos = pos.xyz * sca;
            float3 ipos = InstanceBatchMin.xyz + InstanceBatchSize.xyz * ixyz;
            pos.xyz = ((translation == 0) ? pos.xyz : vpos);
            float3 nalign = float3(0, 0, dot(pos.xy, nxyz.xy) * InstanceBatchMin.w);
            if ((MeshWindMode != 0) && (GlobalWeather.WindEnabled == 1))
            {
                float meshHeight = MeshWindHeight * sca;
                float3 windOffset = WindBendingMotion(ipos, vpos, meshHeight, nxyz, GlobalWeather, NoiseMap, NoiseSS);
                pos.xyz += (translation == 0) ? 0 : windOffset * MeshWindAmount;
            }
            pos.xyz += translation * (ipos - nalign);
            pos.xyz = ((isnormal == 1) && (InstanceScaleParams.w == 1)) ? nxyz : pos.xyz;
        }
        else if (UseInstanceBuffer == 101)//for ModelBatchInstance
        {
            InstanceData1 inst = Instances1[iid];
            //ParamW; //low byte: transform type: 0=normal, 1=box, 2=sphere, 3=capsule, 4=cylinder ... high bytes: rgb
            if (translation == 1.0)
            {
                if ((inst.ParamW & 0xFF) > 2)
                {
                    pos.xyz = pos.xyz * inst.ParamX + float3(0, inst.ParamY * pos.w, 0);
                }
                else
                {
                    pos.xyz = pos.xyz * float3(inst.ParamX, inst.ParamY, inst.ParamZ);
                }
            }
            pos.xyz = mul(pos.xyz, (float3x3) inst.Transform) + inst.Transform._14_24_34 * translation;
        }
    }
    else if ((MeshWindMode != 0) && (GlobalWeather.WindEnabled == 1))
    {
        float3 epos = RelInv._41_42_43;
        float3 motion = 0;
        float3 nxyz = pos.xyz;
        if (MeshWindMode == 4)//GTAIV mode
        {
            float3 offset = WindSimpleMotion(epos, pos.xyz, GlobalWeather, NoiseMap, NoiseSS);
            float amount = vc0.r; //TODO: properly choose wind amount per-vertex!
            motion = offset * amount * MeshWindAmount;
        }
        else if(MeshWindMode == 5)//GTAV mode
        {
            if (MeshWindHeight == 0)
            {
                float3 offset = WindSimpleMotion(epos, pos.xyz, GlobalWeather, NoiseMap, NoiseSS);
                float3 amount = vc1.rgb;
                motion = offset * amount * MeshWindAmount;
            }
            else
            {
                float3 updir = mul(float3(0, 0, 1), (float3x3) World);
                nxyz = (MeshFoliageMode == 1) ? updir : pos.xyz;
                float sca = length(updir);
                float meshHeight = MeshWindHeight * sca;
                float3 offset = WindBendingMotion(epos, pos.xyz, meshHeight, nxyz, GlobalWeather, NoiseMap, NoiseSS);
                //float3 offset = WindSimpleMotion(epos, pos.xyz, GlobalWeather, NoiseMap, NoiseSS);
                float3 amount = vc0.rrb * cos(vc0.g);
                motion = offset * amount * MeshWindAmount;
            }
        }
        else
        {
            if (MeshWindHeight == 0)
            {
                float3 offset = WindSimpleMotion(epos, pos.xyz, GlobalWeather, NoiseMap, NoiseSS);
                float amount = 0.5;//TODO: properly choose wind amount per-vertex!
                motion = offset * amount * MeshWindAmount;
            }
            else
            {
                float3 updir = mul(float3(0, 0, 1), (float3x3) World);
                nxyz = (MeshFoliageMode == 1) ? updir : pos.xyz;
                float sca = length(updir);
                float meshHeight = MeshWindHeight * sca;
                float3 offset = WindBendingMotion(epos, pos.xyz, meshHeight, nxyz, GlobalWeather, NoiseMap, NoiseSS);
                motion = offset * MeshWindAmount;
            }
        }
        pos.xyz += translation * mul((float3x3)World, motion);
        pos.xyz = (isnormal == 0) ? pos.xyz : nxyz;
    }
    if (ParamsMapConfig == 41)
    {
        //push vertices within the paramsmasks box down to oblivion
        float2 bmin = ParamsMasks.xy;
        float2 bmax = ParamsMasks.zw;
        float2 d1 = bmin - pos.xy;
        float2 d2 = pos.xy - bmax;
        float m1 = max(d1.x, d1.y);
        float m2 = max(d2.x, d2.y);
        float m3 = max(m1, m2);
        if (m3 < 0)
        {
            pos.z -= 10000.0;
        }
    }
    return pos.xyz;
}

float3 WorldTransform(float4 pos, float4 vc0, float4 vc1, uint iid)
{
    pos.xyz = InstanceTransform(pos, vc0, vc1, iid, 1, 0);
    return mul(float4(pos.xyz, 1), (float4x3) World);
}
float4 ScreenTransform(float4 pos, float4 vc0, float4 vc1, uint iid)
{
    pos.xyz = InstanceTransform(pos, vc0, vc1, iid, 1, 0);
    return mul(float4(pos.xyz, 1), WorldViewProj);
}
float3 NormalTransform(float3 inorm, float4 vc0, float4 vc1, uint iid)
{
    inorm = (RescaleNormals == 1) ? inorm * 2 - 1 : inorm;
    inorm = InstanceTransform(float4(inorm, 0), vc0, vc1, iid, 0, 1);
    return mul(mul(inorm, (float3x3) World), (float3x3) RelInv);
}
float4 TangentTransform(float4 itang, float4 vc0, float4 vc1, uint iid)
{
    if ((TextureStatus & 2) != 0)//NormalMap
    {
        float3 tang = (RescaleNormals == 1) ? itang.xyz * 2 - 1 : itang.xyz;
        tang = InstanceTransform(float4(tang, 0), vc0, vc1, iid, 0, 0);
        return float4(mul(mul(tang, (float3x3) World), (float3x3) RelInv), itang.w);
    }
    else
    {
        return float4(1, 0, 0, 1);
    }
}
float2 TexcoordTransform(float3 pos, float2 tc, uint iid)
{
    if (MeshUVMode > 0)
    {
        if (MeshUVMode == 2)
        {
            tc = pos.xy;
        }
        return tc * MeshUVScaleOffset.xy + MeshUVScaleOffset.zw;
    }
    else
    {
        return tc;
    }
}
float4 VertexColourTint(float4 vc0, uint iid)
{
    if (UseInstanceBuffer == 2)
    {
        InstanceData2 inst = Instances2[iid];
        uint c = inst.ColorRGB_Scale;
        vc0.rgb = float3((c) & 0xFF, (c >> 8) & 0xFF, (c >> 16) & 0xFF) / 255.0;
    }
    else if (UseInstanceBuffer == 101)//for ModelBatchInstance
    {
        InstanceData1 inst = Instances1[iid];
        uint c = inst.ParamW;
        //ParamW; //low byte: transform type: 0=normal, 1=box, 2=sphere, 3=capsule, 4=cylinder ... high bytes: rgb
        vc0.rgb = float3((c >> 8) & 0xFF, (c >> 16) & 0xFF, (c >> 24) & 0xFF) / 255.0;
    }
    else if (ColourTintMode == 1)
    {
        float4 tnt = TintMap.SampleLevel(TintSS, float2(vc0.b, InstColourTint), 0);
        vc0.rgb = (dot(tnt.rgb, tnt.rgb) != 0) ? tnt.rgb : (float3) 1;
    }
    return vc0;
}


float3 SkinTransform(float4 bw0, float4 bw1, float4 bi0, float4 bi1, float3 pos, float translation, float tangent)
{
    if (MeshTransformMode > 0)
    {
        pos.xyz = mul(MeshTransform, float4(pos.xyz, translation));
    }
    
    if (MeshSkinMode == 0)//4x bone transforms only
    {
        uint4 bu0 = (uint4) (bi0 * 255.002);
        float3x4 b0 = BoneMatrices[bu0.x];
        float3x4 b1 = BoneMatrices[bu0.y];
        float3x4 b2 = BoneMatrices[bu0.z];
        float3x4 b3 = BoneMatrices[bu0.w];
        float4 t0 = (b0[0] * bw0.x) + (b1[0] * bw0.y) + (b2[0] * bw0.z) + (b3[0] * bw0.w);
        float4 t1 = (b0[1] * bw0.x) + (b1[1] * bw0.y) + (b2[1] * bw0.z) + (b3[1] * bw0.w);
        float4 t2 = (b0[2] * bw0.x) + (b1[2] * bw0.y) + (b2[2] * bw0.z) + (b3[2] * bw0.w);
        float4 p = float4(pos, translation);
        pos = float3(dot(t0, p), dot(t1, p), dot(t2, p));
    }
    else if (MeshSkinMode == 1)//4x bone transforms, optional cloth transforms
    {
        uint4 bu0 = (uint4) (bi0 * 255.002);
        if (bu0.z > 254)
        {
            float3 cv0 = ClothVertices[bu0.w].xyz;
            float3 cv1 = ClothVertices[bu0.x].xyz;
            float3 cv2 = ClothVertices[bu0.y].xyz;
            float3 cd0 = cv0 - cv1;
            float3 cd2 = cv2 - cv1;
            float3 cc0 = normalize((cd0.yzx * cd2.zxy) - (cd0.zxy * cd2.yzx));
            float3 cw0 = (cv2 * bw0.x) + (cv1 * bw0.y) + (cv0 * bw0.z);
            float3 cw1 = cw0 + ((bw0.w - 0.5) * 0.1 * -cc0);
            float3 ct0 = (cc0.zxy * pos.yzx) - (cc0.yzx * pos.zxy);
            pos = (translation == 1) ? cw1 : (tangent == 1) ? ct0 : cc0;
        }
        else
        {
            float3x4 b0 = BoneMatrices[bu0.x];
            float3x4 b1 = BoneMatrices[bu0.y];
            float3x4 b2 = BoneMatrices[bu0.z];
            float3x4 b3 = BoneMatrices[bu0.w];
            float4 t0 = (b0[0] * bw0.x) + (b1[0] * bw0.y) + (b2[0] * bw0.z) + (b3[0] * bw0.w);
            float4 t1 = (b0[1] * bw0.x) + (b1[1] * bw0.y) + (b2[1] * bw0.z) + (b3[1] * bw0.w);
            float4 t2 = (b0[2] * bw0.x) + (b1[2] * bw0.y) + (b2[2] * bw0.z) + (b3[2] * bw0.w);
            float4 p = float4(pos, translation);
            pos = float3(dot(t0, p), dot(t1, p), dot(t2, p));
        }
    }
    else if (MeshSkinMode == 2)//8x bone transforms, optional cloth transforms
    {
        uint4 bu0 = (uint4)(bi0 * 255.002);
        uint4 bu1 = (uint4)(bi1 * 255.002);
        if (bu0.x > 254)
        {
            float3 cv0 = ClothVertices[bu0.y + (bu1.y * 256)].xyz;
            float3 cv1 = ClothVertices[bu0.z + (bu1.z * 256)].xyz;
            float3 cv2 = ClothVertices[bu0.w + (bu1.w * 256)].xyz;
            float3 cd0 = cv0 - cv1;
            float3 cd2 = cv2 - cv1;
            float3 cc0 = normalize((cd0.yzx * cd2.zxy) - (cd0.zxy * cd2.yzx));
            float3 cw0 = (cv2 * bw0.x) + (cv1 * bw0.y) + (cv0 * bw0.z);
            float3 cw1 = cw0 + ((bw0.w - 0.5) * 0.1 * -cc0);
            float3 ct0 = (cc0.zxy * pos.yzx) - (cc0.yzx * pos.zxy);
            pos = (translation == 1) ? cw1 : (tangent == 1) ? ct0 : -cc0;
        }
        else
        {
            float3x4 b0 = BoneMatrices[bu0.x];
            float3x4 b1 = BoneMatrices[bu0.y];
            float3x4 b2 = BoneMatrices[bu0.z];
            float3x4 b3 = BoneMatrices[bu0.w];
            float3x4 b4 = BoneMatrices[bu1.x];
            float3x4 b5 = BoneMatrices[bu1.y];
            float3x4 b6 = BoneMatrices[bu1.z];
            float3x4 b7 = BoneMatrices[bu1.w];
            float4 t0 = (b0[0] * bw0.x) + (b1[0] * bw0.y) + (b2[0] * bw0.z) + (b3[0] * bw0.w);
            float4 t1 = (b0[1] * bw0.x) + (b1[1] * bw0.y) + (b2[1] * bw0.z) + (b3[1] * bw0.w);
            float4 t2 = (b0[2] * bw0.x) + (b1[2] * bw0.y) + (b2[2] * bw0.z) + (b3[2] * bw0.w);
            float4 t3 = (b4[0] * bw1.x) + (b5[0] * bw1.y) + (b6[0] * bw1.z) + (b7[0] * bw1.w);
            float4 t4 = (b4[1] * bw1.x) + (b5[1] * bw1.y) + (b6[1] * bw1.z) + (b7[1] * bw1.w);
            float4 t5 = (b4[2] * bw1.x) + (b5[2] * bw1.y) + (b6[2] * bw1.z) + (b7[2] * bw1.w);
            float4 p = float4(pos, translation);
            pos = float3(dot(t0 + t3, p), dot(t1 + t4, p), dot(t2 + t5, p));
        }
    }
    
    return pos;
}
float3 SkinWorldTransform(float4 bw0, float4 bw1, float4 bi0, float4 bi1, float4 pos)
{
    pos.xyz = SkinTransform(bw0, bw1, bi0, bi1, pos.xyz, 1, 0);
    return mul(float4(pos.xyz, 1), (float4x3) World);
}
float4 SkinScreenTransform(float4 bw0, float4 bw1, float4 bi0, float4 bi1, float4 pos)
{
    pos.xyz = SkinTransform(bw0, bw1, bi0, bi1, pos.xyz, 1, 0);
    return mul(float4(pos.xyz, 1), WorldViewProj);
}
float3 SkinNormalTransform(float4 bw0, float4 bw1, float4 bi0, float4 bi1, float3 inorm)
{
    inorm = (RescaleNormals == 1) ? inorm * 2 - 1 : inorm;
    inorm = SkinTransform(bw0, bw1, bi0, bi1, inorm, 0, 0);
    return mul(mul(inorm, (float3x3) World), (float3x3) RelInv);
}
float4 SkinTangentTransform(float4 bw0, float4 bw1, float4 bi0, float4 bi1, float4 itang)
{
    if ((TextureStatus & 2) != 0)//NormalMap
    {
        float3 tang = (RescaleNormals == 1) ? itang.xyz * 2 - 1 : itang.xyz;
        tang = SkinTransform(bw0, bw1, bi0, bi1, tang, 0, 1);
        return float4(mul(mul(tang, (float3x3) World), (float3x3) RelInv), itang.w);
    }
    else
    {
        return float4(1, 0, 0, 1);
    }
}




float3 GetBitangent(float3 norm, float4 tang)
{
    //return cross(tang.xyz, norm) * tang.w;
    return cross(tang.xyz, norm) * ((tang.w == 0) ? 1 : tang.w);
}
float4 GetAlbedo(float2 tc, float4 vc)
{
    float4 c = vc;
    if ((TextureStatus & 1) != 0)//AlbedoMap 
    {
        c = AlbedoMap.Sample(AlbedoSS, tc);
    }
    if (UseInstanceBuffer == 2)
    {
        if (ColourTintMode == 0)
        {
            float3 t = lerp(1, vc.rgb, vc.a);//TODO: fix this!!
            c.rgb = saturate(c.rgb * t + vc.rgb * vc.a);
        }
    }
    if (ColourTintMode == 1)
    {
        c.rgb *= vc.rgb;
    }
    else if (ColourTintMode == 2)
    {
        float4 ct = 0;
        if (c.r > 0) ct += TintMap.SampleLevel(TintSS, float2(TintSettings.r, TintSettings.a), 0) * c.r;
        if (c.g > 0) ct += TintMap.SampleLevel(TintSS, float2(TintSettings.g, TintSettings.a), 0) * c.g;
        if (c.b > 0) ct += TintMap.SampleLevel(TintSS, float2(TintSettings.b, TintSettings.a), 0) * c.b;
        ct.a = c.a;//max(ct.a*c.a, c.a);
        c = ct;//c = lerp(float4(1, 1, 1, 1), float4(ct.rgb, 1), ct.a);
    }
    if (AlphaScale == 0)//disable texture/vertex alpha
    {
        c.a = 1;
    }
    return c;
}
float4 GetAlbedoEx(float2 tc0, float2 tc1, float2 tc2, float4 vc0, float4 vc1, float4 vc2)
{
    if (TextureMode == 2)//2-layer albedo, using second texcoord and blended by alpha
    {
        float4 c1 = ((TextureStatus & 32) != 0) ? ExtraMap1.Sample(ExtraSS1, tc1) : (float4)0;
        float4 c0 = (c1.a < 1) ? GetAlbedo(tc0, vc0) : (float4)1;
        float4 c = lerp(c0, c1, c1.a);
        c.a = c0.a;
        return c;
    }
    else
    {
        return GetAlbedo(tc0, vc0);
    }
}
float4 GetNormal(float2 tc, float3 vnorm, float3 vtang, float3 vbitang, float3 camrel)
{
    vnorm = normalize(vnorm);
    vtang = normalize(vtang);
    vbitang = normalize(vbitang);
    if (NormalDoubleSided == 1)
    {
        float3 camdir = normalize(camrel);
        if (dot(camdir, vnorm) > 0)
        {
            vnorm = -vnorm;
            vbitang = -vbitang;
        }
    }
    if (ParamsMapConfig == 50)
    {
        vbitang = -vbitang;
    }
    
    float4 norm;
    if ((TextureStatus & 2) != 0)//NormalMap
    {
        float4 nmv = NormalMap.Sample(NormalSS, tc);
        if (NormalMapConfig == 0)
        {
            norm.xyz = NormalMapping(nmv.xy, BumpScale, vnorm, vtang, vbitang);
        }
        else if (NormalMapConfig == 50)
        {
            norm.xyz = NormalMapping(nmv.xy, BumpScale, vnorm, vbitang, vtang);
        }
        else if (NormalMapConfig == 7701)
        {
            norm.xyz = NormalMapping(nmv.xy, BumpScale, float3(0, 0, 1), float3(1, 0, 0), float3(0, 1, 0));
        }
        else //if (NormalMapConfig >= 1)
        {
            norm.xyz = (NormalMapConfig == 2) ? (nmv.xzy * 2 - 1) :
                                                (nmv.xyz * 2 - 1);
        }
        //else
        //{
        //    norm.xyz = nmv.xyz;
        //}
        norm.w = nmv.w;
    }
    else
    {
        norm.xyz = vnorm;
        norm.w = 0;
    }
    
    return norm;
}
float4 GetNormalEx(float2 tc0, float2 tc1, float2 tc2, float4 vc0, float4 vc1, float4 vc2, float3 vnorm, float3 vtang, float3 vbitang, float3 camrel)
{
    
    return GetNormal(tc0, vnorm, vtang, vbitang, camrel);
}
float4 GetParams(float2 tc, float4 vc, float4 norm)
{
    //output: smoothness, metallicity, AO
    
    if ((TextureStatus & 4) != 0)//ParamsMap
    {
        float4 p = ParamsMap.Sample(ParamsSS, tc);
        
        return saturate(
                (ParamsMapConfig == 00) ? p.xyzw * float4( 1, 1, 0, 0) + float4(0, 0, 1, 1) : //r:smoothness, g:metal
                (ParamsMapConfig == 01) ? p.xyzw * float4(-1, 1, 0, 0) + float4(1, 0, 1, 1) : //r:roughness, g:metal
                (ParamsMapConfig == 04) ? float4((p.x * ParamsMasks.x + p.y * ParamsMasks.y + p.z * ParamsMasks.z) * MeshParamsMult, 0, 0, 0) + float4(MeshSmoothness, MeshMetallicity, 1, 1) :
                (ParamsMapConfig == 05) ? p.xyzw * float4(MeshParamsMult, 0, 0, 0) + float4(MeshSmoothness, MeshMetallicity, 1, 1) : 
                (ParamsMapConfig == 10) ? p.yxzw * float4(-1, 1, 0, 0) + float4(1, 0, 1, 1) : //r:metal, g:roughness, b:?, a:?
                (ParamsMapConfig == 11) ? p.xyzw * float4(-1, 0, 0, 0) + float4(1, 0, 1, 1) : //r:roughness
                (ParamsMapConfig == 12) ? p.yxzw * float4( 1, 0, 0, 0) + float4(0, 0, 1, 1) : //r:?, g:smoothness
                p.xyzw);
    }
    else
    {
        return 
            (ParamsMapConfig == 50) ? float4(norm.w==1?0:norm.w, MeshMetallicity, 1.0, 1.0) :
            float4(MeshSmoothness, MeshMetallicity, 1.0, 1.0);
    }
}
float4 GetParamsEx(float2 tc0, float2 tc1, float2 tc2, float4 vc0, float4 vc1, float4 vc2, float4 norm)
{
    
    return GetParams(tc0, vc0, norm);
}
float4 GetIrradiance(float2 tc, float4 vc, float4 spec)
{
    //ambient 1, ambient 2, emissive
    
    float amb2 = ((ParamsMapConfig == 4) || (ParamsMapConfig == 5)) ? vc.g : 0;
    
    return float4(1, amb2, EmissiveMult, 1);
}
float4 GetIrradianceEx(float2 tc0, float2 tc1, float2 tc2, float4 vc0, float4 vc1, float4 vc2, float4 spec)
{
    
    return GetIrradiance(tc0, vc0, spec);
}
float4 GetAlphas(float2 tc, float4 vc, float4 diff)
{
    //albedo, normal, params, irradiance (multipliers/masks)
    float a;
    if (DecalMode == 0)
    {
        //a = pow(saturate(diff.a), 0.25);
        a = saturate(diff.a * 5);
        if (a <= 0)
        {
            discard;
        }
        return (float4) a;
    }
    else
    {
        a = (diff.a * vc.a);
        if (a <= 0)
        {
            discard;
        }
        return DecalMasks * a;
    }
}
float4 GetAlphasEx(float2 tc0, float2 tc1, float2 tc2, float4 vc0, float4 vc1, float4 vc2, float4 diff)
{
    
    return GetAlphas(tc0, vc0, diff);
}

