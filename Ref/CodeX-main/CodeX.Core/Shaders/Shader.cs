using System;
using System.Collections.Generic;
using System.Numerics;
using System.Resources;
using System.Runtime.InteropServices;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Utilities;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Buffer = SharpDX.Direct3D11.Buffer;
using Device = SharpDX.Direct3D11.Device;
using Console = CodeX.Core.Engine.Console;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Shaders
{
    public abstract class Shader
    {
        public string Name;
        public int Order;//0=first or don't care
        public bool DrawBackToFront;//for transparent/alpha only shaders
        public ShaderCode[] AllCode;
        public Dictionary<string, ShaderTexture> Textures = new Dictionary<string, ShaderTexture>();
        public Dictionary<string, ShaderVarBuffer> VarBuffers = new Dictionary<string, ShaderVarBuffer>();
        public Dictionary<string, ShaderComputeBuffer> ComputeBuffers = new Dictionary<string, ShaderComputeBuffer>();
        public Dictionary<string, ShaderTechnique> Techniques = new Dictionary<string, ShaderTechnique>();

        public Renderer Renderer;
        public Device Device;
        protected ShaderTechnique CurrentTechnique;
        protected ShaderPass CurrentPass;
        public long DataSize;


        public abstract Shader Create();

        public virtual void Init(Renderer renderer)
        {
            long size = 0;
            if (AllCode != null)
            {
                for (int i = 0; i < AllCode.Length; i++)
                {
                    var c = AllCode[i];
                    if (c?.Bytecode != null)
                    {
                        size += c.Bytecode.Length;
                    }
                }
            }
            if (VarBuffers != null)
            {
                foreach (var kvp in VarBuffers)
                {
                    size += kvp.Value.CalcSize();
                }
            }
            if (ComputeBuffers != null)
            {
                foreach (var kvp in ComputeBuffers)
                {
                    size += kvp.Value.Size;
                }
            }
            DataSize = size;
            Renderer = renderer;
        }
        public virtual void Load(Device d)
        {
            Device = d;
            if (AllCode != null)
            {
                foreach (var code in AllCode)
                {
                    code.EnsureShader(d);
                }
            }
            if (VarBuffers != null)
            {
                foreach (var kvp in VarBuffers)
                {
                    if (kvp.Value.IsShared == false)
                    {
                        kvp.Value.Create(d);
                    }
                }
            }
            if (ComputeBuffers != null)
            {
                foreach (var kvp in ComputeBuffers)
                {
                    kvp.Value.Create(d);
                }
            }
        }
        public virtual void Unload()
        {
            if (AllCode != null)
            {
                foreach (var code in AllCode)
                {
                    code.Dispose();
                }
            }
            if (VarBuffers != null)
            {
                foreach (var kvp in VarBuffers)
                {
                    if (kvp.Value.IsShared == false)
                    {
                        kvp.Value.Dispose();
                    }
                }
            }
            if (ComputeBuffers != null)
            {
                foreach (var kvp in ComputeBuffers)
                {
                    kvp.Value.Dispose();
                }
            }
            Device = null;
        }

        public virtual bool BeginBucket(DeviceContext context, RenderableSceneView view)
        {
            return UpdateSceneVars(view);
        }
        public virtual bool EndBucket(DeviceContext context, RenderableSceneView view)
        {
            UnbindResources(context);
            return true;
        }
        public virtual bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (UpdateInstVars(ref inst) == false) return false;

            var t = GetTechnique(view, ref inst, out int pass);
            if (t != null)
            {
                CurrentTechnique = t;
                if (SetCurrentPass(context, pass))
                {
                    if (SetInputLayout(context, inst.Mesh.VertexLayout))
                    {
                        var ibuf = inst.GetInstanceBuffer();
                        if (ibuf != null)
                        {
                            if (ibuf.Buffer?.SRV != null)//this maybe isn't necessary, but best to be safe
                            {
                                inst.Mesh.RenderInstanced(context, ibuf.Count);
                            }
                        }
                        else
                        {
                            inst.Mesh.Render(context);
                        }
                        return true;
                    }
                }
            }
            CurrentTechnique = null;
            return true; //let's pretend it rendered ok since there's no matching shader for this
        }
        [MI(MO.AggressiveInlining)] public bool SetCurrentPass(DeviceContext context, int pass)
        {
            if (CurrentTechnique == null) return false;
            if (CurrentTechnique.Passes == null) return false;
            if (CurrentTechnique.Passes.Length <= pass) return false;

            if (CurrentPass != null)
            {
                CurrentPass.End(context);
            }

            CurrentPass = CurrentTechnique.Passes[pass];
            CurrentPass.Begin(context);

            return true;
        }
        [MI(MO.AggressiveInlining)] public bool SetCurrentPass(DeviceContext context, ShaderPass pass)
        {
            if (CurrentPass != null)
            {
                CurrentPass.End(context);
            }

            CurrentPass = pass;
            CurrentPass.Begin(context);

            return true;
        }
        [MI(MO.AggressiveInlining)] public bool SetInputLayout(DeviceContext context, VertexLayout layout)
        {
            var l = CurrentPass?.VS?.GetInputLayout(Device, layout);
            if (l == null) return false;

            context.InputAssembler.InputLayout = l;
            return true;
        }
        [MI(MO.AggressiveInlining)] public void UpdateBuffersIfDirty(DeviceContext context)
        {
            foreach (var kvp in VarBuffers)
            {
                if (kvp.Value.IsDirty)
                {
                    kvp.Value.Update(context);
                }
            }
        }
        [MI(MO.AggressiveInlining)] public void UnbindResources(DeviceContext context)
        {
            context.InputAssembler.InputLayout = null;

            if (CurrentPass != null)
            {
                CurrentPass.End(context);
            }

            CurrentPass = null;
            CurrentTechnique = null;
        }


        public virtual ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        { pass = 0; return null; }
        public virtual bool UpdateInstVars(ref RenderableMeshInst inst)
        { return true; }
        public virtual bool UpdateMeshVars(RenderableMesh mesh)
        { return true; }
        public virtual bool UpdateSceneVars(RenderableSceneView view)
        { return true; }
        public virtual DataBag2 CreateShaderInputs() 
        { return null; }
    }

    public enum ShaderBucket : byte // corresponds to main rendering passes - set on each mesh since a shader could be used in multiple passes...
    {
        Solid = 0, //solid surfaces
        Decal1 = 1, //decal overlays on solid surfaces
        Decal2 = 2, //second decal pass
        Alpha1 = 3, //double sided alpha to coverage eg grass
        Alpha2 = 4, //double sided second alpha to coverage pass
        Lighting = 5, //all lights shaders -> output to scene colour
        Galactic1 = 6, //pass 1 for objects outside the atmosphere
        Galactic2 = 7, //pass 2 for objects outside the atmosphere
        Galactic3 = 8, //pass 3 for objects outside the atmosphere
        Atmosphere = 9, //planet atmosphere
        CloudAndFog = 10, //post atmosphere clouds
        Translucency = 11, //water, glass, etc
        CloudAndFog2 = 12, //nearby/local post translucency clouds
        LensFlares = 13, //camera related effects post pass
        Overlay0 = 14,
        Overlay1 = 15,
        Overlay2 = 16,
        Overlay3 = 17,
        _Count = 18,//used by the renderer to init its bucket list
    }
    public static class ShaderBuckets
    {
        public static readonly ShaderBucket[] MainBuckets =
        {
            ShaderBucket.Solid,
            ShaderBucket.Decal1,
            ShaderBucket.Decal2,
            ShaderBucket.Alpha1,
            ShaderBucket.Alpha2,
            ShaderBucket.Lighting,
            ShaderBucket.Galactic1,
            ShaderBucket.Galactic2,
            ShaderBucket.Galactic3,
            ShaderBucket.Atmosphere,
            ShaderBucket.CloudAndFog,
            ShaderBucket.Translucency,
            ShaderBucket.CloudAndFog2,
            ShaderBucket.LensFlares,
        };
        public static readonly ShaderBucket[] ShadowBuckets =
        {
            ShaderBucket.Solid,
            ShaderBucket.Alpha1,
            ShaderBucket.Alpha2,
            ShaderBucket.Translucency,
        };
        public static readonly ShaderBucket[] OverlayBuckets =
        {
            ShaderBucket.Overlay0,
            ShaderBucket.Overlay1,
            ShaderBucket.Overlay2,
            ShaderBucket.Overlay3,
        };
        [MI(MO.AggressiveInlining)] public static ShaderBucket[] GetBuckets(SceneViewType viewType)
        {
            switch (viewType)
            {
                case SceneViewType.ShadowMap: return ShadowBuckets;
                case SceneViewType.Overlay: return OverlayBuckets;
                default: return MainBuckets;
            }
        }

        public static readonly bool[] MainFlags;
        public static readonly bool[] ShadowFlags;
        public static readonly bool[] OverlayFlags;
        [MI(MO.AggressiveInlining)] public static bool[] GetFlags(SceneViewType viewType)
        {
            switch (viewType)
            {
                case SceneViewType.ShadowMap: return ShadowFlags;
                case SceneViewType.Overlay: return OverlayFlags;
                default: return MainFlags;
            }
        }

        static ShaderBuckets()
        {
            var c = (int)ShaderBucket._Count;
            MainFlags = new bool[c];
            ShadowFlags = new bool[c];
            OverlayFlags = new bool[c];
            foreach (var b in MainBuckets) MainFlags[(int)b] = true;
            foreach (var b in ShadowBuckets) ShadowFlags[(int)b] = true;
            foreach (var b in OverlayBuckets) OverlayFlags[(int)b] = true;
        }
    }

    public struct ShaderState
    {
        public enum Raster : byte
        {
            Solid = 0, //solid surfaces, counterclockwise winding
            SolidCW = 1, //solid surfaces, clockwise winding
            SolidDS = 2, //solid surfaces, double sided
            SolidScissor = 3, //solid but with scissor rect enabled
            Wireframe = 4,
            WireframeDS = 5,
        }
        public enum Blend : byte
        {
            Default = 0, //non-premultiplied alpha
            Alpha = 1, //alpha to coverage
            Add = 2, //additive only
            PremultAlpha = 3, //for premultiplied alpha (blend dest rgb by inv src alpha, keep dest alpha)
            PremultAlphaBlend = 4, //same as PremultAlpha, but blend dest alpha by inv src alpha
            Disabled = 5, //no blending
        }
        public enum Depth : byte
        {
            Enabled = 0, //default state (comparison and writes enabled)
            DisableAll = 1, //disable write and comparison
            DisableComp = 2, //disable comparison (only do writes)
            DisableWrite = 3, //disable write (only do comparison)
            DisableWriteRev = 4, //disable write (only do comparison) but with reverse comparison (only render furthest)
        }

        public Raster RasterState;
        public Blend BlendState;
        public Depth DepthState;
        public uint PackedVal;

        public ShaderState(Raster raster, Blend blend, Depth depth)
        {
            RasterState = raster;
            BlendState = blend;
            DepthState = depth;
            UpdatePackedVal();
        }

        public void UpdatePackedVal()
        {
            PackedVal = ((uint)RasterState) + (((uint)BlendState) << 8) + (((uint)DepthState) << 16);
        }

        public static ShaderState Solid = new(Raster.Solid, Blend.Default, Depth.Enabled);
        public static ShaderState SolidB = new(Raster.SolidCW, Blend.Default, Depth.Enabled);
        public static ShaderState Decal = new(Raster.Solid, Blend.Default, Depth.DisableWrite);
        public static ShaderState DecalB = new(Raster.SolidCW, Blend.Default, Depth.DisableWrite);
        public static ShaderState Alpha = new(Raster.SolidDS, Blend.Alpha, Depth.Enabled);
        public static ShaderState AlphaB = new(Raster.SolidCW, Blend.Alpha, Depth.Enabled);
        public static ShaderState AlphaF = new(Raster.Solid, Blend.Alpha, Depth.Enabled);
        public static ShaderState Lighting = new(Raster.Solid, Blend.Add, Depth.Enabled);
        public static ShaderState Galactic = new(Raster.SolidDS, Blend.PremultAlpha, Depth.DisableWrite);
        public static ShaderState Atmosphere = new(Raster.Solid, Blend.Default, Depth.Enabled);
        public static ShaderState CloudAndFog = new(Raster.SolidDS, Blend.Default, Depth.DisableAll);
        public static ShaderState Translucency = new(Raster.Solid, Blend.Default, Depth.Enabled);
        public static ShaderState LensFlares = new(Raster.SolidDS, Blend.Add, Depth.DisableAll);
        public static ShaderState Overlay = new(Raster.Solid, Blend.PremultAlphaBlend, Depth.Enabled);
        public static ShaderState OverlayDS = new(Raster.SolidDS, Blend.PremultAlphaBlend, Depth.Enabled);

        public static ShaderState SolidNoDepth = new(Raster.Solid, Blend.Default, Depth.DisableAll);
        public static ShaderState SolidAddNoDepth = new(Raster.Solid, Blend.Add, Depth.DisableAll);
        public static ShaderState SolidNoBlendNoDepth = new(Raster.Solid, Blend.Disabled, Depth.DisableAll);
        public static ShaderState SolidPremultAlphaNoDepth = new(Raster.Solid, Blend.PremultAlpha, Depth.DisableAll);
        public static ShaderState SolidDSNoBlend = new(Raster.SolidDS, Blend.Disabled, Depth.Enabled);

        public static ShaderState FromShaderBucket(ShaderBucket b)
        {
            switch (b)
            {
                default:
                case ShaderBucket.Solid: return Solid;
                case ShaderBucket.Decal1: return Decal;
                case ShaderBucket.Decal2: return Decal;
                case ShaderBucket.Alpha1: return Alpha;
                case ShaderBucket.Alpha2: return Alpha;
                case ShaderBucket.Lighting: return Lighting;
                case ShaderBucket.Galactic1: return Galactic;
                case ShaderBucket.Galactic2: return Galactic;
                case ShaderBucket.Galactic3: return Galactic;
                case ShaderBucket.Atmosphere: return Atmosphere;
                case ShaderBucket.CloudAndFog: return CloudAndFog;
                case ShaderBucket.Translucency: return Translucency;
                case ShaderBucket.CloudAndFog2: return CloudAndFog;
                case ShaderBucket.LensFlares: return LensFlares;
            }

        }
        public static ShaderState FromOverlayShaderBucket(ShaderBucket b)
        {
            switch (b)
            {
                case ShaderBucket.Overlay0: return Overlay;
                case ShaderBucket.Overlay1: return OverlayDS;
                case ShaderBucket.Overlay2: return OverlayDS;
                case ShaderBucket.Overlay3: return Overlay;
                default: return OverlayDS;
            }
        }
    }

    public class ShaderVarBuffer
    {
        public string Name;
        public Dictionary<string, ShaderVar> Vars = new Dictionary<string, ShaderVar>();
        public int Size;
        public byte[] Data;
        public Buffer Buffer;
        public bool IsShared;
        public bool IsDirty;
        public bool IsCached;//the Buffer is replaced dynamically by another buffer in the cache; so it's not created/destroyed here

        private DataSchemaClass CachedClass;


        public ShaderVarBuffer()
        { }
        public ShaderVarBuffer(params ShaderVar[] vars)
        {
            if (vars == null) return;
            Init(false, vars);
        }
        public ShaderVarBuffer(bool calcOffsets, params ShaderVar[] vars)
        {
            if (vars == null) return;
            Init(calcOffsets, vars);
        }
        public void Init(bool calcOffsets, params ShaderVar[] vars)
        {
            var o = 0;
            foreach (var v in vars)
            {
                Vars[v.Name] = v;
                v.Owner = this;
                if (calcOffsets)
                {
                    v.Offset = o;
                    o += v.Length;
                    //TODO: ensure alignment to 16 bytes!!
                }
            }
            Size = CalcSize();
            if (IsCached == false)
            {
                Data = new byte[Size];
            }
        }

        [MI(MO.AggressiveInlining)] public void Create(Device d)
        {
            if (IsCached == false)
            {
                Buffer = new Buffer(d, Size, ResourceUsage.Dynamic, BindFlags.ConstantBuffer, CpuAccessFlags.Write, ResourceOptionFlags.None, 0);
            }
        }
        [MI(MO.AggressiveInlining)] public void Dispose()
        {
            if ((IsCached == false) && (Buffer != null))
            {
                Buffer.Dispose();
            }
            Buffer = null;
        }
        [MI(MO.AggressiveInlining)] public void Update(DeviceContext c)
        {
            if (IsCached) return;
            var dataBox = c.MapSubresource(Buffer, 0, MapMode.WriteDiscard, SharpDX.Direct3D11.MapFlags.None);
            Marshal.Copy(Data, 0, dataBox.DataPointer, Data.Length);
            c.UnmapSubresource(Buffer, 0);
            IsDirty = false;
        }



        public DataSchemaClass GetDataSchemaClass()
        {
            if (CachedClass != null) return CachedClass;
            var c = new DataSchemaClass();
            c.Name = new JenkHash(Name);
            JenkIndex.Ensure(Name, "Shader");
            var fields = new List<DataSchemaField>();
            foreach (var kvp in Vars)
            {
                JenkIndex.Ensure(kvp.Key, "Shader");
                var par = kvp.Value;
                var fld = new DataSchemaField();
                fld.Name = new JenkHash(kvp.Key);
                fld.Offset = par.Offset;
                fld.DataType = ShaderVarTypes.GetDataBagType(par.Type);
                fld.ArrayType = ShaderVarTypes.GetDataBagArrayType(par.Type);
                fld.ArraySize = ShaderVarTypes.GetDataBagArraySize(par.Type, (uint)par.Count);
                fields.Add(fld);
            }
            c.Fields = fields.ToArray();
            c.DataSize = (uint)Size;
            c.BuildFieldsLookup(null);
            CachedClass = c;
            return c;
        }
        public DataBag2 GetDataBag()
        {
            var cls = GetDataSchemaClass();
            var bag = new DataBag2(cls);
            return bag;
        }


        public int CalcSize()
        {
            var l = 0;
            foreach (var v in Vars)
            {
                l = Math.Max(l, v.Value.Offset + v.Value.Length);
            }
            return l;
        }

        public ShaderVar this[string name] 
        { 
            get 
            {
                if (Vars.TryGetValue(name, out var v))
                {
                    return v;
                }
                return null; 
            }
        }
    }

    public class ShaderVar
    {
        public ShaderVarBuffer Owner;
        public ShaderVarType Type;
        public string Name;
        public int Count;
        public int Offset;
        public int Length;

        public ShaderVar(ShaderVarType type, string name, int count = 1)
        {
            Type = type;
            Name = name;
            Count = count;
            Length = ShaderVarTypes.GetSizeInBytes(type) * count;
        }
        public ShaderVar(ShaderVarType type, string name, int count, int offset)
        {
            Type = type;
            Name = name;
            Count = count;
            Offset = offset;
            Length = ShaderVarTypes.GetSizeInBytes(type) * count;
        }
        public ShaderVar(Type structType, string name, int count = 1)
        {
            Type = ShaderVarType.Struct;
            Name = name;
            Count = count;
            Length = Marshal.SizeOf(structType) * count;
        }

        [MI(MO.AggressiveInlining)] public void Set(int i)
        {
            BufferUtil.WriteInt(Owner.Data, Offset, i);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(uint u)
        {
            BufferUtil.WriteUint(Owner.Data, Offset, u);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(float f)
        {
            BufferUtil.WriteSingle(Owner.Data, Offset, f);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Vector2 f)
        {
            BufferUtil.WriteVector2(Owner.Data, Offset, ref f);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Vector3 f)
        {
            BufferUtil.WriteVector3(Owner.Data, Offset, ref f);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Vector4 f)
        {
            BufferUtil.WriteVector4(Owner.Data, Offset, ref f);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref ColourF c)
        {
            BufferUtil.WriteColourF(Owner.Data, Offset, ref c);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Matrix3x4 m)
        {
            BufferUtil.WriteMatrix3x4(Owner.Data, Offset, ref m);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Matrix4x4 m)
        {
            BufferUtil.WriteMatrix4x4(Owner.Data, Offset, ref m);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void Set(ref Quaternion q)
        {
            BufferUtil.WriteQuaternion(Owner.Data, Offset, ref q);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void SetStruct<T>(ref T s) where T : unmanaged
        {
            BufferUtil.WriteStruct(Owner.Data, Offset, ref s);
            Owner.IsDirty = true;
        }
        [MI(MO.AggressiveInlining)] public void SetArray<T>(T[] a) where T : unmanaged
        {
            BufferUtil.WriteArray(Owner.Data, Offset, a);
            Owner.IsDirty = true;
        }
    }

    public enum ShaderVarType : byte
    {
        None = 0,
        Float = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Float3x4 = 5,
        Float4x4 = 6,
        UInt = 7,
        UInt2 = 8,
        UInt3 = 9,
        UInt4 = 10,
        Int = 11,
        Int2 = 12,
        Int3 = 13,
        Int4 = 14,
        Struct = 15,
    }
    
    public static class ShaderVarTypes
    {
        public static int GetSizeInBytes(ShaderVarType t)
        {
            switch (t)
            {
                case ShaderVarType.None: return 0;
                case ShaderVarType.Float: return 4;
                case ShaderVarType.Float2: return 8;
                case ShaderVarType.Float3: return 12;
                case ShaderVarType.Float4: return 16;
                case ShaderVarType.Float3x4: return 48;
                case ShaderVarType.Float4x4: return 64;
                case ShaderVarType.UInt: return 4;
                case ShaderVarType.UInt2: return 8;
                case ShaderVarType.UInt3: return 12;
                case ShaderVarType.UInt4: return 16;
                case ShaderVarType.Int: return 4;
                case ShaderVarType.Int2: return 8;
                case ShaderVarType.Int3: return 12;
                case ShaderVarType.Int4: return 16;
                default: return 0;
            }
        }

        public static DataBagValueType GetDataBagType(ShaderVarType t)
        {
            switch (t)
            {
                default: return DataBagValueType.None;
                case ShaderVarType.Float: return DataBagValueType.Float;
                case ShaderVarType.Float2: return DataBagValueType.Float2;
                case ShaderVarType.Float3: return DataBagValueType.Float3;
                case ShaderVarType.Float4: return DataBagValueType.Float4;
                case ShaderVarType.Float3x4: return DataBagValueType.Float3x4;
                case ShaderVarType.Float4x4: return DataBagValueType.Float4x4;
                case ShaderVarType.UInt: return DataBagValueType.UInt32;
                case ShaderVarType.UInt2: return DataBagValueType.Array;
                case ShaderVarType.UInt3: return DataBagValueType.Array;
                case ShaderVarType.UInt4: return DataBagValueType.Array;
                case ShaderVarType.Int: return DataBagValueType.Int32;
                case ShaderVarType.Int2: return DataBagValueType.Array;
                case ShaderVarType.Int3: return DataBagValueType.Array;
                case ShaderVarType.Int4: return DataBagValueType.Array;
            }
        }
        public static DataBagValueType GetDataBagArrayType(ShaderVarType t)
        {
            switch (t)
            {
                default: return DataBagValueType.None;
                case ShaderVarType.UInt2:
                case ShaderVarType.UInt3:
                case ShaderVarType.UInt4:
                    return DataBagValueType.UInt32;
                case ShaderVarType.Int2:
                case ShaderVarType.Int3:
                case ShaderVarType.Int4:
                    return DataBagValueType.Int32;
            }
        }
        public static uint GetDataBagArraySize(ShaderVarType t, uint count)
        {
            switch (t)
            {
                default: return 0;
                case ShaderVarType.UInt2: return 2 * count;
                case ShaderVarType.UInt3: return 3 * count;
                case ShaderVarType.UInt4: return 4 * count;
                case ShaderVarType.Int2: return 2 * count;
                case ShaderVarType.Int3: return 3 * count;
                case ShaderVarType.Int4: return 4 * count;
            }
        }

    }


    public class ShaderComputeBuffer
    {
        //output buffer for a compute shader.

        public int StructSize;
        public int StructCount;
        public int Size;
        public Buffer Buffer;
        public ShaderResourceView ShaderResourceView;
        public UnorderedAccessView UnorderedAccessView;


        public ShaderComputeBuffer(int itemSize, int itemCount)
        {
            StructSize = itemSize;
            StructCount = itemCount;
            Size = StructSize * StructCount;
        }
        public void Create(Device device)
        {
            Buffer = DXUtility.CreateBuffer(device, Size, ResourceUsage.Default, BindFlags.ShaderResource | BindFlags.UnorderedAccess, 0, ResourceOptionFlags.BufferStructured, StructSize);
            ShaderResourceView = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
            UnorderedAccessView = DXUtility.CreateUnorderedAccessView(device, Buffer, Format.Unknown, UnorderedAccessViewDimension.Buffer, 0, StructCount, 0, 0);
        }
        public void Dispose()
        {
            if (UnorderedAccessView != null)
            {
                UnorderedAccessView.Dispose();
                UnorderedAccessView = null;
            }
            if (ShaderResourceView != null)
            {
                ShaderResourceView.Dispose();
                ShaderResourceView = null;
            }
            if (Buffer != null)
            {
                Buffer.Dispose();
                Buffer = null;
            }
        }

    }


    public class ShaderTexture
    {
        public string Name;
        public ShaderResourceView ShaderResourceView;
        public SamplerState SamplerState;

        public ShaderTexture() { }
        public ShaderTexture(string name) { Name = name; }

        [MI(MO.AggressiveInlining)] public ShaderTextureStatus Update(RenderableTexture t)
        {
            if (t == null) return ShaderTextureStatus.Missing;
            if (t.IsLoaded == false) return ShaderTextureStatus.NotLoaded;
            ShaderResourceView = t.ShaderResourceView;
            SamplerState = t.Sampler;
            return ShaderTextureStatus.Loaded;
        }
        [MI(MO.AggressiveInlining)] public void Update(ShaderResourceView srv, SamplerState ss = null)
        {
            ShaderResourceView = srv;
            SamplerState = ss;
        }
    }

    public enum ShaderTextureStatus
    {
        Loaded = 0,
        NotLoaded = 1,
        Missing = 2,
    }


    public class ShaderTechnique
    {
        public string Name;
        public ShaderPass[] Passes;

        public ShaderTechnique() { }
        public ShaderTechnique(string name) { Name = name; }
        public ShaderTechnique(string name, ShaderPass[] passes) { Name = name; Passes = passes; }

        public void Init(params ShaderPass[] passes)
        {
            Passes = passes;
        }
    }

    public class ShaderPass
    {
        public string Name;
        public ShaderCodeVS VS;
        public ShaderCodeHS HS;
        public ShaderCodeDS DS;
        public ShaderCodeGS GS;
        public ShaderCodePS PS;
        public ShaderCodeCS CS;


        public ShaderPass() { }
        public ShaderPass(ShaderCodeVS vs, ShaderCodePS ps)
        {
            VS = vs;
            PS = ps;
        }
        public ShaderPass(ShaderCodeVS vs, ShaderCodeGS gs, ShaderCodePS ps)
        {
            VS = vs;
            GS = gs;
            PS = ps;
        }
        public ShaderPass(ShaderCodeVS vs, ShaderCodeHS hs, ShaderCodeDS ds, ShaderCodeGS gs, ShaderCodePS ps)
        {
            VS = vs;
            HS = hs;
            DS = ds;
            GS = gs;
            PS = ps;
        }
        public ShaderPass(ShaderCodeCS cs)
        {
            CS = cs;
        }

        [MI(MO.AggressiveInlining)] public void Begin(DeviceContext c)
        {
            if (VS != null) VS.Begin(c);
            if (HS != null) HS.Begin(c);
            if (DS != null) DS.Begin(c);
            if (GS != null) GS.Begin(c);
            if (PS != null) PS.Begin(c);
            if (CS != null) CS.Begin(c);
        }
        [MI(MO.AggressiveInlining)] public void End(DeviceContext c)
        {
            if (VS != null) VS.End(c);
            if (HS != null) HS.End(c);
            if (DS != null) DS.End(c);
            if (GS != null) GS.End(c);
            if (PS != null) PS.End(c);
            if (CS != null) CS.End(c);
        }
    }

    public abstract class ShaderCode
    {
        public string Name;
        public byte[] Bytecode;
        public KeyValuePair<int, ShaderVarBuffer>[] Buffers;
        public KeyValuePair<int, ShaderTexture>[] Textures;
        public KeyValuePair<int, ShaderComputeBuffer>[] ComputeInputs;
        public KeyValuePair<int, ShaderComputeBuffer>[] ComputeOutputs;


        public void InitVars(params ShaderVarBuffer[] buffers)
        {
            Buffers = InitKvpArray(buffers);
        }
        public void InitTextures(params ShaderTexture[] textures)
        {
            Textures = InitKvpArray(textures);
        }
        public void InitComputeInputs(params ShaderComputeBuffer[] buffers)
        {
            ComputeInputs = InitKvpArray(buffers);
        }
        public void InitComputeOutputs(params ShaderComputeBuffer[] buffers)
        {
            ComputeOutputs = InitKvpArray(buffers);
        }
        private KeyValuePair<int, T>[] InitKvpArray<T>(T[] items)
        {
            if (items == null) return null;
            var list = new List<KeyValuePair<int, T>>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                list.Add(new KeyValuePair<int, T>(i, items[i]));
            }
            return list.ToArray();
        }

        public abstract void EnsureShader(Device d);
        public abstract void Dispose();
        public abstract void Begin(DeviceContext c);
        public abstract void End(DeviceContext c);
        public abstract void Bind(DeviceContext c, Buffer b, int slot);
        public abstract void Bind(DeviceContext c, SamplerState s, int slot);
        public abstract void Bind(DeviceContext c, ShaderResourceView v, int slot);
        public abstract void Bind(DeviceContext c, UnorderedAccessView v, int slot);

        [MI(MO.AggressiveInlining)] protected void Bind(DeviceContext c)
        {
            if (Buffers != null)
            {
                for (int i = 0; i < Buffers.Length; i++)
                {
                    var kvp = Buffers[i];
                    if (kvp.Value.IsDirty)
                    {
                        kvp.Value.Update(c);
                    }
                    Bind(c, kvp.Value?.Buffer, kvp.Key);
                }
            }
            if (Textures != null)
            {
                for (int i = 0; i < Textures.Length; i++)
                {
                    var kvp = Textures[i];
                    Bind(c, kvp.Value?.ShaderResourceView, kvp.Key);
                    Bind(c, kvp.Value?.SamplerState, kvp.Key);
                }
            }
            if (ComputeInputs != null)
            {
                for (int i = 0; i < ComputeInputs.Length; i++)
                {
                    var kvp = ComputeInputs[i];
                    Bind(c, kvp.Value?.ShaderResourceView, kvp.Key);
                }
            }
            if (ComputeOutputs != null)
            {
                for (int i = 0; i < ComputeOutputs.Length; i++)
                {
                    var kvp = ComputeOutputs[i];
                    Bind(c, kvp.Value?.UnorderedAccessView, kvp.Key);
                }
            }
        }
        [MI(MO.AggressiveInlining)] protected void Unbind(DeviceContext c)
        {
            if (Buffers != null)
            {
                for (int i = 0; i < Buffers.Length; i++)
                {
                    var kvp = Buffers[i];
                    Bind(c, (Buffer)null, kvp.Key);
                }
            }
            if (Textures != null)
            {
                for (int i = 0; i < Textures.Length; i++)
                {
                    var kvp = Textures[i];
                    Bind(c, (SamplerState)null, kvp.Key);
                    Bind(c, (ShaderResourceView)null, kvp.Key);
                }
            }
            if (ComputeInputs != null)
            {
                for (int i = 0; i < ComputeInputs.Length; i++)
                {
                    var kvp = ComputeInputs[i];
                    Bind(c, (ShaderResourceView)null, kvp.Key);
                }
            }
            if (ComputeOutputs != null)
            {
                for (int i = 0; i < ComputeOutputs.Length; i++)
                {
                    var kvp = ComputeOutputs[i];
                    Bind(c, (UnorderedAccessView)null, kvp.Key);
                }
            }
        }
    }
    public class ShaderCodeVS : ShaderCode
    {
        public VertexShader Shader;
        public VertexLayout RequiredVertexLayout;
        
        private Dictionary<VertexLayout, InputLayout> InputLayouts { get; set; }
        public InputLayout GetInputLayout(Device d, VertexLayout vl)
        {
            if (InputLayouts == null)
            {
                InputLayouts = new Dictionary<VertexLayout, InputLayout>();
            }
            if (InputLayouts.TryGetValue(vl, out InputLayout inputLayout))
            {
                return inputLayout;
            }
            var velems = vl.Elements;
            var ielems = new InputElement[velems.Length]; //TODO: use only shader's required semantics?
            for (int i = 0; i < velems.Length; i++)
            {
                ielems[i] = velems[i].GetInputElement();
            }
            try
            {
                var l = new InputLayout(d, Bytecode, ielems);
                InputLayouts[vl] = l;
                return l;
            }
            catch 
            { }



            if (RequiredVertexLayout != null)
            {
                //try to add required elements to satisfy the vertex shader.. 
                var reqelems = RequiredVertexLayout.Elements;
                var elemlist = new List<InputElement>();
                elemlist.AddRange(ielems);
                for (int i = 0; i < reqelems.Length; i++)
                {
                    var reqelem = reqelems[i];
                    var found = false;
                    for (int j = 0; j < velems.Length; j++)
                    {
                        var velem = velems[j];
                        if ((velem.SemanticName == reqelem.SemanticName) && (velem.SemanticIndex == reqelem.SemanticIndex))
                        {
                            found = true;
                            break;
                        }
                    }
                    if (found == false)
                    {
                        int offset = reqelem.Offset;
                        int slot = reqelem.Slot;
                        for (int j = 0; j < velems.Length; j++)
                        {
                            var velem = velems[j];
                            if (velem.SemanticName == reqelem.SemanticName)
                            {
                                offset = velem.Offset;//try duplicate an existing semantic if there is one
                                slot = velem.Slot;
                                break;
                            }
                        }
                        var ie = reqelem.GetInputElement();
                        ie.AlignedByteOffset = offset;
                        ie.Slot = slot;
                        elemlist.Add(ie);
                    }
                }
                if (elemlist.Count > ielems.Length)
                {
                    try
                    {
                        var l = new InputLayout(d, Bytecode, elemlist.ToArray());
                        InputLayouts[vl] = l;
                        return l;
                    }
                    catch
                    { }
                }
            }

            InputLayouts[vl] = null;//don't keep trying
            return null;
        }

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new VertexShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
            if (InputLayouts != null)
            {
                foreach (var kvp in InputLayouts)
                {
                    kvp.Value?.Dispose();
                }
                InputLayouts.Clear();
                InputLayouts = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.VertexShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.VertexShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.VertexShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.VertexShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.VertexShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        { }
    }
    public class ShaderCodeHS : ShaderCode
    {
        public HullShader Shader;

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new HullShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.HullShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.HullShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.HullShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.HullShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.HullShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        { }
    }
    public class ShaderCodeDS : ShaderCode
    {
        public DomainShader Shader;

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new DomainShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.DomainShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.DomainShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.DomainShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.DomainShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.DomainShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        { }
    }
    public class ShaderCodeGS : ShaderCode
    {
        public GeometryShader Shader;

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new GeometryShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.GeometryShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.GeometryShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.GeometryShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.GeometryShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.GeometryShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        { }
    }
    public class ShaderCodePS : ShaderCode
    {
        public PixelShader Shader;

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new PixelShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.PixelShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.PixelShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.PixelShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.PixelShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.PixelShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        { }
    }
    public class ShaderCodeCS : ShaderCode
    {
        public ComputeShader Shader;

        public override void EnsureShader(Device d)
        {
            if (Shader == null)
            {
                Shader = new ComputeShader(d, Bytecode);
            }
        }
        public override void Dispose()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
            }
        }
        public override void Begin(DeviceContext c)
        {
            c.ComputeShader.Set(Shader);
            Bind(c);
        }
        public override void End(DeviceContext c)
        {
            Unbind(c);
            c.ComputeShader.Set(null);
        }
        public override void Bind(DeviceContext c, Buffer b, int slot)
        {
            c.ComputeShader.SetConstantBuffer(slot, b);
        }
        public override void Bind(DeviceContext c, SamplerState s, int slot)
        {
            c.ComputeShader.SetSampler(slot, s);
        }
        public override void Bind(DeviceContext c, ShaderResourceView v, int slot)
        {
            c.ComputeShader.SetShaderResource(slot, v);
        }
        public override void Bind(DeviceContext c, UnorderedAccessView v, int slot)
        {
            c.ComputeShader.SetUnorderedAccessView(slot, v);
        }
    }



    public class ShaderConfig
    {
        public Shader Shader;
        public ShaderBucket ShaderBucket;
        //public DataBag2 ShaderInputs;//TODO: support shader inputs overrides
        //public int ShaderTechnique;//TODO: support technique overrides
        //public Texture[] Textures;//TODO: support texture overrides
        public Vector4 ColourValue;//optional, used by OutlineShader
        public Light Light;//optional, used by OutlineShader
        public Bone Bone;//optional, used by OutlineShader
        //TODO: make all this generic
    }




    public static class CoreShaders
    {
        private static Dictionary<Type, Shader> ShaderCache = new Dictionary<Type, Shader>();
        private static object CacheSyncRoot = new object();

        private static Setting ShadersFolderSetting = Settings.Register("Core.ShadersFolder", SettingType.String, "", true);

        public static T Get<T>() where T : Shader, new()
        {
            lock (CacheSyncRoot)
            {
                var t = typeof(T);
                if (ShaderCache.TryGetValue(t, out var shader))
                {
                    return (T)shader;
                }
                shader = new T();
                ShaderCache.Add(t, shader);
                return (T)shader;
            }
        }

        public static T GetCode<T>(string name) where T : ShaderCode, new()
        {
            var folder = ShadersFolderSetting.GetString();
            byte[] code = null;
            if (string.IsNullOrEmpty(folder) == false)
            {
                folder = folder.Replace("/", "\\");
                if (!folder.EndsWith("\\")) folder += "\\";
                var path = folder + name + ".cso";
                if (System.IO.File.Exists(path))
                {
                    code = System.IO.File.ReadAllBytes(path);
                }
            }
            if (code == null)
            {
                code = (byte[])CoreShadersResource.ResourceManager.GetObject(name, null);
            }
            if (code != null)
            {
                var r = new T();
                r.Name = name;
                r.Bytecode = code;
                return r;
            }

            Console.Write("CoreShaders", "Couldn't find " + name);

            return null;
        }


    }


}
