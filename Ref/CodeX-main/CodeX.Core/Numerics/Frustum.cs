using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public class Frustum
    {
        public Plane[] Planes = new Plane[6];
        public Vector3 Position;
        public Vector3L Position64;
        public bool EnableFarClip
        {
            get => ClipPlaneCount == 6;
            set => ClipPlaneCount = value ? 6 : 5;
        }
        private int ClipPlaneCount = 5;

        public void Update(ref Matrix4x4 vp)
        {
            //left, right, top, bottom, near, far
            Planes[0] = Plane.Normalize(new Plane((vp.M14 + vp.M11), (vp.M24 + vp.M21), (vp.M34 + vp.M31), (vp.M44 + vp.M41)));
            Planes[1] = Plane.Normalize(new Plane((vp.M14 - vp.M11), (vp.M24 - vp.M21), (vp.M34 - vp.M31), (vp.M44 - vp.M41)));
            Planes[2] = Plane.Normalize(new Plane((vp.M14 - vp.M12), (vp.M24 - vp.M22), (vp.M34 - vp.M32), (vp.M44 - vp.M42)));
            Planes[3] = Plane.Normalize(new Plane((vp.M14 + vp.M12), (vp.M24 + vp.M22), (vp.M34 + vp.M32), (vp.M44 + vp.M42)));
            Planes[4] = Plane.Normalize(new Plane((vp.M14 - vp.M13), (vp.M24 - vp.M23), (vp.M34 - vp.M33), (vp.M44 - vp.M43)));
            Planes[5] = Plane.Normalize(new Plane((vp.M13), (vp.M23), (vp.M33), (vp.M43)));
        }

        public bool ContainsSphere(ref Vector3 c, float cls, float r)
        {
            //cls = c length squared, for optimization
            if (cls < (r * r))
            {
                return true; //frustrum center is in the sphere
            }
            float nr = -r;
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                if (Plane.DotCoordinate(Planes[i], c) < nr)
                {
                    return false;
                }
            }
            return true;
        }
        public bool ContainsSphereNoOpt(ref Vector3 c, float r)
        {
            float nr = -r;
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                if (Plane.DotCoordinate(Planes[i], c) < nr)
                {
                    return false;
                }
            }
            return true;
        }
        public bool ContainsAABB(ref BoundingBox box)
        {
            var c = (box.Maximum + box.Minimum) * 0.5f - Position;
            var e = (box.Maximum - box.Minimum) * 0.5f;
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                var pd = Planes[i].D;
                var pn = Planes[i].Normal;
                var d = (c.X * pn.X) + (c.Y * pn.Y) + (c.Z * pn.Z);
                var r = (e.X * (pn.X > 0 ? pn.X : -pn.X)) + (e.Y * (pn.Y > 0 ? pn.Y : -pn.Y)) + (e.Z * (pn.Z > 0 ? pn.Z : -pn.Z));
                if ((d + r) < -pd) return false;
                //if ((d - r) < -pd) ; //intersecting
            }
            return true;
        }
        public bool ContainsAABB(ref Vector3 cen, ref Vector3 e)
        {
            var c = cen - Position;
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                var pn = Planes[i].Normal;
                var d = (c.X * pn.X) + (c.Y * pn.Y) + (c.Z * pn.Z); //Vector3.Dot(c, pn);// 
                var r = (e.X * (pn.X > 0 ? pn.X : -pn.X)) + (e.Y * (pn.Y > 0 ? pn.Y : -pn.Y)) + (e.Z * (pn.Z > 0 ? pn.Z : -pn.Z)); //Vector3.Dot(e, pn.Abs()); //
                if ((d + r) < 0) return false;
            }
            return true;
        }
        public bool ContainsAABBNoOpt(ref Vector3 bmin, ref Vector3 bmax)
        {
            var c = (bmax + bmin) * 0.5f - Position;
            var e = (bmax - bmin) * 0.5f;
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                var pd = Planes[i].D;
                var pn = Planes[i].Normal;
                var d = (c.X * pn.X) + (c.Y * pn.Y) + (c.Z * pn.Z);
                var r = (e.X * (pn.X > 0 ? pn.X : -pn.X)) + (e.Y * (pn.Y > 0 ? pn.Y : -pn.Y)) + (e.Z * (pn.Z > 0 ? pn.Z : -pn.Z));
                if ((d + r) < -pd) return false;
                //if ((d - r) < -pd) ; //intersecting
            }
            return true;
        }
        public bool ContainsCube(ref Vector3 c, float e)
        {
            for (int i = 0; i < ClipPlaneCount; i++)
            {
                var pd = Planes[i].D;
                var pn = Planes[i].Normal;
                float d = (c.X * pn.X) + (c.Y * pn.Y) + (c.Z * pn.Z);
                float r = (e * (pn.X > 0 ? pn.X : -pn.X)) + (e * (pn.Y > 0 ? pn.Y : -pn.Y)) + (e * (pn.Z > 0 ? pn.Z : -pn.Z));
                if ((d + r) < -pd) return false;
                //if ((d + r) < 0) return false;
            }
            return true;
        }

    }
}
