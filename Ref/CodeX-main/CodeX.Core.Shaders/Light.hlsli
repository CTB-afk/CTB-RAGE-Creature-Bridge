

struct LIGHTVS_OUTPUT
{
    float4 Pos : SV_POSITION;
    float4 Screen : TEXCOORD0;
};


struct GeneralLightParams
{
    row_major float4x4 ViewProj;
    row_major float4x4 ViewProjInv;
    float4 CameraPos;
    uint EnableShadows;
    uint EnableEnvMap;
    uint EnablePad0;
    uint EnablePad1;
    float2 SSAOOffset; //half-texel offset for sampling SSAO texture
    uint SampleCount; //for MSAA
    float SampleMult; //for MSAA
};

struct EntityLightParams
{
    float3 Position;
    float Intensity;
    float3 Colour;
    float Range;
    float3 Direction;
    float Power;
    float3 TangentX;
    float Angle1;
    float3 TangentY;
    float Angle2;
    float3 Extent;
    uint Type;
    float4 CullingPlane;
    uint ShadowSampleCount;
    float ShadowSampleOffset;
    float ShadowSampleBias;
    float ShadowNearClip;
};

struct AmbientLightParams
{
    float4 Colour1;
    float4 Colour2;
    float4 Colour3;
    float4 Colour4;
    float4 BasisX;
    float4 BasisY;
    float4 BasisZ;
};

struct DirectionalLightParams
{
    float4 Direction;
    float4 Colour;
    float4 Ambient;
};

struct GlobalLightParams
{
    DirectionalLightParams Dir;
    AmbientLightParams Amb;
};

struct CSMParams
{
    float4 CamScenePos; //in shadow scene coords
    row_major float4x4 CamSceneView;
    row_major float4x4 LightView;
    float4 LightDir;
    float4 CascadeOffsets[8];
    float4 CascadeScales[8];
    float4 CascadeDepths[8]; //in scene eye space
    int CascadeCount;
    int CascadeVisual;
    int PCFLoopStart;
    int PCFLoopEnd;
    float BorderPaddingMin;
    float BorderPaddingMax;
    float Bias;
    float BlurBetweenCascades;
    float CascadeCountInv;
    float TexelSize;
    float TexelSizeX;
    float ShadowMaxDistance; //2000 or so
};




void CSMCalculatePCFPercentLit(uniform CSMParams smp, Texture2D smtex, SamplerComparisonState smsam, in float4 vShadowTexCoord, in float fRightTexelDepthDelta, in float fUpTexelDepthDelta, in float fBlurRowSize, in float fCascade, out float fPercentLit)
{
    //--------------------------------------------------------------------------------------
    // Use PCF to sample the depth map and return a percent lit value.
    //--------------------------------------------------------------------------------------
    fPercentLit = 0.0f;
    
    // A very simple solution to the depth bias problems of PCF is to use an offset.
    // Unfortunately, too much offset can lead to Peter-panning (shadows near the base of object disappear )
    // Too little offset can lead to shadow acne ( objects that should not be in shadow are partially self shadowed ).
    float depthcompare = vShadowTexCoord.z - smp.Bias;

    // This loop could be unrolled, and texture immediate offsets could be used if the kernel size were fixed.
    // This would be performance improvment.
    for (int x = smp.PCFLoopStart; x < smp.PCFLoopEnd; ++x)
    {
        for (int y = smp.PCFLoopStart; y < smp.PCFLoopEnd; ++y)
        {
            float dc = depthcompare + (fRightTexelDepthDelta * (float) x) + (fUpTexelDepthDelta * (float) y);
            
            // Compare the transformed pixel depth to the depth read from the map.
            fPercentLit += smtex.SampleCmpLevelZero(smsam,
                float2(
                    vShadowTexCoord.x + (((float) x) * smp.TexelSizeX),
                    vShadowTexCoord.y + (((float) y) * smp.TexelSize) //,
                    ), dc);
        }
    }
    fPercentLit /= (float) fBlurRowSize;
}
void CSMCalculateBlendAmountForMap(uniform CSMParams smp, in float4 vShadowMapTextureCoord, in out float fCurrentPixelsBlendBandLocation, out float fBlendBetweenCascadesAmount)
{
    //--------------------------------------------------------------------------------------
    // Calculate amount to blend between two cascades and the band where blending will occure.
    //--------------------------------------------------------------------------------------
    // Calcaulte the blend band for the map based selection.
    float2 distanceToOne = float2(1.0f - vShadowMapTextureCoord.x, 1.0f - vShadowMapTextureCoord.y);
    fCurrentPixelsBlendBandLocation = min(vShadowMapTextureCoord.x, vShadowMapTextureCoord.y);
    float fCurrentPixelsBlendBandLocation2 = min(distanceToOne.x, distanceToOne.y);
    fCurrentPixelsBlendBandLocation =
        min(fCurrentPixelsBlendBandLocation, fCurrentPixelsBlendBandLocation2);
    fBlendBetweenCascadesAmount = smp.BlurBetweenCascades != 0.0 ?
        (fCurrentPixelsBlendBandLocation / smp.BlurBetweenCascades) : 0.0;
}
void CSMComputeCoordinatesTransform(uniform CSMParams smp, in int iCascadeIndex, inout float4 vShadowTexCoord)
{
    //transform X coord for current cascade.
    vShadowTexCoord.x *= smp.CascadeCountInv; // m_fShadowPartitionSize;  // precomputed (float)iCascadeIndex / (float)CASCADE_CNT
    vShadowTexCoord.x += (smp.CascadeCountInv * (float) iCascadeIndex); // (m_fShadowPartitionSize * (float)iCascadeIndex);
}
void CSMCalculateRightAndUpTexelDepthDeltas(uniform CSMParams smp, in float3 vShadowTexDDX, in float3 vShadowTexDDY, out float fUpTextDepthWeight, out float fRightTextDepthWeight)
{
    // This function calculates the screen space depth for shadow space texels
        
    // We use the derivatives in X and Y to create a transformation matrix.  Because these derivives give us the 
    // transformation from screen space to shadow space, we need the inverse matrix to take us from shadow space 
    // to screen space.  This new matrix will allow us to map shadow map texels to screen space.  This will allow 
    // us to find the screen space depth of a corresponding depth pixel.
    // This is not a perfect solution as it assumes the underlying geometry of the scene is a plane.  A more 
    // accureate way of finding the actual depth would be to do a deferred rendering approach and actually 
    //sample the depth.
    
    // Using an offset, or using variance shadow maps is a better approach to reducing these artifacts in most cases.
    
    float2x2 matScreentoShadow = float2x2(vShadowTexDDX.xy, vShadowTexDDY.xy);
    float fDeterminant = determinant(matScreentoShadow);
    
    float fInvDeterminant = (fDeterminant != 0) ? (1.0f / fDeterminant) : 0;
    
    float2x2 matShadowToScreen = float2x2(
        matScreentoShadow._22 * fInvDeterminant, matScreentoShadow._12 * -fInvDeterminant,
        matScreentoShadow._21 * -fInvDeterminant, matScreentoShadow._11 * fInvDeterminant);

    float2 vRightShadowTexelLocation = float2(smp.TexelSize, 0.0f);
    float2 vUpShadowTexelLocation = float2(0.0f, smp.TexelSize);
    
    // Transform the right pixel by the shadow space to screen space matrix.
    float2 vRightTexelDepthRatio = mul(vRightShadowTexelLocation, matShadowToScreen);
    float2 vUpTexelDepthRatio = mul(vUpShadowTexelLocation, matShadowToScreen);

    // We can now caculate how much depth changes when you move up or right in the shadow map.
    // We use the ratio of change in x and y times the dervivite in X and Y of the screen space 
    // depth to calculate this change.
    fUpTextDepthWeight =
        vUpTexelDepthRatio.x * vShadowTexDDX.z 
        + vUpTexelDepthRatio.y * vShadowTexDDY.z;
    fRightTextDepthWeight =
        vRightTexelDepthRatio.x * vShadowTexDDX.z 
        + vRightTexelDepthRatio.y * vShadowTexDDY.z;
        
}
float CSMAmount(uniform CSMParams smp, Texture2D smtex, SamplerComparisonState smsam, float4 lspos)
{
    float4 shadowcoord = float4(lspos.xyz, 1);
    float shadowdepth = lspos.w;
    if (abs(shadowdepth) > smp.ShadowMaxDistance)
    {
        return 1;
    }
    else
    {
        float4 vShadowMapTextureCoord = 0.0f;
        float4 vShadowMapTextureCoord_blend = 0.0f;

        //float4 vVisualizeCascadeColor = float4(0.0f, 0.0f, 0.0f, 1.0f);

        float fPercentLit = 0.0f;
        float fPercentLit_blend = 0.0f;


        float fUpTextDepthWeight = 0;
        float fRightTextDepthWeight = 0;
        float fUpTextDepthWeight_blend = 0;
        float fRightTextDepthWeight_blend = 0;

        int iBlurRowSize = smp.PCFLoopEnd - smp.PCFLoopStart;
        iBlurRowSize *= iBlurRowSize;
        float fBlurRowSize = (float) iBlurRowSize;

        int iCascadeFound = 0;
        int iNextCascadeIndex = 1;

        // The interval based selection technique compares the pixel's depth against the frustum's cascade divisions.
        float fCurrentPixelDepth = shadowdepth;

        // This for loop is not necessary when the frustum is uniformaly divided and interval based selection is used.
        // In this case fCurrentPixelDepth could be used as an array lookup into the correct frustum. 
        int iCurrentCascadeIndex = 0;

        float4 vShadowMapTextureCoordViewSpace = shadowcoord;

        if (smp.CascadeCount == 1)
        {
            vShadowMapTextureCoord = vShadowMapTextureCoordViewSpace * smp.CascadeScales[0];
            vShadowMapTextureCoord += smp.CascadeOffsets[0];
        }
        if (smp.CascadeCount > 1)
        {
            for (int iCascadeIndex = 0; iCascadeIndex < smp.CascadeCount && iCascadeFound == 0; ++iCascadeIndex)
            {
                vShadowMapTextureCoord = vShadowMapTextureCoordViewSpace * smp.CascadeScales[iCascadeIndex];
                vShadowMapTextureCoord += smp.CascadeOffsets[iCascadeIndex];

                if (min(vShadowMapTextureCoord.x, vShadowMapTextureCoord.y) > smp.BorderPaddingMin
                    && max(vShadowMapTextureCoord.x, vShadowMapTextureCoord.y) < smp.BorderPaddingMax //)
                    && (vShadowMapTextureCoord.z < 1))
                {
                    iCurrentCascadeIndex = iCascadeIndex;
                    iCascadeFound = 1;
                }
            }
        }

        if (iCascadeFound == 0 || vShadowMapTextureCoord.z >= 1)
        {
            //colour = float4(0.1, 0.3, 1.0, 0.5);
            return 1.0; //out of range!
        }
        else
        {
            CSMComputeCoordinatesTransform(smp, iCurrentCascadeIndex, vShadowMapTextureCoord);


            //static const float4 vCascadeColorsMultiplier[8] =
            //{
            //    float4(1.5f, 0.0f, 0.0f, 1.0f),
            //    float4(0.0f, 1.5f, 0.0f, 1.0f),
            //    float4(0.0f, 0.0f, 5.5f, 1.0f),
            //    float4(1.5f, 0.0f, 5.5f, 1.0f),
            //    float4(1.5f, 1.5f, 0.0f, 1.0f),
            //    float4(1.0f, 1.0f, 1.0f, 1.0f),
            //    float4(0.0f, 1.0f, 5.5f, 1.0f),
            //    float4(0.5f, 3.5f, 0.75f, 1.0f)
            //};
            //vVisualizeCascadeColor = vCascadeColorsMultiplier[iCurrentCascadeIndex];
            //colour = vVisualizeCascadeColor;

            // Repeat texcoord calculations for the next cascade. 
            // The next cascade index is used for blurring between maps.
            iNextCascadeIndex = min(smp.CascadeCount - 1, iCurrentCascadeIndex + 1);

            float fBlendBetweenCascadesAmount = 1.0f;
            float fCurrentPixelsBlendBandLocation = 1.0f;

            CSMCalculateBlendAmountForMap(smp, vShadowMapTextureCoord, fCurrentPixelsBlendBandLocation, fBlendBetweenCascadesAmount);


            float3 vCascadeScale = smp.CascadeScales[iCurrentCascadeIndex].xyz;
            float3 vShadowMapTextureCoordDDX = ddx(vShadowMapTextureCoordViewSpace).xyz * vCascadeScale;
            float3 vShadowMapTextureCoordDDY = ddy(vShadowMapTextureCoordViewSpace).xyz * vCascadeScale;
            CSMCalculateRightAndUpTexelDepthDeltas(smp, vShadowMapTextureCoordDDX, vShadowMapTextureCoordDDY, fUpTextDepthWeight, fRightTextDepthWeight);
            
            CSMCalculatePCFPercentLit(smp, smtex, smsam, vShadowMapTextureCoord, fRightTextDepthWeight, fUpTextDepthWeight, fBlurRowSize, (float) iCurrentCascadeIndex, fPercentLit);

            if (smp.CascadeCount > 1)
            {
                if (fCurrentPixelsBlendBandLocation < smp.BlurBetweenCascades)
                { // the current pixel is within the blend band.

                   // Repeat texcoord calculations for the next cascade. 
                   // The next cascade index is used for blurring between maps.
                    vShadowMapTextureCoord_blend = vShadowMapTextureCoordViewSpace * smp.CascadeScales[iNextCascadeIndex];
                    vShadowMapTextureCoord_blend += smp.CascadeOffsets[iNextCascadeIndex];

                    CSMComputeCoordinatesTransform(smp, iNextCascadeIndex, vShadowMapTextureCoord_blend);

                    // We repeat the calcuation for the next cascade layer, when blending between maps.
                    if (fCurrentPixelsBlendBandLocation < smp.BlurBetweenCascades)
                    {
                        // the current pixel is within the blend band.
                        CSMCalculateRightAndUpTexelDepthDeltas(smp, vShadowMapTextureCoordDDX, vShadowMapTextureCoordDDY, fUpTextDepthWeight_blend, fRightTextDepthWeight_blend);
                        CSMCalculatePCFPercentLit(smp, smtex, smsam, vShadowMapTextureCoord_blend, fRightTextDepthWeight_blend, fUpTextDepthWeight_blend, fBlurRowSize, (float) iNextCascadeIndex, fPercentLit_blend);
                        fPercentLit = lerp(fPercentLit_blend, fPercentLit, fBlendBetweenCascadesAmount);
                        // Blend the two calculated shadows by the blend amount.
                    }
                }
            }

            return fPercentLit;

        }
    }
}
float CSMSceneDepth(uniform CSMParams smp, float3 camRelPos, out float4 lspos)
{
    float4 scenePos = float4(camRelPos + smp.CamScenePos.xyz, 1.0);
    lspos = mul(scenePos, smp.LightView);
    return mul(scenePos, smp.CamSceneView).z;
}
float4 CSMVertexTransform(uniform CSMParams smp, float3 camRelPos)
{
    float4 r;
    float d = CSMSceneDepth(smp, camRelPos, r);
    return float4(r.xyz, d);
}





float3 GetReflectedDir(float3 camRel, float3 norm)
{
    float3 incident = normalize(camRel);
    float3 refl = normalize(reflect(incident, norm));
    return refl;
}
float4 GetLineSegmentNearestPoint(float3 v, float3 a, float3 b)
{
    float3 ab = b - a;
    float3 av = v - a;
    if (dot(av, ab) <= 0.0f)// Point is lagging behind start of the segment, so perpendicular distance is not viable.
    {
        return float4(av, length(av));
    }
    else
    {
        float3 bv = v - b;
        if (dot(bv, ab) >= 0.0f)// Point is advanced past the end of the segment, so perpendicular distance is not viable.
        {
            return float4(bv, length(bv));
        }
        else
        {
            float3 abv = cross(ab, av);
            float d = length(abv) / length(ab);
            return float4(normalize(cross(abv, ab)) * d, d); //improve this!
        }
    }
}
float GetAttenuation(float ldist, float range, float power)
{
    float d = ldist / range;
    return saturate((1 - d) / (1 + d * d * power));
}





float3 PBRFresnelSchlick(float cosTheta, float3 F0)
{
    return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
}
float3 PBRFresnelSchlickRoughness(float cosTheta, float3 F0, float roughness)
{
    return F0 + (max((float3)(1.0 - roughness), F0) - F0) * pow(saturate(1.0 - cosTheta), 5.0);
}
float PBRDistributionGGX(float3 N, float3 H, float roughness)
{
    float a = roughness * roughness;
    float a2 = a * a;
    float NdotH = max(dot(N, H), 0.0);
    float NdotH2 = NdotH * NdotH;
	
    float num = a2;
    float denom = (NdotH2 * (a2 - 1.0) + 1.0);
    denom = 3.14159265359 * denom * denom;
	
    return num / denom;
}
float PBRGeometrySchlickGGX(float NdotV, float roughness)
{
    float r = (roughness + 1.0);
    float k = (r * r) / 8.0;

    float num = NdotV;
    float denom = NdotV * (1.0 - k) + k;
	
    return num / denom;
}
float PBRGeometrySmith(float3 N, float3 V, float3 L, float roughness)
{
    float NdotV = max(dot(N, V), 0.0);
    float NdotL = max(dot(N, L), 0.0);
    float ggx2 = PBRGeometrySchlickGGX(NdotV, roughness);
    float ggx1 = PBRGeometrySchlickGGX(NdotL, roughness);
	
    return ggx1 * ggx2;
}

float3 DirectionalLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, float3 ldir, float3 lcol)
{
    //PBR version based off https://learnopengl.com/PBR/Lighting
    // and https://cdn2.unrealengine.com/Resources/files/2013SiggraphPresentationsNotes-26915738.pdf

    float roughness = 1.0 - parm.r;
    float metallic = parm.g;
    
    float3 N = normalize(norm);
    float3 V = -normalize(pos);

    float3 F0 = (float3)0.04;
    F0 = lerp(F0, albo, metallic);
    
    float3 L = normalize(ldir);
    float3 H = normalize(V + L);
    
    // cook-torrance brdf
    float NDF = PBRDistributionGGX(N, H, roughness);
    float G = PBRGeometrySmith(N, V, L, roughness);
    float3 F = PBRFresnelSchlick(max(dot(H, V), 0.0), F0);
    
    float3 kS = F;
    float3 kD = (float3)1.0 - kS;
    kD *= 1.0 - metallic;
    
    float3 numerator = NDF * G * F;
    float denominator = 4.0 * max(dot(N, V), 0.0) * max(dot(N, L), 0.0) + 0.0001;
    float3 specular = min(numerator / denominator, 10); //dexy: limit to stop values getting out of control
    
    // add to outgoing radiance
    float NdotL = max(dot(N, L), 0.0);
    float3 Lo = (kD * albo / 3.14159265359 + specular) * lcol * NdotL;
    
    return Lo;
}
float3 DirectionalLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, float4 lspos, uniform DirectionalLightParams light, uint enableShadows, uniform CSMParams smp, Texture2D smtex, SamplerComparisonState smsam)
{    
    float shadowlit = 1.0;
    if (enableShadows == 1)
    {
        shadowlit = CSMAmount(smp, smtex, smsam, lspos);
    }

    float3 ldir = -light.Direction.xyz;
    float3 lcol = light.Colour.rgb * shadowlit;
    
    return DirectionalLight(albo, norm, parm, irra, pos, ldir, lcol);
}
float3 DirectionalLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform DirectionalLightParams light, uint enableShadows, uniform CSMParams smp, Texture2D smtex, SamplerComparisonState smsam)
{
    //deferred shading version
    float4 lightspacepos;
    float shadowdepth = CSMSceneDepth(smp, pos, lightspacepos);
    float4 lspos = float4(lightspacepos.xyz, shadowdepth);
    return DirectionalLight(albo, norm, parm, irra, pos, lspos, light, enableShadows, smp, smtex, smsam);
}


float3 AmbientLight(float3 albo, float3 norm, float3 parm, float3 pos, float3 ac, float ao)
{
    //PBR version based off https://learnopengl.com/PBR/IBL/Diffuse-irradiance
    // and https://cdn2.unrealengine.com/Resources/files/2013SiggraphPresentationsNotes-26915738.pdf
    
    float3 N = normalize(norm);
    float3 V = -normalize(pos);
    float3 F0 = (float3) 0.04;
    
    float roughness = 1.0 - parm.r;
    float metallic = parm.g;
    F0 = lerp(F0, albo, metallic);
    float3 diffuse = albo * ac.rgb;
    float3 kS = PBRFresnelSchlickRoughness(max(dot(N, V), 0.0), F0, roughness);
    float3 kD = saturate(1.0 - kS);
    float3 ambient = (kD * diffuse) * saturate(ao);
    return ambient;
}
float3 AmbientLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform AmbientLightParams light, float ao)
{
    //no environment mapping version - use ambient light params only
    float bf = saturate(norm.z * 0.5 + 0.5);
    float4 irr1 = ((light.Colour1 * irra.r) + (light.Colour3 * irra.g)) * (1.0 - bf);
    float4 irr2 = ((light.Colour2 * irra.r) + (light.Colour4 * irra.g)) * bf;
    float4 irr = irr1 + irr2;
    
    return AmbientLight(albo, norm, parm, pos, irr.rgb, ao);
}
float3 AmbientLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform AmbientLightParams light, float ao, uint envenable, TextureCube envimap, SamplerState envismp, TextureCube envsmap, SamplerState envssmp, Texture2D envbmap, SamplerState envbsmp)
{
    float3 c;
    
    if (light.BasisX.w == 1)//enable basis transform
    {
        float3x3 mat = float3x3(light.BasisX.xyz, light.BasisY.xyz, light.BasisZ.xyz);
        norm = mul(norm, mat);
        pos = mul(pos, mat);
    }
    
    //environment mapped version - ignore ambient light params
    if (envenable == 1)
    {
        //PBR version based off https://learnopengl.com/PBR/IBL/Specular-IBL
        //and https://cdn2.unrealengine.com/Resources/files/2013SiggraphPresentationsNotes-26915738.pdf
        float3 N = normalize(norm);
        float3 V = -normalize(pos);
        float3 R = reflect(-V, N);
        float3 F0 = (float3) 0.04;
        float roughness = 1.0 - parm.r;
        float metallic = parm.g;
        F0 = lerp(F0, albo, metallic);
        float3 F = PBRFresnelSchlickRoughness(max(dot(N, V), 0.0), F0, roughness);
        float3 kS = F;
        float3 kD = 1.0 - kS;
        kD *= 1.0 - metallic;
        float3 irradiance = envimap.Sample(envismp, N).rgb;
        
        //add second ambient channel to irradiance based on normal
        float bf = saturate(norm.z * 0.5 + 0.5);
        float3 amb2 = lerp(light.Colour3.rgb, light.Colour4.rgb, bf) * irra.g;
        irradiance += amb2;
        
        float3 diffuse = irradiance * albo;
        const float MAX_REFLECTION_LOD = 4.0;
        float3 prefilteredColor = envsmap.SampleLevel(envssmp, R, roughness * MAX_REFLECTION_LOD).rgb;
        float2 envBRDF = envbmap.Sample(envbsmp, float2(max(dot(N, V), 0.0), roughness)).rg;
        float3 specular = prefilteredColor * (F * envBRDF.x + envBRDF.y);
        float3 ambient = (kD * diffuse + specular) * saturate(ao);
        c = ambient;
    }
    else
    {
        c = AmbientLight(albo, norm, parm, irra, pos, light, ao);
    }
    
    c += albo * irra.b; //add emissive value to output
    
    return c;
}



float SpotShadowAmount(uniform EntityLightParams light, Texture2D smtex, SamplerComparisonState smsam, float4 lspos)
{
    float rv = 1;
    if (light.ShadowSampleCount > 0)
    {
        float3 p = lspos.xyz;
        float tx = dot(p, light.TangentX);
        float ty = dot(p, light.TangentY);
        float tz = dot(p, light.Direction);
        float ta = tan(light.Angle2);
        float tf = -1 / (ta * tz);
        float2 t = float2(tx, ty) * tf * 0.5 + 0.5;
        float m33 = light.Range / (light.ShadowNearClip - light.Range); //-1.001001; //far/(near-far) //TODO: optimise this!
        float m43 = light.ShadowNearClip * m33; //-0.001001001 * light.Range; //near*far/(near-far)
        float pz = tz*m33 + m43;
        float pw = tz*-1;
        float cmp = ((pz - light.ShadowSampleBias) / pw);
        
        float pcfo = light.ShadowSampleOffset;
        int pcfsc = light.ShadowSampleCount;
        int pcfstart = -pcfsc;
        int pcfend = pcfsc + 1;
        int pcfcnt = pcfend - pcfstart;
        float pcflit = 0;
        for (int x = pcfstart; x < pcfend; x++)
        {
            for (int y = pcfstart; y < pcfend; y++)
            {
                float2 pcfoffs = float2(x, y) * pcfo;
                float sv = smtex.SampleCmpLevelZero(smsam, t+pcfoffs, cmp);
                pcflit += sv;
            }
        }
        rv = pcflit / (pcfcnt * pcfcnt);
        
        //float sv = smtex.SampleCmpLevelZero(smsam, t, cmp);
        //rv = sv;
    }
    
    return rv;
}
float3 SpotLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform EntityLightParams light, Texture2D smtex, SamplerComparisonState smsam)
{
    float3 ldisp = light.Position - pos; //both are actually camera relative
    float3 ldir = normalize(ldisp);
    float ldist = length(ldisp);
    float3 lcol = light.Colour;
    float ang = acos(-dot(ldir, light.Direction));
    float iang = light.Angle1;
    float oang = light.Angle2;
    float3 res = 0;
    if (ang <= oang)
    {
        float lamt = 1;
        lamt *= SpotShadowAmount(light, smtex, smsam, float4(ldisp, ldist));
    
        lamt *= saturate(1 - ((ang - iang) / (oang - iang)));
        lamt *= GetAttenuation(ldist, light.Range, light.Power);
    
        lcol *= lamt;
    
        res = DirectionalLight(albo, norm, parm, irra, pos, ldir, lcol);
    }
    return res;
}

float3 PointLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform EntityLightParams light)
{
    float3 ldisp = light.Position - pos; //both are actually camera relative
    float3 ldir = normalize(ldisp);
    float ldist = length(ldisp);
    float3 lcol = light.Colour;
    
    float lamt = 1;
    lamt *= GetAttenuation(ldist, light.Range, light.Power);
    
    lcol *= lamt;
    
    return DirectionalLight(albo, norm, parm, irra, pos, ldir, lcol);
}

float3 CapsuleLight(float3 albo, float3 norm, float3 parm, float3 irra, float3 pos, uniform EntityLightParams light)
{
    float3 ext = light.Direction * light.Extent.y;
    float3 p1 = light.Position - ext;
    float3 p2 = light.Position + ext;
    float4 nearest = GetLineSegmentNearestPoint(pos, p1, p2);
    
    float3 ldisp = -nearest.xyz;
    float3 ldir = normalize(ldisp);
    float ldist = length(ldisp);//nearest.w;//
    float3 lcol = light.Colour;
    
    float lamt = 1;
    lamt *= GetAttenuation(ldist, light.Range, light.Power);
    
    lcol *= lamt;
    
    return DirectionalLight(albo, norm, parm, irra, pos, ldir, lcol);
}


float3 NormalMapping(float2 nmv, float strength, float3 norm, float3 tang, float3 bita)
{
    float2 nxy = nmv.xy * 2 - 1;
    float2 bxy = nxy * strength;
    float bxyz = sqrt(abs(1 - dot(nxy, nxy)));
    float3 t1 = tang * bxy.x;
    float3 t2 = bita * bxy.y + t1;
    float3 t3 = norm * bxyz + t2;
    return normalize(t3);
}

