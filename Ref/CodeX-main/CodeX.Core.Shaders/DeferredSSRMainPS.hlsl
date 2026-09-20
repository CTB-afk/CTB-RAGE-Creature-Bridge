#include "ScreenSpace.hlsli"

Texture2DMS<float> DepthTex : register(t0);
Texture2DMS<float4> NormalTex : register(t1);
Texture2D<float> HiZTex : register(t2);

cbuffer SSRSceneVars : register(b0)
{
    row_major float4x4 View;
    row_major float4x4 ViewProj;
    row_major float4x4 ViewProjInv;
    row_major float4x4 ProjInv;
    row_major float4x4 Proj;
    uint SampleCount;
    uint SceneHiZMips;
    uint SceneUnused1;
    uint SceneUnused2;
    uint SceneWidth;
    uint SceneHeight;
    float SceneWidthInv;
    float SceneHeightInv;
}


struct VS_OUTPUT
{
    float4 Pos : SV_POSITION;
    float2 Screen : TEXCOORD0;
};

float getRayZ(float iZ0, float iZr, float S)
{
    return 1 / (iZ0 + (S * iZr)); //perspective-corrected interpolation for Z
}

float4 main(VS_OUTPUT input) : SV_TARGET
{
    int2 sspos = int2(input.Pos.xy);
    float depth = DepthTex.Load(sspos, 0); //TODO: handle multisampling properly
    if (depth == 0) return float4(0, 0, 0, 1);//don't calculate reflections for sky pixels!
    float3 norm = NormalTex.Load(sspos, 0).xyz * 2 - 1;//TODO: handle multisampling properly
    float3 normvs = normalize(mul(norm, (float3x3) View));//+x right, +y up, +z towards cam
    float4 posvsh = mul(float4(input.Screen, depth, 1), ProjInv);
    float3 posvs = posvsh.xyz / posvsh.w;//+x right of center, +y above center, +z behind camera
    float3 dirvs = normalize(posvs);
    float3 refvs = (dot(norm, norm) < 0.1) ? dirvs : normalize(reflect(dirvs, normvs));
    
    float maxDistance = 10000;
    float maxSteps = 32;
    float strideMax = 16;
    float strideZcutoff = 0.025;//higher values reduce the stride more for distant pixels
    float jitter = 0;//float((sspos.x + sspos.y) & 1); //
    float zThickness = 0.3;
    float thickZfactor = 0.2;//bigger values increase thickness more for distant depth samples
    float zNear = -0.01;
    float2 shalf = float2(SceneWidth, SceneHeight) * 0.5;
    float2 sflip = shalf * float2(1, -1);
    
    float3 csDir = refvs;
    float3 csOrig = posvs;
    float rayLength = ((csOrig.z + csDir.z * maxDistance) > zNear) ? ((zNear - csOrig.z) / csDir.z) : maxDistance; // Clip to the near plane
    float3 csEndPoint = csOrig + (csDir * rayLength);
    float4 H0 = mul(float4(csOrig, 1), Proj); // Project into homogeneous clip space
    float4 H1 = mul(float4(csEndPoint, 1), Proj);
    float2 P0 = floor((H0.xy / H0.w) * sflip + shalf) + 0.5; // Screen-space endpoints (P0 == input.Pos.xy)
    float2 P1 = floor((H1.xy / H1.w) * sflip + shalf) + 0.5; //(note: Y is inverted in clip space vs screen space!)
    //return float4(abs(P0 - input.Pos.xy) * 1000, 0, 1);
    float2 Pd = P1 - P0;
    P1 += ((dot(Pd, Pd) < 0.0001) ? 0.01 : 0); // If the line is degenerate, make it cover at least one pixel to avoid handling zero-pixel extent as a special case later
    float2 delta = P1 - P0;
    bool permute = false;
    if (abs(delta.x) < abs(delta.y)) // This is a more-vertical line
    {
        permute = true; // Permute so that the primary iteration is in x to collapse all quadrant-specific DDA cases later
        delta = delta.yx;
        P0 = P0.yx;
        P1 = P1.yx;
    }
    float stepDir = sign(delta.x);
    float invdx = stepDir / delta.x; // == abs(1/delta.x)
    float2 dP = float2(stepDir, delta.y * invdx);
    float2 P = P0 + (dP * jitter);
    float Z0 = csOrig.z;
    float Z1 = csEndPoint.z;
    float S = 0;//from 0 to 1, linear interpolation over the line (might not get to the end!)
    float dS = invdx;
    float iZ0 = 1 / Z0;//parameters for perspective-corrected interpolation of rayZ
    float iZr = (1 / Z1) - iZ0;
    float stepCount = 0;
    float rayZprev = Z0;
    float raySprev = 0;
    float2 rayPprev = P;
    float sceneZprev = Z0;
    float hit = 0;
    float2 hitPixel = permute ? P1.yx : P1;
    
    
    bool useHiZ = true;
    if (useHiZ)
    {
        int level = 2;
        float levelstride = (float)((int)1 << level);
        float levelstridei = 1 / levelstride;
        float2 lP = floor(P) * levelstridei; //position for this level
        float2 cell = floor(lP);
        float2 cellIncrX = float2(sign(delta.x), 0);
        float2 cellIncrY = float2(0, sign(delta.y));
        
        for (stepCount = 0; stepCount < maxSteps; stepCount++)
        {
            //step one cell at a time
            //find S for the point where ray exits the current cell, determine if step in Y direction (permutated)
            //compare start/end rayZ with cellZ
            
            
            //how far until ray exits this cell? is exit on X or Y axis? and +/-?
            float2 cP = max(0, lP - cell);//current position within the current cell (where ray enters cell)
            float remX = (dP.x >= 0) ? (1 - cP.x) : (-cP.x);//distance to next X cell boundary
            float remY = (dP.y >= 0) ? (1 - cP.y) : (-cP.y);//distance to next Y cell boundary
            float remXt = remX / dP.x;//time to next X cell boundary
            float remYt = remY / dP.y;//time to next Y cell boundary
            float remT = max(0, min(remXt, remYt));//smallest time to next cell boundary (X or Y)
            float endS = S + (dS * remT * levelstride);//S for the end of this segment
            float2 endlP = lP + (dP * remT);//lP for the end of this segment
            float2 cellIncr = (remXt <= remYt) ? cellIncrX : cellIncrY;//step to the next cell
            
            
            float rayZ0 = getRayZ(iZ0, iZr, S);//start Z value (where ray enters the cell)
            float rayZ1 = getRayZ(iZ0, iZr, endS);//end Z
            float rayZmin = min(rayZ0, rayZ1);
            float rayZmax = max(rayZ0, rayZ1);
            
            float sceneZ = HiZTex.Load(int3((permute ? cell.yx : cell) - 0.5, level));
            if(sceneZ == 0)
            {
                break;//point is off the screen.
            }
            
            if ((stepCount > 2) && (rayZmin < sceneZ))//  && (sceneZ <= rayZmax))
            {
                hit = 1;
                //hitPixel = (permute ? lP.yx : lP) * levelstride;
                hitPixel = ((permute ? cell.yx : cell) - 0.5) * levelstride;
                break;
            }
            
            
            cell += cellIncr;
            lP = endlP;
            S = endS;
        }
        
    }
    else
    {
        float strideScale = saturate(exp(csOrig.z * strideZcutoff));//reduce the stride for distant pixels (negative exponent)
        float stride = min(1 + strideScale * strideMax, strideMax);
        for (stepCount = 0; stepCount < maxSteps; stepCount++)
        {
            P += dP * stride;
            S += dS * stride;
            hitPixel = permute ? P.yx : P;
            float sceneZ = HiZTex.Load(int3(hitPixel, 0));
            float rayZ = getRayZ(iZ0, iZr, S);
            float thickscale = 1 - max(rayZprev * thickZfactor, -100);
            float thick = zThickness * thickscale;
            if ((rayZ <= sceneZ) && (sceneZ < (rayZ + thick)))
            {
                hit = 1;
                break;
            }
            if ((rayZ <= sceneZprev) && (sceneZprev <= rayZprev) && (stepCount > 1))
            {
                hit = 1; //the ray stepped beyond the previous scene Z, so there could have been a hit in the interval.
                break;
            }
            if (S >= 1)//don't go past the end point
            {
                break;
            }
            rayZprev = rayZ;
            raySprev = S;
            rayPprev = P;
            sceneZprev = sceneZ;
        }
        if (hit > 0)
        {
            hit = 0;
            S = raySprev;
            P = rayPprev;
            float thickscale = 1 - max(rayZprev * thickZfactor, -100);
            float thick = zThickness * thickscale * 2 / stride;
            for (stepCount = 0; stepCount <= stride; stepCount++)
            {
                P += dP;
                S += dS;
                hitPixel = permute ? P.yx : P;
                float sceneZ = HiZTex.Load(int3(hitPixel, 0));
                float rayZ = getRayZ(iZ0, iZr, S);
                if ((rayZ <= sceneZ) && (sceneZ < (rayZ + thick)))
                {
                    hit = 1;
                    break;
                }
                if ((rayZ <= sceneZprev) && (sceneZprev <= rayZprev))
                {
                    hit = 1;
                    break;
                }
                rayZprev = rayZ;
                sceneZprev = sceneZ;
            }
        }
    }
    
    
    float2 uv = hitPixel * float2(SceneWidthInv, SceneHeightInv);
    return float4(hit * uv, hit, 1);
}
