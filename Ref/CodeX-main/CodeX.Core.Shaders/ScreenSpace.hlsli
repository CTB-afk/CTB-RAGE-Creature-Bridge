




float2 SSRViewToScreen(float3 p, float4x4 proj, float2 siz)
{
    float4 pv = mul(float4(p, 1), proj);
    float2 px = ((pv.xy / pv.w) * float2(0.5, -0.5) + 0.5) * siz;
    return min(px, siz - 1);
}
float3 SSRScreenToView(float2 p, float4x4 projinv, float2 siz, Texture2D depthBuffer)
{
    int3 i = min(max(0, int3(p.x, p.y, 0)), int3(siz - 1, 0));
    float devz = depthBuffer.Load(i).r;
    float4 pv = float4((p / siz) * float2(2, -2) + float2(-1, 1), devz, 1);
    float4 pw = mul(pv, projinv);
    return pw.xyz / pw.w;
}


bool ScreenSpaceReflect(
    float3 raypos,
    float3 raydir,
    out float2 hitpx,
    out float3 hitpt,
    Texture2D depthBuffer,
    float2 depthBufferSize,
    float4x4 proj,
    float4x4 projInv //,
)
{
    
    //approach based on https://lettier.github.io/3d-game-shaders-for-beginners/screen-space-reflection.html
    
    int steps = 64;
    float maxDistance = 15;
    float thickness = 1.9;
    float resolution = 1;//0.3;
    
    
    float3 startpt = raypos;
    float2 startpx = SSRViewToScreen(startpt, proj, depthBufferSize);
    float3 endpt = raypos + raydir * maxDistance;
    float2 endpx = SSRViewToScreen(endpt, proj, depthBufferSize);
    
    float2 deltapx = endpx - startpx;
    float2 deltapxa = abs(deltapx);
    bool usex = deltapxa.x >= deltapxa.y;
    float delta = min((usex ? deltapxa.x : deltapxa.y) * resolution, steps);//limit to steps to stop exploding
    float2 increm = deltapx / max(delta, 1e-3);
    
    float s0 = 0;
    float s1 = 0;
    int h0 = 0;
    int h1 = 0;
    float viewdist = startpt.z;
    float depth = thickness;
    
    int i;
    int imax = delta;
    float2 px = startpx;
    float3 pos = startpt;
    float2 srch;
    for (i = 0; i < imax; i++)
    {
        px += increm;
        pos = SSRScreenToView(px, projInv, depthBufferSize, depthBuffer);
        srch = (px - startpx) / deltapx;
        s1 = usex ? srch.x : srch.y;
        viewdist = (startpt.z * endpt.z) / lerp(endpt.z, startpt.z, s1);//perspective corrected interpolation
        depth = viewdist - pos.z;
        if ((depth > 0) && (depth < thickness))
        {
            h0 = 1;
            break;
        }
        s0 = s1;
    }
    s1 = (s0 + s1) * 0.5;
    steps *= h0;
    
    //for (i = 0; i < steps; i++)
    //{
    //    px = lerp(startpx, endpx, s1);
    //    pos = SSRScreenToView(px, projInv, depthBufferSize, depthBuffer);
    //    viewdist = (startpt.z * endpt.z) / lerp(endpt.z, startpt.z, s1);
    //    depth = viewdist - pos.z;
    //    if ((depth > 0) && (depth < thickness))
    //    {
    //        h1 = 1;
    //        s1 = (s0 + s1) * 0.5;
    //    }
    //    else
    //    {
    //        float t = s1;
    //        s1 = s1 + ((s1 - s0) * 0.5);
    //        s0 = t;
    //    }
    //}
    
    
    
    
    hitpt = pos;
    hitpx = px;

    
    return true;
}




void ScreenSpaceRefract(
    float3 raypos,
    float3 raydir,
    out float2 hitpx,
    out float3 hitpt,
    Texture2D depthBuffer,
    float2 depthBufferSize,
    float4x4 proj,
    float4x4 projInv //,
)
{
    float maxDistance = 15;
    float depthfudge = 1.0;
    
    float3 startpt = raypos;
    float2 startpx = SSRViewToScreen(startpt, proj, depthBufferSize);
    float3 startvp = SSRScreenToView(startpx, projInv, depthBufferSize, depthBuffer);
    float dz = (startpt.z - startvp.z);
    float rf = saturate(dz * depthfudge);
    //maxDistance *= rf;
    
    float3 endpt = raypos + raydir * maxDistance;
    float2 endpx = SSRViewToScreen(endpt, proj, depthBufferSize);

    
    float3 endvp = SSRScreenToView(endpx, projInv, depthBufferSize, depthBuffer);
    //if(endvp.z < startvp.z) rf = 0;
    
    hitpx = lerp(startpx, endpx, rf);
    hitpt = SSRScreenToView(hitpx, projInv, depthBufferSize, depthBuffer);
    
    if ((hitpt.z - startpt.z) > 0)
    {
        hitpx = startpx;
        hitpt = startvp;
    }
}



