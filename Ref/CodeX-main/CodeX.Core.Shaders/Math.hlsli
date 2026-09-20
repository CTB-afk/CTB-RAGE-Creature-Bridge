



float3 mulvq(float3 v, float4 q)
{
    float3 u = q.xyz;
    float s = q.w;
    return (dot(u, v) * u * 2.0f) + (s * s - dot(u, u)) * v + (cross(u, v) * s * 2.0f);
}

float4 mulqq(float4 a, float4 b)
{
    return float4(((a.xyz * b.w) + (b.xyz * a.w)) + ((a.yzx * b.zxy) - (a.zxy * b.yzx)), (a.w * b.w) - dot(a.xyz, b.xyz));
}

float4 qaxang(float3 ax, float ang)
{
    float ha = ang * 0.5f;
    float sha = sin(ha);
    return float4(ax.x * sha, ax.y * sha, ax.z * sha, cos(ha));
}

float4 qinv(float4 q)
{
    float4 r;
    float invlensq = 1.0 / ((q.x * q.x) + (q.y * q.y) + (q.z * q.z) + (q.a * q.a));
    r.x = -q.x * invlensq;
    r.y = -q.y * invlensq;
    r.z = -q.z * invlensq;
    r.a = q.a * invlensq;
    return r;
}

float4 qnorm(float4 q)
{
    float4 r;
    float invl = 1.0 / sqrt((q.x * q.x) + (q.y * q.y) + (q.z * q.z) + (q.a * q.a));
    r.x = q.x * invl;
    r.y = q.y * invl;
    r.z = q.z * invl;
    r.a = q.a * invl;
    return r;
}


float4 qrand(float4 unitRand)
{
	//stolen from http://mathproofs.blogspot.com.au/2005/05/uniformly-distributed-random-unit.html
    float t0 = 6.2831853f * unitRand.x;
    float t1 = acos(1 - 2 * unitRand.y);
    float t2 = 0.5f * (3.1415926f * unitRand.z + asin(unitRand.w) + 1.570796326f);
    float s0 = sin(t0);
    float s1 = sin(t1);
    float s2 = sin(t2);
    float c0 = cos(t0);
    float c1 = cos(t1);
    float c2 = cos(t2);
    return qnorm(float4(s0 * s1 * s2, c0 * s1 * s2, c1 * s2, c2));
	//seems to work well...

	//return qnorm(unitRand*2-1);
}





float NearIntersection(float3 v3Pos, float3 v3Ray, float fDistance2, float fRadius2)
{
	// Returns the near intersection point of a line and a sphere
	float B = 2.0 * dot(v3Pos, v3Ray);
	float C = fDistance2 - fRadius2;
	float fDet = max(0.0, B*B - 4.0 * C);
	return 0.5 * (-B - sqrt(fDet));
}

float FarIntersection(float3 v3Pos, float3 v3Ray, float fDistance2, float fRadius2)
{
	// Returns the far intersection point of a line and a sphere
	float B = 2.0 * dot(v3Pos, v3Ray);
	float C = fDistance2 - fRadius2;
	float fDet = max(0.0, B*B - 4.0 * C);
	return 0.5 * (-B + sqrt(fDet));
}



bool RaySphereIntersect(float3 s, float3 d, out float ht)
{
	float3 r = -s;
	float rls = dot(r, r);
    if (rls < 1.0)
    {
        ht = 0;
        return true;
    }
	else
    {
		float rd = dot(r, d);
		if (rd < 0.0)
		{
			ht = 0;
			return false;
		}
		else
        {
			float dd = rls - (rd * rd);
			if (dd > 1.0)
			{
				ht = 0;
				return false;
			}
			else
            {
				ht = rd - sqrt(1.0 - dd);
				return true;
            }
        }
    }
}
bool RaySphereIntersect(float3 s, float3 d, float r, out float ht)
{
	float rls = dot(s, s);
	float rsq = r * r;
    if (rls < rsq)
    {
        ht = 0;
        return true;
    }
	else
    {
		float rd = dot(s, d);
		if (rd < 0.0)
		{
			ht = 0;
			return false;
		}
		else
        {
			float dd = rls - (rd * rd);
			if (dd > rsq)
			{
				ht = 0;
				return false;
			}
			else
            {
				ht = rd - sqrt(rsq - dd);
				return true;
            }
        }
    }
}
bool RaySphereIntersect(float3 s, float3 d, float r, out float ts, out float te)
{
	float r2 = r * r;
	float s2 = dot(s, s);
	if (s2 <= r2)
	{
		ts = 0.0;
		te = FarIntersection(s, d, s2, r2);
		return true;
	}
	else
    {
		ts = NearIntersection(s, d, s2, r2);
		te = FarIntersection(s, d, s2, r2);
		return te>ts && ts>0;
    }

	//float ht = 0.0;
	//float3 ss = s/r;
	//if(RaySphereIntersect(ss, d, ht))
	//{
	//    ts = ht*r;
	//    float3 se = ss+d*(ht+3.0);
	//    RaySphereIntersect(se, -d, ht);
	//    te = ts+(3.0-ht)*r;
	//    return true;
	//}
	//else
	//{
	//    ts = 3.402823466e+38;
	//    te = 0.0;
	//    return false;
	//}
}
bool RayEllipseIntersect(float3 rs, float3 re, float3 e, out float ts, out float te)
{
	float3 ps = rs / e;
	float3 pe = re / e;
	float3 pd = normalize(pe - ps);
	float ht = 0.0;
	if (RaySphereIntersect(ps, pd, ht))
	{
		ts = length(((ps + (pd*ht))*e) - rs);
		RaySphereIntersect(pe, -pd, ht);
		te = length(((pe - (pd*ht))*e) - rs);
		return true;
	}
	else
	{
		ts = 3.402823466e+38;
		te = 0.0;
		return false;
	}
}


float PointRayDist(float3 p, float3 ro, float3 rd)
{
	return length(cross(rd, p - ro));
}

float PointLineDist(float3 p, float3 la, float3 lb)
{
	float3 lr = lb - la;
	return length(cross(lr, la - p)) / length(lr);
}
float SpiralDist(float2 pos, float2 spiral)
{
	static const float twopi = 6.283185307;
	static const float e = 2.718281828;
	float r = length(pos);
	float t = atan2(pos.y, pos.x);
	if (r == 0.0) return 0.0;
	float n = (log(r / spiral.x) / spiral.y - t) / (twopi);
	float ur = spiral.x * pow(e, spiral.y * (t + twopi * ceil(n)));
	float lr = spiral.x * pow(e, spiral.y * (t + twopi * floor(n)));
	return min(abs(ur - r), abs(r - lr));
}



float PointLineDistance2D(float2 v, float2 w, float2 p, out float t)
{
	//transcribed from SO.
	// Return minimum distance between line segment vw and point p
	float2 vw = w - v;
	float2 vp = p - v;
	float l2 = dot(vw, vw);  // i.e. |w-v|^2 -  avoid a sqrt
	t = 0.0;
	if (l2 == 0.0) return length(vp);   // v == w case
	// Consider the line extending the segment, parameterized as v + t (w - v).
	// We find projection of point p onto the line. 
	// It falls where t = [(p-v) . (w-v)] / |w-v|^2
	// We clamp t from [0,1] to handle points outside the segment vw.
	t = saturate(dot(vp, vw) / l2);
	float2 projection = v + t * vw;  // Projection falls on the segment
	return length(p - projection);
}






float3 Rotate(float3 v, float3 axis, float angle)
{
	float x = axis.x;
	float y = axis.y;
	float z = axis.z;
	float sina = sin(angle);
	float cosa = cos(angle);
	float xx = x * x;
	float yy = y * y;
	float zz = z * z;
	float xy = x * y;
	float xz = x * z;
	float yz = y * z;
	float xsina = x * sina;
	float ysina = y * sina;
	float zsina = z * sina;
	float xycosa = xy - (xy * cosa);
	float xzcosa = xz - (xz * cosa);
	float yzcosa = yz - (yz * cosa);
	float m11 = xx + (cosa * (1.0f - xx));
	float m12 = xycosa + zsina;
	float m13 = xzcosa - ysina;
	float m21 = xycosa - zsina;
	float m22 = yy + (cosa * (1.0f - yy));
	float m23 = yzcosa + xsina;
	float m31 = xzcosa + ysina;
	float m32 = yzcosa - xsina;
	float m33 = zz + (cosa * (1.0f - zz));
	return float3((((m11 * v.x) + (m21 * v.y)) + (m31 * v.z)),
		(((m12 * v.x) + (m22 * v.y)) + (m32 * v.z)),
		(((m13 * v.x) + (m23 * v.y)) + (m33 * v.z)));
}






float3 InvStereographic(float2 xy)
{
	float dp = dot(xy, xy);
	return float3(2.0 * xy.x, 2.0 * xy.y, (dp - 1)) / (dp + 1);
}




float3 BlackBodyColour(float temp)
{
    float tp = temp * 0.01f;
    return (temp <= 6600.0) ?
        float3(
            1,
            min(max(0.390081 * log(max(tp, 1)) - 0.631841, 0.001), 1),
            min(max(0.543206 * log(max(tp - 10, 1)) - 1.196254, 0.001), 1)
        ) :
        float3(
            min(max(pow(max(tp - 60, 0), -0.133204) * 1.292936, 0), 1),
            min(max(pow(max(tp - 60, 0), -0.075514) * 1.129890, 0), 1),
            1);

    //float4 BlackBodyColour4(float temp)
    //{
    //    float4 colour;
    //    float tp = temp * 0.01f;
    //    if (temp <= 6600)
    //    {
    //        colour.x = 1.0f;
    //        colour.y = min(max(0.390081f * log(tp) - 0.631841f, 0.0f), 1.0f);
    //        colour.z = min(max(0.543206f * log(tp - 10.0f) - 1.196254f, 0.0f), 1.0f);
    //    }
    //    else
    //    {
    //        colour.x = min(max(pow(max(tp - 60.0f, 0), -0.133204f) * 1.292936f, 0.0f), 1.0f);
    //        colour.y = min(max(pow(max(tp - 60.0f, 0), -0.075514f) * 1.129890f, 0.0f), 1.0f);
    //        colour.z = 1.0f;
    //    }
    //    colour.w = 1.0f;
    //    return colour;
    //}
}






float3 CamRelFromSceneDepth(float2 screenpos, float depth, float4x4 viewProjInv)
{
    float4 spos = float4(screenpos, depth, 1);
    float4 cpos = mul(spos, viewProjInv);
    float3 camrel = cpos.xyz / cpos.w;
    return camrel;
}
float DistanceFromSceneDepth(float2 screenpos, float depth, float4x4 viewProjInv)
{
    return length(CamRelFromSceneDepth(screenpos, depth, viewProjInv));
}







//for unpacking colours etc
uint4 Unpack4x8(uint v)
{
    return uint4(v >> 24, v >> 16, v >> 8, v) & 0xFF;
}
float4 Unpack4x8UNF(uint v)
{
    float4 u = (float4) Unpack4x8(v);
    return u * 0.003921568627451f; // u * 1/255
}



