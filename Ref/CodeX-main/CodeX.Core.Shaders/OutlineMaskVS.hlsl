

cbuffer OutlineInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float3x4 MeshTransform;
    float4 OutlineColour;
    uint UseSkeleton;
    uint UseBone;
    uint UseLightType;
    uint UseInstanceBuffer;
    uint MeshTransformMode;
    uint InstUnused1;
    uint InstUnused2;
    uint InstUnused3;
    float3 LightPosition;
    float LightRange;
    float3 LightDirection;
    float LightExtent;
    float3 LightTangentX;
    float LightAngle1;
    float3 LightTangentY;
    float LightAngle2;
}
cbuffer OutlineBoneVars : register(b1)
{
    row_major float3x4 BoneMatrices[256];
}

struct InstanceData1
{
    row_major float3x4 Transform;
    float ParamX;
    float ParamY;
    float ParamZ;
    uint ParamW;
};
StructuredBuffer<InstanceData1> Instances1 : register(t0);




float4 InstanceTransform(float4 pos, uint iid, float translation)
{
    if (MeshTransformMode > 0)
    {
        if (translation == 1)
        {
            pos.xyz = mul(MeshTransform, float4(pos.xyz, translation));
        }
    }
    if (UseLightType == 2)//spot
    {
        float arads = LightAngle2;
        float3 tpos = (pos.xyz * sin(arads)) + float3(0, 0, pos.w * cos(arads));
        float3 cpos = ((pos.w > 0) ? normalize(tpos) : tpos) * LightRange;
        pos.xyz = (cpos.x * LightTangentX) + (cpos.y * LightTangentY) + (cpos.z * LightDirection) + LightPosition;
    }
    else if (UseLightType == 3)//point
    {
        float3 cpos = pos.xyz * LightRange;
        pos.xyz = cpos + LightPosition;
    }
    else if (UseLightType == 4)//capsule
    {
        float3 ext = float3(0, LightExtent, 0);
        float3 cpos = pos.xyz * LightRange + ext * (pos.w * 2 - 1);
        pos.xyz = (cpos.x * LightTangentX) + (cpos.z * LightTangentY) + (cpos.y * LightDirection) + LightPosition;
    }
    if (UseSkeleton == 1)
    {
        float3x4 bm = BoneMatrices[UseBone % 255];
        pos.xyz = mul(bm, float4(pos.xyz, translation));
    }
    if (UseInstanceBuffer == 101)//for ModelBatchInstance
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
    return pos;
}
float4 ScreenTransform(float4 pos, uint iid)
{
    pos = InstanceTransform(pos, iid, 1);
    return mul(float4(pos.xyz, 1), WorldViewProj);
}


float4 main(float4 pos : POSITION, uint iid : SV_InstanceID) : SV_POSITION
{
    return ScreenTransform(pos, iid);
}
