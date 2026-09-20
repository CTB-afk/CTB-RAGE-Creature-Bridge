using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.GTA5.Prefabs
{
    public class GTA5Animator : Animator
    {
        public Rsc7Clip Clip;//clip to play
        public Rsc7Anim Anim;//for use when playing a specific anim. (when Clip==null)
        public Rsc7Skeleton Skeleton;//skeleton to animate
        public Rsc7Clip[] UVClips;//need one UV clip per geometry shader ID
        public Matrix3x4[] UVTransforms;//animated UV transform values for shaders
        public Rsc7Expression[] Expressions;//expressions to evaluate after animating
        public Rsc7ClothInstance[] Clothes;//cloth instances to update after skeleton
        public Dictionary<uint, Vector4> AnimValues = new();
        public Dictionary<JenkHash, Vector4> Variables;
        public Stack<Vector4> ExpressionsStack;
        public bool EnableExpressions = true;
        public bool EnableRootMotion = false;

        public override void Update(float elapsed)
        {
            base.Update(elapsed);
            Skeleton = Target?.Skeleton as Rsc7Skeleton;
            if (Skeleton == null) return;

            if (Target is GTA5Ped ped)
            {
                Clothes = ped.Clothes;
                Expressions = ped.Expressions;
            }

            if (Clip is Rsc7ClipSingle sclip)
            {
                UpdateClip(sclip);
            }
            else if (Clip is Rsc7ClipMulti mclip)
            {
                UpdateClip(mclip);
            }
            else if (Anim != null)
            {
                UpdateAnim(Anim, (float)CurrentTime);
            }
            if (UVClips != null)
            {
                if (UVTransforms == null)
                {
                    UVTransforms = new Matrix3x4[UVClips.Length];
                }
                for (int i = 0; i < UVClips.Length; i++)
                {
                    if (Clip is Rsc7ClipSingle uvsclip)
                    {
                        UpdateClip(uvsclip, i);
                    }
                    else if (Clip is Rsc7ClipMulti uvmclip)
                    {
                        UpdateClip(uvmclip, i);
                    }
                }
            }
            if (EnableExpressions && (Expressions != null))
            {
                if (ExpressionsStack == null) ExpressionsStack = new Stack<Vector4>();
                for (int i = 0; i < Expressions.Length; i++)
                {
                    var expr = Expressions[i];
                    if (expr == null) continue;
                    UpdateExpression(expr);
                }
            }

            UpdateSkeleton();
            UpdateUVTransforms();

            Skeleton.AnimateRenderables = true;
            Skeleton.UpdateBoneTransforms();
            Target?.Piece?.UpdateRigs();

            if (Clothes != null)
            {
                for (int i = 0; i < Clothes.Length; i++)
                {
                    Clothes[i]?.Update(CurrentTime);
                }
            }

        }

        private void UpdateClip(Rsc7ClipSingle clip, int uvIndex = -1)
        {
            var anim = clip.AnimationRef.Item;
            if (anim == null) return;
            var t = clip.GetPlaybackTime(CurrentTime);
            UpdateAnim(anim, t, uvIndex);
        }
        private void UpdateClip(Rsc7ClipMulti clip, int uvIndex = -1)
        {
            var clips = clip.Clips.Items;
            if (clips == null) return;
            for (int i = 0; i < clips.Length; i++)
            {
                var cclip = clips[i];
                if (cclip == null) continue;
                var canim = cclip.AnimationRef.Item;
                if (canim == null) continue;
                var t = cclip.GetPlaybackTime(CurrentTime);
                UpdateAnim(canim, t, uvIndex);
            }
        }
        private void UpdateAnim(Rsc7Anim anim, float t, int uvIndex = -1)
        {
            if (anim == null) return;
            var boneids = anim.BoneIds.Items;
            if (boneids == null) return;

            var f = anim.GetFramePosition(t);

            for (int i = 0; i < boneids.Length; i++)
            {
                ref var boneid = ref boneids[i];
                var key = boneid.Packed;
                if (uvIndex >= 0)
                {
                    key = (key & 0xFF000000) + 0x00FF0000 //force typeid to 0xFF to indicate UV
                        + ((uint)uvIndex & 0xFFFF);//use UV index for boneid in the key
                }

                var v = anim.Evaluate(f, i);
                if (boneid.TypeId == 1)//quaternion - needs to be normalized
                {
                    v = Vector4.Normalize(v);
                }

                AnimValues[key] = v;
            }

        }

        private void UpdateExpression(Rsc7Expression expr)
        {
            if (expr == null) return;
            var tracks = expr.Tracks.Items;
            var streams = expr.Streams.Items;
            if (streams == null) return;
            for (int i = 0; i < streams.Length; i++)
            {
                //if (i > 0) break;

                var stream = streams[i];
                if (stream == null) continue;
                var ops = stream.Instructions;
                if (ops == null) continue;

                var st = ExpressionsStack;
                st.Clear();//should be empty anyway

                for (int o = 0; o < ops.Length; o++)
                {
                    var op = ops[o];
                    if (op == null) break;//probably should stop if hit this!

                    var bo = op as Rsc7ExpressionOpBone;

                    switch (op.Type)
                    {
                        case Rsc7ExpressionOpType.End:
                            if (st.Count != 0)
                            { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.Pop:
                            if (st.Count > 0) st.Pop();
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.Dup:
                            if (st.Count > 0) st.Push(st.Peek());
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.Push0:
                            st.Push(Vector4.Zero);
                            break;
                        case Rsc7ExpressionOpType.Push1:
                            st.Push(Vector4.One);
                            break;
                        case Rsc7ExpressionOpType.VectorAbs:
                            if (st.Count > 0) st.Push(Vector4.Abs(st.Pop()));
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorNeg:
                            if (st.Count > 0) st.Push(-st.Pop());
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorRcp:
                            if (st.Count > 0) st.Push(Vector4.One / st.Pop());
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorSqrt:
                            if (st.Count > 0) st.Push(Vector4.SquareRoot(st.Pop()));
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorNeg3:
                            if (st.Count > 0) st.Push(-st.Pop());//TODO: WHAT IS THIS?
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorSquare:
                            if (st.Count > 0) { var v = st.Pop(); st.Push(v * v); }
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorDeg2Rad:
                            if (st.Count > 0) st.Push(st.Pop() * FloatUtil.DegToRadMult);
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorRad2Deg:
                            if (st.Count > 0) st.Push(st.Pop() * FloatUtil.RadToDegMult);
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorSaturate:
                            if (st.Count > 0) st.Push(st.Pop().Saturate());
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.FromEuler:
                            if (st.Count > 0)
                            {
                                var v = st.Pop();
                                var q = QuaternionFromEuler(v.XYZ());
                                st.Push(q.ToVector4());
                            }
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.ToEuler:
                            if (st.Count > 0)
                            {
                                var q = st.Pop().ToQuaternion();
                                var v = QuaternionToEuler(q);
                                st.Push(v);
                            }
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorAdd:
                            if (st.Count > 1) st.Push(st.Pop() + st.Pop());
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorSub:
                            if (st.Count > 1)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                st.Push(b - a);
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorMul:
                            if (st.Count > 1) st.Push(st.Pop() * st.Pop());
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorMin:
                            if (st.Count > 1) st.Push(Vector4.Min(st.Pop(), st.Pop()));
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorMax:
                            if (st.Count > 1) st.Push(Vector4.Max(st.Pop(), st.Pop()));
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.QuatMul:
                            if (st.Count > 1)
                            {
                                var a = st.Pop().ToQuaternion();
                                var b = st.Pop().ToQuaternion();
                                st.Push((b * a).ToVector4());
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorGreaterThan:
                            if (st.Count > 1)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                st.Push(a.GreaterThan(b));
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorLessThan:
                            if (st.Count > 1)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                st.Push(a.LessThan(b));
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorGreaterEqual:
                            if (st.Count > 1)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                st.Push(a.GreaterEqual(b));
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorLessEqual:
                            if (st.Count > 1)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                st.Push(a.LessEqual(b));
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorClamp:
                            if (st.Count > 2)
                            {
                                var max = st.Pop();
                                var min = st.Pop();
                                var val = st.Pop();
                                if (min.X > max.X) { }
                                if (min.Y > max.Y) { }
                                if (min.Z > max.Z) { }
                                st.Push(Vector4.Clamp(val, min, max));
                            }
                            else { st.Pop(); st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorLerp:
                            if (st.Count > 2)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                var amt = st.Pop();
                                st.Push(Vector4.Lerp(a, b, amt.X)); //TODO: check ordering
                            }
                            else { st.Pop(); st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorMad:
                            if (st.Count > 2)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                var c = st.Pop();
                                st.Push((c * b) + a);
                            }
                            else { st.Pop(); st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.QuatSlerp:
                            if (st.Count > 2)
                            {
                                var a = st.Pop().ToQuaternion();
                                var b = st.Pop().ToQuaternion();
                                var amt = st.Pop();
                                st.Push(Quaternion.Slerp(a, b, amt.X).ToVector4()); //TODO: check ordering
                            }
                            else { st.Pop(); st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.ToVector:
                            if (st.Count > 2)
                            {
                                var a = st.Pop();
                                var b = st.Pop();
                                var c = st.Pop();
                                st.Push(new Vector4(c.X, b.X, a.X, 0));
                            }
                            else { st.Pop(); st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.PushTime:
                            st.Push(new Vector4((float)CurrentTime));
                            break;
                        case Rsc7ExpressionOpType.VectorTransform:
                            if (st.Count > 1)
                            {
                                var q = st.Pop().ToQuaternion();
                                var v = st.Pop().XYZ();
                                st.Push(new Vector4(q.Multiply(v), 0)); //TODO: check ordering
                            }
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.PushDeltaTime:
                            st.Push(new Vector4(ElapsedTime));
                            break;
                        case Rsc7ExpressionOpType.VectorEqual:
                            if (st.Count > 1) st.Push(st.Pop().Equal(st.Pop()));
                            else { st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.VectorNotEqual:
                            if (st.Count > 1) st.Push(st.Pop().NotEqual(st.Pop()));
                            else { st.Pop(); }//don't go here
                            break;


                        case Rsc7ExpressionOpType.BlendVector:
                        case Rsc7ExpressionOpType.BlendQuaternion:
                            if (op is Rsc7ExpressionOpBlend blendop)
                            {
                                st.Push(blendop.Evaluate(tracks, this));
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;


                        case Rsc7ExpressionOpType.TrackGet:
                            if (bo != null)
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, false);
                                if (bo.ComponentIndex != 0)
                                { }
                                st.Push(val);
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackGetComp:
                            if (bo != null)
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, false);
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionToEuler(val.ToQuaternion());
                                }
                                switch (bo.ComponentIndex)
                                {
                                    case 0: st.Push(new Vector4(val.X)); break;
                                    case 1: st.Push(new Vector4(val.Y)); break;
                                    case 2: st.Push(new Vector4(val.Z)); break;
                                    default: st.Push(new Vector4(val.X));
                                        break;
                                }
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackGetOffset:
                            if (bo != null)
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, true);
                                if (bo.ComponentIndex != 0)
                                { }
                                st.Push(val);
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackGetOffsetComp:
                            if (bo != null)
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, true);
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionToEuler(val.ToQuaternion());
                                }
                                switch (bo.ComponentIndex)
                                {
                                    case 0: st.Push(new Vector4(val.X)); break;
                                    case 1: st.Push(new Vector4(val.Y)); break;
                                    case 2: st.Push(new Vector4(val.Z)); break;
                                    default: st.Push(new Vector4(val.X)); break;
                                }
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackGetObject:
                            if (bo != null)
                            {
                                var bone = GetTrackBone(bo);
                                GetAbsTransform(bone, out var pq, out var pt);
                                var val = Vector4.Zero;
                                if (bo.Track == 0)//position
                                {
                                    val = new Vector4(pt, 0);
                                }
                                else if (bo.Track == 1)//rotation
                                {
                                    val = pq.ToVector4();
                                }
                                if (bo.ComponentIndex != 0)
                                { }
                                st.Push(val);
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackSet:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var key = GetTrackKey(bo);
                                var val = st.Pop();
                                if (bo.ComponentIndex != 0)
                                { }
                                SetTrackValue(key, val, false);
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackSetComp:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, false);
                                var xval = st.Pop();
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionToEuler(val.ToQuaternion());
                                }
                                switch (bo.ComponentIndex)
                                {
                                    case 0: val.X = xval.X; break;
                                    case 1: val.Y = xval.X; break;
                                    case 2: val.Z = xval.X; break;
                                    default: break;
                                }
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionFromEuler(val.XYZ()).ToVector4();
                                }
                                SetTrackValue(key, val, false);
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackSetOffset:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var key = GetTrackKey(bo);
                                var val = st.Pop();
                                if (bo.ComponentIndex != 0)
                                { }
                                SetTrackValue(key, val, true);
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackSetOffsetComp:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, true);
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionToEuler(val.ToQuaternion());
                                }
                                var xval = st.Pop();
                                switch (bo.ComponentIndex)
                                {
                                    case 0: val.X = xval.X; break;
                                    case 1: val.Y = xval.X; break;
                                    case 2: val.Z = xval.X; break;
                                    default: break;
                                }
                                if ((bo.Track == 1) || (bo.Format == 1))
                                {
                                    val = QuaternionFromEuler(val.XYZ()).ToVector4();
                                }
                                SetTrackValue(key, val, true);
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackSetObject:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var bone = GetTrackBone(bo);
                                var key = GetTrackKey(bo);
                                var val = st.Pop();
                                if (bo.ComponentIndex != 0)
                                { }
                                SetTrackValue(key, val, false); //TODO: convert from absolute
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.TrackValid://?
                            if (bo != null)
                            {
                                var key = GetTrackKey(bo);
                                var val = GetTrackValue(key, bo.UseDefaults, false);
                                st.Push(Vector4.One);//????? //TODO!
                            }
                            else { st.Push(Vector4.One); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.ObjectConvertFrom:
                            if ((bo != null) && (st.Count > 0))
                            {
                                var v1 = st.Pop();//transform this value into the given bone's parent space
                                var bone = GetTrackBone(bo);
                                var pbone = bone?.Parent as Rsc7Bone;
                                GetAbsTransform(pbone, out var pq, out var pt);
                                var oi = Quaternion.Inverse(pq);
                                if (bo.Track == 0)//position
                                {
                                    v1 = new Vector4(oi.Multiply(v1.XYZ() - pt), 0);
                                }
                                else if (bo.Track == 1)//rotation
                                {
                                    v1 = (oi * v1.ToQuaternion()).ToVector4();
                                }
                                else
                                { }
                                st.Push(v1);
                            }
                            else { }//don't go here
                            break;


                        case Rsc7ExpressionOpType.GetVariable:
                            if (op is Rsc7ExpressionOpVariable getvar)
                            {
                                var val = GetVariable(getvar.Variable);
                                st.Push(val);
                            }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.SetVariable:
                            if ((op is Rsc7ExpressionOpVariable setvar) && (st.Count > 0))
                            {
                                var val = st.Pop();
                                SetVariable(setvar.Variable, val);
                            }
                            else { if (st.Count > 0) st.Pop(); }//don't go here
                            break;


                        case Rsc7ExpressionOpType.Jump:
                            if (op is Rsc7ExpressionOpJump jo)
                            {
                                o += (int)jo.InstructionOffset;
                            }
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.JumpIfTrue:
                            if ((op is Rsc7ExpressionOpJump jot) && (st.Count > 0))
                            {
                                var val = st.Peek();
                                if (val.X != 0) o += (int)jot.InstructionOffset;
                            }
                            else { }//don't go here
                            break;
                        case Rsc7ExpressionOpType.JumpIfFalse:
                            if ((op is Rsc7ExpressionOpJump jof) && (st.Count > 0))
                            {
                                var val = st.Peek();
                                if (val.X == 0) o += (int)jof.InstructionOffset;
                            }
                            else { }//don't go here
                            break;


                        case Rsc7ExpressionOpType.PushFloat:
                            if (op is Rsc7ExpressionOpFloat opf) { st.Push(new Vector4(opf.Value)); }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        case Rsc7ExpressionOpType.PushVector:
                            if (op is Rsc7ExpressionOpVector opv) { st.Push(opv.Value); }
                            else { st.Push(Vector4.Zero); }//don't go here
                            break;
                        
                        case Rsc7ExpressionOpType.DefineSpring:
                            if (op is Rsc7ExpressionOpSpring ospr)
                            {
                            }
                            else { }//don't go here
                            break;

                        case Rsc7ExpressionOpType.LookAt:
                            if (op is Rsc7ExpressionOpLookAt olat)
                            {
                                var v2 = st.Pop();
                                var v1 = st.Pop();
                                var v0 = st.Pop();
                                var r = olat.Process(v0, v1, v2);
                                st.Push(r);
                            }
                            else { if (st.Count > 2) st.Pop();st.Pop();st.Pop(); st.Push(Vector4.UnitW); }//don't go here
                            break;




                        default:
                            break;
                    }

                }

            }

        }


        private void UpdateSkeleton()
        {
            var bonemap = Skeleton?.BonesMap;
            if (bonemap == null) return;

            foreach (var kvp in AnimValues)
            {
                var boneid = new Rsc7AnimBoneId(kvp.Key);
                if (boneid.TypeId == 0xFF) continue;//this is a UV channel - will be handled later
                if (bonemap.TryGetValue(boneid.BoneId, out var bone) == false) continue;
                if (bone == null) continue;
                var v = kvp.Value;
                switch (boneid.TrackId)
                {
                    case 0: //bone position
                        bone.AnimTranslation = v.XYZ();
                        break;
                    case 1: //bone orientation
                        bone.AnimRotation = v.ToQuaternion();
                        break;
                    case 2: //scale?
                        bone.AnimScale = v.XYZ();
                        break;
                    case 5://root motion vector
                        if (EnableRootMotion)
                        {
                            bone.AnimTranslation += v.XYZ();//let's really hope a bone position track came first
                        }
                        break;
                    case 6://quaternion... root rotation
                        if (EnableRootMotion)
                        {
                            bone.AnimRotation = v.ToQuaternion() * bone.AnimRotation;//as above
                        }
                        break;
                    case 7://vector3... (camera position?)
                        break;
                    case 8://quaternion... (camera rotation?)
                        break;
                    case 24://face stuff //single float
                        //var fv = new Vector3(0, v.X * 0.005f, 0);//not sure about this
                        //bone.AnimTranslation = bone.Position + bone.AnimRotation.Multiply(fv);//not sure about this
                        break;
                    case 25://face stuff //vector3 roll/pitch/yaw
                        //var mult = -0.314159265f;
                        //bone.AnimRotation = bone.Rotation * Quaternion.CreateFromYawPitchRoll(v.Z * mult, v.Y * mult, v.X * mult);;
                        break;
                    case 26://face stuff
                        //bone.AnimRotation = bone.Rotation * v.ToQuaternion();//is this right?
                        break;
                    default:
                        break;
                }

            }

        }

        private void UpdateUVTransforms()
        {
            if (UVTransforms == null) return;
            for (int i = 0; i < UVTransforms.Length; i++)
            {
                var globalAnimUV0 = new Vector4(1.0f, 0.0f, 0.0f, 0.0f);
                var globalAnimUV1 = new Vector4(0.0f, 1.0f, 0.0f, 0.0f);
                var key0 = new Rsc7AnimBoneId((ushort)i, 0xFF, 17).Packed;
                var key1 = new Rsc7AnimBoneId((ushort)i, 0xFF, 18).Packed;
                if (AnimValues.TryGetValue(key0, out var val0)) globalAnimUV0 = val0;
                if (AnimValues.TryGetValue(key1, out var val1)) globalAnimUV1 = val1;
                UVTransforms[i].Row1 = globalAnimUV0;
                UVTransforms[i].Row2 = globalAnimUV1;
            }
        }





        [MethodImpl(MethodImplOptions.AggressiveInlining)] public uint GetTrackKey(ushort boneId, byte type, byte track)
        {
            return boneId + ((uint)type << 16) + ((uint)track << 24);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public uint GetTrackKey(Rsc7ExpressionOpBone op)
        {
            return op.BoneId + ((uint)op.Format << 16) + ((uint)op.Track << 24);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public Rsc7Bone GetTrackBone(Rsc7ExpressionOpBone op)
        {
            var bonemap = Skeleton?.BonesMap;
            if (bonemap == null) return null;
            bonemap.TryGetValue(op.BoneId, out var bone);
            return bone;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public Vector4 GetTrackValue(uint key, bool usedefaults, bool relative)
        {
            var boneid = new Rsc7AnimBoneId(key);
            var defval = (boneid.TypeId == 1) ? Vector4.UnitW : Vector4.Zero;
            var bonemap = Skeleton?.BonesMap;
            if (relative)
            {
                if (AnimValues.TryGetValue(key, out var animVal) == false) animVal = defval;
                if (bonemap == null) return animVal;
                if (bonemap.TryGetValue(boneid.BoneId, out var bone) == false) return animVal;
                switch (boneid.TrackId)
                {
                    case 0: return animVal - new Vector4(bone.Position, 0);
                    case 1: return (Quaternion.Inverse(bone.Rotation) * animVal.ToQuaternion()).ToVector4();
                    case 2: return animVal / new Vector4(bone.Scale, 1);
                    default: return animVal;
                }
            }
            else
            {
                if (AnimValues.TryGetValue(key, out var animVal)) return animVal;
                if (bonemap == null) return defval;
                if (bonemap.TryGetValue(boneid.BoneId, out var bone) == false) return defval;
                switch (boneid.TrackId)
                {
                    case 0: return new Vector4(bone.Position, 0);
                    case 1: return bone.Rotation.ToVector4();
                    case 2: return new Vector4(usedefaults ? bone.Scale : bone.AnimScale, 0);
                    default: return defval;
                }
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public void SetTrackValue(uint key, in Vector4 val, bool relative)
        {
            if (relative)
            {
                var boneid = new Rsc7AnimBoneId(key);
                var newval = val;// (boneid.TypeId == 1) ? Vector4.UnitW : Vector4.Zero;
                var bonemap = Skeleton?.BonesMap;
                if ((bonemap != null) && bonemap.TryGetValue(boneid.BoneId, out var bone))
                {
                    switch (boneid.TrackId)
                    {
                        case 0: newval = new Vector4(bone.Position, 0) + val; break;
                        case 1: newval = Quaternion.Normalize(bone.Rotation * val.ToQuaternion()).ToVector4(); break;
                        case 2: newval = new Vector4(bone.Scale, 1) * val; break;
                        default: break;
                    }
                }
                AnimValues[key] = newval;
            }
            else
            {
                AnimValues[key] = val;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public Vector4 GetVariable(JenkHash name)
        {
            if (Variables == null) return Vector4.Zero;
            Variables.TryGetValue(name, out var val);
            return val;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public void SetVariable(JenkHash name, in Vector4 val)
        {
            if (Variables == null) Variables = new();
            Variables[name] = val;
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static Quaternion QuaternionFromEuler(in Vector3 e)
        {
            var angles = Vector128.Multiply(Vector128.AsVector128(e), 0.5f);
            var scx = MathF.SinCos(angles[0]);
            var scy = MathF.SinCos(angles[1]);
            var scz = MathF.SinCos(angles[2]);
            var cxcxcxcx = Vector128.Create(scx.Cos);
            var sxsxsxsx = Vector128.Create(scx.Sin);
            var sysycycy = Vector128.Create(scy.Sin, scy.Sin, scy.Cos, scy.Cos);
            var cycysysy = Vector128.Create(scy.Cos, scy.Cos, scy.Sin, scy.Sin);
            var szczszcz = Vector128.Create(scz.Sin, scz.Cos, scz.Sin, scz.Cos);
            var czszczsz = Vector128.Create(scz.Cos, scz.Sin, scz.Cos, scz.Sin);
            var sign0 = Vector128.Create(-0.0f, 0.0f, 0.0f, 0.0f);
            var sign1 = Vector128.Create(0.0f, 0.0f, -0.0f, 0.0f);
            var lhs = Vector128.Xor(sign0, Vector128.Multiply(Vector128.Multiply(cxcxcxcx, sysycycy), szczszcz));
            var rhs = Vector128.Xor(sign1, Vector128.Multiply(Vector128.Multiply(sxsxsxsx, cycysysy), czszczsz));
            var res = Vector128.Add(lhs, rhs);
            var q = res.AsVector4().ToQuaternion();
            //var q2 = QuaternionExt.CreateFromEulerAnglesRad(e);//seems to be the same result. (or very close)
            return q;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static Vector4 QuaternionToEuler(in Quaternion quat)
        {
            var sign = Vector128.Create(-0.0f);
            var sqrt2 = Vector128.Create(1.414213562373f);
            var qin = Vector128.AsVector128(quat.ToVector4());
            var q = Vector128.Multiply(qin, sqrt2);
            var qp = Vector128.Xor(sign, q);
            var qp2 = Vector128.Multiply(qp, qp);
            var qw = Vector128.Multiply(qp, Vector128.Create(q[3]));
            var qy = Vector128.Multiply(qp, Vector128.Create(qp[1]));
            var y = Vector128.Xor(sign, Vector128.Subtract(qw, Vector128.Create(qy[2], qy[3], qy[0], qy[1])));
            var x = Vector128.Subtract(Vector128.Create(1.0f), Vector128.Add(Vector128.Create(qp2[1]), qp2));
            var z = Vector128.Xor(sign, Vector128.Add(qw, Vector128.Multiply(Vector128.Create(qp[0]), Vector128.Create(qp[2]))));
            var axy_x = MathF.Atan2(y[0], x[0]);
            var axy_z = MathF.Atan2(y[2], x[2]);
            var axy_w = MathF.Atan2(y[3], x[3]);
            var az_y = MathF.Asin(z[1]);
            var e = new Vector4(axy_x, az_y, axy_z, axy_w);
            //var e2 = QuaternionExt.GetEulerAnglesRad(quat);//seems to be the same result. (or very close)
            return e;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)] public void GetAbsTransform(Rsc7Bone bone, out Quaternion q, out Vector3 t)
        {
            var curq = Quaternion.Identity;
            var curt = Vector3.Zero;
            while (bone != null)
            {
                var tkey = GetTrackKey(bone.Tag, 0, 0);
                var rkey = GetTrackKey(bone.Tag, 1, 1);
                if (AnimValues.TryGetValue(tkey, out var tval) == false) tval = new Vector4(bone.Position, 0);//maybe use AnimTranslation instead?
                if (AnimValues.TryGetValue(rkey, out var rval) == false) rval = bone.Rotation.ToVector4();//maybe use AnimRotation instead?
                var quat = rval.ToQuaternion();
                curt = quat.Multiply(curt) + tval.XYZ();
                curq = quat * curq;
                bone = bone.Parent as Rsc7Bone;
            }
            q = Quaternion.Normalize(curq);
            t = curt;
        }


    }
}
