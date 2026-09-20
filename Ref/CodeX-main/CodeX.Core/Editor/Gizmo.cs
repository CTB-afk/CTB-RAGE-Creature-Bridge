using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;

namespace CodeX.Core.Editor
{
    public class Gizmo : Entity
    {
        public Camera Camera;
        public SceneViewProjection Projection;
        public EditorSelection CurrentSelection;
        public EditorTransformSpace TransformSpace = EditorTransformSpace.ObjectSpace;
        public string Tool = "Default";
        public float PixelSize = 100;

        public GizmoAxis EnableAxes = GizmoAxis.XYZ;
        public GizmoAxis MousedAxis = GizmoAxis.None;
        public GizmoAxis DraggedAxis = GizmoAxis.None;
        public Vector3 DraggedAxisDir;
        public Vector3 DraggedAxisSideDir;
        public Vector3 DraggedAxisSideDir1;
        public Vector3 DraggedAxisSideDir2;
        public Vector3 DragStartPosition;
        public Vector3 DragStartScale;
        public Quaternion DragStartOrientation;
        public Quaternion DragStartOrientationInv;
        public Vector3 DragStartVec; //projected onto the plane/axis being dragged
        public Vector3 DragScale;//to keep track of current scaling value since gizmo Scale is camera-dependent
        public bool IsDragging;
        public bool WasDragging = false;
        public float SnapAngleDegrees = 0.0f;//5.0f;//rotation snapping
        public bool ScaleLockXY = false;//set such that X and Y can't be scaled independently

        private Model DefaultModel;
        private Model MoveModel;
        private Model RotateModel;
        private Model ScaleModel;

        private Mesh MoveX;//main move axes handles
        private Mesh MoveY;
        private Mesh MoveZ;
        private Mesh MoveXh;//hovered move axes handles
        private Mesh MoveYh;
        private Mesh MoveZh;
        private Mesh MoveXYh;//hovered 2-axis move handles
        private Mesh MoveXZh;
        private Mesh MoveYZh;

        private Mesh ScaX;//main scale axes handles
        private Mesh ScaY;
        private Mesh ScaZ;
        private Mesh ScaXh;//hovered scale axes handles
        private Mesh ScaYh;
        private Mesh ScaZh;
        private Mesh ScaXYh;//hovered 2-axis scale handles
        private Mesh ScaXZh;
        private Mesh ScaYZh;
        private Mesh ScaXYZ;//outer (uniform) scale handle
        private Mesh ScaXYZh;//hovered uniform scale handle

        private Mesh RotX;//main rotate axes handles
        private Mesh RotY;
        private Mesh RotZ;
        private Mesh RotXh;//hovered rotate axes handles
        private Mesh RotYh;
        private Mesh RotZh;
        private Mesh RotM;//depth mask mesh for rotate axes handles
        private Mesh RotXp;//pivot axes display
        private Mesh RotYp;
        private Mesh RotZp;
        private Mesh RotXph;//hovered pivot axes
        private Mesh RotYph;
        private Mesh RotZph;
        private Mesh RotXYZ;//outer (screen space) rotation handle
        private Mesh RotXYZh;//hovered outer handle

        private Entity CamFacingEntity;
        private Model CamFacingScaleModel;//cam-facing model to contain outer scale handle
        private Model CamFacingRotateModel;//cam-facing model to contain outer rotation handle

        private Vector3[] Axes = { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ };
        private Vector3[] Sides1 = { Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX };
        private Vector3[] Sides2 = { Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY };


        public event EventHandler OperationBegin;
        public event EventHandler OperationEnd;


        public Gizmo()
        {
            Shape o2s(Shape s)
            {
                s.SetOverlayShader<OverlayShader>(ShaderBucket.Overlay3);
                s.ShaderInputs = s.Shader.CreateShaderInputs();
                s.ShaderInputs.SetUInt32(0x3F492388, 2u);//"ShadingMode"
                s.ShaderInputs.SetFloat(0x17FACF8E, 2.0f);//"ShadingMult"
                s.ShaderInputs.SetFloat(0x89406E60, 8.0f);//"ShadingAdd"
                s.ShaderInputs.SetFloat(0x293C9122, 1.0f);//"AlphaMult"
                s.ShaderInputs.SetFloat3(0x59D18F24, new Vector3(0.5f, 0.0f, 0.0f));//"PBRParams"
                return s;
            }
            
            var lineSize = 0.015f;
            var lineSizeD = 0.01f;//line size for default gizmo, thinner than the others
            var colourX = 0xFF0000FF;
            var colourY = 0xFF00FF00;
            var colourZ = 0xFFFF0000;
            var colourH = 0xFF00FFFF;//hovered
            var colourT = 0x8000FFFF;//transparent hovered
            var colourR = 0xFF0000CC;//dim red
            var colourG = 0xFF7F7F7F;//dim grey

            var ds = 0.6f;//default gizmo size
            var dx = new Matrix3x4(-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, Vector3.Zero);//rotates Z axis to X axis
            var dy = new Matrix3x4(Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY, Vector3.Zero);//rotates Z axis to Y axis
            var dz = new Matrix3x4(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, Vector3.Zero);//(identity)
            var defaultX = o2s(Shape.CreateArrow(6, 6, false, ds, lineSizeD, 0.1f * ds, 0.05f * ds, colourR, dx));
            var defaultY = o2s(Shape.CreateArrow(6, 6, false, ds, lineSizeD, 0.1f * ds, 0.05f * ds, colourR, dy));
            var defaultZ = o2s(Shape.CreateArrow(6, 6, false, ds, lineSizeD, 0.1f * ds, 0.05f * ds, colourG, dz));
            DefaultModel = new Model(defaultX, defaultY, defaultZ);


            var ms = 1.0f;//move gizmo size
            var mh = ms * 1.1f;//hovered move gizmo size
            var ma = ms * 0.36f;//move 2-axis indicator box size
            var mb = 2.0f * lineSize;//thickness of the box
            var mc = mb * -0.5f;//offset to center the box on the axes
            var md = lineSize;//offset the boxes away from the origin
            var mo = 0.18f;//offset the main axis indicators along its axis
            var mxy = Matrix3x4.CreateTransform(new Vector3(md, md, mc), new Vector3(ma, ma, mb));
            var mxz = Matrix3x4.CreateTransform(new Vector3(md, mc, md), new Vector3(ma, mb, ma));
            var myz = Matrix3x4.CreateTransform(new Vector3(mc, md, md), new Vector3(mb, ma, ma));
            Matrix3x4 mx = dx, my = dy, mz = dz;
            mx.Translation = new Vector3(mo, 0, 0);
            my.Translation = new Vector3(0, mo, 0);
            mz.Translation = new Vector3(0, 0, mo);
            MoveX = o2s(Shape.CreateArrow(6, 6, false, ms, lineSize, 0.3f * ms, 0.055f * ms, colourX, mx));
            MoveY = o2s(Shape.CreateArrow(6, 6, false, ms, lineSize, 0.3f * ms, 0.055f * ms, colourY, my));
            MoveZ = o2s(Shape.CreateArrow(6, 6, false, ms, lineSize, 0.3f * ms, 0.055f * ms, colourZ, mz));
            MoveXh = o2s(Shape.CreateArrow(6, 6, false, mh, lineSize, 0.3f * mh, 0.055f * mh, colourH, mx));
            MoveYh = o2s(Shape.CreateArrow(6, 6, false, mh, lineSize, 0.3f * mh, 0.055f * mh, colourH, my));
            MoveZh = o2s(Shape.CreateArrow(6, 6, false, mh, lineSize, 0.3f * mh, 0.055f * mh, colourH, mz));
            MoveXYh = o2s(Shape.CreateCube(false, false, 1, colourT, mxy));
            MoveXZh = o2s(Shape.CreateCube(false, false, 1, colourT, mxz));
            MoveYZh = o2s(Shape.CreateCube(false, false, 1, colourT, myz));
            MoveXh.Enabled = false;
            MoveYh.Enabled = false;
            MoveZh.Enabled = false;
            MoveXYh.Enabled = false;
            MoveXZh.Enabled = false;
            MoveYZh.Enabled = false;
            MoveModel = new Model(MoveXYh, MoveXZh, MoveYZh, MoveX, MoveY, MoveZ, MoveXh, MoveYh, MoveZh);



            var ss = 1.0f;//scale gizmo size
            var sh = ss * 1.1f;//hovered scale gizmo size
            var sso = ss * 0.9f * 1.35f;//outer (uniform) scale handle size
            var ssoh = ss * 0.9f * 1.4f;//hovered outer scale handle size
            var sa = ss * 0.7f;//scale 2-axis indicator triangle size
            var sb = 2.0f * lineSize;//thickness of the 2 and 3 axis indicators
            var sc = sb * -0.5f;//offset to center the triangle on the axes
            var sd = lineSize;//offset the triangles away from the origin
            var so = 0.18f;//offset the main axis indicators along its axis
            var sp = ss - so;//length of the axis indicator line
            var sph = sh - so;//length of hovered axis indicator line
            var smhs = ss * 0.05f;//scale mesh head size (box on the end of each axis)
            var smho = Matrix3x4.CreateTranslation(new Vector3(0, 0, sp));//initial head cube offset matrix
            var shho = Matrix3x4.CreateTranslation(new Vector3(0, 0, sph));//initial hovered head cube offset matrix
            var sxyh = new Matrix3x4(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new Vector3(sd, sd, sc));
            var sxzh = new Matrix3x4(Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitY, new Vector3(sd, -sc, sd));
            var syzh = new Matrix3x4(Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX, new Vector3(sc, sd, sd));
            Matrix3x4 sx = dx, sy = dy, sz = dz;
            sx.Translation = new Vector3(so, 0, 0);
            sy.Translation = new Vector3(0, so, 0);
            sz.Translation = new Vector3(0, 0, so);
            var smhx = Shape.CreateCube(true, false, smhs, colourX, smho);
            var smhy = Shape.CreateCube(true, false, smhs, colourY, smho);
            var smhz = Shape.CreateCube(true, false, smhs, colourZ, smho);
            var smhh = Shape.CreateCube(true, false, smhs, colourH, shho);
            var smlx = Shape.CreateCylinder2(6, false, lineSize, sp, colourX);
            var smly = Shape.CreateCylinder2(6, false, lineSize, sp, colourY);
            var smlz = Shape.CreateCylinder2(6, false, lineSize, sp, colourZ);
            var smlh = Shape.CreateCylinder2(6, false, lineSize, sph, colourH);
            var smah = Shape.Combine(smlh, smhh);
            var smxy = Shape.CreateTriPrism(new Vector3(sa, sa, sb), false, colourT, sxyh);
            var smxz = Shape.CreateTriPrism(new Vector3(sa, sa, sb), false, colourT, sxzh);
            var smyz = Shape.CreateTriPrism(new Vector3(sa, sa, sb), false, colourT, syzh);
            ScaX = o2s(Shape.Transform(Shape.Combine(smlx, smhx), sx));
            ScaY = o2s(Shape.Transform(Shape.Combine(smly, smhy), sy));
            ScaZ = o2s(Shape.Transform(Shape.Combine(smlz, smhz), sz));
            ScaXh = o2s(Shape.Transform(smah, sx, true));
            ScaYh = o2s(Shape.Transform(smah, sy, true));
            ScaZh = o2s(Shape.Transform(smah, sz, true));
            ScaXYh = o2s(smxy);
            ScaXZh = o2s(smxz);
            ScaYZh = o2s(smyz);
            ScaXYZ = o2s(Shape.CreateTorus(50, 8, false, sso, lineSize, colourG, dz));
            ScaXYZh = o2s(Shape.CreateTorus(50, 8, false, ssoh, lineSize, colourH, dz));
            ScaXh.Enabled = false;
            ScaYh.Enabled = false;
            ScaZh.Enabled = false;
            ScaXYh.Enabled = false;
            ScaXZh.Enabled = false;
            ScaYZh.Enabled = false;
            ScaXYZh.Enabled = false;
            ScaleModel = new Model(ScaX, ScaY, ScaZ, ScaXh, ScaYh, ScaZh, ScaXYh, ScaXZh, ScaYZh);
            CamFacingScaleModel = new Model(ScaXYZ, ScaXYZh);


            var rs = 0.9f;//rotate gizmo size
            var rsh = rs * 1.05f;//hovered axis rotate gizmo size
            var rso = rs * 1.35f;//outer (screen space) rotate handle size
            var rsoh = rs * 1.4f;//hovered outer rotate handle size
            var rm = rs * 0.95f;//rotate main axes blocker mask size
            var rp = rs * 0.3f;//pivot indicator size
            var rph = rs * 0.4f;//hovered pivot indicator size
            RotX = o2s(Shape.CreateTorus(50, 8, false, rs, lineSize, colourX, dx));
            RotY = o2s(Shape.CreateTorus(50, 8, false, rs, lineSize, colourY, dy));
            RotZ = o2s(Shape.CreateTorus(50, 8, false, rs, lineSize, colourZ, dz));
            RotXh = o2s(Shape.CreateTorus(50, 8, false, rsh, lineSize, colourH, dx));
            RotYh = o2s(Shape.CreateTorus(50, 8, false, rsh, lineSize, colourH, dy));
            RotZh = o2s(Shape.CreateTorus(50, 8, false, rsh, lineSize, colourH, dz));
            RotM = o2s(Shape.CreateSphere(4, false, rm, 0x00000000));
            RotXp = o2s(Shape.CreateCylinder2(6, false, lineSize, rp, colourG, dx));
            RotYp = o2s(Shape.CreateCylinder2(6, false, lineSize, rp, colourG, dy));
            RotZp = o2s(Shape.CreateCylinder2(6, false, lineSize, rp, colourG, dz));
            RotXph = o2s(Shape.CreateCylinder2(6, false, lineSize, rph, colourX, dx));
            RotYph = o2s(Shape.CreateCylinder2(6, false, lineSize, rph, colourY, dy));
            RotZph = o2s(Shape.CreateCylinder2(6, false, lineSize, rph, colourZ, dz));
            RotXYZ = o2s(Shape.CreateTorus(50, 8, false, rso, lineSize, colourG, dz));
            RotXYZh = o2s(Shape.CreateTorus(50, 8, false, rsoh, lineSize, colourH, dz));
            RotXh.Enabled = false;
            RotYh.Enabled = false;
            RotZh.Enabled = false;
            RotXph.Enabled = false;
            RotYph.Enabled = false;
            RotZph.Enabled = false;
            RotXYZh.Enabled = false;
            RotateModel = new Model(RotXp, RotYp, RotZp, RotXph, RotYph, RotZph, RotM, RotX, RotY, RotZ, RotXh, RotYh, RotZh);
            CamFacingRotateModel = new Model(RotXYZ, RotXYZh);


            var p = new Piece(DefaultModel, MoveModel, ScaleModel, RotateModel);
            SetPiece(p);
            UpdateBounds();


            var ph = new Piece(CamFacingScaleModel, CamFacingRotateModel);
            CamFacingEntity = new Entity(ph);
            CamFacingEntity.UpdateBounds();
        }


        public void Update(EditorSelection selection, SceneView view, InputManager input, float elapsed)
        {
            RequireRenderThreadSync = true;

            Camera = view.Camera;
            CurrentSelection = selection;
            Projection = null;
            if (CurrentSelection != null)
            {
                Level = CurrentSelection.Level;
                for (int i = 0; i < view.Projections.Count; i++) //add gizmo entity to relevant projection
                {
                    var p = view.Projections[i];
                    if (p.Level == Level)
                    {
                        Projection = p;
                    }
                }
            }
            if (Projection == null) return;

            var pos = selection.Position;
            var ori = (TransformSpace == EditorTransformSpace.ObjectSpace) ? selection.Orientation : Quaternion.Identity;
            var sca = GetScaleForPosition(pos);
            SetTransform(pos, ori, sca);


            var ray = Projection.GetMouseRay(input);
            var rsp = IsDragging ? DragStartPosition : Position;
            var rso = IsDragging ? DragStartOrientationInv : OrientationInv;
            ray.Position = rso.Multiply(ray.Position - rsp);
            ray.Direction = rso.Multiply(ray.Direction);

            switch (Tool)
            {
                case "Move": MoveUpdate(ray, input, elapsed); break;
                case "Scale": ScaleUpdate(ray, input); break;
                case "Rotate": RotateUpdate(ray, input); break;
            }

            UpdateCamFacingTransform();

            Projection.Entities.Add(this);
            Projection.Entities.Add(CamFacingEntity);


            if (IsDragging)
            {
                if (input.MouseLButtonDown == false)
                {
                    IsDragging = false;
                    RaiseOperationEnd();
                }
                else
                {
                    input.MouseControlDisableThisFrame = true;
                }
            }
            WasDragging = IsDragging;
        }

        private void MoveUpdate(Ray ray, InputManager input, float elapsed)
        {
            var size = Scale.X;
            var axhitrad = 0.063f * size;
            var axhitstart = 0.18f * size;
            var axhitend = 1.2f * size;
            var sidehitend = 0.4f * size;
            var sidehitstart = 0.063f * size;
            var allhitrad = 0.063f * size;

            //test for single and double axes hits
            var bb = new BoundingBox();
            var bb2 = new BoundingBox();
            var hitd = float.MaxValue;
            float d, d2;
            var hitax = GizmoAxis.None;
            for (int i = 0; i < 3; i++)
            {
                var ax = (GizmoAxis)(1 << i);
                var s = Sides1[i] * axhitrad + Sides2[i] * axhitrad;
                bb.Minimum = Axes[i] * axhitstart - s;
                bb.Maximum = Axes[i] * axhitend + s;
                if (ray.Intersects(ref bb, out d)) //single axis
                {
                    if (d < hitd)
                    {
                        hitd = d;
                        hitax = ax;
                    }
                }
                for (int n = i + 1; n < 3; n++)
                {
                    //double axis hit test - don't hit if in the central area (L shape hit area)
                    var ax2 = (GizmoAxis)(1 << n);
                    bb.Minimum = Vector3.Zero;
                    bb.Maximum = Axes[i] * sidehitend + Axes[n] * sidehitend;
                    bb2.Minimum = Vector3.Zero;
                    bb2.Maximum = Axes[i] * sidehitstart + Axes[n] * sidehitstart;
                    if (ray.Intersects(ref bb, out d) && !ray.Intersects(ref bb2, out d2))
                    {
                        if (d < hitd)
                        {
                            hitd = d;
                            hitax = ax | ax2;
                        }
                    }
                }
            }

            //small box at the center for all axes hit.
            var ss = (Axes[0] + Axes[1] + Axes[2]) * allhitrad;
            bb.Minimum = -ss;
            bb.Maximum = ss;
            if (ray.Intersects(ref bb, out d))
            {
                if (d < hitd)
                {
                    hitd = d;
                    hitax = GizmoAxis.XYZ;
                }
            }

            if (input.MouseControlDisabled)
            {
                hitax = GizmoAxis.None;//don't interact with the mouse if the UI is hovered
            }

            MousedAxis = hitax;

            if ((MousedAxis != GizmoAxis.None) && input.MouseControlLBJustPressed)
            {
                IsDragging = true;
                RaiseOperationBegin();
            }

            if (IsDragging && !WasDragging)
            {
                //drag start. mark the start vector and axes
                DraggedAxis = MousedAxis;
                DragStartPosition = Position;
                DragStartOrientationInv = OrientationInv;
                DraggedAxisDir = Axes[0];
                DraggedAxisSideDir = Axes[1];

                switch (DraggedAxis)
                {
                    case GizmoAxis.XZ: DraggedAxisSideDir = Axes[2]; break;
                    case GizmoAxis.YZ: DraggedAxisDir = Axes[1]; DraggedAxisSideDir = Axes[2]; break;
                    case GizmoAxis.Y: DraggedAxisDir = Axes[1]; break;
                    case GizmoAxis.Z: DraggedAxisDir = Axes[2]; break;
                }
                switch (DraggedAxis) //find the best second axis to use, for single axis motion only.
                {
                    case GizmoAxis.X:
                    case GizmoAxis.Y:
                    case GizmoAxis.Z:
                        var curax = GetAxisIndex(DraggedAxis);
                        var minax = 0;
                        var mindp = float.MaxValue;
                        for (int i = 0; i < 3; i++)
                        {
                            if (i != curax)
                            {
                                float dp = Math.Abs(Vector3.Dot(ray.Direction, Axes[i]));
                                if (dp < mindp)
                                {
                                    mindp = dp;
                                    minax = i;
                                }
                            }
                        }
                        DraggedAxisSideDir = Axes[minax];
                        break;
                }
                if (DraggedAxis == GizmoAxis.XYZ)
                {
                    //all axes, move in the screen plane
                    var vmat = Projection.Params.ViewInvMatrix;
                    DraggedAxisDir = OrientationInv.Multiply(vmat.Row1().XYZ());
                    DraggedAxisSideDir = OrientationInv.Multiply(vmat.Row2().XYZ());
                }


                var hit = GetAxisRayHit(DraggedAxisDir, DraggedAxisSideDir, ray, out DragStartVec);
                if ((MousedAxis == GizmoAxis.None) || !hit)
                {
                    IsDragging = false; //somehow the ray was parallel to the plane?
                }

            }
            else if (IsDragging)
            {
                //continue drag.
                var hit = GetAxisRayHit(DraggedAxisDir, DraggedAxisSideDir, ray, out var newvec);
                if (hit)
                {
                    var diff = newvec - DragStartVec;
                    switch (DraggedAxis)
                    {
                        case GizmoAxis.X: diff.Y = 0; diff.Z = 0; break;
                        case GizmoAxis.Y: diff.X = 0; diff.Z = 0; break;
                        case GizmoAxis.Z: diff.X = 0; diff.Y = 0; break;
                    }

                    if (TransformSpace == EditorTransformSpace.ObjectSpace)
                    {
                        diff = Orientation.Multiply(diff);
                    }

                    if (diff.Length() < 10000.0f) //limit movement in one go, to avoid losing the widget...
                    {
                        var newpos = DragStartPosition + diff;
                        if (newpos != Position)
                        {
                            var displa = newpos - Position;
                            var veloci = displa / elapsed;
                            //if (veloci.Length() > 1.0f) veloci.Normalize();//limit the induced velocity?
                            var newsca = GetScaleForPosition(newpos);
                            SetTransform(newpos, newsca);
                            //OnPositionChange?.Invoke(newpos, Position);
                            CurrentSelection.Position = newpos;
                            CurrentSelection.Velocity = veloci;
                        }
                        else
                        {
                            CurrentSelection.Velocity = Vector3.Zero;
                        }
                    }
                }
            }
            else
            {
                DraggedAxis = GizmoAxis.None;
            }


        }

        private void ScaleUpdate(Ray ray, InputManager input)
        {
            var size = Scale.X;
            var axhitrad = 0.063f * size;//1-axis hit box size ("radius")
            var axhitstart = 0.18f * size;//1-axis hit box start
            var axhitend = 1.2f * size;//1-axis hit box end
            var outertri = 0.8f * size;//2-axis triangle hit size
            var rs = 0.9f;//outer ring size size
            var rso = rs * 1.35f;//outer ring (uniform) scale handle size
            var ocircsize = rso * size; //outer ring radius
            var ocircthick = 0.1f * size;//outer ring hit width
            var ocirchiti = ocircsize - ocircthick;
            var ocirchito = ocircsize + ocircthick;
            var camrel = Position - Camera.Position;

            //test for single and double axes hits
            var bb = new BoundingBox();
            var hitd = float.MaxValue;
            var hitax = GizmoAxis.None;
            for (int i = 0; i < 3; i++)
            {
                var ax = (GizmoAxis)(1 << i);
                var s = Sides1[i] * axhitrad + Sides2[i] * axhitrad;
                bb.Minimum = Axes[i] * axhitstart - s;
                bb.Maximum = Axes[i] * axhitend + s;
                if (ray.Intersects(ref bb, out float d)) //single axis
                {
                    if (d < hitd)
                    {
                        hitd = d;
                        hitax = ax;
                    }
                }
                var s1 = Axes[i];
                var s2 = Sides1[i];
                if (GetAxisRayHit(s1, s2, ray, out var hitp))
                {
                    //test if hitp is within the triangle - 2 axes scale
                    var hitpl = (Orientation.Multiply(hitp)+camrel).Length();
                    if (hitpl > hitd) continue;
                    var hitrel = hitp;
                    var d1 = Vector3.Dot(hitrel, s1);
                    var d2 = Vector3.Dot(hitrel, s2);
                    if ((d1 > 0) && (d2 > 0))
                    {
                        if ((d1 < outertri) && (d2 < outertri) && ((d1 + d2) < outertri))
                        {
                            var sax = GizmoAxis.None;
                            switch (i)
                            {
                                case 0: sax = GizmoAxis.Y; break;
                                case 1: sax = GizmoAxis.Z; break;
                                case 2: sax = GizmoAxis.X; break;
                            }
                            hitd = hitpl;
                            hitax = ax | sax;
                        }
                    }
                }
            }

            //test for the outer ring hit
            if ((hitax == GizmoAxis.None) && (EnableAxes == GizmoAxis.XYZ))
            {
                var sdir = Vector3.Normalize(OrientationInv.Multiply(camrel));
                //if (cam.IsMapView || cam.IsOrthographic)
                //{
                //    sdir = cam.ViewDirection;
                //}
                var ad1 = Math.Abs(Vector3.Dot(sdir, Vector3.UnitY));
                var ad2 = Math.Abs(Vector3.Dot(sdir, Vector3.UnitZ));
                var ax1 = Vector3.Normalize(Vector3.Cross(sdir, (ad1 > ad2) ? Vector3.UnitY : Vector3.UnitZ));
                var ax2 = Vector3.Normalize(Vector3.Cross(sdir, ax1));
                if (GetAxisRayHit(ax1, ax2, ray, out var hitp))
                {
                    var hitrad = hitp.Length();
                    if ((hitrad > ocirchiti) && (hitrad < ocirchito))
                    {
                        hitax = GizmoAxis.XYZ;
                    }
                }
            }

            if (ScaleLockXY)
            {
                switch (hitax)
                {
                    case GizmoAxis.X:
                    case GizmoAxis.Y:
                        hitax = GizmoAxis.XY;
                        break;
                    case GizmoAxis.XZ:
                    case GizmoAxis.YZ:
                        hitax = GizmoAxis.XYZ;
                        break;
                }
            }


            if (input.MouseControlDisabled)
            {
                hitax = GizmoAxis.None;//don't interact with the mouse if the UI is hovered
            }

            MousedAxis = hitax;



            if ((MousedAxis != GizmoAxis.None) && input.MouseControlLBJustPressed)
            {
                IsDragging = true;
                RaiseOperationBegin();
            }

            if (IsDragging && !WasDragging)
            {
                //drag start. mark the start vector and axes
                DraggedAxis = MousedAxis;
                DragScale = CurrentSelection.Scale;
                DragStartScale = DragScale;
                DragStartPosition = Position;
                DragStartOrientationInv = OrientationInv;
                DraggedAxisDir = Axes[0];
                DraggedAxisSideDir = Axes[1];

                switch (DraggedAxis)
                {
                    case GizmoAxis.XZ: DraggedAxisSideDir = Axes[2]; break;
                    case GizmoAxis.YZ: DraggedAxisDir = Axes[1]; DraggedAxisSideDir = Axes[2]; break;
                    case GizmoAxis.Y: DraggedAxisDir = Axes[1]; break;
                    case GizmoAxis.Z: DraggedAxisDir = Axes[2]; break;
                }
                switch (DraggedAxis) //find the best second axis to use, for single axis only.
                {
                    case GizmoAxis.X:
                    case GizmoAxis.Y:
                    case GizmoAxis.Z:
                        var curax = GetAxisIndex(DraggedAxis);
                        var minax = 0;
                        var mindp = float.MaxValue;
                        for (int i = 0; i < 3; i++)
                        {
                            if (i != curax)
                            {
                                float dp = Math.Abs(Vector3.Dot(ray.Direction, Axes[i]));
                                if (dp < mindp)
                                {
                                    mindp = dp;
                                    minax = i;
                                }
                            }
                        }
                        DraggedAxisSideDir = Axes[minax];
                        break;
                }
                if (DraggedAxis == GizmoAxis.XYZ)
                {
                    //all axes, uniform scale in the screen plane
                    var ad1 = Math.Abs(Vector3.Dot(ray.Direction, Vector3.UnitY));
                    var ad2 = Math.Abs(Vector3.Dot(ray.Direction, Vector3.UnitZ));
                    DraggedAxisDir = Vector3.Normalize(Vector3.Cross(ray.Direction, (ad1 > ad2) ? Vector3.UnitY : Vector3.UnitZ));
                    DraggedAxisSideDir = Vector3.Normalize(Vector3.Cross(ray.Direction, DraggedAxisDir));
                }


                var hit = GetAxisRayHit(DraggedAxisDir, DraggedAxisSideDir, ray, out DragStartVec);
                if ((MousedAxis == GizmoAxis.None) || !hit)
                {
                    IsDragging = false; //somehow the ray was parallel to the plane?
                }

            }
            else if (IsDragging)
            {
                //continue drag.
                var hit = GetAxisRayHit(DraggedAxisDir, DraggedAxisSideDir, ray, out var newvec);
                if (hit)
                {
                    var diff = newvec - DragStartVec;
                    switch (DraggedAxis)
                    {
                        case GizmoAxis.X: diff.Y = 0; diff.Z = 0; break;
                        case GizmoAxis.Y: diff.X = 0; diff.Z = 0; break;
                        case GizmoAxis.Z: diff.X = 0; diff.Y = 0; break;
                    }

                    var odl = Math.Max(DragStartVec.Length(), 0.0001f); //don't divide by 0
                    var ndl = Math.Max((DragStartVec + diff).Length(), 0.001f); //don't scale to 0 size
                    var dl = ndl / odl;

                    if (diff.Length() < 10000.0f) //limit movement in one go, to avoid crazy values...
                    {
                        var sv = Vector3.One;
                        switch (DraggedAxis)
                        {
                            case GizmoAxis.X: sv = new Vector3(dl, 1, 1); break;
                            case GizmoAxis.Y: sv = new Vector3(1, dl, 1); break;
                            case GizmoAxis.Z: sv = new Vector3(1, 1, dl); break;
                            case GizmoAxis.XY: sv = new Vector3(dl, dl, 1); break;
                            case GizmoAxis.YZ: sv = new Vector3(1, dl, dl); break;
                            case GizmoAxis.XZ: sv = new Vector3(dl, 1, dl); break;
                            case GizmoAxis.XYZ: sv = new Vector3(dl); break;
                        }
                        var scale = DragStartScale * sv;
                        if (scale != DragScale)
                        {
                            //OnScaleChange?.Invoke(scale, DragScale);
                            CurrentSelection.Scale = scale;
                            DragScale = scale;
                        }
                    }

                }
            }
            else
            {
                DraggedAxis = GizmoAxis.None;
            }



        }

        private void RotateUpdate(Ray ray, InputManager input)
        {
            var size = Scale.X;
            var rs = 0.9f;//rotate gizmo size
            var rso = rs * 1.35f;//outer (screen space) rotate handle size
            var ocircsize = rso * size; //outer ring radius
            var icircsize = rs * size; //inner ring radius
            var icircthick = 0.15f * size; //inner ring hit width
            var ocircthick = 0.1f * size;//outer ring hit width
            var icirchiti = icircsize - icircthick*0.75f;
            var icirchito = icircsize + icircthick;
            var ocirchiti = ocircsize - ocircthick;
            var ocirchito = ocircsize + ocircthick;
            var camrel = Position - Camera.Position;
            var camdist = camrel.Length();

            //test for the main axes hits
            var cullvalue = -0.25f;// -0.18f;
            var hitd = float.MaxValue;
            var hitp = Vector3.Zero;//camrel
            var hitrel = Vector3.Zero;
            var hitax = GizmoAxis.None;
            var hitaxd = Vector3.UnitX;
            var hitax1 = Vector3.UnitY;
            var hitax2 = Vector3.UnitZ;
            for (int i = 0; i < 3; i++)
            {
                var ax = (GizmoAxis)(1 << i);
                if ((ax & EnableAxes) == 0) continue;
                var s1 = Sides1[i];
                var s2 = Sides2[i];
                if (GetAxisRayHit(s1, s2, ray, out hitp))
                {
                    var hitdist = (hitp - ray.Position).Length();
                    var hitreld = (camdist - hitdist) / size;
                    if (hitreld < cullvalue) continue; //this hit was at the backside of the widget; ignore
                    var hitrad = hitp.Length();
                    if ((hitrad > icirchiti) && (hitrad < icirchito) && (hitdist < hitd))
                    {
                        hitd = hitdist;
                        hitax = ax;
                        hitax1 = s1;
                        hitax2 = s2;
                        hitrel = hitp;
                        hitaxd = Axes[i];
                    }
                }
            }

            //test for the outer ring hit
            if ((hitax == GizmoAxis.None) && (EnableAxes == GizmoAxis.XYZ))
            {
                var sdir = Vector3.Normalize(OrientationInv.Multiply(camrel));
                //if (cam.IsMapView || cam.IsOrthographic)
                //{
                //    sdir = cam.ViewDirection;
                //}
                var ad1 = Math.Abs(Vector3.Dot(sdir, Vector3.UnitY));
                var ad2 = Math.Abs(Vector3.Dot(sdir, Vector3.UnitZ));
                var ax1 = Vector3.Normalize(Vector3.Cross(sdir, (ad1 > ad2) ? Vector3.UnitY : Vector3.UnitZ));
                var ax2 = Vector3.Normalize(Vector3.Cross(sdir, ax1));
                if (GetAxisRayHit(ax1, ax2, ray, out hitp))
                {
                    var hitrad = hitp.Length();
                    if ((hitrad > ocirchiti) && (hitrad < ocirchito))
                    {
                        hitax = GizmoAxis.XYZ;
                        hitax1 = ax1;
                        hitax2 = ax2;
                        hitrel = hitp;
                        hitaxd = sdir;
                    }
                }
            }


            if (input.MouseControlDisabled)
            {
                hitax = GizmoAxis.None;//don't interact with the mouse if the UI is hovered
            }

            MousedAxis = hitax;

            if ((MousedAxis != GizmoAxis.None) && input.MouseControlLBJustPressed)
            {
                IsDragging = true;
                RaiseOperationBegin();
            }


            if (IsDragging && !WasDragging)
            {
                //drag start. mark the start vector and axes
                DraggedAxis = MousedAxis;
                DragStartPosition = Position;
                DragStartOrientation = Orientation;
                DragStartOrientationInv = OrientationInv;
                DraggedAxisDir = hitaxd;
                DraggedAxisSideDir1 = hitax1;
                DraggedAxisSideDir2 = hitax2;

                var hit = GetAxisRayHit(DraggedAxisSideDir1, DraggedAxisSideDir2, ray, out DragStartVec);
                if ((MousedAxis == GizmoAxis.None) || !hit)
                {
                    IsDragging = false;
                }
            }
            else if (IsDragging)
            {
                //continue drag.
                var hit = GetAxisRayHit(DraggedAxisSideDir1, DraggedAxisSideDir2, ray, out var newvec);
                if (hit)
                {
                    var diff = newvec - DragStartVec;
                    //if (diff.Length() < 10000.0f) //put some limit to the plane intersection...
                    {
                        var nv = Vector3.Normalize(newvec);
                        var ov = Vector3.Normalize(DragStartVec);
                        var na = AngleOnAxes(nv, DraggedAxisSideDir1, DraggedAxisSideDir2);
                        var oa = AngleOnAxes(ov, DraggedAxisSideDir1, DraggedAxisSideDir2);
                        var a = SnapAngle(na - oa);
                        var rot = Quaternion.CreateFromAxisAngle(DraggedAxisDir, a);
                        var newori = Quaternion.Normalize(Quaternion.Multiply(DragStartOrientation, rot));
                        if (newori != Orientation)
                        {
                            SetOrientation(newori);
                            //OnRotationChange?.Invoke(Rotation, oldrot);
                            CurrentSelection.Orientation = newori;
                        }
                    }
                }
            }
            else
            {
                DraggedAxis = GizmoAxis.None;
            }

        }


        public override void RenderThreadSync()
        {
            //update render thread dependent vars

            DefaultModel.Enabled = Tool == "Default";
            MoveModel.Enabled = Tool == "Move";
            ScaleModel.Enabled = Tool == "Scale";
            RotateModel.Enabled = Tool == "Rotate";
            CamFacingScaleModel.Enabled = ScaleModel.Enabled;
            CamFacingRotateModel.Enabled = RotateModel.Enabled;


            var axis = (DraggedAxis != GizmoAxis.None) ? DraggedAxis : MousedAxis;
            switch (Tool)
            {
                case "Move":
                    MoveXYh.Enabled = (axis & GizmoAxis.XY) == GizmoAxis.XY;
                    MoveXZh.Enabled = (axis & GizmoAxis.XZ) == GizmoAxis.XZ;
                    MoveYZh.Enabled = (axis & GizmoAxis.YZ) == GizmoAxis.YZ;
                    MoveXh.Enabled = (axis & GizmoAxis.X) != GizmoAxis.None;
                    MoveYh.Enabled = (axis & GizmoAxis.Y) != GizmoAxis.None;
                    MoveZh.Enabled = (axis & GizmoAxis.Z) != GizmoAxis.None;
                    MoveX.Enabled = !MoveXh.Enabled;
                    MoveY.Enabled = !MoveYh.Enabled;
                    MoveZ.Enabled = !MoveZh.Enabled;
                    break;
                case "Scale":
                    ScaXYh.Enabled = (axis == GizmoAxis.XY);
                    ScaXZh.Enabled = (axis == GizmoAxis.XZ);
                    ScaYZh.Enabled = (axis == GizmoAxis.YZ);
                    ScaXh.Enabled = (axis & GizmoAxis.X) != GizmoAxis.None;
                    ScaYh.Enabled = (axis & GizmoAxis.Y) != GizmoAxis.None;
                    ScaZh.Enabled = (axis & GizmoAxis.Z) != GizmoAxis.None;
                    ScaXYZh.Enabled = (axis == GizmoAxis.XYZ);
                    ScaX.Enabled = !ScaXh.Enabled;
                    ScaY.Enabled = !ScaYh.Enabled;
                    ScaZ.Enabled = !ScaZh.Enabled;
                    ScaXYZ.Enabled = !ScaXYZh.Enabled;
                    break;
                case "Rotate":
                    RotXh.Enabled = (axis == GizmoAxis.X);
                    RotYh.Enabled = (axis == GizmoAxis.Y);
                    RotZh.Enabled = (axis == GizmoAxis.Z);
                    RotXYZh.Enabled = (axis == GizmoAxis.XYZ);
                    RotXph.Enabled = RotXh.Enabled || RotXYZh.Enabled;
                    RotYph.Enabled = RotYh.Enabled || RotXYZh.Enabled;
                    RotZph.Enabled = RotZh.Enabled || RotXYZh.Enabled;
                    RotX.Enabled = !RotXh.Enabled;
                    RotY.Enabled = !RotYh.Enabled;
                    RotZ.Enabled = !RotZh.Enabled;
                    RotXYZ.Enabled = !RotXYZh.Enabled;
                    RotXp.Enabled = !RotXph.Enabled;
                    RotYp.Enabled = !RotYph.Enabled;
                    RotZp.Enabled = !RotZph.Enabled;
                    break;
            }


        }



        private void RaiseOperationBegin()
        {
            if (OperationBegin != null)
            {
                OperationBegin(this, EventArgs.Empty);
            }
        }
        private void RaiseOperationEnd()
        {
            if (OperationEnd != null)
            {
                OperationEnd(this, EventArgs.Empty);
            }
        }


        private void UpdateCamFacingTransform()
        {
            var ori = Quaternion.Identity;
            var cam = Camera;
            if (cam != null)
            {
                var camdir = Vector3.Normalize(Position - cam.Position);
                var camup = Vector3.Cross(camdir, Vector3.Normalize(cam.ViewInvQuaternion.Multiply(Vector3.UnitX)));
                ori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, camdir, camup));
            }
            CamFacingEntity.SetTransform(Position, ori, Scale);
        }


        private Vector3 GetScaleForPosition(Vector3 pos)
        {
            var cam = Camera;
            return new Vector3((cam != null) ? cam.PixelSizeToWorldSize(PixelSize, pos) : 1.0f);
        }
        private bool GetAxisRayHit(Vector3 ax1, Vector3 ax2, Ray ray, out Vector3 pos)
        {
            //helper method for double sided ray/plane intersection
            var pn = Vector3.Cross(ax1, ax2);
            var p = new Plane(pn, 0);
            if (ray.Intersects(ref p, out pos))
            {
                return true;
            }
            else
            {
                p = new Plane(-pn, 0);
                if (ray.Intersects(ref p, out pos))
                {
                    return true;
                }
            }
            pos = Vector3.Zero;
            return false;
        }
        private int GetAxisIndex(GizmoAxis axis)
        {
            switch (axis)
            {
                default:
                case GizmoAxis.X: return 0;
                case GizmoAxis.Y: return 1;
                case GizmoAxis.Z: return 2;
            }
        }
        private float AngleOnAxes(Vector3 v, Vector3 ax1, Vector3 ax2)
        {
            var d1 = Vector3.Dot(v, ax1);
            var d2 = Vector3.Dot(v, ax2);
            return MathF.Atan2(d2, d1);
        }
        private float SnapAngle(float a)
        {
            if (SnapAngleDegrees <= 0.0f) return a;
            var snaprad = SnapAngleDegrees * 0.0174532925f;
            var ahalf = a + (snaprad * 0.5f);
            var mod = ahalf % snaprad;
            var snapped = ahalf - mod;
            return snapped;
        }

    }

    public enum GizmoAxis
    {
        None = 0,
        X = 1,
        Y = 2,
        Z = 4,
        XY = 3,
        XZ = 5,
        YZ = 6,
        XYZ = 7,
    }
}
