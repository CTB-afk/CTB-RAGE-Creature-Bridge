using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class Light : BaseObject, MetaNode
    {
        public LightParams Params;
        public BoundingBox BoundingBox;
        public Entity Entity;
        public Piece Piece;
        public Shader Shader = CoreShaders.Get<LightShader>();
        public SceneView SceneView;//shadowmap or envmap view
        public bool StreamStaticShadowmap;
        public bool StreamUpdateShadowmap;
        public bool DisableSelfShadow;

        public Vector3 WorldPosition
        {
            get
            {
                var p = Params.Position;
                var bones = (Entity?.Skeleton ?? Piece?.Skeleton)?.BoneTransforms;
                if (Params.UseBone && (bones != null) && (Params.BoneIndex >= 0) && (Params.BoneIndex < bones.Length))
                {
                    p = bones[Params.BoneIndex].Transform(p);
                }
                if (Entity != null)
                {
                    p = Entity.WorldTransform.MultiplyW(p);
                }
                return p;
            }
        }
        public Quaternion WorldOrientation
        {
            get
            {
                //TODO!
                return Quaternion.Identity;
            }
        }
        public Vector3 WorldScale
        {
            get
            {
                //TODO!
                return Vector3.One;
            }
        }



        public void UpdateBoundingBox()
        {
            BoundingBox = Params.GetBoundingBox();
        }


        public void EnsureSceneView(Scene scene)
        {
            if (SceneView != null) return;
            if ((Params.CastShadows == false) && (Params.Type != LightType.Ambient)) return;

            switch (Params.Type)
            {
                case LightType.Ambient:
                    SceneView = SceneView.CreateEnviromap(scene, this);
                    break;
                case LightType.Directional:
                    SceneView = SceneView.CreateCSMShadowmap(scene, this);
                    break;
                case LightType.Spot:
                    SceneView = SceneView.CreateSpotShadowmap(scene, this);
                    break;
                case LightType.Point:
                    //SceneView = SceneView.CreatePointShadowmap(scene, this);
                    break;
                case LightType.Capsule:
                    //SceneView = SceneView.CreateCapsuleShadowmap(scene, this);
                    break;
            }
        }



        public bool RayIntersect(SceneRayIntersection ri)
        {
            return Params.RayIntersect(ri);
        }


        public static Light CreateAmbient(bool envmap, Vector3 c0up, Vector3 c0dn, Vector3 c1up, Vector3 c1dn, float intensity)
        {
            var l = new Light();
            l.Params.Type = LightType.Ambient;
            l.Params.Intensity = intensity;
            l.Params.UseEnvironmentMap = envmap;
            l.Params.Colour1 = c0up;
            l.Params.Colour2 = c0dn;
            l.Params.Colour3 = c1up;
            l.Params.Colour4 = c1dn;
            l.UpdateBoundingBox();
            return l;
        }
        public static Light CreateDirectional(Vector3 dir, Vector3 colour, Vector3 ambient, float intensity)
        {
            var l = new Light();
            l.Params.Type = LightType.Directional;
            l.Params.Direction = dir;
            l.Params.Colour1 = colour;
            l.Params.Colour2 = ambient;
            l.Params.Intensity = intensity;
            l.Params.CastShadows = true;
            l.UpdateBoundingBox();
            return l;
        }
        public static Light CreateSpot(Vector3 pos, Vector3 dir, Vector3 tx, Vector3 ty, Vector3 colour, float intensity, float range, float power, float innerAngle, float outerAngle)
        {
            var l = new Light();
            l.Params.Type = LightType.Spot;
            l.Params.Position = pos;
            l.Params.Direction = dir;
            l.Params.TangentX = tx;
            l.Params.TangentY = ty;
            l.Params.Colour1 = colour;
            l.Params.Intensity = intensity;
            l.Params.Range = range;
            l.Params.Power = power;
            l.Params.Angle1 = innerAngle;
            l.Params.Angle2 = outerAngle;
            l.Params.CastShadows = true;
            l.Params.ShadowNearClip = range * 0.001f;
            l.UpdateBoundingBox();
            return l;
        }
        public static Light CreatePoint(Vector3 pos, Vector3 colour, float intensity, float range, float power)
        {
            var l = new Light();
            l.Params.Type = LightType.Point;
            l.Params.Position = pos;
            l.Params.Colour1 = colour;
            l.Params.Intensity = intensity;
            l.Params.Range = range;
            l.Params.Power = power;
            l.UpdateBoundingBox();
            return l;
        }
        public static Light CreateCapsule(Vector3 pos, Vector3 ext, Vector3 dir, Vector3 tx, Vector3 ty, Vector3 colour, float intensity, float range, float power)
        {
            var l = new Light();
            l.Params.Type = LightType.Capsule;
            l.Params.Extents = ext;
            l.Params.Position = pos;
            l.Params.Direction = dir;
            l.Params.TangentX = tx;
            l.Params.TangentY = ty;
            l.Params.Colour1 = colour;
            l.Params.Intensity = intensity;
            l.Params.Range = range;
            l.Params.Power = power;
            l.UpdateBoundingBox();
            return l;
        }


        public virtual Light Clone()
        {
            var l = MemberwiseClone() as Light;
            return l;
        }


        private static Shape SpotMesh;
        private static Shape PointMesh;
        private static Shape CapsuleMesh;
        public static Shape GetSpotMesh()
        {
            if (SpotMesh == null)
            {
                SpotMesh = Shape.CreateConeLight(3, false, 1.0f, 0.0f);
            }
            return SpotMesh;
        }
        public static Shape GetPointMesh()
        {
            if (PointMesh == null)
            {
                PointMesh = Shape.CreateSphere(4, true, 1.0f);
            }
            return PointMesh;
        }
        public static Shape GetCapsuleMesh()
        {
            if (CapsuleMesh == null)
            {
                CapsuleMesh = Shape.CreateCapsule(5, false, 1.0f, 0.0f);
            }
            return CapsuleMesh;
        }

        private static Piece SpotPiece;
        private static Piece PointPiece;
        private static Piece CapsulePiece;
        public static Piece GetSpotPiece()
        {
            if (SpotPiece == null)
            {
                SpotPiece = new Piece(GetSpotMesh());
            }
            return SpotPiece;
        }
        public static Piece GetPointPiece()
        {
            if (PointPiece == null)
            {
                PointPiece = new Piece(GetPointMesh());
            }
            return PointPiece;
        }
        public static Piece GetCapsulePiece()
        {
            if (CapsulePiece == null)
            {
                CapsulePiece = new Piece(GetCapsuleMesh());
            }
            return CapsulePiece;
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Params = reader.ReadStruct<LightParams>("Params");
            UpdateBoundingBox();
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            if (Name != null) writer.WriteString("Name", Name);
            writer.WriteStruct("Params", Params);
        }
    }

    public enum LightType : uint
    {
        Ambient = 0,
        Directional = 1,
        Spot = 2,
        Point = 3,
        Capsule = 4,
    }

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public struct LightParams
    {
        public LightType Type;
        public Vector3 Extents;
        public Vector3 Position;
        public Vector3 Direction;
        public Vector3 TangentX;
        public Vector3 TangentY;
        public Vector3 Colour1;
        public Vector3 Colour2;
        public Vector3 Colour3;
        public Vector3 Colour4;
        public Vector4 CullPlane;
        public float Intensity;
        public float Range; //aka falloff
        public float Power; //aka falloff exponent
        public float Angle1;
        public float Angle2;
        public float ShadowNearClip;
        public bool CastShadows;
        public bool UseEnvironmentMap;
        public bool UseEnvironmentBasis;//allow envmap to rotate using Direction and tangents
        public int BoneIndex;
        public bool UseBone;
        public bool Disabled;//toggled due to time of day, controls whether or not this light is rendered

        public Vector4 AmbientBasisX => new Vector4(TangentX, UseEnvironmentBasis ? 1.0f : 0.0f);


        public bool RayIntersect(SceneRayIntersection ri)
        {
            float hitdist;
            switch (Type)
            {
                case LightType.Spot:
                    var ss = new BoundingSphere(Position, Range);
                    if (ri.Ray.Intersects(ref ss, out hitdist) && (hitdist < ri.CurrentHitDist))
                    {
                        var cr = MathF.Sin(Angle2);
                        var ch = MathF.Cos(Angle2);
                        var isflat = (ch < 0.01f);
                        var sc = new BoundingCone();
                        sc.PointA = Position;
                        sc.PointB = Position + Direction * (ch * Range);
                        sc.RadiusA = isflat ? Range : 0.0f;
                        sc.RadiusB = isflat ? Range : cr * Range;
                        sc.Capped = isflat;
                        if (ri.Ray.Intersects(ref sc, out var hitdist2) && (hitdist2 > 0) && (hitdist2 < ri.CurrentHitDist))
                        {
                            ri.CurrentHitDist = hitdist2;
                            return true;
                        }
                        if (hitdist > 0)
                        {
                            var hpr = ri.Ray.Position + ri.Ray.Direction * hitdist;//sphere hit point
                            var hpd = Vector3.Normalize(hpr - Position);
                            var hdd = Vector3.Dot(hpd, Direction);
                            if (hdd > ch)
                            {
                                ri.CurrentHitDist = hitdist;
                                return true;
                            }
                        }
                    }
                    break;
                case LightType.Point:
                    var bs = new BoundingSphere(Position, Range);
                    if (ri.Ray.Intersects(ref bs, out hitdist) && (hitdist > 0) && (hitdist < ri.CurrentHitDist))
                    {
                        ri.CurrentHitDist = hitdist;
                        return true;
                    }
                    break;
                case LightType.Capsule:
                    var ex = Direction * Extents.Y;
                    var bc = new BoundingCapsule(Position - ex, Position + ex, Range);
                    if (ri.Ray.Intersects(ref bc, out hitdist) && (hitdist > 0) && (hitdist < ri.CurrentHitDist))
                    {
                        ri.CurrentHitDist = hitdist;
                        return true;
                    }
                    break;
            }
            return false;
        }

        public BoundingBox GetBoundingBox()
        {
            var r = new Vector3(Range);
            switch (Type)
            {
                default:
                case LightType.Ambient:
                case LightType.Directional:
                    return new BoundingBox(new Vector3(-1e30f), new Vector3(1e30f));
                case LightType.Spot:
                    return new BoundingBox(Position - r, Position + r);//this could be a lot better!
                case LightType.Point:
                    return new BoundingBox(Position - r, Position + r);
                case LightType.Capsule:
                    var ext = Direction * Extents.Y;
                    var p1 = Position - ext;
                    var p2 = Position + ext;
                    return new BoundingBox(Vector3.Min(p1, p2) - r, Vector3.Max(p1, p2) + r);
            }
        }

    }

}
