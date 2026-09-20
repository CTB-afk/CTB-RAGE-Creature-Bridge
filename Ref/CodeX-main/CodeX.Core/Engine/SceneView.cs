using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public class SceneView
    {
        public Scene Scene;
        public Camera Camera;
        public Light Light; //optional
        public SceneView Cascade; //optional, use for CubeMap (for cube sides) and ShadowMap (for cascade shadows)
        public ShadowView ShadowView; //optional, calculates and stores shadowmap view data
        public bool RenderEveryFrame;
        public bool RenderThisFrame;
        public bool RenderCompleted;
        public SceneViewParams Params;
        public List<SceneViewProjection> Projections;
        public SceneViewProjection LocalProjection;
        public HashSet<Entity> ViewEntities;//optional set of entities to only render in this view
        public Level EnvLevel;//level to begin rendering envmap from
        public Vector3 EnvLevelPos;
        public Vector3L EnvLevelPos64;
        public Quaternion EnvLevelOri;
        public Quaternion EnvLevelRel;
        public bool LocalOnly;//only use local projection, don't use multiple

        public SceneViewType Type { get => Params.Type; }
        public SceneViewShading Shading { get => Params.Shading; }


        public bool IsInvalidated;//currently only used by environment map
        public void Invalidate(bool immediate)
        {
            IsInvalidated = true;
        }


        private List<SceneViewProjection> ProjectionsPool = new List<SceneViewProjection>();
        private int ProjectionsPoolIndex = 0;
        private SceneViewProjection GetPooledProjection()
        {
            while (ProjectionsPool.Count <= ProjectionsPoolIndex)
            {
                ProjectionsPool.Add(new SceneViewProjection(this));
            }
            return ProjectionsPool[ProjectionsPoolIndex++];
        }

        private static readonly Vector3[] CubemapFwd = { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ };
        private static readonly Vector3[] CubemapUp = { Vector3.UnitY, Vector3.UnitY, -Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY };

        public SceneView()
        {
            Projections = new List<SceneViewProjection>();
            LocalProjection = new SceneViewProjection(this);
        }

        public virtual bool Update()
        {
            //return true to update entities for projections this frame

            switch (Type)
            {
                case SceneViewType.Screen:
                case SceneViewType.Overlay:
                case SceneViewType.Texture:
                    UpdateDefault();
                    break;
                case SceneViewType.CubeMap:
                    UpdateCubemap();
                    break;
                case SceneViewType.EnviroMap:
                    UpdateEnviromap();
                    break;
                case SceneViewType.ShadowMap:
                    if (Light != null)
                    {
                        switch (Light.Params.Type)
                        {
                            case LightType.Directional:
                                UpdateCSMShadowmap();
                                break;
                            case LightType.Spot:
                                UpdateSpotShadowmap();
                                break;
                            case LightType.Point:
                                UpdatePointShadowmap();
                                break;
                            case LightType.Capsule:
                                UpdateCapsuleShadowmap();
                                break;
                        }
                    }
                    break;
            }

            if ((RenderEveryFrame || RenderThisFrame) == false) return false;
            return true;
        }
        public virtual bool RenderThreadSync()
        {
            //return true to allow this view to be rendered this frame

            if (Type == SceneViewType.None) return false;
            if (RenderCompleted == false) RenderThisFrame = true;
            if ((RenderEveryFrame || RenderThisFrame) == false) return false;
            if (RenderCompleted) IsInvalidated = false;
            RenderThisFrame = false;

            if (ShadowView != null)
            {
                ShadowView.UpdateRenderData();
            }

            return true;
        }

        private void UpdateDefault()
        {
            var p = LocalProjection.Params;
            if (Camera != null)
            {
                p.RelMatrix = Matrix4x4.Identity;
                p.RelInvMatrix = Matrix4x4.Identity;
                p.ViewMatrix = Camera.ViewMatrix;
                p.ViewInvMatrix = Matrix4x4Ext.Invert(p.ViewMatrix);
                p.ProjMatrix = Camera.ProjMatrix;
                p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
                p.ViewProjMatrix = Camera.ViewProjMatrix;
                p.ViewProjInvMatrix = Camera.ViewProjInvMatrix;
                p.Position = Camera.Position;
                p.Position64 = Camera.FollowEntity?.Position64 ?? new Vector3L();
                Params.Width = Camera.Width;
                Params.Height = Camera.Height;
            }
            LocalProjection.Params = p;
            LocalProjection.Frustum.Update(ref p.ViewProjMatrix);
            LocalProjection.Frustum.Position = p.Position;
            LocalProjection.Frustum.Position64 = p.Position64;
            LocalProjection.Level = Camera?.FollowEntity?.Level;
            UpdateProjections();
        }
        private void UpdateEnviromap()
        {
            int i = 0;
            var c = this;
            const float fov = (float)(0.5 * Math.PI);
            var znear = Camera.ZNear;
            var zfar = Camera.ZFar;
            var campos = Camera.Position;
            var campos64 = Camera.FollowEntity?.Position64 ?? new Vector3L();
            var camlevel = Camera.FollowEntity?.Level;
            if (EnvLevel != null)
            {
                campos = EnvLevelPos;
                campos64 = EnvLevelPos64;
                camlevel = EnvLevel;
            }
            var deltap = EnvironmentMap.AutoUpdateSetting.GetBool() ? (LocalProjection.Params.Position - campos).Length() : 0.0f;
            var update = (IsInvalidated || (deltap > 15.0f));//only update the cubemap if the camera moved a certain amount. TODO: configure/change this!
            RenderThisFrame = update;
            while (c != null)
            {
                var zax = CubemapFwd[i];
                var yax = CubemapUp[i];
                var xax = Vector3.Cross(yax, zax);
                var p = c.LocalProjection.Params;
                p.RelMatrix = Matrix4x4.Identity;
                p.RelInvMatrix = Matrix4x4.Identity;
                p.ViewMatrix.Row1(new Vector4(xax, 0));
                p.ViewMatrix.Row2(new Vector4(yax, 0));
                p.ViewMatrix.Row3(new Vector4(zax, 0));
                p.ViewMatrix.Row4(Vector4.UnitW);
                p.ViewInvMatrix = Matrix4x4Ext.Invert(p.ViewMatrix);
                p.ProjMatrix = Matrix4x4Ext.PerspectiveFovRH(fov, 1.0f, zfar, znear);
                p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
                p.ViewProjMatrix = Matrix4x4.Multiply(p.ViewMatrix, p.ProjMatrix);
                p.ViewProjInvMatrix = Matrix4x4Ext.Invert(p.ViewProjMatrix);
                p.Position = update ? campos : p.Position;
                p.Position64 = update ? campos64 : p.Position64;
                c.LocalProjection.Params = p;
                c.LocalProjection.Frustum.Update(ref p.ViewProjMatrix);
                c.LocalProjection.Frustum.Position = p.Position;
                c.LocalProjection.Frustum.Position64 = p.Position64;
                c.LocalProjection.Level = camlevel;
                c.EnvLevel = EnvLevel;
                c.EnvLevelPos = EnvLevelPos;
                c.EnvLevelPos64 = EnvLevelPos64;
                c.EnvLevelOri = EnvLevelOri;
                c.UpdateProjections();
                i++;
                c = c.Cascade;
            }
        }
        private void UpdateCubemap()
        {
            int i = 0;
            var c = this;
            const float fov = (float)(0.5 * Math.PI);
            var znear = Camera.ZNear;
            var zfar = Camera.ZFar;
            var campos = Camera.Position;
            var campos64 = Camera.FollowEntity?.Position64 ?? new Vector3L();
            var camlevel = Camera.FollowEntity?.Level;
            if (EnvLevel != null)
            {
                campos = EnvLevelPos;
                campos64 = EnvLevelPos64;
                camlevel = EnvLevel;
            }
            while (c != null)
            {
                var zax = CubemapFwd[i];
                var yax = CubemapUp[i];
                var xax = Vector3.Cross(yax, zax);
                var p = c.LocalProjection.Params;
                p.RelMatrix = Matrix4x4.Identity;
                p.RelInvMatrix = Matrix4x4.Identity;
                p.ViewMatrix.Row1(new Vector4(xax, 0));
                p.ViewMatrix.Row2(new Vector4(yax, 0));
                p.ViewMatrix.Row3(new Vector4(zax, 0));
                p.ViewMatrix.Row4(Vector4.UnitW);
                p.ViewInvMatrix = Matrix4x4Ext.Invert(p.ViewMatrix);
                p.ProjMatrix = Matrix4x4Ext.PerspectiveFovRH(fov, 1.0f, zfar, znear);
                p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
                p.ViewProjMatrix = Matrix4x4.Multiply(p.ViewMatrix, p.ProjMatrix);
                p.ViewProjInvMatrix = Matrix4x4Ext.Invert(p.ViewProjMatrix);
                p.Position = campos;
                p.Position64 = campos64;
                c.RenderThisFrame = true;
                c.LocalProjection.Params = p;
                c.LocalProjection.Frustum.Update(ref p.ViewProjMatrix);
                c.LocalProjection.Frustum.Position = p.Position;
                c.LocalProjection.Frustum.Position64 = p.Position64;
                c.LocalProjection.Level = camlevel;
                c.EnvLevel = EnvLevel;
                c.EnvLevelPos = EnvLevelPos;
                c.EnvLevelPos64 = EnvLevelPos64;
                c.EnvLevelOri = EnvLevelOri;
                c.UpdateProjections();
                i++;
                c = c.Cascade;
            }
        }
        private void UpdateCSMShadowmap()
        {
            var csmv = ShadowView as CSMShadowView;
            if (csmv == null) return;


            var closestz = 0.0f;
            var closestd = 500.0f;
            var worldBox = new BoundingBox();
            var defaultView = Scene.DefaultView;
            var defaultProj = defaultView.Projections[0];//todo: use all projections for shadows
            if (defaultProj.Entities.Count > 0) //determine the shadowmap worldbox from the default view entities
            {
                worldBox.Minimum = new Vector3(float.MaxValue);
                worldBox.Maximum = new Vector3(float.MinValue);
                var ec = defaultProj.Entities.Count;
                for (int e = 0; e < ec; e++)
                {
                    var ent = defaultProj.Entities[e];
                    if (ent.StreamingDistance <= 0.0f) continue;
                    if (ent.StreamingDistance < closestd)
                    {
                        closestd = ent.StreamingDistance;
                        closestz = ent.Position.Z - Camera.Position.Z;
                    }
                    //if ((ec > 20) && (ent.BoundingSphere.Radius > 100)) continue;
                    //if (ent.StreamingDistance - ent.BoundingSphere.Radius > 100) continue;
                    //worldBox.Minimum = Vector3.Min(worldBox.Minimum, ent.BoundingBox.Minimum);
                    //worldBox.Maximum = Vector3.Max(worldBox.Maximum, ent.BoundingBox.Maximum);
                }
            }

            var acz = Math.Abs(closestz);
            var xrng = Math.Max(acz, 500.0f);
            var zrng = Math.Max(10.0f, acz);
            var boxz = Camera.Position.Z + closestz;
            worldBox.Minimum = Camera.Position - new Vector3(xrng);
            worldBox.Maximum = Camera.Position + new Vector3(xrng);
            worldBox.Minimum.Z = boxz - zrng;
            worldBox.Maximum.Z = boxz + zrng;




            //worldBox.Minimum = Camera.Position - 10.0f;
            //worldBox.Maximum = Camera.Position + 10.0f;

            csmv.Update(Camera, Light.Params.Direction, worldBox);

            int i = 0;
            var c = this;
            while (c != null)
            {
                var cascade = csmv.Cascades[i];
                var p = c.LocalProjection.Params;
                p.RelMatrix = Matrix4x4.Identity;
                p.RelInvMatrix = Matrix4x4.Identity;
                p.ViewMatrix = csmv.LightView;
                p.ViewInvMatrix = Matrix4x4Ext.Invert(p.ViewMatrix);
                p.ProjMatrix = cascade.RenderData.Ortho;
                p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
                p.ViewProjMatrix = cascade.RenderData.Matrix;
                p.ViewProjInvMatrix = cascade.RenderData.MatrixInv;
                p.Position = csmv.SceneOrigin;
                p.Position64 = Camera.FollowEntity?.Position64 ?? new Vector3L();
                c.LocalProjection.Params = p;
                c.LocalProjection.Frustum.Update(ref p.ViewProjMatrix);
                c.LocalProjection.Frustum.Position = csmv.SceneOrigin;
                c.LocalProjection.Frustum.Position64 = p.Position64;
                c.LocalProjection.Level = Camera.FollowEntity?.Level;
                c.LocalProjection.MinEntitySize = cascade.RenderData.WorldUnitsPerTexel * 4.0f * Math.Max(i*i, 1);
                c.Projections.Clear();
                c.Projections.Add(c.LocalProjection);
                i++;
                c = c.Cascade;
            }
        }
        private void UpdateSpotShadowmap()
        {
            var ssv = ShadowView as SpotShadowView;
            if (ssv == null) return;

            var p = LocalProjection.Params;
            if (Light != null)
            {
                var ent = Light.Entity;
                var skel = ent?.Skeleton ?? ent?.Piece?.Skeleton;
                var bones = skel?.BoneTransforms;
                var pos = Light.Params.Position;
                var dir = Light.Params.Direction;
                var tan = Light.Params.TangentX;
                if (Light.Params.UseBone && (bones != null) && (Light.Params.BoneIndex >= 0) && (Light.Params.BoneIndex < bones.Length))
                {
                    var bone = bones[Light.Params.BoneIndex];
                    pos = bone.Transform(pos);
                    dir = bone.Rotate(dir);
                    tan = bone.Rotate(tan);
                }
                if (ent != null)
                {
                    pos = ent.WorldTransform.MultiplyW(pos);
                    dir = ent.WorldTransform.MultiplyRot(dir);
                    tan = ent.WorldTransform.MultiplyRot(tan);
                }
                var tany = Vector3.Normalize(Vector3.Cross(dir, tan));
                p.RelMatrix = Matrix4x4.Identity;
                p.RelInvMatrix = Matrix4x4.Identity;
                p.ViewMatrix = Matrix4x4Ext.LookAtRH(Vector3.Zero, dir, tany);
                p.ViewInvMatrix = Matrix4x4Ext.Invert(p.ViewMatrix);
                p.ProjMatrix = Matrix4x4Ext.PerspectiveFovRH(Light.Params.Angle2*2.0f, 1, Light.Params.ShadowNearClip, Light.Params.Range);
                p.ProjInvMatrix = Matrix4x4Ext.Invert(p.ProjMatrix);
                p.ViewProjMatrix = Matrix4x4.Multiply(p.ViewMatrix, p.ProjMatrix);
                p.ViewProjInvMatrix = Matrix4x4Ext.Invert(p.ViewProjMatrix);
                p.Position = pos;
                p.Position64 = Vector3L.Zero;
            }
            LocalProjection.Params = p;
            LocalProjection.Frustum.Update(ref p.ViewProjMatrix);
            LocalProjection.Frustum.Position = p.Position;
            LocalProjection.Frustum.Position64 = p.Position64;
            LocalProjection.Frustum.EnableFarClip = true;
            LocalProjection.Level = Camera?.FollowEntity?.Level;
            Projections.Clear();
            Projections.Add(LocalProjection);
            RenderThisFrame = true;
        }
        private void UpdatePointShadowmap()
        {
            //TODO
        }
        private void UpdateCapsuleShadowmap()
        {
            //TODO
        }


        private void UpdateProjections()
        {
            ProjectionsPoolIndex = 0;
            Projections.Clear();
            if (LocalOnly || (Camera?.FollowEntity == null))
            {
                Projections.Add(LocalProjection);
                return;
            }

            var level = EnvLevel ?? Camera.CurrentLevel;
            var cpos = LocalProjection.Params.Position64;
            var viewPos = new Vector3D(LocalProjection.Params.Position);
            var viewDir = -LocalProjection.Params.ViewMatrix.Column3().XYZ();
            var viewUp = LocalProjection.Params.ViewMatrix.Column2().XYZ();
            var projMatrix = LocalProjection.Params.ProjMatrix;
            var projInvMatrix = LocalProjection.Params.ProjInvMatrix;
            var relOri = Quaternion.Identity;

            if (EnvLevel != null)
            {
                viewDir = EnvLevelOri.Multiply(viewDir);
                viewUp = EnvLevelOri.Multiply(viewUp);
                relOri = EnvLevelRel;
            }

            var prevp = (SceneViewProjection)null;
            while (level != null)
            {
                var p = GetPooledProjection();
                Projections.Add(p);

                var q = QuaternionExt.LookAtRH(Vector3.Zero, viewDir, viewUp);
                var crpos = cpos + new Vector3L(viewPos * level.UnitsPerMeter);
                p.Level = level;
                p.Params.ProjMatrix = projMatrix;
                p.Params.ProjInvMatrix = projInvMatrix;
                p.Params.RelMatrix = relOri.ToMatrix();
                p.Params.RelInvMatrix = Quaternion.Inverse(relOri).ToMatrix();
                p.Params.ViewMatrix = q.ToMatrix();
                p.Params.ViewInvMatrix = Matrix4x4Ext.Invert(p.Params.ViewMatrix);
                p.Params.ViewProjMatrix = Matrix4x4.Multiply(p.Params.ViewMatrix, p.Params.ProjMatrix);
                p.Params.ViewProjInvMatrix = Matrix4x4Ext.Invert(p.Params.ViewProjMatrix);
                p.Params.Position64 = crpos;
                p.Params.Position = viewPos.ToVector3();
                p.Frustum.Update(ref p.Params.ViewProjMatrix);
                p.Frustum.Position64 = crpos;
                p.Frustum.Position = viewPos.ToVector3();

                viewDir = level.Orientation.Multiply(viewDir);
                viewUp = level.Orientation.Multiply(viewUp);
                var plevel = level.Level;
                if (plevel != null)
                {
                    var uconv = level.MetersPerUnit * plevel.UnitsPerMeter;
                    viewPos = new Vector3D(level.Position) + level.Orientation.Multiply(viewPos);
                    cpos = level.Position64 + new Vector3L(level.Orientation.Multiply(cpos.ToVector3D()) * uconv);
                    relOri = level.Orientation * relOri;
                }
                level = plevel;

                p.ChildProjection = prevp;
                if (prevp != null)
                {
                    prevp.ParentProjection = p;
                }
                prevp = p;
            }


        }

        public void ClearProjections()
        {
            for (int i = 0; i < Projections.Count; i++)
            {
                Projections[i].Clear();
            }
        }

        public static SceneView CreateDefault(Scene s)
        {
            var v = new SceneView();
            v.Scene = s;
            v.Camera = s.Camera;
            v.RenderEveryFrame = true;
            v.Params.Type = SceneViewType.Screen;
            v.Params.Shading = SceneViewShading.Deferred;
            v.Params.LodLevel = 0;
            v.Params.Order = 100000;
            v.Params.PostProcessing = true;
            return v;
        }
        public static SceneView CreateEnviromap(Scene s, Light l)
        {
            SceneView r = null;
            SceneView p = null;
            var ts = EnvironmentMap.EnvMapSize;
            for (int i = 0; i < 6; i++)//add a cascaded view for each of the cube faces
            {
                var v = new SceneView();
                v.Scene = s;
                v.Camera = s.Camera;
                v.Light = l;
                v.RenderEveryFrame = false;
                v.RenderThisFrame = true;
                v.IsInvalidated = true;
                v.Params.Type = SceneViewType.EnviroMap;
                v.Params.Shading = SceneViewShading.Forward;
                v.Params.LodLevel = 2;
                v.Params.Order = 1000 + i;
                v.Params.Cascade = i;
                v.Params.Width = ts;
                v.Params.Height = ts;
                v.Params.SampleCount = 1;
                v.Params.PostProcessing = true;
                if (r == null) r = v;
                if (p != null) p.Cascade = v;
                p = v;
            }
            return r;
        }
        public static SceneView CreateCSMShadowmap(Scene s, Light l)
        {
            SceneView r = null;
            SceneView p = null;
            var cc = CSMShadowmap.CascadeCount.GetInt();
            var ts = CSMShadowmap.TextureSize.GetInt();
            for (int i = 0; i < cc; i++)
            {
                var v = new SceneView();
                v.Scene = s;
                v.Camera = s.Camera;
                v.Light = l;
                v.RenderEveryFrame = true;
                v.Params.Type = SceneViewType.ShadowMap;
                v.Params.Shading = SceneViewShading.DepthOnly;
                v.Params.LodLevel = 0;
                v.Params.Order = 100 + i;
                v.Params.Cascade = i;
                v.Params.Width = ts;
                v.Params.Height = ts;
                if (r == null) r = v;
                if (p != null) p.Cascade = v;
                p = v;
            }

            r.ShadowView = new CSMShadowView();

            return r;
        }
        public static SceneView CreateSpotShadowmap(Scene s, Light l)
        {
            var ts = SpotShadowmap.TextureSize.GetInt();
            var v = new SceneView();
            v.Scene = s;
            v.Light = l;
            v.Camera = s.Camera;
            v.Params.Type = SceneViewType.ShadowMap;
            v.Params.Shading = SceneViewShading.DepthOnly;
            v.Params.LodLevel = 0;
            v.Params.Order = 200;
            v.Params.Width = ts;
            v.Params.Height = ts;
            v.ShadowView = new SpotShadowView(l);
            return v;
        }
        public static SceneView CreatePointShadowmap(Scene s, Light l)
        {
            //TODO: setup cascade for DPM/cube
            var v = new SceneView();
            v.Scene = s;
            v.Light = l;
            v.Camera = s.Camera;
            v.Params.Type = SceneViewType.ShadowMap;
            v.Params.Shading = SceneViewShading.DepthOnly;
            v.Params.LodLevel = 0;
            v.Params.Order = 300;
            return v;
        }
        public static SceneView CreateCapsuleShadowmap(Scene s, Light l)
        {
            //TODO: setup cascade for DPM/cube
            var v = new SceneView();
            v.Scene = s;
            v.Light = l;
            v.Camera = s.Camera;
            v.Params.Type = SceneViewType.ShadowMap;
            v.Params.Shading = SceneViewShading.DepthOnly;
            v.Params.LodLevel = 0;
            v.Params.Order = 400;
            return v;
        }
        public static SceneView CreateOverlay(Scene s)
        {
            var v = new SceneView();
            v.Scene = s;
            v.RenderEveryFrame = true;
            v.Params.Type = SceneViewType.Overlay;
            v.Params.Shading = SceneViewShading.LDR;
            v.Params.LodLevel = 0;
            v.Params.Order = 1000000;
            return v;
        }
        public static SceneView CreateTexture(Scene s, int w, int h, int sc = 1, int sq = 0)
        {
            var v = new SceneView();
            v.Scene = s;
            v.RenderEveryFrame = true;
            v.Params.Type = SceneViewType.Texture;
            v.Params.Shading = SceneViewShading.Forward;
            v.Params.LodLevel = 0;
            v.Params.Order = 10000;
            v.Params.Width = w;
            v.Params.Height = h;
            v.Params.SampleCount = sc;
            v.Params.SampleQuality = sq;
            return v;
        }
        public static SceneView CreateCubemap(Scene s, int res)
        {
            SceneView r = null;
            SceneView p = null;
            for (int i = 0; i < 6; i++)//add a cascaded view for each of the cube faces
            {
                var v = new SceneView();
                v.Scene = s;
                v.Camera = s.Camera;
                v.RenderEveryFrame = true;
                v.Params.Type = SceneViewType.CubeMap;
                v.Params.Shading = SceneViewShading.Forward;
                v.Params.LodLevel = 0;
                v.Params.Order = 10000 + i;
                v.Params.Cascade = i;
                v.Params.Width = res;
                v.Params.Height = res;
                v.Params.SampleCount = 1;
                //v.Params.PostProcessing = true;
                if (r == null) r = v;
                if (p != null) p.Cascade = v;
                p = v;
            }
            return r;
        }


        public override string ToString()
        {
            return Type.ToString() + ": " + Shading.ToString();
        }
    }

    public class SceneViewProjection
    {
        public SceneView View;
        public SceneViewProjectionParams Params;
        public SceneViewProjection ParentProjection;
        public SceneViewProjection ChildProjection;
        public Level Level;
        public Frustum Frustum = new Frustum();
        public List<Entity> Entities = new List<Entity>();
        public List<Entity> Lights = new List<Entity>();
        public float MinEntitySize;

        public SceneViewProjection(SceneView view)
        {
            View = view;
        }

        public void Clear()
        {
            Entities.Clear();
            Lights.Clear();
        }

        public void SortEntities(bool furthestFirst = false)
        {
            if (View.Params.Type == SceneViewType.ShadowMap) return;//not much point sorting shadow projections
            if (furthestFirst)
            {
                Entities.Sort((a, b) => b.CurrentDistance.CompareTo(a.CurrentDistance)); //distance sort back to front for render
            }
            else
            {
                Entities.Sort((a, b) => a.CurrentDistance.CompareTo(b.CurrentDistance)); //distance sort front to back for render
            }
        }

        public Ray Unproject(int x, int y)
        {
            float fx = ((float)x / View.Params.Width) * 2.0f - 1.0f;
            float fy = ((float)y / View.Params.Height) * -2.0f + 1.0f;
            return Unproject(fx, fy);
        }
        public Ray Unproject(float fx, float fy)
        {
            var r = new Ray();
            var near = Params.ViewProjInvMatrix.MultiplyW(new Vector3(fx, fy, 1.0f));
            var farr = Params.ViewProjInvMatrix.MultiplyW(new Vector3(fx, fy, 0.0f));
            r.Direction = Vector3.Normalize(farr - near);
            //r.Position = near;
            r.Position = Frustum.Position;
            return r;
        }
        public Ray GetMouseRay(InputManager input)
        {
            return input.MouseCursorVisible ? Unproject(input.MouseX, input.MouseY) : Unproject(0.0f, 0.0f);
        }

    }

    public struct SceneViewProjectionParams
    {
        public Matrix4x4 RelMatrix;//orientation of this projection's level relative to the innermost
        public Matrix4x4 RelInvMatrix;
        public Matrix4x4 ViewMatrix;
        public Matrix4x4 ViewInvMatrix;
        public Matrix4x4 ProjMatrix;
        public Matrix4x4 ProjInvMatrix;
        public Matrix4x4 ViewProjMatrix;
        public Matrix4x4 ViewProjInvMatrix;
        public Vector3 Position; //camera position for camera-relative rendering
        public Vector3L Position64;
    }

    public struct SceneViewParams
    {
        public SceneViewType Type;
        public SceneViewShading Shading;
        public int Width; //size of the viewport
        public int Height; 
        public int LodLevel; //lowest lod level that will be rendered in this view
        public int Order; //lower order views get rendered first
        public int Cascade; //index of this view cascade
        public int SampleCount; //MSAA sample count
        public int SampleQuality; //MSAA sample quality
        public bool PostProcessing; //enable/disable post stage
    }


    public enum SceneViewType
    {
        None = 0, //not rendered, perhaps use for eg CPU occlusion test
        Screen = 1, //render to shared screen buffers
        Overlay = 2, //render to final LDR screen buffer, use for eg editor widgets
        EnviroMap = 3, //render to a environment map texture
        ShadowMap = 4, //render to a shadowmap texture
        Texture = 5, //render to a 2D texture
        CubeMap = 6, //render to a cube texture
    }
    public enum SceneViewShading
    {
        LDR = 0, //low data range forward shading, use for basic rendering direct to screen output
        Forward = 1, //HDR forward shading, use for basic scenarios where lighting isn't too important
        Deferred = 2, //HDR deferred shading
        DepthOnly = 3, //for shadowmap rendering
    }

}
