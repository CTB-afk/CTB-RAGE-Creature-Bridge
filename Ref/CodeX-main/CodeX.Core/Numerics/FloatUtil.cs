using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Numerics
{
    public static class FloatUtil
    {
        public static bool TryParse(string s, out float f)
        {
            if (float.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out f))
            {
                return true;
            }
            return false;
        }
        public static float Parse(string s)
        {
            TryParse(s, out float f);
            return f;
        }
        public static float[] Parse(string[] arr)
        {
            if (arr == null) return null;
            var vals = new float[arr.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                vals[i] = Parse(arr[i]);
            }
            return vals;
        }
        public static string ToString(float f)
        {
            var c = CultureInfo.InvariantCulture;
            var s = f.ToString(c);
            var t = Parse(s);
            if (t == f) return s;
            return f.ToString("G9", c);
        }
        public static string[] ToStrings(float[] arr)
        {
            if (arr == null) return null;
            var strs = new string[arr.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                strs[i] = ToString(arr[i]);
            }
            return strs;
        }

        public static string GetDoubleString(double d)
        {
            return d.ToString(CultureInfo.InvariantCulture);
        }


        public static string GetVector2String(Vector2 v, string d = ", ")
        {
            return $"{ToString(v.X)}{d}{ToString(v.Y)}";
        }
        public static string GetVector2XmlString(Vector2 v)
        {
            return $"x=\"{ToString(v.X)}\" y=\"{ToString(v.Y)}\"";
        }
        public static string GetVector3String(Vector3 v, string d = ", ")
        {
            return $"{ToString(v.X)}{d}{ToString(v.Y)}{d}{ToString(v.Z)}";
        }
        public static string GetVector3StringFormat(Vector3 v, string format)
        {
            var c = CultureInfo.InvariantCulture;
            return $"{v.X.ToString(format, c)}, {v.Y.ToString(format, c)}, {v.Z.ToString(format, c)}";
        }
        public static string GetVector3XmlString(Vector3 v)
        {
            return $"x=\"{ToString(v.X)}\" y=\"{ToString(v.Y)}\" z=\"{ToString(v.Z)}\"";
        }
        public static string GetVector4String(Vector4 v, string d = ", ")
        {
            return $"{ToString(v.X)}{d}{ToString(v.Y)}{d}{ToString(v.Z)}{d}{ToString(v.W)}";
        }
        public static string GetVector4XmlString(Vector4 v)
        {
            return $"x=\"{ToString(v.X)}\" y=\"{ToString(v.Y)}\" z=\"{ToString(v.Z)}\" w=\"{ToString(v.W)}\"";
        }
        public static string GetQuaternionXmlString(Quaternion q)
        {
            return $"x=\"{ToString(q.X)}\" y=\"{ToString(q.Y)}\" z=\"{ToString(q.Z)}\" w=\"{ToString(q.W)}\"";
        }
        public static string GetHalf2String(Half2 v, string d = ", ")
        {
            var f = (Vector2)v;
            return $"{ToString(f.X)}{d}{ToString(f.Y)}";
        }
        public static string GetHalf4String(Half4 v, string d = ", ")
        {
            var f = (Vector4)v;
            return $"{ToString(f.X)}{d}{ToString(f.Y)}{d}{ToString(f.Z)}{d}{ToString(f.W)}";
        }
        public static string GetDec3NString(uint v, string d = ", ")
        {
            var f = Dec3NToVector4(v);
            return $"{ToString(f.X)}{d}{ToString(f.Y)}{d}{ToString(f.Z)}{d}{ToString(f.W)}";
        }
        public static string GetColourFString(ColourF v, string d = ", ")
        {
            var c = CultureInfo.InvariantCulture;
            return $"{v.Red.ToString(c)}{d}{v.Green.ToString(c)}{d}{v.Blue.ToString(c)}{d}{v.Alpha.ToString(c)}";
        }
        public static string GetColourString(Colour v, string d = ", ")
        {
            var c = CultureInfo.InvariantCulture;
            return $"{v.R.ToString(c)}{d}{v.G.ToString(c)}{d}{v.B.ToString(c)}{d}{v.A.ToString(c)}";
        }
        public static string GetShort4NString(ulong v, string d = ", ")
        {
            var f = Short4NToVector4(v);
            return $"{ToString(f.X)}{d}{ToString(f.Y)}{d}{ToString(f.Z)}{d}{ToString(f.W)}";
        }
        public static string GetUShort2String(uint v, string d = ", ")
        {
            var c = CultureInfo.InvariantCulture;
            return $"{((ushort)(v & 0xFFFF)).ToString(c)}{d}{((ushort)((v >> 16) & 0xFFFF)).ToString(c)}";
        }
        public static string GetUShort2NString(uint v, string d = ", ")
        {
            var f = Short2NToVector2(v);
            return $"{ToString(f.X)}{d}{ToString(f.Y)}";
        }

        public static Vector2 ParseVector2String(string s, char d = ',')
        {
            Vector2 p = new Vector2(0.0f);
            string[] ss = s.Split(d);
            if (ss.Length > 0)
            {
                TryParse(ss[0].Trim(), out p.X);
            }
            if (ss.Length > 1)
            {
                TryParse(ss[1].Trim(), out p.Y);
            }
            return p;
        }
        public static Vector3 ParseVector3String(string s, char d = ',')
        {
            Vector3 p = new Vector3(0.0f);
            string[] ss = s.Split(d);
            if (ss.Length > 0)
            {
                TryParse(ss[0].Trim(), out p.X);
            }
            if (ss.Length > 1)
            {
                TryParse(ss[1].Trim(), out p.Y);
            }
            if (ss.Length > 2)
            {
                TryParse(ss[2].Trim(), out p.Z);
            }
            return p;
        }
        public static Vector4 ParseVector4String(string s, char d = ',')
        {
            Vector4 p = new Vector4(0.0f);
            string[] ss = s.Split(d);
            if (ss.Length > 0)
            {
                TryParse(ss[0].Trim(), out p.X);
            }
            if (ss.Length > 1)
            {
                TryParse(ss[1].Trim(), out p.Y);
            }
            if (ss.Length > 2)
            {
                TryParse(ss[2].Trim(), out p.Z);
            }
            if (ss.Length > 3)
            {
                TryParse(ss[3].Trim(), out p.W);
            }
            return p;
        }
        public static Half2 ParseHalf2String(string s, char d = ',')
        {
            return ParseVector2String(s, d);
        }
        public static Half4 ParseHalf4String(string s, char d = ',')
        {
            return ParseVector4String(s, d);
        }
        public static uint ParseDec3NString(string s, char d = ',')
        {
            return Vector4ToDec3N(ParseVector4String(s, d));
        }
        public static Colour ParseColourString(string s, char d = ',')
        {
            var c = CultureInfo.InvariantCulture;
            Colour p = new Colour(0);
            string[] ss = s.Split(d);
            if (ss.Length > 0)
            {
                byte.TryParse(ss[0].Trim(), c, out p.R);
            }
            if (ss.Length > 1)
            {
                byte.TryParse(ss[1].Trim(), c, out p.G);
            }
            if (ss.Length > 2)
            {
                byte.TryParse(ss[2].Trim(), c, out p.B);
            }
            if (ss.Length > 3)
            {
                byte.TryParse(ss[3].Trim(), c, out p.A);
            }
            return p;
        }
        public static ulong ParseShort4NString(string s, char d = ',')
        {
            return Vector4ToShort4N(ParseVector4String(s, d));
        }
        public static uint ParseUShort2String(string s, char d = ',')
        {
            var c = CultureInfo.InvariantCulture;
            uint p = 0;
            string[] ss = s.Split(d);
            if (ss.Length > 0)
            {
                ushort.TryParse(ss[0].Trim(), c, out var x);
                p += x;
            }
            if (ss.Length > 1)
            {
                ushort.TryParse(ss[1].Trim(), c, out var y);
                p += ((uint)y << 16);
            }
            return p;
        }
        public static uint ParseUShort2NString(string s, char d = ',')
        {
            return Vector2ToShort2N(ParseVector2String(s, d));
        }



        [MI(MO.AggressiveInlining)] public static Vector4 Dec3NToVector4(uint u)
        {
            //see https://docs.microsoft.com/en-us/previous-versions/windows/desktop/bb322868(v%3Dvs.85)
            var ux = (u >> 0) & 0x3FF;
            var uy = (u >> 10) & 0x3FF;
            var uz = (u >> 20) & 0x3FF;
            var uw = (u >> 30) & 0x3;
            var sx = (ux & 0x200) > 0;
            var sy = (uy & 0x200) > 0;
            var sz = (uz & 0x200) > 0;
            var x = ((sx ? ux : ~ux) & 0x1FF) / (sx ? 511.0f : -511.0f);
            var y = ((sy ? uy : ~uy) & 0x1FF) / (sy ? 511.0f : -511.0f);
            var z = ((sz ? uz : ~uz) & 0x1FF) / (sz ? 511.0f : -511.0f);
            var w = (uw == 3) ? -1.0f : uw;//(0,1,2)=>(0,1,2); (3)=>(-1)
            return new Vector4(x, y, z, w);
        }
        [MI(MO.AggressiveInlining)] public static uint Vector4ToDec3N(in Vector4 v)
        {
            //see https://docs.microsoft.com/en-us/previous-versions/windows/desktop/bb322868(v%3Dvs.85)
            var sx = (v.X >= 0.0f);
            var sy = (v.Y >= 0.0f);
            var sz = (v.Z >= 0.0f);
            var sw = (v.W >= 0.0f);
            var x = Math.Min((uint)(Math.Abs(v.X) * 511.0f), 511);
            var y = Math.Min((uint)(Math.Abs(v.Y) * 511.0f), 511);
            var z = Math.Min((uint)(Math.Abs(v.Z) * 511.0f), 511);
            var w = Math.Min((uint)(v.W), 2);
            var ux = ((sx ? x : ~x) & 0x1FF) + (sx ? 0x200 : 0);
            var uy = ((sy ? y : ~y) & 0x1FF) + (sy ? 0x200 : 0);
            var uz = ((sz ? z : ~z) & 0x1FF) + (sz ? 0x200 : 0);
            var uw = sw ? w : 3;//(0,1,2)=>(0,1,2); (-1)=>(3)
            var u = ux + (uy << 10) + (uz << 20) + (uw << 30);
            return (uint)u;
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Short4NToVector4(ulong u)
        {
            var ux = (u & 0xFFFF);
            var uy = ((u >> 16) & 0xFFFF);
            var uz = ((u >> 32) & 0xFFFF);
            var uw = ((u >> 48) & 0xFFFF);
            var sx = (ux & 0x8000) > 0;
            var sy = (uy & 0x8000) > 0;
            var sz = (uz & 0x8000) > 0;
            var sw = (uw & 0x8000) > 0;
            var x = ((sx ? ~ux : ux) & 0x7FFF) / (sx ? -32767.0f : 32767.0f);
            var y = ((sy ? ~uy : uy) & 0x7FFF) / (sy ? -32767.0f : 32767.0f);
            var z = ((sz ? ~uz : uz) & 0x7FFF) / (sz ? -32767.0f : 32767.0f);
            var w = ((sw ? ~uw : uw) & 0x7FFF) / (sw ? -32767.0f : 32767.0f);
            return new Vector4(x, y, z, w);
        }
        [MI(MO.AggressiveInlining)] public static ulong Vector4ToShort4N(in Vector4 v)
        {
            var sx = (v.X < 0.0f);
            var sy = (v.X < 0.0f);
            var sz = (v.X < 0.0f);
            var sw = (v.X < 0.0f);
            var x = Math.Min((uint)(Math.Abs(v.X) * 32767.0f), 32767);
            var y = Math.Min((uint)(Math.Abs(v.Y) * 32767.0f), 32767);
            var z = Math.Min((uint)(Math.Abs(v.Z) * 32767.0f), 32767);
            var w = Math.Min((uint)(Math.Abs(v.W) * 32767.0f), 32767);
            var ux = ((sx ? ~x : x) & 0x7FFFul) + (sx ? 0x8000ul : 0ul);
            var uy = ((sy ? ~y : y) & 0x7FFFul) + (sy ? 0x8000ul : 0ul);
            var uz = ((sz ? ~z : z) & 0x7FFFul) + (sz ? 0x8000ul : 0ul);
            var uw = ((sw ? ~w : w) & 0x7FFFul) + (sw ? 0x8000ul : 0ul);
            var u = ux + (uy << 16) + (uz << 32) + (uw << 48);
            return u;
        }

        [MI(MO.AggressiveInlining)] public static Vector2 Short2NToVector2(uint u)
        {
            var ux = (u & 0xFFFF);
            var uy = ((u >> 16) & 0xFFFF);
            var sx = (ux & 0x8000) > 0;
            var sy = (uy & 0x8000) > 0;
            var x = ((sx ? ~ux : ux) & 0x7FFF) / (sx ? -32767.0f : 32767.0f);
            var y = ((sy ? ~uy : uy) & 0x7FFF) / (sy ? -32767.0f : 32767.0f);
            return new Vector2(x, y);
        }
        [MI(MO.AggressiveInlining)] public static uint Vector2ToShort2N(in Vector2 v)
        {
            var sx = (v.X < 0.0f);
            var sy = (v.X < 0.0f);
            var x = Math.Min((uint)(Math.Abs(v.X) * 32767.0f), 32767);
            var y = Math.Min((uint)(Math.Abs(v.Y) * 32767.0f), 32767);
            var ux = ((sx ? ~x : x) & 0x7FFFu) + (sx ? 0x8000u : 0u);
            var uy = ((sy ? ~y : y) & 0x7FFFu) + (sy ? 0x8000u : 0u);
            var u = ux + (uy << 16);
            return u;
        }


        [MI(MO.AggressiveInlining)] public static float Saturate(float f)
        {
            return (f > 1.0f) ? 1.0f : (f < 0.0f) ? 0.0f : f;
        }
        [MI(MO.AggressiveInlining)] public static double Saturate(double f)
        {
            return (f > 1.0) ? 1.0 : (f < 0.0) ? 0.0 : f;
        }
        [MI(MO.AggressiveInlining)] public static float Clamp(float f, float min, float max)
        {
            return f > max ? max : f < min ? min : f;
        }
        [MI(MO.AggressiveInlining)] public static double Clamp(double f, double min, double max)
        {
            return f > max ? max : f < min ? min : f;
        }


        [MI(MO.AggressiveInlining)] public static float Frac(float f)
        {
            return f - MathF.Floor(f);
        }
        [MI(MO.AggressiveInlining)] public static float Frac(double d)
        {
            return (float)(d - Math.Floor(d));
        }

        [MI(MO.AggressiveInlining)] public static float DegToRad(float deg)
        {
            return deg * DegToRadMult;
        }
        [MI(MO.AggressiveInlining)] public static float RadToDeg(float rad)
        {
            return rad * RadToDegMult;
        }


        public const float Pi = 3.1415926535897932384626433832795f;
        public const float NegPi = -Pi;
        public const float TwoPi = Pi * 2.0f;
        public const float HalfPi = Pi / 2.0f;
        public const float FourThirdsPi = 4.1887902047863909846168578443727f;
        public const float DegToRadMult = Pi / 180.0f;
        public const float RadToDegMult = 180.0f / Pi;
        public const float ZeroTolerance = 1E-06f; //dexy: moved here from SharpDX.MathUtil

        [MI(MO.AggressiveInlining)] public static bool IsZero(float a)//dexy: moved here from SharpDX.MathUtil
        {
            return System.Math.Abs(a) < 1E-06f;
        }
        [MI(MO.AggressiveInlining)] public static bool IsOne(float a)//dexy: moved here from SharpDX.MathUtil
        {
            return IsZero(a - 1f);
        }
        [MI(MO.AggressiveInlining)] public unsafe static bool NearEqual(float a, float b)//dexy: moved here from SharpDX.MathUtil
        {
            if (IsZero(a - b))
            {
                return true;
            }

            int num = *(int*)(&a);
            int num2 = *(int*)(&b);
            if (num < 0 != num2 < 0)
            {
                return false;
            }

            return System.Math.Abs(num - num2) <= 4;
        }

        [MI(MO.AggressiveInlining)] public static double Lerp(double from, double to, double amount)//dexy: moved here from SharpDX.MathUtil
        {
            return (1.0 - amount) * from + amount * to;
        }
        [MI(MO.AggressiveInlining)] public static float Lerp(float from, float to, float amount)//dexy: moved here from SharpDX.MathUtil
        {
            return (1f - amount) * from + amount * to;
        }
        [MI(MO.AggressiveInlining)] public static byte Lerp(byte from, byte to, float amount)//dexy: moved here from SharpDX.MathUtil
        {
            return (byte)Lerp((float)from, (float)to, amount);
        }
        [MI(MO.AggressiveInlining)] public static double SmoothStep(double amount)
        {
            if (amount <= 0.0) return 0.0;
            if (amount >= 1.0) return 1.0;
            return amount * amount * (3.0 - 2.0 * amount);
        }
        [MI(MO.AggressiveInlining)] public static float SmoothStep(float amount)//dexy: moved here from SharpDX.MathUtil
        {
            if (amount <= 0f) return 0f;
            if (amount >= 1f) return 1f;
            return amount * amount * (3f - 2f * amount);
        }
        [MI(MO.AggressiveInlining)] public static float SmoothStepInv(float amount)//dexy: a curve same as smoothstep but mirrored around y=x
        {
            if (amount <= 0f) return 0f;
            if (amount >= 1f) return 1f;
            return 0.5f - MathF.Sin(MathF.Asin(1f - 2f * amount) / 3f);
        }

        [MI(MO.AggressiveInlining)] public static Vector3 WrapAngles(Vector3 a)
        {
            var x = WrapAngle(a.X);
            var y = WrapAngle(a.Y);
            var z = WrapAngle(a.Z);
            return new Vector3(x, y, z);
        }
        [MI(MO.AggressiveInlining)] public static float WrapAngle(float a)
        {
            while (a < NegPi) a += TwoPi;
            while (a > Pi) a -= TwoPi;
            return a;
        }
        [MI(MO.AggressiveInlining)] public static float WrapAngleU(float a)
        {
            while (a < 0) a += TwoPi;
            while (a > TwoPi) a -= TwoPi;
            return a;
        }
        [MI(MO.AggressiveInlining)] public static float AngleDiff(float a, float b)
        {
            var d = WrapAngle(a - b);
            return d;
        }
        [MI(MO.AggressiveInlining)] public static Vector3 AngleDiffs(Vector3 a, Vector3 b)
        {
            var x = AngleDiff(a.X, b.X);
            var y = AngleDiff(a.Y, b.Y);
            var z = AngleDiff(a.Z, b.Z);
            return new Vector3(x, y, z);
        }


        [MI(MO.AggressiveInlining)] public static float CatmullRom(float v0, float v1, float v2, float v3, float t)
        {
            //from wikipedia: catmull-rom spline (on https://en.wikipedia.org/wiki/Cubic_Hermite_spline)
            var a = (3.0f * (v1 - v2)) + v3 - v0;
            var b = (2.0f * v0) - (5.0f * v1) + (4.0f * v2) - v3;
            var c = v2 - v0;
            return (0.5f * t * ((t * ((t * a) + b)) + c)) + v1;
        }
        [MI(MO.AggressiveInlining)] public static float CatmullRom(float v0, float v1, float v2, float v3, float t, out float d)
        {
            //version with derivative by dexyfex (yaey calculus)
            var a = (3.0f * (v1 - v2)) + v3 - v0;
            var b = (2.0f * v0) - (5.0f * v1) + (4.0f * v2) - v3;
            var c = v2 - v0;
            d = 0.5f * ((t * ((t * (3.0f * a)) + (2.0f * b))) + c);
            return (0.5f * t * ((t * ((t * a) + b)) + c)) + v1;
        }
        [MI(MO.AggressiveInlining)] public static double CatmullRom(double v0, double v1, double v2, double v3, double t)
        {
            //from wikipedia: catmull-rom spline (on https://en.wikipedia.org/wiki/Cubic_Hermite_spline)
            var a = (3.0 * (v1 - v2)) + v3 - v0;
            var b = (2.0 * v0) - (5.0 * v1) + (4.0 * v2) - v3;
            var c = v2 - v0;
            return (0.5 * t * ((t * ((t * a) + b)) + c)) + v1;
        }
        [MI(MO.AggressiveInlining)] public static double CatmullRom(double v0, double v1, double v2, double v3, double t, out double d)
        {
            //version with derivative by dexyfex (yaey calculus)
            var a = (3.0 * (v1 - v2)) + v3 - v0;
            var b = (2.0 * v0) - (5.0 * v1) + (4.0 * v2) - v3;
            var c = v2 - v0;
            d = 0.5 * ((t * ((t * (3.0 * a)) + (2.0 * b))) + c);
            return (0.5 * t * ((t * ((t * a) + b)) + c)) + v1;
        }


    }
}
