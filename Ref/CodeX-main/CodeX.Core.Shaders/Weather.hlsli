#include "Noise.hlsli"


struct GlobalWeatherParams
{
    float WindTime;
    float WindAnimX;
    float WindAnimY;
    float WindAngle;
    float WindStrength;
    uint WindEnabled;
    uint WindPad1;
    uint WindPad2;
};




float WindAnimatedIntensity(float3 P, float TimeRand, GlobalWeatherParams Weather, Texture2D<float4> NoiseMap, SamplerState NoiseSS)
{
    float noiseBaseFac = 0.1; //amount to multiply position by to get base noise coords
    float strengthFac = Weather.WindStrength; //amount of second layer noise to include, and overall bending amount
    float3 Anim = float3(Weather.WindAnimX, Weather.WindAnimY, Weather.WindTime) + TimeRand;
    float3 noiseCoord = float3(P.xy, P.z) * noiseBaseFac + Anim;
    float noise1 = smoothstep(0, 1, IQNoise3D(noiseCoord, NoiseMap, NoiseSS));
    float noise2 = smoothstep(0, 1, IQNoise3D(noiseCoord * 2.5, NoiseMap, NoiseSS));
    return lerp(noise1, (noise1 * 0.9 + 0.1) * noise2, strengthFac) * strengthFac;
}


float3 WindBendingMotion(float3 O, float3 VL, float MeshHeight, inout float3 Normal, GlobalWeatherParams Weather, Texture2D<float4> NoiseMap, SamplerState NoiseSS)
{
    //based off https://www.youtube.com/watch?v=gfQNjC69PCM
    //O = object position (bending center)
    //VL = V relative to O  (world vertex position relative to O)
    //MeshHeight = vertex height at which max bending occurs
    float twistFac = 0.1; //amount to blend rotation center from vertex center to object center
    float twistMin = 0; //reduce this to allow stretching on upwind side
    float twistMax = 1; //control crunching on downwind side
    float heightFac = 1; //reduce this to make things more bendy
    float normalBendFac = 0.2; //amount to bend normals from pointing straight up
    
    float2 rnd = frac(O.xy * 100);
    float timeRand = rnd.x * 0.2;
    float bendval = WindAnimatedIntensity(float3((O + VL).xy, O.z), timeRand, Weather, NoiseMap, NoiseSS);
    float BendIntensity = min(1, max(0.0001, bendval + 0.0001));
    float WindAngle = Weather.WindAngle + sin(Weather.WindTime * (0.9 + rnd.y * 0.1)) * 0.3;
    float2 WindDirection = float2(cos(WindAngle), sin(WindAngle));
    float2 WindTangent = float2(WindDirection.y, -WindDirection.x);
    
    float Height = MeshHeight * heightFac;
    float Radius = (Height / BendIntensity) * 0.63661977; //(2/pi)
    float VLd = dot(VL.xy, WindDirection); //VL component along Wind(Bend) direction
    float VLt = dot(VL.xy, WindTangent); //VL component along Wind(Bend) tangent
    float2 TangentComponent = VLt * WindTangent;
    float A = VL.z / Radius;
    float2 Av = float2(-cos(A), sin(A));
    float2 Am = Av * (Radius - max(twistMin, VLd * twistFac)); //float2 Am = Av * (Radius - VLd); //(changed to allow bending whole 3D models instead of single blades)
    float VCx = Am.x + Radius + (VLd * min(twistMax, 1 - twistFac)); //float VCx = Am.x + Radius; //(each vertex will bend around its own center, instead of the model center)
    float2 FinXY = (VCx * WindDirection) + TangentComponent; //final vector XY
    float3 FinXYZ = float3(FinXY, Am.y); //final 3D vector (still relative to O)
    float3 FinOff = FinXYZ - VL;
    
    float3 normalCenter = float3(WindDirection * Radius, 0);
    float3 normalBent = normalize(FinXYZ + normalCenter);
    Normal = lerp(Normal, normalBent, normalBendFac);

    return FinOff;
}


float3 WindSimpleMotion(float3 O, float3 VL, GlobalWeatherParams Weather, Texture2D<float4> NoiseMap, SamplerState NoiseSS)
{
    float2 rnd = frac(O.xy * 100);
    float timeRand = rnd.x * 0.2;
    float bendval = WindAnimatedIntensity(float3((O + VL).xy, O.z), timeRand, Weather, NoiseMap, NoiseSS);
    float WindAngle = Weather.WindAngle + sin(Weather.WindTime * (0.9 + rnd.y * 0.1)) * 0.3;
    float2 WindDirection = float2(cos(WindAngle), sin(WindAngle));
    float3 FinOff = float3(WindDirection, -bendval * 0.1) * bendval;
    return FinOff;
}

