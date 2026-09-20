using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Buffer = SharpDX.Direct3D11.Buffer;

namespace CodeX.Core.UI
{
    public class UIShader : Shader
    {
        public ShaderCodeVS MainVS = CoreShaders.GetCode<ShaderCodeVS>("UIMainVS");
        public ShaderCodePS MainPS = CoreShaders.GetCode<ShaderCodePS>("UIMainPS");
        public ShaderCodeVS TextVS = CoreShaders.GetCode<ShaderCodeVS>("UITextVS");
        public ShaderCodeGS TextGS = CoreShaders.GetCode<ShaderCodeGS>("UITextGS");
        public ShaderCodePS TextPS = CoreShaders.GetCode<ShaderCodePS>("UITextPS");

        public UIShaderVars UIVars = new UIShaderVars();
        public UIShaderTextVars UITextVars = new UIShaderTextVars();

        public ShaderTexture Texture = new ShaderTexture("Texture");

        public ShaderPass MainPass;
        public ShaderPass TextPass;
        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");

        private DeviceContext Context;
        private Matrix4x4 WorldViewProj;
        private RenderableMesh QuadMesh;
        //private RenderableMesh InstMesh;
        private long CacheFrame = -1;
        private Dictionary<UIText, TextCacheEntry> TextCache = new();
        private List<UIText> TextCacheRemove = new();
        private UIChar[] TextCharBuffer = new UIChar[131072];//max chars for one control. TODO: allow more text
        public VertexLayout TextVertexLayout = new VertexLayout(0x2222, 0x5555);//TTTT, all float2, to match UIChar
        public int TextVertexStride = BufferUtil.GetStructSize<UIChar>();
        public Stack<ScissorRect> ScissorStack = new Stack<ScissorRect>();

        public UIShader()
        {
            Name = "UIShader";

            VarBuffers[UIVars.Name] = UIVars;
            VarBuffers[UITextVars.Name] = UITextVars;

            AllCode = new ShaderCode[]
            {
                MainVS,
                MainPS,
                TextVS,
                TextGS,
                TextPS,
            };

            MainVS.RequiredVertexLayout = new VertexLayout("PCT");
            TextVS.RequiredVertexLayout = TextVertexLayout;

            MainVS.InitVars(UIVars);
            MainPS.InitVars(UIVars);
            TextGS.InitVars(UIVars, UITextVars);
            TextPS.InitVars(UIVars, UITextVars);

            //MainVS.InitTextures(Instances1);
            MainPS.InitTextures(Texture);
            TextPS.InitTextures(Texture);

            MainPass = new ShaderPass(MainVS, MainPS);
            TextPass = new ShaderPass(TextVS, TextGS, TextPS);
            MainTechnique.Init(MainPass, TextPass);

            Techniques[MainTechnique.Name] = MainTechnique;
        }

        public override Shader Create()
        {
            return new UIShader();
        }


        public override void Unload()
        {
            base.Unload();
            DisposeTextCache();
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            var uient = inst.Inst.EntityRef as UIEntity;
            var control = uient?.Canvas?.Control;
            if (control == null) return true;

            Context = context;
            WorldViewProj = inst.Inst.WorldViewProjMatrix;
            QuadMesh = Renderer.RenderShapes.UnsignedQuad;
            //InstMesh = inst.Mesh;

            var currentFrame = Renderer.CurrentFrame;
            if (currentFrame != CacheFrame)
            {
                ResetTextCache();
                CacheFrame = currentFrame;
            }


            //default render states for the Solid bucket
            Renderer.SetShaderState(context, ShaderState.Solid, true);


            RenderControl(control, Vector3.Zero);

            //return base.Render(context, view, ref inst);
            return true;
        }

        public void RenderControl(UIControl control, in Vector3 offset, float alpha = 1.0f)
        {
            if (control.Visible == false) return;

            //TODO: render thread sync for this stuff?
            alpha *= control.Alpha;
            var apos = control.Position + control.Offset + offset;
            var uitext = control as UIText;

            if (control.DrawBacking || (uitext != null))
            {
                var tmat = WorldViewProj;
                var cpos = new Vector4(apos, 1.0f);
                var csiz = new Vector4(control.Size, 0.0f);
                var tex = control.Texture;
                var rtex = (tex != null) ? Renderer.RenderableCache.GetRenderableTexture(tex) : null;
                var texs = Texture.Update(rtex);
                var texm = (texs == ShaderTextureStatus.Loaded) ? ((uint)control.TextureMode) : 0u;

                if (control.UseTransform)
                {
                    tmat = Matrix4x4.CreateTranslation(-apos);
                    tmat = tmat * control.Transform;
                    tmat = tmat * Matrix4x4.CreateTranslation(apos);
                    tmat = tmat * WorldViewProj;
                }

                UIVars.WorldViewProj.Set(ref tmat);
                UIVars.ControlPosition.Set(ref cpos);
                UIVars.ControlSize.Set(ref csiz);
                UIVars.BackColour.Set(ref control.BackColour);
                UIVars.GradColourX.Set(ref control.GradColourX);
                UIVars.GradColourY.Set(ref control.GradColourY);
                UIVars.TextureUVOffsetScale.Set(ref control.TextureUVOffsetScale);
                UIVars.TextureThreshMinMax.Set(ref control.TextureThreshMinMax);
                UIVars.TextureMode.Set(texm);
                UIVars.FinalAlpha.Set(alpha);

                if (control.DrawBacking)
                {
                    SetCurrentPass(Context, MainPass);
                    SetInputLayout(Context, QuadMesh.VertexLayout);
                    QuadMesh.Render(Context);
                }
            }


            var children = control.ChildrenArr;
            if ((children != null) || (uitext != null))
            {
                var clip = control.ClipChildren;
                if (clip)
                {
                    SetScissorRect(control.Size, apos);
                    if (IsScissorValid() == false)
                    {
                        UndoScissorRect();
                        return;
                    }
                }

                if (uitext != null)
                {
                    RenderText(uitext);
                }
                if (children != null)
                {
                    for (int i = 0; i < children.Length; i++)
                    {
                        RenderControl(children[i], apos, alpha);
                    }
                }

                if (clip) UndoScissorRect();
            }

        }

        private void RenderText(UIText control)
        {
            if (control.Font == null) return;
            if (string.IsNullOrEmpty(control.Text)) return;
            var tb = GetTextBuffer(control);
            if (tb == null) return;
            if (tb.Buffer == null) return;

            var tex = control.Font.Texture;
            var rtex = (tex != null) ? Renderer.RenderableCache.GetRenderableTexture(tex) : null;
            var texs = Texture.Update(rtex);
            if (texs != ShaderTextureStatus.Loaded) return;

            //saves doing this stuff twice
            Context.InputAssembler.PrimitiveTopology = SharpDX.Direct3D.PrimitiveTopology.PointList;
            Context.InputAssembler.SetVertexBuffers(0, new VertexBufferBinding(tb.Buffer, TextVertexStride, 0));
            Context.InputAssembler.SetIndexBuffer(null, SharpDX.DXGI.Format.R16_UInt, 0);

            if (control.TextShadow)
            {
                var sblr = control.TextShadowBlur;
                var sthr = new Vector2(0.5f - control.TextShadowWidth) + new Vector2(-sblr, sblr);
                UITextVars.TextColour.Set(ref control.TextShadowColour);
                UITextVars.TextOffset.Set(ref control.TextShadowOffset);
                UITextVars.TextThreshMinMax.Set(ref sthr);
                SetCurrentPass(Context, TextPass);
                SetInputLayout(Context, TextVertexLayout);
                Context.Draw(tb.CharCount, 0);
            }

            UITextVars.TextColour.Set(ref control.ForeColour);
            UITextVars.TextOffset.Set(ref control.TextOffset);
            UITextVars.TextThreshMinMax.Set(ref control.TextThresholds);
            SetCurrentPass(Context, TextPass);
            SetInputLayout(Context, TextVertexLayout);
            Context.Draw(tb.CharCount, 0);

        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] private void SetScissorRect(in Vector3 csiz, in Vector3 cpos)
        {
            var l = (int)MathF.Round(cpos.X);//TODO: how to handle transformed 3D scissor anyway??
            var t = (int)MathF.Round(cpos.Y);
            var r = l + (int)csiz.X;
            var b = t + (int)csiz.Y;
            if (ScissorStack.Count > 0)//make sure the new scissor area isn't outside an old one
            {
                var rect = ScissorStack.Peek();
                l = Math.Max(l, rect.Left);
                t = Math.Max(t, rect.Top);
                r = Math.Min(r, rect.Right);
                b = Math.Min(b, rect.Bottom);
            }

            //enable the scissor rect for the control's area
            Context.Rasterizer.State = Renderer.RenderStates.RSSolidScissor;
            Context.Rasterizer.SetScissorRectangle(l, t, r, b);
            ScissorStack.Push(new ScissorRect()
            {
                Left = l,
                Top = t,
                Right = r,
                Bottom = b,
            });
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private void UndoScissorRect()
        {
            ScissorStack.Pop();
            if (ScissorStack.Count > 0)//revert to a previous scissor state if one exists
            {
                var rect = ScissorStack.Peek();
                Context.Rasterizer.State = Renderer.RenderStates.RSSolidScissor;
                Context.Rasterizer.SetScissorRectangle(rect.Left, rect.Top, rect.Right, rect.Bottom);
                return;
            }

            //remove the scissor since we aren't reverting to a parent's scissor rect
            Context.Rasterizer.State = Renderer.RenderStates.RSSolid;
            Context.Rasterizer.SetScissorRectangle(0, 0, 0, 0);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private bool IsScissorValid()
        {
            //returns false if nothing would be visible with the current scissor rect
            if (ScissorStack.Count == 0) return true;
            var rect = ScissorStack.Peek();
            if (rect.Left >= rect.Right) return false;
            if (rect.Top >= rect.Bottom) return false;
            return true;
        }


        private void ResetTextCache()
        {
            //unload cached text vertex buffers not used last frame
            foreach (var kvp in TextCache)
            {
                if (kvp.Value.LastUseFrame < CacheFrame)
                {
                    TextCacheRemove.Add(kvp.Key);
                    kvp.Value.Buffer?.Dispose();
                    kvp.Value.Buffer = null;
                }
            }
            for (int i = 0; i < TextCacheRemove.Count; i++)
            {
                TextCache.Remove(TextCacheRemove[i]);
            }
            TextCacheRemove.Clear();
        }
        private void DisposeTextCache()
        {
            //dispose all cached text vertex buffers
            foreach (var kvp in TextCache)
            {
                kvp.Value.Buffer?.Dispose();
                kvp.Value.Buffer = null;
            }
            TextCache.Clear();
        }
        private TextCacheEntry GetTextBuffer(UIText control)
        {
            //get a cached vertex buffer for this control, update it if necessary
            TextCache.TryGetValue(control, out var entry);
            var reuse = false;//reuse cache entry instances to try reduce garbage creation
            if ((entry != null) && control.TextUpdate)
            {
                entry.Buffer?.Dispose();
                entry.Buffer = null;
                control.TextUpdate = false;//TODO:synchronise this!
                reuse = true;
            }
            if (reuse || (entry == null))
            {
                var cc = control.Font.GetChars(control, TextCharBuffer);
                var bs = cc * TextVertexStride;
                if (bs == 0) return null;

                if (entry == null) entry = new TextCacheEntry();
                entry.Buffer = Buffer.Create(Device, BindFlags.VertexBuffer, TextCharBuffer, bs, ResourceUsage.Default, CpuAccessFlags.None, ResourceOptionFlags.None, 0);
                entry.CharCount = cc;

                TextCache[control] = entry;
            }
            entry.LastUseFrame = CacheFrame;
            return entry;
        }
        private class TextCacheEntry
        {
            public Buffer Buffer;
            public long LastUseFrame;
            public int CharCount;
        }

        public struct ScissorRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    public class UIShaderVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 WorldViewProj;
        float4 ControlPosition;
        float4 ControlSize;
        float4 BackColour;
        float4 GradColourX;
        float4 GradColourY;
        float4 TextureUVOffsetScale;
        float2 TextureThreshMinMax;
        uint TextureMode; //0=none, 1=RGBA direct, 2=RGBA tint, 3=distance field using fore colour
        float FinalAlpha;
         */
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar ControlPosition = new ShaderVar(ShaderVarType.Float4, "ControlPosition");
        public ShaderVar ControlSize = new ShaderVar(ShaderVarType.Float4, "ControlSize");
        public ShaderVar BackColour = new ShaderVar(ShaderVarType.Float4, "BackColour");
        public ShaderVar GradColourX = new ShaderVar(ShaderVarType.Float4, "GradColourX");
        public ShaderVar GradColourY = new ShaderVar(ShaderVarType.Float4, "GradColourY");
        public ShaderVar TextureUVOffsetScale = new ShaderVar(ShaderVarType.Float4, "TextureUVOffsetScale");
        public ShaderVar TextureThreshMinMax = new ShaderVar(ShaderVarType.Float2, "TextureThreshMinMax");
        public ShaderVar TextureMode = new ShaderVar(ShaderVarType.UInt, "TextureMode");
        public ShaderVar FinalAlpha = new ShaderVar(ShaderVarType.Float, "FinalAlpha");


        public UIShaderVars()
        {
            Name = "UIVars";
            Init(true,
                WorldViewProj,
                ControlPosition,
                ControlSize,
                BackColour,
                GradColourX,
                GradColourY,
                TextureUVOffsetScale,
                TextureThreshMinMax,
                TextureMode,
                FinalAlpha
                );
        }
    }
    public class UIShaderTextVars : ShaderVarBuffer
    {
        /*
        float4 TextColour;
        float2 TextOffset;
        float2 TextThreshMinMax;//min:normally 0.5-0.1   max:normally 0.5+0.1
        */
        public ShaderVar TextColour = new ShaderVar(ShaderVarType.Float4, "TextColour");
        public ShaderVar TextOffset = new ShaderVar(ShaderVarType.Float2, "TextOffset");
        public ShaderVar TextThreshMinMax = new ShaderVar(ShaderVarType.Float2, "TextThreshMinMax");
        public UIShaderTextVars()
        {
            Name = "UITextVars";
            Init(true,
                TextColour,
                TextOffset,
                TextThreshMinMax
                );
        }
    }

}
