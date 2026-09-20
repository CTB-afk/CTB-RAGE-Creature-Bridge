#include "Orbit.hlsli"

float3 OrbitPos(float t)
{
    float ct = cos(t);
    float st = sin(t);
    float e = Eccentricity;
    float r = SemiMajor * (1 - e * e) / (1 + e * ct); //hi kepler
    return mulvq(float3(ct * r, 0, st * r), Orientation);
}

VS_OUTPUT main(VS_INPUT input)
{
    
    static const float twopi = 6.283185307179586476925286766559;
    uint belt = (ReferencePosition.w > 0) ? 1 : 0;
    uint idl = input.vertexIdx / 2;
    uint idw = input.vertexIdx & 1;
    float idf = ((float) idl) / LineCount;
    float t0 = (twopi * idf) + CurrentT; //TODO: any way to push more verts towards the camera..?
    float3 p0 = OrbitPos(t0);
    float3 p1 = OrbitPos(t0 + 0.005);

    float3 f0 = (((idf == 1) && (belt == 0)) ? (float3) 0 : (p0 - ReferencePosition.xyz)) - CameraPosition.xyz;
    float fadefac = (belt == 1) ? 1 : saturate(idf); //draw full ring for belts..

    float3 p2 = p0 * 1.1;
    float3 norm = normalize(p2 - p0); //triangle offset direction
    float3 tang = normalize(p1 - p0); //approx direction of orbit tangent
	//float3 bita = cross(norm, tang); //bitangent (orbit "up")

    float3 fdir = normalize(f0);
    float dotp = dot(norm, fdir);
    float dota = abs(dotp);
    float blendfac = saturate(1 - pow(dota, 3) + 0.4);

    float adjfac = (idw == 0) ? 1 : -1;
    float adjdist = length(f0) * 1.2e-3f * adjfac;

    float3 adjdir = normalize(cross(tang, fdir)); // (dota*bita) + ((1 - dota)*norm);//norm
    float3 fn = f0 + (adjdir * adjdist);

    
    VS_OUTPUT output;
    output.Position = mul(float4(fn, 1), ViewProj);
    //output.Position.z *= 0.01;
    output.Position.z = 0;
	//output.Position.z = max(10000 / output.Position.z, 0); //1;// 0;// saturate(1 - 1 / (max(output.Position.z, 1e-10)));
    output.Data = float4(fadefac * blendfac, adjfac, 0, 0);

	return output;
}

