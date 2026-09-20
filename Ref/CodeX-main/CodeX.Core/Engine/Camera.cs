using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Camera
    {
        public Vector3 TargetRotation = Vector3.Zero;
        public Vector3 CurrentRotation = Vector3.Zero;
        public float TargetDistance = 1.0f;
        public float CurrentDistance = 1.0f;
        public float ZoomCurrentTime = 0.0f;
        public float ZoomTargetTime = 2.0f;
        public float ZoomVelocity = 0.0f;
        public float ZoomSpeed = 0.1f;
        public int Width = 1920;
        public int Height = 1080;
        public float FieldOfView = 1.0f;
        public float AspectRatio = 1920.0f / 1080.0f;
        public float ZNear = 0.0001f;
        public float ZFar = 10000000000.0f;
        public float CollisionsMaxDistance = 20.0f;
        public Entity FollowEntity = null;
        public Level CurrentLevel;
        public Vector3 LocalLookAt = Vector3.UnitZ;
        public float VOffset = 0.0f;
        public bool UpdateProj = true;
        public bool IsMapView = false;
        public bool IsOrthographic = false;
        public float OrthographicSize = 20.0f;
        public float OrthographicTargetSize = 20.0f;
        public Matrix4x4 ProjMatrix = Matrix4x4.Identity;
        public Vector3 Position = Vector3.Zero;
        public Vector3 UpDirection = Vector3.UnitY;
        public Vector3 ViewDirection = Vector3.UnitZ;
        public Quaternion ViewQuaternion = Quaternion.Identity;
        public Quaternion ViewInvQuaternion = Quaternion.Identity;
        public Matrix4x4 ViewMatrix = Matrix4x4.Identity;
        public Matrix4x4 ViewInvMatrix = Matrix4x4.Identity;
        public Matrix4x4 ViewProjMatrix = Matrix4x4.Identity;
        public Matrix4x4 ViewProjInvMatrix = Matrix4x4.Identity;
        private object ControlSyncRoot = new object();

        public static Setting Smoothing = Settings.Register("Camera.Smoothing", SettingType.Float, 15.0f);
        public static Setting Collisions = Settings.Register("Camera.Collisions", SettingType.Bool, true);


        public void SetFollowEntity(Entity e)
        {
            FollowEntity = e;

            if (CurrentLevel != e.Level)
            {
                CurrentLevel = e.Level;
            }

        }

        public void Update(float elapsed)
        {
            lock (ControlSyncRoot)
            {
                UpdateFollow(elapsed);
                UpdateProjMatrix();

                ViewProjMatrix = Matrix4x4.Multiply(ViewMatrix, ProjMatrix);
                ViewProjInvMatrix = Matrix4x4Ext.Invert(ViewProjMatrix);

            }
        }
        private void UpdateFollow(float elapsed)
        {
            const float ythresh = 1.55f;
            const float nythresh = -1.55f;
            Vector3 up = Vector3.UnitY;
            if (TargetRotation.Y > ythresh) TargetRotation.Y = ythresh;
            if (TargetRotation.Y < nythresh) TargetRotation.Y = nythresh;
            float smooth = Smoothing.GetFloat();
            float sv = (smooth == 0.0f) ? 1.0f : Math.Min(smooth * elapsed, 1.0f);
            CurrentRotation = FloatUtil.WrapAngles(CurrentRotation + (FloatUtil.AngleDiffs(TargetRotation, CurrentRotation) * sv));

            //if (TargetDistance > 11000.0f) TargetDistance = 11000.0f; //11km max zoom dist
            if (TargetDistance < 0.0001f) TargetDistance = 0.0001f; //0.1mm min zoom dist...
            ZoomCurrentTime += elapsed;
            if (ZoomCurrentTime > ZoomTargetTime) ZoomCurrentTime = ZoomTargetTime;
            float currentTime = ZoomCurrentTime / ZoomTargetTime;
            float deltaDist = TargetDistance - CurrentDistance;
            if (currentTime < 1.0f && deltaDist > 0.0f)
            {
                //TODO: when to properly reset ZoomCurrentTime?
                float y = currentTime * currentTime * currentTime; //powf(currentTime, 3.0f);
                deltaDist *= y;
            }
            CurrentDistance = CurrentDistance + deltaDist * ZoomSpeed;

            if (IsOrthographic || IsMapView)
            {
                if (OrthographicTargetSize > 20000.0f) OrthographicTargetSize = 20000.0f;
                if (OrthographicTargetSize < 1.0f) OrthographicTargetSize = 1.0f;
                OrthographicSize = OrthographicSize + ((OrthographicTargetSize - OrthographicSize) * sv);
                UpdateProj = true;
            }




            if (IsMapView)
            {
                //in map view, need a constant view matrix aligned to XY.

                Vector3 cpos = new Vector3();
                if (FollowEntity != null)
                {
                    cpos = FollowEntity.Position;
                }
                LocalLookAt = Vector3.Zero;
                Position = cpos;
                //Position.Z = 1000.0f;
                ViewDirection = -Vector3.UnitZ;
                UpDirection = Vector3.UnitY;
            }
            else
            {
                //normal view mode

                Vector3 rdir = new Vector3();
                float cryd = MathF.Cos(CurrentRotation.Y);
                rdir.X = -MathF.Sin(-CurrentRotation.X) * cryd;
                rdir.Z = -MathF.Cos(-CurrentRotation.X) * cryd;
                rdir.Y = MathF.Sin(CurrentRotation.Y);
                Vector3 lookat = new Vector3(0.0f, VOffset, 0.0f);
                Vector3 cpos = new Vector3();
                if (FollowEntity != null)
                {
                    up = FollowEntity.Orientation.Multiply(up);
                    lookat = FollowEntity.Orientation.Multiply(lookat);
                    rdir = FollowEntity.Orientation.Multiply(rdir);
                    cpos = FollowEntity.Position;
                }

                var actualDistance = CurrentDistance;
                if (Collisions.GetBool() && (CurrentLevel?.PhysicsSim != null))
                {
                    var ignoreEntity = FollowEntity;
                    if (FollowEntity is Player player)
                    {
                        ignoreEntity = player.Vehicle ?? player.Character ?? FollowEntity;
                    }
                    var ray = new Ray(cpos + lookat, rdir);
                    var hit = CurrentLevel.PhysicsSim.RayCast(ray, CollisionsMaxDistance, ignoreEntity);
                    if (hit.Hit)
                    {
                        var hitbias = 0.1f;//bias camera in front of the hit
                        var usedist = Math.Max(0, hit.HitT - hitbias);
                        actualDistance = Math.Min(actualDistance, usedist);
                    }
                }

                LocalLookAt = (rdir * actualDistance) + lookat;
                Position = cpos + LocalLookAt;
                ViewDirection = Vector3.Normalize(-rdir);
                UpDirection = up;
            }


            ViewQuaternion = QuaternionExt.LookAtRH(Vector3.Zero, ViewDirection, UpDirection);
            ViewInvQuaternion = Quaternion.Inverse(ViewQuaternion);
            ViewMatrix = ViewQuaternion.ToMatrix();
            ViewInvMatrix = Matrix4x4Ext.Invert(ViewMatrix);


            if ((FollowEntity != null) && (FollowEntity.Level != CurrentLevel))
            {
                SetFollowEntity(FollowEntity);
            }

        }
        private void UpdateProjMatrix()
        {
            if (!UpdateProj) return;
            if (IsMapView)
            {
                ProjMatrix = Matrix4x4Ext.OrthoRH(AspectRatio * OrthographicSize, OrthographicSize, 3000.0f, 1.0f);
            }
            else if (IsOrthographic)
            {
                ProjMatrix = Matrix4x4Ext.OrthoRH(AspectRatio * OrthographicSize, OrthographicSize, ZFar, ZNear);
            }
            else
            {
                ProjMatrix = Matrix4x4Ext.PerspectiveFovRH(FieldOfView, AspectRatio, ZFar, ZNear);
            }
            UpdateProj = false;
        }

        public void SetWindowSize(int w, int h)
        {
            lock (ControlSyncRoot)
            {
                Width = w;
                Height = h;
                AspectRatio = Width / (float)Height;
                UpdateProj = true;
            }
        }

        public void Rotate(float x, float y)
        {
            lock (ControlSyncRoot)
            {
                TargetRotation.X = FloatUtil.WrapAngle(TargetRotation.X + x);
                TargetRotation.Y = FloatUtil.WrapAngle(TargetRotation.Y + y);
            }
        }
        public void Rotate(Vector3 v)
        {
            lock (ControlSyncRoot)
            {
                TargetRotation = FloatUtil.WrapAngles(TargetRotation + v);
            }
        }


        public void Zoom(float z)
        {
            lock (ControlSyncRoot)
            {
                float v = (z > 0) ? (1.0f + z) : (z < 0) ? (1.0f / (1.0f - z)) : 1.0f;
                var nd = TargetDistance * v;
                if (nd > 1e26f) return;
                if (float.IsRealNumber(nd) == false) return;
                TargetDistance = nd;
                OrthographicTargetSize *= v;
            }
        }



        public float PixelSizeToWorldSize(float pixelSize, Vector3 position)
        {
            var camrel = (position - Position);
            var projpos = ViewProjMatrix.MultiplyW(camrel);
            var dist = (1.0f / (projpos.Z + ProjMatrix.M33)) * ProjMatrix.M43;
            float sssize = pixelSize / Height;
            float size = sssize * dist;
            if (IsMapView || IsOrthographic)
            {
                size = sssize * OrthographicSize;
            }
            return size;
        }

    }

}
