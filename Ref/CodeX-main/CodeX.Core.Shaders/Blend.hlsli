#include "Light.hlsli"
#include "Weather.hlsli"

Texture2D<float4> AlbedoMap0 : register(t0);
Texture2D<float4> AlbedoMap1 : register(t1);
Texture2D<float4> AlbedoMap2 : register(t2);
Texture2D<float4> AlbedoMap3 : register(t3);
Texture2D<float4> NormalMap0 : register(t4);
Texture2D<float4> NormalMap1 : register(t5);
Texture2D<float4> NormalMap2 : register(t6);
Texture2D<float4> NormalMap3 : register(t7);
Texture2D<float4> ParamsMap0 : register(t8);
Texture2D<float4> ParamsMap1 : register(t9);
Texture2D<float4> ParamsMap2 : register(t10);
Texture2D<float4> ParamsMap3 : register(t11);
Texture2D<float4> MasksMap : register(t12);
Texture2D<float4> LODColourMap : register(t13);
Texture2D<float4> LODNormalMap : register(t14);
//Texture2D<float4> HeightMap : register(t15);
SamplerState AlbedoSS0 : register(s0);
SamplerState AlbedoSS1 : register(s1);
SamplerState AlbedoSS2 : register(s2);
SamplerState AlbedoSS3 : register(s3);
SamplerState NormalSS0 : register(s4);
SamplerState NormalSS1 : register(s5);
SamplerState NormalSS2 : register(s6);
SamplerState NormalSS3 : register(s7);
SamplerState ParamsSS0 : register(s8);
SamplerState ParamsSS1 : register(s9);
SamplerState ParamsSS2 : register(s10);
SamplerState ParamsSS3 : register(s11);
SamplerState MasksSS : register(s12);
SamplerState LODColourSS : register(s13);
SamplerState LODNormalSS : register(s14);
//SamplerState HeightSS : register(s15);

Texture2D Shadowmap : register(t15);
SamplerComparisonState ShadowmapSampler : register(s15);

cbuffer DefaultShaderInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float4x4 WorldView;
    row_major float4x4 World;
    row_major float4x4 RelInv;
    row_major float3x4 UVWTransform;
    uint UseSkeleton;
    uint UseBone;
    uint UseInstanceBuffer;
    float InstColourTint;
    float4 InstanceBatchMin;
    float4 InstanceBatchSize;
    float4 InstanceScaleParams;
}
cbuffer DefaultShaderSceneVars : register(b1)
{
    GlobalWeatherParams GlobalWeather;
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint RenderMode;
    uint RenderModeIndex;
    uint RenderTexCoord;
}
cbuffer DefaultShaderShadowmapVars : register(b3)
{
    CSMParams ShadowParams;
}

cbuffer BlendShaderMeshVars : register(b2)
{
    float4 BumpScales;
    float4 UVScaleOffset;
    float4 UVIndices;
    float4 UVLookupIndex;
    float4 LODColourLevels;
    float4 LODColourBlends;
    float4 HBBScales;
    float4 HBBOffsets;
    row_major float3x4 MeshTransform;
    uint MeshTransformMode;
    uint MeshUnused1;
    uint MeshUnused2;
    uint MeshUnused3;
    uint RescaleNormals;
    uint BlendMode;
    uint DecalMode;
    uint MasksMode;
}


struct VS_INPUT_PT
{
    float4 Position : POSITION;
    float2 Texcoord0 : TEXCOORD0;
};
struct VS_INPUT_PNCCTTTTTTXX
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float2 Texcoord3 : TEXCOORD3;
    float2 Texcoord4 : TEXCOORD4;
    float2 Texcoord5 : TEXCOORD5;
    float4 Tangent0 : TANGENT0;
    float4 Tangent1 : TANGENT1;
};

struct VS_OUTPUT_FORWARD
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent0 : TEXCOORD3;
    float4 Tangent1 : TEXCOORD4;
    float3 Bitangent0 : TEXCOORD5;
    float3 Bitangent1 : TEXCOORD6;
    float4 CamRelPos : TEXCOORD7;
    float4 LightShadow : TEXCOORD8;
};
struct VS_OUTPUT_DEFERRED
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float4 Colour2 : COLOR2;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
    float2 Texcoord2 : TEXCOORD2;
    float4 Tangent0 : TEXCOORD3;
    float4 Tangent1 : TEXCOORD4;
    float3 Bitangent0 : TEXCOORD5;
    float3 Bitangent1 : TEXCOORD6;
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


struct MaterialParams
{
    float4 Albedo;
    float3 Normal;
    float AmbientOcclusion;
    float Smoothness;
    float Metallicity;
    float Emissive;
    float Ambient2;
};


float3 WorldTransform(float3 pos)
{
    if (MeshTransformMode > 0)
    {
        pos = mul(MeshTransform, float4(pos, 1));
    }
    return mul(float4(pos, 1), (float4x3) World);
}
float4 ScreenTransform(float3 pos)
{
    if (MeshTransformMode > 0)
    {
        pos = mul(MeshTransform, float4(pos, 1));
    }
    return mul(float4(pos, 1), WorldViewProj);
}
float3 NormalTransform(float3 inorm)
{
    return mul((RescaleNormals == 1) ? inorm * 2 - 1 : inorm, (float3x3) World);
}
float4 Tangent0Transform(float4 itang)
{
    return float4(mul((RescaleNormals == 1) ? itang.xyz * 2 - 1 : itang.xyz, (float3x3) World), itang.w);
}
float4 Tangent1Transform(float4 itang)
{
    return (BlendMode >= 50) ? itang : 
        float4(mul((RescaleNormals == 1) ? itang.xyz * 2 - 1 : itang.xyz, (float3x3) World), itang.w);
}


float3 GetBitangent(float3 norm, float4 tang, float2 tca, float tcb)
{
    return ((BlendMode >= 12) && (BlendMode < 50)) ? float3(tca, tcb) : cross(tang.xyz, norm) * tang.w;
}
float4 GetAlphas(float2 tc, float4 diff)
{
    //albedo, normal, params, irradiance (multipliers/masks)
    
    return float4(diff.a, diff.a, diff.a, diff.a); //TODO
}


float2 Blend2(float2 c0, float2 c1, float2 c2, float2 c3, float4 bf)
{
    return c0 * bf.x + c1 * bf.y + c2 * bf.z + c3 * bf.w;
}
float3 Blend3(float3 c0, float3 c1, float3 c2, float3 c3, float4 bf)
{
    return c0 * bf.x + c1 * bf.y + c2 * bf.z + c3 * bf.w;
}
float4 Blend4(float4 c0, float4 c1, float4 c2, float4 c3, float4 bf)
{
    return c0*bf.x + c1*bf.y + c2*bf.z + c3*bf.w;
}
float4 GetBlendFactors(float4 masks, float4 h)
{
    masks.a = saturate(1 - (masks.r + masks.g + masks.b));
    float4 f = masks * (h + HBBOffsets) * HBBScales;
    
    float hbbrange = 0.1;//height blend range - TODO: use individual layer blend values?
    float fs = max(max(f.r, f.g), max(f.b, f.a)) - hbbrange;
    f = max(f - fs, 0);
    float4 bf = f / dot(f, 1);
    
    return bf;
}
float2 GetLookupUV(float2 tc0, float2 tc1, float2 tc2)
{
    return 
      (UVLookupIndex.x == 1) ? tc0
    : (UVLookupIndex.x == 2) ? tc1
    : (UVLookupIndex.x == 3) ? tc2 : tc0;
}
float2 GetScaledUV(float2 tc0, float2 tc1, float2 tc2, uint layer)
{
    float uvindex = UVIndices[layer];
    return
      (uvindex == 1) ? tc0 * UVScaleOffset.xy + UVScaleOffset.zw
    : (uvindex == 2) ? tc1
    : (uvindex == 3) ? tc2 : tc0 * UVScaleOffset.xy + UVScaleOffset.zw;
}
float3 LayerNormal(float4 nmv, float3 vn, float4 vt0, float4 vt1, float3 vb0, float3 vb1, float3 ln, uint layer)
{
    float strength = BumpScales[layer];
    float uvindex = UVIndices[layer];
    float3 tang = (uvindex == 1) ? vt0.xyz : vt1.xyz;
    float3 bita = (uvindex == 1) ? vb0.xyz : vb1.xyz;
    vn = ln; //normalize(lerp(vn, ln, LODColourBlends[layer])); //presumably something controls blending this
    return NormalMapping(nmv.xy, strength, vn, tang, bita);
}
float4 ColourTint0(float4 c, float4 l, float4 p, uint layer)
{
    float b = LODColourBlends[layer];
    float i = LODColourLevels[layer];
    float f = saturate(p.w * b);
    float4 t = l; //l * saturate(l * i); //this still doesn't seem exactly right
    return lerp(c, t, f);
}
float4 ColourTint4(float4 vc0)
{
    //used in vertex shader for BlendMode 4
    float4 c = 1;
    if (BlendMode == 4)
    {
        c = LODColourMap.SampleLevel(LODColourSS, float2(vc0.b, LODColourLevels.x), 0);
    }
    return c;
}

MaterialParams GetMaterial0(VS_OUTPUT_DEFERRED input)
{
    float4 vc0 = input.Colour0;
    float4 vc1 = input.Colour1;
    float2 tc0 = input.Texcoord0;
    float2 tc1 = input.Texcoord1;
    float2 tc2 = input.Texcoord2;
    float3 vn = input.Normal;
    float4 vt0 = input.Tangent0;
    float3 vb0 = input.Bitangent0;
    float4 vt1 = input.Tangent1;
    float3 vb1 = input.Bitangent1;
    
    float2 lookupUV = GetLookupUV(tc0, tc1, tc2);
    float2 uv0 = GetScaledUV(tc0, tc1, tc2, 0);
    float2 uv1 = GetScaledUV(tc0, tc1, tc2, 1);
    float2 uv2 = GetScaledUV(tc0, tc1, tc2, 2);
    float2 uv3 = GetScaledUV(tc0, tc1, tc2, 3);

    float4 p0 = ParamsMap0.Sample(ParamsSS0, uv0);
    float4 p1 = ParamsMap1.Sample(ParamsSS1, uv1);
    float4 p2 = ParamsMap2.Sample(ParamsSS2, uv2); //z=height
    float4 p3 = ParamsMap3.Sample(ParamsSS3, uv3); //w=tint amount

    float4 h = float4(p0.z, p1.z, p2.z, p3.z);
    float4 mm = float4(MasksMap.Sample(MasksSS, lookupUV).rgb, 0);
    float4 mb = lerp(mm, float4(vc0.xyz, vc1.r), vc0.a);//blend between using masks map and vertex colour for blending
    float4 bf = GetBlendFactors(mb, h);
    
    float4 lc = LODColourMap.Sample(LODColourSS, tc0);
    float3 ln = NormalMapping(LODNormalMap.Sample(LODNormalSS, tc0).xy, 1.0, vn, vt0.xyz, vb0);
    
    float4 a0 = (bf.x > 0) ? ColourTint0(AlbedoMap0.Sample(AlbedoSS0, uv0), lc, p0, 0) : (float4) 1;
    float4 a1 = (bf.y > 0) ? ColourTint0(AlbedoMap1.Sample(AlbedoSS1, uv1), lc, p1, 1) : (float4) 1;
    float4 a2 = (bf.z > 0) ? ColourTint0(AlbedoMap2.Sample(AlbedoSS2, uv2), lc, p2, 2) : (float4) 1;
    float4 a3 = (bf.w > 0) ? ColourTint0(AlbedoMap3.Sample(AlbedoSS3, uv3), lc, p3, 3) : (float4) 1;
    float3 n0 = (bf.x > 0) ? LayerNormal(NormalMap0.Sample(NormalSS0, uv0), vn, vt0, vt1, vb0, vb1, ln, 0) : float3(0, 0, 1);
    float3 n1 = (bf.y > 0) ? LayerNormal(NormalMap1.Sample(NormalSS1, uv1), vn, vt0, vt1, vb0, vb1, ln, 1) : float3(0, 0, 1);
    float3 n2 = (bf.z > 0) ? LayerNormal(NormalMap2.Sample(NormalSS2, uv2), vn, vt0, vt1, vb0, vb1, ln, 2) : float3(0, 0, 1);
    float3 n3 = (bf.w > 0) ? LayerNormal(NormalMap3.Sample(NormalSS3, uv3), vn, vt0, vt1, vb0, vb1, ln, 3) : float3(0, 0, 1);
    
    float4 p = Blend4(p0, p1, p2, p3, bf);
    float4 a = Blend4(a0, a1, a2, a3, bf);
    float3 n = Blend3(n0, n1, n2, n3, bf);
    
    a.a = 1;
    //a.rgba = mm;
    
    MaterialParams m;
    m.Albedo = a;
    m.Normal = normalize(n);
    m.AmbientOcclusion = 1;//saturate(p.r);//1;//
    m.Smoothness = saturate(1 - p.g); //0.3;//
    m.Metallicity = 0.0;
    m.Emissive = 0;
    m.Ambient2 = 0;
    
    return m;
}

MaterialParams GetMaterial1(VS_OUTPUT_DEFERRED input)
{
    float4 vc0 = input.Colour0;
    float4 vc1 = input.Colour1;
    float4 vc2 = input.Colour2;
    float2 tc0 = input.Texcoord0;
    float2 tc1 = input.Texcoord1;
    float2 tc2 = input.Texcoord2;
    float3 vn = input.Normal;
    float4 vt0 = input.Tangent0;
    float3 vb0 = input.Bitangent0;
    float4 vt1 = input.Tangent1;
    float3 vb1 = input.Bitangent1;

    
    float4 ms = (MasksMode == 1) ? MasksMap.Sample(MasksSS, tc1) : vc1;
    float4 bf = (BlendMode == 2) ? (ms * (1 - vc0.a) + vc1 * vc0.a) : ms;
    
    float4 c1 = AlbedoMap0.Sample(AlbedoSS0, tc0);
    float4 c2 = AlbedoMap1.Sample(AlbedoSS1, tc0);
    float4 c3 = AlbedoMap2.Sample(AlbedoSS2, tc0);
    float4 c4 = AlbedoMap3.Sample(AlbedoSS3, tc0);
    float4 t1, t2, tv;
    t1 = c1 * (1 - bf.b) + c2 * bf.b;
    t2 = c3 * (1 - bf.b) + c4 * bf.b;
    tv = t1 * (1 - bf.g) + t2 * bf.g;
    float4 a = tv;
    float3 n;
    if (BumpScales.x == 0)
    {
        n = vn;
    }
    else
    {
        float4 b1 = NormalMap0.Sample(NormalSS0, tc0);
        float4 b2 = NormalMap1.Sample(NormalSS1, tc0);
        float4 b3 = NormalMap2.Sample(NormalSS2, tc0);
        float4 b4 = NormalMap3.Sample(NormalSS3, tc0);
        float4 n1, n2, nv;
        n1 = b1 * (1 - bf.b) + b2 * bf.b;
        n2 = b3 * (1 - bf.b) + b4 * bf.b;
        nv = n1 * (1 - bf.g) + n2 * bf.g;
        n = NormalMapping(nv.xy, BumpScales.x, vn, vt0.xyz, vb0);
    }
    
    if (BlendMode == 4)//tinting mode
    {
        a.rgb *= vc2.rgb;
    }
    
    a.a = 1.0;
    
    MaterialParams m;
    m.Albedo = a;
    m.Normal = normalize(n);
    m.AmbientOcclusion = 1;
    m.Smoothness = 0.0;
    m.Metallicity = 0.0;
    m.Emissive = 0;
    m.Ambient2 = input.Colour0.g;
    
    return m;
}

MaterialParams GetMaterial2(VS_OUTPUT_DEFERRED input)
{
    float2 tc0 = input.Texcoord0;
    float2 tc1 = input.Texcoord1;
    float2 tc2 = input.Texcoord2;
    float3 vb0 = input.Bitangent0;
    float3 vb1 = input.Bitangent1;
    float2 tc3 = vb0.xy;
    float2 tc4 = vb1.xy;
    float2 tc5 = float2(vb0.z, vb1.z);
    
    float4 c0 = AlbedoMap0.Sample(AlbedoSS0, tc0);
    float4 c1 = AlbedoMap1.Sample(AlbedoSS1, tc1);
    float4 c2 = (BlendMode >= 13) ? AlbedoMap2.Sample(AlbedoSS2, tc2) : 0;
    float4 c3 = (BlendMode >= 14) ? AlbedoMap3.Sample(AlbedoSS3, tc3) : 0;
    float4 a = c0;
    if (BlendMode == 12)//2 layer
    {
        a = lerp(c0, c1, tc2.g);
    }
    else if (BlendMode == 13)//3 layer
    {
        a = lerp(lerp(c0, c1, tc3.g), c2, tc4.r);
    }
    else if (BlendMode == 14)//4 layer
    {
        a = lerp(lerp(lerp(c0, c1, tc4.g), c2, tc5.r), c3, tc5.g);
    }
    
    a.a = 1;
    
    MaterialParams m;
    m.Albedo = a;
    m.Normal = normalize(input.Normal);
    m.AmbientOcclusion = 1;
    m.Smoothness = 0.0;
    m.Metallicity = 0.0;
    m.Emissive = 0;
    m.Ambient2 = input.Colour0.g;
    
    return m;
}

MaterialParams GetMaterial3(VS_OUTPUT_DEFERRED input)
{
    float3 vn = input.Normal;
    float4 vt0 = input.Tangent0;
    float4 vt1 = input.Tangent1;
    float3 vb0 = input.Bitangent0;
    float4 vc0 = input.Colour0;
    float4 vc1 = input.Colour1;
    float2 tc0 = input.Texcoord0;
    
    
    float4 c0 = (vc0.x > 0) ? AlbedoMap0.Sample(AlbedoSS0, tc0) : 0;
    float4 c1 = (vc0.y > 0) ? AlbedoMap1.Sample(AlbedoSS1, tc0) : 0;
    float4 c2 = (vc0.z > 0) ? AlbedoMap2.Sample(AlbedoSS2, tc0) : 0;
    float4 c3 = (vc0.w > 0) ? AlbedoMap3.Sample(AlbedoSS3, tc0) : 0;
    float4 c4 = (vc1.x > 0) ? NormalMap0.Sample(NormalSS0, tc0) : 0;
    float4 c5 = (vc1.y > 0) ? NormalMap1.Sample(NormalSS1, tc0) : 0;
    float4 n0 = (vc0.x > 0) ? NormalMap2.Sample(NormalSS2, tc0) : 0;
    float4 n1 = (vc0.y > 0) ? NormalMap3.Sample(NormalSS3, tc0) : 0;
    float4 n2 = (vc0.z > 0) ? ParamsMap0.Sample(ParamsSS0, tc0) : 0;
    float4 n3 = (vc0.w > 0) ? ParamsMap1.Sample(ParamsSS1, tc0) : 0;
    float4 n4 = (vc1.x > 0) ? ParamsMap2.Sample(ParamsSS2, tc0) : 0;
    float4 n5 = (vc1.y > 0) ? ParamsMap3.Sample(ParamsSS3, tc0) : 0;
    float4 cb = LODColourMap.Sample(LODColourSS, tc0);
    float4 nb = LODNormalMap.Sample(LODNormalSS, tc0);

    n0.w = (n0.w == 1) ? 0 : n0.w;
    n1.w = (n1.w == 1) ? 0 : n1.w;
    n2.w = (n2.w == 1) ? 0 : n2.w;
    n3.w = (n3.w == 1) ? 0 : n3.w;
    n4.w = (n4.w == 1) ? 0 : n4.w;
    n5.w = (n5.w == 1) ? 0 : n5.w;
    nb.w = (nb.w == 1) ? 0 : nb.w;
    
    
    float bb = saturate(1 - (vc0.x + vc0.y + vc0.z + vc0.w + vc1.x + vc1.y));
    float4 a = cb*bb + c0*vc0.x + c1*vc0.y + c2*vc0.z + c3*vc0.w + c4*vc1.x + c5*vc1.y;
    float4 n = nb*bb + n0*vc0.x + n1*vc0.y + n2*vc0.z + n3*vc0.w + n4*vc1.x + n5*vc1.y;

    a *= vt1;
    a.a = 1;

    
    float3 nm = NormalMapping(n.xy, BumpScales.x, vn, vt0.xyz, vb0);
    
    
    
    MaterialParams m;
    m.Albedo = saturate(a);
    m.Normal = nm;
    m.AmbientOcclusion = 1;
    m.Smoothness = n.w;
    m.Metallicity = 0.0;
    m.Emissive = 0;
    m.Ambient2 = 0;
    
    return m;
}


MaterialParams GetMaterial(VS_OUTPUT_DEFERRED input)
{
    if (BlendMode >= 50)
    {
        return GetMaterial3(input);
    }
    else if (BlendMode >= 12)
    {
        return GetMaterial2(input);
    }
    else if (BlendMode > 0) //&&(BlendMode<5)
    {
        return GetMaterial1(input);
    }
    else
    {
        return GetMaterial0(input);
    }
}