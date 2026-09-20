using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using System.Runtime.InteropServices;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using System.Diagnostics;
using CodeX.Core.Numerics;
using System.Linq;

namespace CodeX.Games.RDR2.Files
{
    public enum FxdbMagic : uint
    {
        SGDB = 0x42444753,      // companion
        SGD1 = 0x31444753,      // rdr3
        // SGD2 = 0x32444753,   // gta5 gen9
    }

    [TC(typeof(EXP))] public class FxdbFile : FilePack
    {
        public const uint MetaVersion = 0;

        public FxdbMagic Magic { get; set; } = FxdbMagic.SGD1;
        public FxdbShader[] VertexShaders { get; set; }
        public FxdbShader[] PixelShaders { get; set; }
        public FxdbShader[] GeometryShaders { get; set; }
        public FxdbShader[] DomainShaders { get; set; }
        public FxdbShader[] HullShaders { get; set; }
        public FxdbShader[] ComputeShaders { get; set; }
        public FxdbEffect[] Effects { get; set; }

        public FxdbFile(Rpf8FileEntry file) : base(file)
        {
        }

        public FxdbFile() : base(null)
        {
        }

        public override void Load(byte[] data)
        {
            Debug.Assert(Marshal.SizeOf<FxdbCompressedDataHeader>() == FxdbCompressedDataHeader.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbRasterizerStateDesc>() == FxdbRasterizerStateDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbDepthStencilStateDesc>() == FxdbDepthStencilStateDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbStencilOpDesc>() == FxdbStencilOpDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbBlendStateDesc>() == FxdbBlendStateDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbSamplerStateDesc>() == FxdbSamplerStateDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbTechniqueDesc>() == FxdbTechniqueDesc.SizeOf);
            Debug.Assert(Marshal.SizeOf<FxdbRenderShaderSetDesc>() == FxdbRenderShaderSetDesc.SizeOf);

            var e = FileInfo as Rpf8BinaryFileEntry;
            if (e == null) return;//PSO has to be a binary file entry, not a resource

            using var ms = new MemoryStream(data);
            using var r = new DataReader(ms);

            Magic = (FxdbMagic)r.ReadUInt32();
            if (Magic != FxdbMagic.SGDB && Magic != FxdbMagic.SGD1)
                throw new Exception($"Unknown file magic 0x{(uint)Magic:X08}.");

            // TODO: shader names are not unique :(
            // XML export/import assumes they are
            VertexShaders = ReadShadersList(r);
            PixelShaders = ReadShadersList(r);
            GeometryShaders = ReadShadersList(r);
            DomainShaders = ReadShadersList(r);
            HullShaders = ReadShadersList(r);
            ComputeShaders = ReadShadersList(r);
            Effects = ReadEffectsList(r);
        }

        private FxdbShader[] ReadShadersList(DataReader r)
        {
            var count = r.ReadUInt32();
            var shaders = new FxdbShader[count];

            for (int i = 0; i < count; i++)
            {
                shaders[i] = new();
                shaders[i].Read(r, Magic);
            }

            return shaders;
        }

        private FxdbEffect[] ReadEffectsList(DataReader r)
        {
            var count = r.ReadUInt32();
            var effects = new FxdbEffect[count];

            for (int i = 0; i < count; i++)
            {
                effects[i] = new();
                effects[i].Read(r);
            }

            return effects;
        }

        public override byte[] Save()
        {
            throw new NotImplementedException(nameof(Save));
        }

        public override void Read(MetaNodeReader reader)
        {
            throw new NotImplementedException("XML import not supported yet");

            //var ctx = reader.CustomContext;
            //reader.CustomContext = new FxdbMetaContext(this, null);
            //VertexShaders = reader.ReadNodeArray<FxdbShader>("VertexShaders");
            //PixelShaders = reader.ReadNodeArray<FxdbShader>("PixelShaders");
            //GeometryShaders = reader.ReadNodeArray<FxdbShader>("GeometryShaders");
            //DomainShaders = reader.ReadNodeArray<FxdbShader>("DomainShaders");
            //HullShaders = reader.ReadNodeArray<FxdbShader>("HullShaders");
            //ComputeShaders = reader.ReadNodeArray<FxdbShader>("ComputeShaders");
            //Effects = reader.ReadNodeArray<FxdbEffect>("Effects");
            //reader.CustomContext = ctx;
        }

        public override void Write(MetaNodeWriter writer)
        {
            var ctx = writer.CustomContext;
            writer.CustomContext = new FxdbMetaContext(this, null);
            writer.WriteUInt32("@version", MetaVersion);
            writer.WriteNodeArray("VertexShaders", VertexShaders);
            writer.WriteNodeArray("PixelShaders", PixelShaders);
            writer.WriteNodeArray("GeometryShaders", GeometryShaders);
            writer.WriteNodeArray("DomainShaders", DomainShaders);
            writer.WriteNodeArray("HullShaders", HullShaders);
            writer.WriteNodeArray("ComputeShaders", ComputeShaders);
            writer.WriteNodeArray("Effects", Effects);
            writer.CustomContext = ctx;
        }
    }

    [TC(typeof(EXP))] public class FxdbShader : MetaNode
    {
        public string Name { get; set; }
        public byte FeatureLevel { get; set; }
        public byte[] Bytecode { get; set; }
        public ulong Signature { get; set; } // atDataHash64 of Bytecode + Usage
        public FxdbShaderUsage Usage { get; set; }
        public FxdbShaderData Data { get; set; }

        public void Read(DataReader r, FxdbMagic magic)
        {
            Name = r.ReadString1bLen();
            FeatureLevel = magic == FxdbMagic.SGD1 ? r.ReadByte() : (byte)0;
            var bytecodeLen = r.ReadUInt32();
            Bytecode = r.ReadBytes((int)bytecodeLen);
            Signature = magic == FxdbMagic.SGD1 ? r.ReadUInt64() : 0;
            Usage = new(r);
            Data = new(r);

            if (MemoryMarshal.TryRead<FxdbCompressedDataHeader>(Bytecode, out var header) && header.Magic == FxdbCompressedDataHeader.MagicIdent)
            {
                Bytecode = Rpf8Compression.Decompress(Bytecode[12..], header.DecompressedSize);
            }
        }

        public override string ToString() => $"{Name}: {FeatureLevel}, 0x{Signature:X16}";

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            FeatureLevel = reader.ReadByte("FeatureLevel");
            Usage = reader.ReadNode<FxdbShaderUsage>("Usage");
            Data = reader.ReadNode<FxdbShaderData>("Data");
            // TODO: shader names are not unique
            //Bytecode = reader.ReadExternal(GetBytecodeExternalFilename());
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteByte("FeatureLevel", FeatureLevel);
            writer.WriteNode("Usage", Usage);
            writer.WriteNode("Data", Data);
            //writer.WriteExternal(GetBytecodeExternalFilename(), Bytecode);
        }

        public string GetBytecodeExternalFilename() => Name.Replace(":", "_") + ".cso";
    }

    [StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbCompressedDataHeader
    {
        public const int SizeOf = 12;
        public const ushort MagicIdent = 0xDCE7;

        public ushort Magic;
        public byte Compressor; // OodleFormat
        public byte padding03;
        public int CompressedAndHeaderSize;
        public int DecompressedSize;
    }

    public enum FxdbIndexedSemantic : byte
    {
        // rage::sga::IndexedSemantic
        POSITION = 0x0,
        POSITION1 = 0x1,
        POSITION2 = 0x2,
        POSITION3 = 0x3,
        NORMAL = 0x4,
        NORMAL1 = 0x5,
        NORMAL2 = 0x6,
        NORMAL3 = 0x7,
        TANGENT = 0x8,
        TANGENT1 = 0x9,
        TANGENT2 = 0xA,
        TANGENT3 = 0xB,
        BINORMAL = 0xC,
        BINORMAL1 = 0xD,
        BINORMAL2 = 0xE,
        BINORMAL3 = 0xF,
        BLENDWEIGHT = 0x10,
        BLENDWEIGHT1 = 0x11,
        BLENDWEIGHT2 = 0x12,
        BLENDWEIGHT3 = 0x13,
        BLENDINDICES = 0x14,
        BLENDINDICES1 = 0x15,
        BLENDINDICES2 = 0x16,
        BLENDINDICES3 = 0x17,
        COLOR = 0x18,
        COLOR1 = 0x19,
        COLOR2 = 0x1A,
        COLOR3 = 0x1B,
        TEXCOORD = 0x1C,
        TEXCOORD1 = 0x1D,
        TEXCOORD2 = 0x1E,
        TEXCOORD3 = 0x1F,
        TEXCOORD4 = 0x20,
        TEXCOORD5 = 0x21,
        TEXCOORD6 = 0x22,
        TEXCOORD7 = 0x23,
        TEXCOORD8 = 0x24,
        TEXCOORD9 = 0x25,
        TEXCOORD10 = 0x26,
        TEXCOORD11 = 0x27,
        TEXCOORD12 = 0x28,
        TEXCOORD13 = 0x29,
        TEXCOORD14 = 0x2A,
        TEXCOORD15 = 0x2B,
        TEXCOORD16 = 0x2C,
        TEXCOORD17 = 0x2D,
        TEXCOORD18 = 0x2E,
        TEXCOORD19 = 0x2F,
        TEXCOORD20 = 0x30,
        TEXCOORD21 = 0x31,
        TEXCOORD22 = 0x32,
        TEXCOORD23 = 0x33,
        SV_Position = 0x34,
        SV_InstanceID = 0x35,
        SV_PrimitiveID = 0x36,
        SV_VertexID = 0x37,
        SV_Depth = 0x38,
        SV_ViewportArrayIndex = 0x39,
        SV_SampleIndex = 0x3A,
        SV_RenderTargetArrayIndex = 0x3B,
        SV_TessFactor = 0x3C,
        SV_InsideTessFactor = 0x3D,
        SV_DomainLocation = 0x3E,
        SV_IsFrontFace = 0x3F,
        SV_GSInstanceID = 0x40,
        SV_OutputControlPointID = 0x41,
        SV_Coverage = 0x42,
        SV_DispatchThreadID = 0x43,
        SV_GroupID = 0x44,
        SV_GroupIndex = 0x45,
        SV_GroupThreadID = 0x46,
        SV_DepthGreaterEqual = 0x47,
        SV_DepthLessEqual = 0x48,
        SV_ClipDistance = 0x4C,
        SV_ClipDistance1 = 0x4D,
        SV_ClipDistance2 = 0x4E,
        SV_ClipDistance3 = 0x4F,
        SV_CullDistance = 0x50,
        SV_CullDistance1 = 0x51,
        SV_CullDistance2 = 0x52,
        SV_CullDistance3 = 0x53,
        SV_Target = 0x54,
        SV_Target1 = 0x55,
        SV_Target2 = 0x56,
        SV_Target3 = 0x57,
        SV_Target4 = 0x58,
        SV_Target5 = 0x59,
        SV_Target6 = 0x5A,
        SV_Target7 = 0x5B,
    }

    public enum FxdbBufferFormat : byte
    {
        // rage::sga::BufferFormat
        // equivalent to Rsc8DrawableVertexElementFormat
        NONE = 0,
        R32G32B32A32_TYPELESS = 1,
        R32G32B32A32_FLOAT = 2,
        R32G32B32A32_UINT = 3,
        R32G32B32A32_SINT = 4,
        R32G32B32_TYPELESS = 5,
        R32G32B32_FLOAT = 6,
        R32G32B32_UINT = 7,
        R32G32B32_SINT = 8,
        R16G16B16A16_TYPELESS = 9,
        R16G16B16A16_FLOAT = 10,
        R16G16B16A16_UNORM = 11,
        R16G16B16A16_UINT = 12,
        R16G16B16A16_SNORM = 13,
        R16G16B16A16_SINT = 14,
        R32G32_TYPELESS = 15,
        R32G32_FLOAT = 16,
        R32G32_UINT = 17,
        R32G32_SINT = 18,
        D32_FLOAT_S8X24_UINT = 20,
        B10G10R10A2_UNORM = 21,
        R10G10B10A2_SNORM = 22,
        R10G10B10A2_TYPELESS = 23,
        R10G10B10A2_UNORM = 24,
        R10G10B10A2_UINT = 25,
        R11G11B10_FLOAT = 26,
        R8G8B8A8_TYPELESS = 27,
        R8G8B8A8_UNORM = 28,
        R8G8B8A8_UNORM_SRGB = 29,
        R8G8B8A8_UINT = 30,
        R8G8B8A8_SNORM = 31,
        R8G8B8A8_SINT = 32,
        R16G16_TYPELESS = 33,
        R16G16_FLOAT = 34,
        R16G16_UNORM = 35,
        R16G16_UINT = 36,
        R16G16_SNORM = 37,
        R16G16_SINT = 38,
        R32_TYPELESS = 39,
        D32_FLOAT = 40,
        R32_FLOAT = 41,
        R32_UINT = 42,
        R32_SINT = 43,
        R8G8_TYPELESS = 48,
        R8G8_UNORM = 49,
        R8G8_UINT = 50,
        R8G8_SNORM = 51,
        R8G8_SINT = 52,
        R16_TYPELESS = 53,
        R16_FLOAT = 54,
        D16_UNORM = 55,
        R16_UNORM = 56,
        R16_UINT = 57,
        R16_SNORM = 58,
        R16_SINT = 59,
        R8_TYPELESS = 60,
        R8_UNORM = 61,
        R8_UINT = 62,
        R8_SNORM = 63,
        R8_SINT = 64,
        A8_UNORM = 65,
        R9G9B9E5_SHAREDEXP = 67,
        BC1_TYPELESS = 70,
        BC1_UNORM = 71,
        BC1_UNORM_SRGB = 72,
        BC2_TYPELESS = 73,
        BC2_UNORM = 74,
        BC2_UNORM_SRGB = 75,
        BC3_TYPELESS = 76,
        BC3_UNORM = 77,
        BC3_UNORM_SRGB = 78,
        BC4_TYPELESS = 79,
        BC4_UNORM = 80,
        BC4_SNORM = 81,
        BC5_TYPELESS = 82,
        BC5_UNORM = 83,
        BC5_SNORM = 84,
        B5G6R5_UNORM = 85,
        B5G5R5A1_UNORM = 86,
        B8G8R8A8_UNORM = 87,
        B8G8R8A8_TYPELESS = 90,
        B8G8R8A8_UNORM_SRGB = 91,
        BC6H_TYPELESS = 94,
        BC6H_UF16 = 95,
        BC6H_SF16 = 96,
        BC7_TYPELESS = 97,
        BC7_UNORM = 98,
        BC7_UNORM_SRGB = 99,
        NV12 = 103,
        B4G4R4A4_UNORM = 115,
        D16_UNORM_S8_UINT = 118,
        R16_UNORM_X8_TYPELESS = 119,
        X16_TYPELESS_G8_UINT = 120,
        ETC1 = 121,
        ETC1_SRGB = 122,
        ETC1A = 123,
        ETC1A_SRGB = 124,
        R4G4_UNORM = 127,
    }

    [TC(typeof(EXP))] public class FxdbShaderUsageMask : MetaNode
    {
        // rage::sga::ShaderUsageMask
        public ulong SemanticsMask { get; set; }
        public ulong SVSemanticsMask { get; set; }
        public FxdbBufferFormat[] SemanticsFormats { get; set; } // [52] - up to TEXCOORD23
        public uint Padding { get; set; }

        public FxdbShaderUsageMask() { }
        public FxdbShaderUsageMask(DataReader r) => Read(r);

        public FxdbIndexedSemantic[] GetSemantics()
        {
            var semantics = new FxdbIndexedSemantic[BitOperations.PopCount(SemanticsMask) + BitOperations.PopCount(SVSemanticsMask)];
            var semanticIdx = 0;
            for (var s = FxdbIndexedSemantic.POSITION; s <= FxdbIndexedSemantic.TEXCOORD23; s++)
            {
                var bit = (int)s;
                if ((SemanticsMask & (1UL << bit)) != 0)
                {
                    semantics[semanticIdx++] = s;
                }
            }
            for (var s = FxdbIndexedSemantic.SV_Position; s <= FxdbIndexedSemantic.SV_Target7; s++)
            {
                var bit = (int)s - (int)FxdbIndexedSemantic.SV_Position;
                if ((SVSemanticsMask & (1UL << bit)) != 0)
                {
                    semantics[semanticIdx++] = s;
                }
            }
            return semantics;
        }

        public void SetSemantics(IEnumerable<FxdbIndexedSemantic> semantics)
        {
            SemanticsMask = 0;
            SVSemanticsMask = 0;

            if (semantics == null)
            {
                return;
            }

            foreach (var s in semantics)
            {
                if (s < FxdbIndexedSemantic.SV_Position)
                {
                    var bit = (int)s;
                    SemanticsMask |= (1UL << bit);
                }
                else
                {
                    var bit = (int)s - (int)FxdbIndexedSemantic.SV_Position;
                    SVSemanticsMask |= (1UL << bit);
                }
            }
        }

        public void Read(DataReader r)
        {
            SemanticsMask = r.ReadUInt64();
            SVSemanticsMask = r.ReadUInt64();
            SemanticsFormats = r.ReadStructs<FxdbBufferFormat>(52);
            Padding = r.ReadUInt32();
        }

        public void Write(DataWriter w)
        {
            w.Write(SemanticsMask);
            w.Write(SVSemanticsMask);
            w.WriteArray(SemanticsFormats ?? new FxdbBufferFormat[52], (w, f) => w.Write((byte)f));
            w.Write(Padding);
        }

        public override string ToString() => $"{SemanticsMask}, {SVSemanticsMask}";

        public void Read(MetaNodeReader reader)
        {
            var semanticsStr = reader.ReadString("Semantics");
            var semantics = semanticsStr.Split(",", StringSplitOptions.TrimEntries).Select(Enum.Parse<FxdbIndexedSemantic>);
            SetSemantics(semantics);
            var typesStr = reader.ReadString("Formats");
            var formats = semanticsStr.Split(",", StringSplitOptions.TrimEntries).Select(Enum.Parse<FxdbBufferFormat>).ToArray();
            SemanticsFormats = new FxdbBufferFormat[52];
            var formatIndex = 0;
            foreach (var s in semantics)
            {
                if (s >= FxdbIndexedSemantic.SV_Position)
                {
                    // system-value semantics expected to appear after normal semantics, exit once we get to them
                    break;
                }

                SemanticsFormats[(int)s] = formats[formatIndex++];
            }
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Semantics", string.Join(", ", GetSemantics()));
            writer.WriteString("Formats", string.Join(", ", SemanticsFormats.Where(t => t != FxdbBufferFormat.NONE)));
        }
    }

    [TC(typeof(EXP))] public class FxdbShaderUsage : MetaNode
    {
        // rage::sga::ShaderUsage
        public FxdbShaderUsageMask Inputs { get; set; }
        public FxdbShaderUsageMask Outputs { get; set; }

        public FxdbShaderUsage() { }
        public FxdbShaderUsage(DataReader r) => Read(r);

        public void Read(DataReader r)
        {
            Inputs = new(r);
            Outputs = new(r);
        }

        public void Write(DataWriter w)
        {
            Inputs.Write(w);
            Outputs.Write(w);
        }

        public void Read(MetaNodeReader reader)
        {
            Inputs = reader.ReadNode<FxdbShaderUsageMask>("Inputs");
            Outputs = reader.ReadNode<FxdbShaderUsageMask>("Outputs");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNode("Inputs", Inputs);
            writer.WriteNode("Outputs", Outputs);
        }
    }

    [TC(typeof(EXP))] public class FxdbShaderData : MetaNode
    {
        // rage::sga::ShaderData
        public ushort ResourceCount { get; set; }
        public ushort ElementCount { get; set; }
        public ushort AnnotationCount { get; set; }
        public ushort DataLength { get; set; }
        public FxdbShaderResourceData[] Resources { get; set; }
        public FxdbShaderElementData[] Elements { get; set; }
        public FxdbShaderAnnotation[] Annotations { get; set; }
        public byte[] NameHeap { get; set; }
        public byte[] DefaultValuesBuffer { get; set; }


        public FxdbShaderData() { }
        public FxdbShaderData(DataReader r) => Read(r);

        public void Read(DataReader r)
        {
            var dataLen = r.ReadUInt32();
            var dataStartPos = r.Position;

            ResourceCount = r.ReadUInt16();
            ElementCount = r.ReadUInt16();
            AnnotationCount = r.ReadUInt16();
            DataLength = r.ReadUInt16(); // same as the dataLen var
            Resources = r.ReadArray<FxdbShaderResourceData>(ResourceCount, r => new(r));
            Elements = r.ReadArray<FxdbShaderElementData>(ElementCount, r => new(r));
            Annotations = r.ReadArray<FxdbShaderAnnotation>(AnnotationCount, r => new(r));

            var defaultValuesBufferSize = 0;
            if (Elements != null)
            {
                for (int i = 0; i < Elements.Length; i++)
                {
                    var elem = Elements[i];
                    if (elem.DefaultValueOffset != 0) { defaultValuesBufferSize += elem.CalcElementByteSize(); }
                }
            }

            var nameHeapSize = (DataLength - (r.Position - dataStartPos)) - defaultValuesBufferSize;
            NameHeap = r.ReadBytes((int)nameHeapSize);
            DefaultValuesBuffer = r.ReadBytes(defaultValuesBufferSize);

            // resolve relative offsets (names, annotations, resource elements, default values)
            if (Resources != null)
            {
                for (int i = 0; i < Resources.Length; i++)
                {
                    var res = Resources[i];

                    int nameOffset = res.NameOffset;
                    nameOffset -= FxdbShaderResourceData.SizeOf * (ResourceCount - i);
                    nameOffset -= FxdbShaderElementData.SizeOf * ElementCount;
                    nameOffset -= FxdbShaderAnnotation.SizeOf * AnnotationCount;

                    res.Name = GetStringFromNameHeap(nameOffset);
                    JenkIndex.Ensure(res.Name.ToLowerInvariant(), "RDR2");

                    if (res.SemanticNameOffset != 0)
                    {
                        int semanticNameOffset = res.SemanticNameOffset;
                        semanticNameOffset -= FxdbShaderResourceData.SizeOf * (ResourceCount - i);
                        semanticNameOffset -= FxdbShaderElementData.SizeOf * ElementCount;
                        semanticNameOffset -= FxdbShaderAnnotation.SizeOf * AnnotationCount;

                        res.SemanticName = GetStringFromNameHeap(semanticNameOffset);
                        JenkIndex.Ensure(res.SemanticName.ToLowerInvariant(), "RDR2");
                    }

                    if (res.ElementCount != 0 && Elements != null)
                    {
                        res.Elements = new FxdbShaderElementData[res.ElementCount];

                        int elementsStartIndex = res.ElementsOffset;
                        elementsStartIndex -= FxdbShaderResourceData.SizeOf * (ResourceCount - i);
                        elementsStartIndex /= FxdbShaderElementData.SizeOf;

                        for (int k = 0; k < res.Elements.Length; k++)
                        {
                            res.Elements[k] = Elements[elementsStartIndex + k];
                        }
                    }

                    if (res.AnnotationCount != 0 && Annotations != null)
                    {
                        res.Annotations = new FxdbShaderAnnotation[res.AnnotationCount];

                        int annotationsStartIndex = res.AnnotationsOffset;
                        annotationsStartIndex -= FxdbShaderResourceData.SizeOf * (ResourceCount - i);
                        annotationsStartIndex -= FxdbShaderElementData.SizeOf * ElementCount;
                        annotationsStartIndex /= FxdbShaderAnnotation.SizeOf;

                        for (int k = 0; k < res.Annotations.Length; k++)
                        {
                            res.Annotations[k] = Annotations[annotationsStartIndex + k];
                        }
                    }
                }
            }
            if (Elements != null)
            {
                for (int i = 0; i < Elements.Length; i++)
                {
                    var elem = Elements[i];

                    int nameOffset = elem.NameOffset;
                    nameOffset -= FxdbShaderElementData.SizeOf * (ElementCount - i);
                    nameOffset -= FxdbShaderAnnotation.SizeOf * AnnotationCount;

                    elem.Name = GetStringFromNameHeap(nameOffset);
                    JenkIndex.Ensure(elem.Name.ToLowerInvariant(), "RDR2");

                    if (elem.SemanticNameOffset != 0)
                    {
                        int semanticNameOffset = elem.SemanticNameOffset;
                        semanticNameOffset -= FxdbShaderElementData.SizeOf * (ElementCount - i);
                        semanticNameOffset -= FxdbShaderAnnotation.SizeOf * AnnotationCount;

                        elem.SemanticName = GetStringFromNameHeap(semanticNameOffset);
                        JenkIndex.Ensure(elem.SemanticName.ToLowerInvariant(), "RDR2");
                    }

                    int defaultValueOffset = elem.DefaultValueOffset;
                    if (defaultValueOffset != 0)
                    {
                        defaultValueOffset -= FxdbShaderElementData.SizeOf * (ElementCount - i);
                        defaultValueOffset -= FxdbShaderAnnotation.SizeOf * AnnotationCount;
                        defaultValueOffset -= (int)nameHeapSize;

                        int defaultValueEndOffset = defaultValueOffset + elem.CalcElementByteSize();

                        elem.DefaultValue = DefaultValuesBuffer[defaultValueOffset..defaultValueEndOffset];
                    }

                    if (elem.AnnotationCount != 0 && Annotations != null)
                    {
                        elem.Annotations = new FxdbShaderAnnotation[elem.AnnotationCount];

                        int annotationsStartIndex = elem.AnnotationsOffset;
                        annotationsStartIndex -= FxdbShaderElementData.SizeOf * (ElementCount - i);
                        annotationsStartIndex /= FxdbShaderAnnotation.SizeOf;

                        for (int k = 0; k < elem.Annotations.Length; k++)
                        {
                            elem.Annotations[k] = Annotations[annotationsStartIndex + k];
                        }
                    }
                }
            }
            if (Annotations != null)
            {
                for (int i = 0; i < Annotations.Length; i++)
                {
                    var ann = Annotations[i];

                    if (ann.Type == FxdbShaderAnnotationType.String)
                    {
                        int strOffset = (int)ann.Value;
                        strOffset -= FxdbShaderAnnotation.SizeOf * (AnnotationCount - i);

                        ann.ValueAsString = GetStringFromNameHeap(strOffset);
                    }
                }
            }


            //if ((Elements?.Sum(e => e.AnnotationCount) ?? 0) + (Resources?.Sum(e => e.AnnotationCount) ?? 0) != AnnotationCount)
            //{ } // no hit
            
            //if ((Resources?.Sum(e => e.ElementCount) ?? 0) != ElementCount)
            //{ } // no hit

            if (dataLen != DataLength)
            { }
            if ((r.Position - dataStartPos) != DataLength)
            { }
        }

        public override string ToString() => $"{ResourceCount}, {ElementCount}, {AnnotationCount}, {DataLength}";

        public string GetStringFromNameHeap(int offset)
        {
            ReadOnlySpan<byte> nameSpan = NameHeap.AsSpan(offset);
            nameSpan = nameSpan[..nameSpan.IndexOf((byte)0)];
            return Encoding.UTF8.GetString(nameSpan);
        }

        public void Read(MetaNodeReader r)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter w)
        {
            w.WriteNodeArray("Resources", Resources);
            // Elements included in Resources
            // Annotations included in both Resources and Elements
        }
    }

    [TC(typeof(EXP))] public class FxdbShaderResourceData : MetaNode
    {
        // rage::sga::ShaderResourceData
        public const int SizeOf = 24;

        public byte ResourceTypeAndResourceClassAndUnkFlag { get; set; }
        public FxdbImageDimension ImageDimension { get; set; }
        public byte BindPoint { get; set; }
        public byte AnnotationCount { get; set; }
        public byte ElementCount { get; set; }
        public byte UnkAndSrtIndex { get; set; }
        public ushort ElementsOffset { get; set; }
        public ushort NameOffset { get; set; }
        public ushort SemanticNameOffset { get; set; }
        public ushort ByteSize { get; set; }
        public ushort AnnotationsOffset { get; set; }
        public JenkHash NameHash { get; set; }
        public JenkHash SemanticNameHash { get; set; }

        public FxdbResourceType ResourceType
        {
            get => (FxdbResourceType)(ResourceTypeAndResourceClassAndUnkFlag & 0xF);
        }

        public FxdbResourceClass ResourceClass
        {
            get => (FxdbResourceClass)((ResourceTypeAndResourceClassAndUnkFlag >> 4) & 0x3);
        }

        public bool UnkFlag
        {
            get => (ResourceTypeAndResourceClassAndUnkFlag & (1 << 6)) != 0;
        }

        public FxdbSrtIndex SrtIndex
        {
            get => (FxdbSrtIndex)(UnkAndSrtIndex >> 6);
        }

        public byte Unk
        {
            get => (byte)(UnkAndSrtIndex & 0x3F);
        }

        public string Name { get; set; }
        public string SemanticName { get; set; }
        public FxdbShaderElementData[] Elements { get; set; }
        public FxdbShaderAnnotation[] Annotations { get; set; }

        public FxdbShaderResourceData() { }
        public FxdbShaderResourceData(DataReader r) => Read(r);

        public void Read(DataReader r)
        {
            ResourceTypeAndResourceClassAndUnkFlag = r.ReadByte();
            ImageDimension = (FxdbImageDimension)r.ReadByte();
            BindPoint = r.ReadByte();
            AnnotationCount = r.ReadByte();
            ElementCount = r.ReadByte();
            UnkAndSrtIndex = r.ReadByte();
            ElementsOffset = r.ReadUInt16();
            NameOffset = r.ReadUInt16();
            SemanticNameOffset = r.ReadUInt16();
            ByteSize = r.ReadUInt16();
            AnnotationsOffset = r.ReadUInt16();
            NameHash = r.ReadUInt32();
            SemanticNameHash = r.ReadUInt32();
        }

        public void Read(MetaNodeReader r)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter w)
        {
            w.WriteString("Name", Name);
            if (SemanticName != null) w.WriteString("SemanticName", SemanticName);
            w.WriteEnum("ResourceType", ResourceType);
            w.WriteEnum("ResourceClass", ResourceClass);
            w.WriteEnum("ImageDimension", ImageDimension);
            w.WriteByte("BindPoint", BindPoint);
            w.WriteEnum("SrtIndex", SrtIndex);
            w.WriteByte("Unk", Unk);
            w.WriteBool("UnkFlag", UnkFlag);
            if (ByteSize != 0) w.WriteUInt16("ByteSize", ByteSize);
            w.WriteNodeArray("Elements", Elements);
            w.WriteNodeArray("Annotations", Annotations);
        }

        public override string ToString() => $"{ResourceClass}, {ResourceType} - {Name ?? NameHash.ToString()}";
    }

    public enum FxdbResourceType : byte
    {
        // rage::sga::ResourceType
        CBuffer = 0,
        Typed = 1,
        Texture = 2,
        Sampler = 3,
        UavRwTyped = 4,
        Structured = 5,
        UavRwStructured = 6,
        ByteAddress = 7,
        UavRwByteAddress = 8,
        UavAppendStructured = 9,
        UavConsumeStructured = 10,
        UavRwStructuredWithCounter = 11,
        UavRwTexture = 12,
        Invalid = 13,
    }

    public enum FxdbResourceClass : byte
    {
        // rage::sga::ResourceClass
        ShaderResource = 0,
        UnorderedAccess = 1,
        Sampler = 2,
        CBuffer = 3,
    }

    public enum FxdbSrtIndex : byte
    {
        // rage::sga::SrtIndex
        Unk0 = 0,
        Unk1 = 1,
    }

    public enum FxdbImageDimension : byte
    {
        // rage::sga::ImageDimension
        Texture1D = 0,
        Texture2D = 1,
        TextureCUBE = 2,
        Texture3D = 3,
        Buffer = 4,
        Invalid = 5,
    }

    [TC(typeof(EXP))] public class FxdbShaderElementData : MetaNode
    {
        // rage::sga::ShaderElementData
        public const int SizeOf = 24;

        public FxdbVariableType Type { get; set; }
        public byte AnnotationCount { get; set; }
        public ushort ArraySize { get; set; } // 0 for non-arrays
        public ushort StartOffset { get; set; }
        public ushort NameOffset { get; set; }
        public ushort SemanticNameOffset { get; set; }
        public ushort DefaultValueOffset { get; set; } // 0 indicates no default value
        public ushort AnnotationsOffset { get; set; }
        public ushort Padding0E { get; set; }
        public JenkHash NameHash { get; set; }
        public JenkHash SemanticNameHash { get; set; }

        public string Name { get; set; }
        public string SemanticName { get; set; }
        public byte[] DefaultValue { get; set; }
        public FxdbShaderAnnotation[] Annotations { get; set; }

        public FxdbShaderElementData() { }
        public FxdbShaderElementData(DataReader r) => Read(r);

        public void Read(DataReader r)
        {
            Type = (FxdbVariableType)r.ReadByte();
            AnnotationCount = r.ReadByte();
            ArraySize = r.ReadUInt16();
            StartOffset = r.ReadUInt16();
            NameOffset = r.ReadUInt16();
            SemanticNameOffset = r.ReadUInt16();
            DefaultValueOffset = r.ReadUInt16();
            AnnotationsOffset = r.ReadUInt16();
            Padding0E = r.ReadUInt16();
            NameHash = r.ReadUInt32();
            SemanticNameHash = r.ReadUInt32();
        }

        public void Read(MetaNodeReader r)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter w)
        {
            w.WriteString("Name", Name);
            if (SemanticName != null) w.WriteString("SemanticName", SemanticName);
            w.WriteEnum("Type", Type);
            if (ArraySize != 0) w.WriteUInt16("ArraySize", ArraySize);
            w.WriteUInt16("StartOffset", StartOffset);
            if (DefaultValue != null)
            {
                switch (Type)
                {
                    case FxdbVariableType.Bool:
                    case FxdbVariableType.Int:
                    case FxdbVariableType.Int2:
                    case FxdbVariableType.Int3:
                    case FxdbVariableType.Int4:
                        var asInts = MemoryMarshal.Cast<byte, int>(DefaultValue);
                        w.WriteInt32Array("DefaultValue", asInts.ToArray());
                        break;
                    case FxdbVariableType.UInt:
                    case FxdbVariableType.UInt2:
                    case FxdbVariableType.UInt3:
                    case FxdbVariableType.UInt4:
                        var asUInts = MemoryMarshal.Cast<byte, uint>(DefaultValue);
                        w.WriteUInt32Array("DefaultValue", asUInts.ToArray());
                        break;
                    case FxdbVariableType.Float:
                    case FxdbVariableType.Float2:
                    case FxdbVariableType.Float3:
                    case FxdbVariableType.Float4:
                    case FxdbVariableType.Matrix34:
                    case FxdbVariableType.Matrix44:
                        var asFloats = MemoryMarshal.Cast<byte, float>(DefaultValue);
                        w.WriteSingleArray("DefaultValue", asFloats.ToArray());
                        break;
                    default:
                        w.WriteByteArray("DefaultValue", DefaultValue);
                        break;
                }
            }
            w.WriteNodeArray("Annotations", Annotations);
        }

        public override string ToString() => $"{Type} - {Name ?? NameHash.ToString()}";

        public int CalcElementByteSize()
        {
            var num = ArraySize == 0 ? 1 : ArraySize;
            return num * VariableTypeByteSize(Type);
        }

        public static int VariableTypeByteSize(FxdbVariableType type) => type switch
        {
            FxdbVariableType.Bool or
            FxdbVariableType.Int or
            FxdbVariableType.UInt or
            FxdbVariableType.Float => 4,
            FxdbVariableType.Int2 or
            FxdbVariableType.UInt2 or
            FxdbVariableType.Float2 => 8,
            FxdbVariableType.Int3 or
            FxdbVariableType.UInt3 or
            FxdbVariableType.Float3 => 12,
            FxdbVariableType.Int4 or
            FxdbVariableType.UInt4 or
            FxdbVariableType.Float4 => 16,
            FxdbVariableType.Matrix34 or
            FxdbVariableType.Matrix44 => 64,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, $"Type '{type}' has no byte size"),
        };
    }

    public enum FxdbVariableType : byte
    {
        // rage::sga::VariableType 
        Bool = 0,
        Int = 1,
        Int2 = 2,
        Int3 = 3,
        Int4 = 4,
        UInt = 5,
        UInt2 = 6,
        UInt3 = 7,
        UInt4 = 8,
        Float = 9,
        Float2 = 10,
        Float3 = 11,
        Float4 = 12,
        Matrix34 = 13,
        Matrix44 = 14,
        Invalid = 15,
    }

    [TC(typeof(EXP))] public class FxdbShaderAnnotation : MetaNode
    {
        // rage::sga::ShaderAnnotation
        public const int SizeOf = 8;

        public uint TypeAndNameHash { get; set; }
        public uint Value { get; set; } // int, float or offset in name heap

        public FxdbShaderAnnotationType Type
        {
            get => (FxdbShaderAnnotationType)(TypeAndNameHash & 3);
        }

        public uint NameHash // masked hash & 0x3FFFFFFF, top 2 bits missing to fit the type :(
        {
            get => TypeAndNameHash >> 2;
        }

        public int ValueAsInt
        {
            get => unchecked((int)Value);
            set => Value = unchecked((uint)value);
        }

        public float ValueAsFloat
        {
            get => BitConverter.UInt32BitsToSingle(Value);
            set => Value = BitConverter.SingleToUInt32Bits(value);
        }

        public string ValueAsString { get; set; }

        public FxdbShaderAnnotation() { }
        public FxdbShaderAnnotation(DataReader r) => Read(r);

        public void Read(DataReader r)
        {
            TypeAndNameHash = r.ReadUInt32();
            Value = r.ReadUInt32();
        }

        public void Read(MetaNodeReader r)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter w)
        {
            w.WriteUInt32("NameHash", NameHash);
            w.WriteEnum("Type", Type);
            switch (Type)
            {
                case FxdbShaderAnnotationType.Int: w.WriteInt32("Value", ValueAsInt); break;
                case FxdbShaderAnnotationType.Float: w.WriteSingle("Value", ValueAsFloat); break;
                case FxdbShaderAnnotationType.String: w.WriteString("Value", ValueAsString); break;
            }
        }

        public override string ToString() => $"{Type}, 0x{NameHash:08X} - {Value:08X} ({ValueAsInt}, {ValueAsFloat}, {ValueAsString})";
    }

    public enum FxdbShaderAnnotationType : byte
    {
        Int = 0,
        Float = 1,
        String = 2,
    }

    [TC(typeof(EXP))] public class FxdbEffect : MetaNode, IDataReadWrite
    {
        // rage::sga::Effect (kinda, the file layout and the memory layout at runtime are way different)
        public string Name { get; set; }
        public uint DataBufferSize { get; set; }
        public uint[] VertexShaderIndices { get; set; }
        public uint[] PixelShaderIndices { get; set; }
        public uint[] GeometryShaderIndices { get; set; }
        public uint[] DomainShaderIndices { get; set; }
        public uint[] HullShaderIndices { get; set; }
        public uint[] ComputeShaderIndices { get; set; }
        public byte[] UnkStruct { get; set; }
        public ulong Unk1 { get; set; }
        public FxdbRasterizerStateDesc[] RasterizerStates { get; set; }
        public FxdbDepthStencilStateDesc[] DepthStencilStates { get; set; }
        public FxdbBlendStateDesc[] BlendStates { get; set; }
        public FxdbSamplerStateDesc[] SamplerStates { get; set; }
        public FxdbTechniqueDesc[] Techniques { get; set; }
        public FxdbRenderShaderSetDesc[] RenderShaderSets { get; set; }
        public JenkHash[][] Unks { get; set; }
        public FxdbSamplerStateRef[] SamplerStateRefs { get; set; }
        public FxdbShaderData ShaderData { get; set; }
        public FxdbShaderData PropertiesShaderData { get; set; } // used to store misc properties in the annotations of the first and only resource, named 'proplst': __rage_drawbucket, __rage_instanced, ...
        public byte[] StringTable { get; set; }

        public string LookupString(int offset)
        {
            ReadOnlySpan<byte> str = StringTable;
            str = str[offset..];
            str = str[..str.IndexOf((byte)0)];
            return Encoding.UTF8.GetString(str);
        }

        public void Read(DataReader r)
        {
            Name = r.ReadString1bLen();
            DataBufferSize = r.ReadUInt32();
            VertexShaderIndices = r.ReadStructArray<uint>();
            PixelShaderIndices = r.ReadStructArray<uint>();
            GeometryShaderIndices = r.ReadStructArray<uint>();
            DomainShaderIndices = r.ReadStructArray<uint>();
            HullShaderIndices = r.ReadStructArray<uint>();
            ComputeShaderIndices = r.ReadStructArray<uint>();
            UnkStruct = r.ReadBytes(72);
            Unk1 = r.ReadUInt64();
            RasterizerStates = r.ReadStructArray<FxdbRasterizerStateDesc>();
            DepthStencilStates = r.ReadStructArray<FxdbDepthStencilStateDesc>();
            BlendStates = r.ReadStructArray<FxdbBlendStateDesc>();
            SamplerStates = r.ReadStructArray<FxdbSamplerStateDesc>();
            Techniques = r.ReadStructArray<FxdbTechniqueDesc>();
            RenderShaderSets = r.ReadStructArray<FxdbRenderShaderSetDesc>();
            var unks = r.ReadStructArray<uint>();
            if (unks != null)
            {
                var unksParsed = new List<JenkHash[]>();
                for (int i = 0; i < unks.Length; i++)
                {
                    var count = unks[i];
                    var arr = new JenkHash[count];
                    for (int j = 0; j < count && i + 1 + j < unks.Length; j++)
                    {
                        arr[j] = unks[i + 1 + j];
                    }
                    i += (int)count;
                    unksParsed.Add(arr);
                }
                Unks = unksParsed.ToArray();
            }
            SamplerStateRefs = r.ReadStructArray<FxdbSamplerStateRef>();
            ShaderData = new(r);
            PropertiesShaderData = new(r);

            // unkData, unused, though seems to be an array of rage::sga::DescriptorTable
            var unkDataCount = r.ReadUInt32();
            if (unkDataCount != 0)
            { } // no hit, always 0
            for (int i = 0; i < unkDataCount; i++)
            {
                var unkDataLen = r.ReadUInt32();
                r.ReadBytes((int)unkDataLen);
            }

            var stringTableLen = r.ReadUInt32();
            StringTable = r.ReadBytes((int)stringTableLen);
        }

        public void Write(DataWriter w)
        {
            throw new NotImplementedException();
        }

        public override string ToString() => $"{Name}: ";

        public void Read(MetaNodeReader r)
        {
            var ctx = (FxdbMetaContext)r.CustomContext;
            r.CustomContext = ctx with { Effect = this };
            Name = r.ReadString("Name");
            RasterizerStates = r.ReadNodeArray<FxdbRasterizerStateDesc>("RasterizerStates");
            DepthStencilStates = r.ReadNodeArray<FxdbDepthStencilStateDesc>("DepthStencilStates");
            BlendStates = r.ReadNodeArray<FxdbBlendStateDesc>("BlendStates");
            SamplerStates = r.ReadNodeArray<FxdbSamplerStateDesc>("SamplerStates");
            RenderShaderSets = r.ReadNodeArray<FxdbRenderShaderSetDesc>("RenderShaderSets");
            Techniques = r.ReadNodeArray<FxdbTechniqueDesc>("Techniques");
            ShaderData = r.ReadNode<FxdbShaderData>("ShaderData");
            PropertiesShaderData = r.ReadNode<FxdbShaderData>("PropertiesShaderData");
            r.CustomContext = ctx;
        }

        public void Write(MetaNodeWriter w)
        {
            var ctx = (FxdbMetaContext)w.CustomContext;
            w.CustomContext = ctx with { Effect = this };
            w.WriteString("Name", Name);
            w.WriteNodeArray("RasterizerStates", RasterizerStates);
            w.WriteNodeArray("DepthStencilStates", DepthStencilStates);
            w.WriteNodeArray("BlendStates", BlendStates);
            w.WriteNodeArray("SamplerStates", SamplerStates);
            w.WriteNodeArray("RenderShaderSets", RenderShaderSets);
            w.WriteNodeArray("Techniques", Techniques);
            w.WriteNode("ShaderData", ShaderData);
            w.WriteNode("PropertiesShaderData", PropertiesShaderData);

            w.WriteByteArray("UnkStruct", UnkStruct);
            w.WriteString("Unk1", $"0x{Unk1:X16}");
            if (Unks != null)
            {
                w.WriteInt32("RenderShaderSetsCount", RenderShaderSets.Length);
                w.WriteInt32("TechniquesCount", Techniques.Length);
                w.WriteInt32("UnksParsedCount", Unks.Length);
                w.WriteStringArray("UnksParsed", Unks.Select(arr => string.Join(" ", arr.Select(h => h.ToString()))).ToArray());
            }
            w.CustomContext = ctx;
        }
    }

    public enum FxdbFillMode : byte
    {
        // same as D3D12_FILL_MODE
        Wireframe = 2,
        Solid = 3,
    }

    public enum FxdbCullMode : byte
    {
        // same as D3D12_CULL_MODE
        None = 1,
        Front = 2,
        Back = 3,
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbRasterizerStateDesc : MetaNode
    {
        // rage::sga::RasterizerStateDesc
        // similar to D3D12_RASTERIZER_DESC
        public const int SizeOf = 16;

        public FxdbFillMode FillMode;
        public FxdbCullMode CullMode;
        [MarshalAs(UnmanagedType.I1)] public bool FrontCounterClockwise;
        public sbyte DepthBias;
        public float DepthBiasClamp;
        public float SlopeScaledDepthBias;
        [MarshalAs(UnmanagedType.I1)] public bool DepthClipEnable;
        public byte Unknown0D; // seems unused by both D3D12 and Vulkan renderers
        [MarshalAs(UnmanagedType.I1)] public bool MultisampleEnable;
        [MarshalAs(UnmanagedType.I1)] public bool AntialiasedLineEnable;

        public void Read(MetaNodeReader reader)
        {
            FillMode = reader.ReadEnum<FxdbFillMode>("FillMode");
            CullMode = reader.ReadEnum<FxdbCullMode>("CullMode");
            FrontCounterClockwise = reader.ReadBool("FrontCounterClockwise");
            DepthBias = reader.ReadSByte("DepthBias");
            DepthBiasClamp = reader.ReadSingle("DepthBiasClamp");
            SlopeScaledDepthBias = reader.ReadSingle("SlopeScaledDepthBias");
            DepthClipEnable = reader.ReadBool("DepthClipEnable");
            Unknown0D = reader.ReadByte("Unknown0D");
            MultisampleEnable = reader.ReadBool("MultisampleEnable");
            AntialiasedLineEnable = reader.ReadBool("AntialiasedLineEnable");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteEnum("FillMode", FillMode);
            writer.WriteEnum("CullMode", CullMode);
            writer.WriteBool("FrontCounterClockwise", FrontCounterClockwise);
            writer.WriteSByte("DepthBias", DepthBias);
            writer.WriteSingle("DepthBiasClamp", DepthBiasClamp);
            writer.WriteSingle("SlopeScaledDepthBias", SlopeScaledDepthBias);
            writer.WriteBool("DepthClipEnable", DepthClipEnable);
            writer.WriteByte("Unknown0D", Unknown0D);
            writer.WriteBool("MultisampleEnable", MultisampleEnable);
            writer.WriteBool("AntialiasedLineEnable", AntialiasedLineEnable);
        }
    }

    public enum FxdbComparisonFunc : byte
    {
        // same as D3D12_COMPARISON_FUNC
        Never = 1,
        Less = 2,
        Equal = 3,
        LessEqual = 4,
        Greater = 5,
        NotEqual = 6,
        GreaterEqual = 7,
        Always = 8,
    }

    public enum FxdbStencilOp : byte
    {
        // same as D3D12_STENCIL_OP
        Keep = 1,
        Zero = 2,
        Replace = 3,
        IncrementAndClamp = 4,
        DecrementAndClamp = 5,
        Invert = 6,
        IncrementAndWrap = 7,
        DecrementAndWrap = 8,
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbDepthStencilStateDesc : MetaNode
    {
        // rage::sga::DepthStencilStateDesc
        // similar to D3D12_DEPTH_STENCIL_DESC1
        public const int SizeOf = 24;

        [MarshalAs(UnmanagedType.I1)] public bool DepthEnable;
        [MarshalAs(UnmanagedType.I1)] public bool DepthWriteEnable;
        public FxdbComparisonFunc DepthFunc;
        [MarshalAs(UnmanagedType.I1)] public bool StencilEnable;
        public byte StencilReadMask;
        public byte StencilWriteMask;
        public FxdbStencilOpDesc FrontFace;
        public FxdbStencilOpDesc BackFace;
        [MarshalAs(UnmanagedType.I1)] public bool HasDifferentBackFace; // Vulkan only. If true, creates VkStencilOpState from BackFace and BackFaceStencilRead/WriteMask; otherwise, copies FrontFace
        [MarshalAs(UnmanagedType.I1)] public bool DepthBoundsTestEnable;
        public byte Unknown10;
        public byte Unknown11;
        public byte BackFaceStencilReadMask; // Vulkan only
        public byte BackFaceStencilWriteMask; // Vulkan only
        public int Unknown14;

        public void Read(MetaNodeReader reader)
        {
            DepthEnable = reader.ReadBool("DepthEnable");
            DepthWriteEnable = reader.ReadBool("DepthWriteEnable");
            DepthFunc = reader.ReadEnum<FxdbComparisonFunc>("DepthFunc");
            StencilEnable = reader.ReadBool("StencilEnable");
            StencilReadMask = reader.ReadByte("StencilReadMask");
            StencilWriteMask = reader.ReadByte("StencilWriteMask");
            FrontFace = reader.ReadNode<FxdbStencilOpDesc>("FrontFace");
            BackFace = reader.ReadNode<FxdbStencilOpDesc>("BackFace");
            HasDifferentBackFace = reader.ReadBool("HasDifferentBackFace");
            DepthBoundsTestEnable = reader.ReadBool("DepthBoundsTestEnable");
            Unknown10 = reader.ReadByte("Unknown10");
            Unknown11 = reader.ReadByte("Unknown11");
            BackFaceStencilReadMask = reader.ReadByte("BackFaceStencilReadMask");
            BackFaceStencilWriteMask = reader.ReadByte("BackFaceStencilWriteMask");
            Unknown14 = reader.ReadInt32("Unknown14");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteBool("DepthEnable", DepthEnable);
            writer.WriteBool("DepthWriteEnable", DepthWriteEnable);
            writer.WriteEnum("DepthFunc", DepthFunc);
            writer.WriteBool("StencilEnable", StencilEnable);
            writer.WriteByte("StencilReadMask", StencilReadMask);
            writer.WriteByte("StencilWriteMask", StencilWriteMask);
            writer.WriteNode("FrontFace", FrontFace);
            writer.WriteNode("BackFace", BackFace);
            writer.WriteBool("HasDifferentBackFace", HasDifferentBackFace);
            writer.WriteBool("DepthBoundsTestEnable", DepthBoundsTestEnable);
            writer.WriteByte("Unknown10", Unknown10);
            writer.WriteByte("Unknown11", Unknown11);
            writer.WriteByte("BackFaceStencilReadMask", BackFaceStencilReadMask);
            writer.WriteByte("BackFaceStencilWriteMask", BackFaceStencilWriteMask);
            writer.WriteInt32("Unknown14", Unknown14);
        }
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbStencilOpDesc : MetaNode
    {
        // similar to D3D12_DEPTH_STENCILOP_DESC
        public const int SizeOf = 4;

        public FxdbStencilOp StencilFailOp;
        public FxdbStencilOp StencilDepthFailOp;
        public FxdbStencilOp StencilPassOp;
        public FxdbComparisonFunc StencilFunc;

        public void Read(MetaNodeReader reader)
        {
            StencilFailOp = reader.ReadEnum<FxdbStencilOp>("StencilFailOp");
            StencilDepthFailOp = reader.ReadEnum<FxdbStencilOp>("StencilDepthFailOp");
            StencilPassOp = reader.ReadEnum<FxdbStencilOp>("StencilPassOp");
            StencilFunc = reader.ReadEnum<FxdbComparisonFunc>("StencilFunc");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteEnum("StencilFailOp", StencilFailOp);
            writer.WriteEnum("StencilDepthFailOp", StencilDepthFailOp);
            writer.WriteEnum("StencilPassOp", StencilPassOp);
            writer.WriteEnum("StencilFunc", StencilFunc);
        }
    }

    public enum FxdbBlendOp : byte
    {
        // same as D3D12_BLEND_OP
        Add = 1,
        Subtract = 2,
        ReverseSubtract = 3,
        Min = 4,
        Max = 5,
    }

    public enum FxdbBlendFactor : byte
    {
        // same as D3D12_BLEND
        Zero = 1,
        One = 2,
        SrcColor = 3,
        InvSrcColor = 4,
        SrcAlpha = 5,
        InvSrcAlpha = 6,
        DestAlpha = 7,
        InvDestAlpha = 8,
        DestColor = 9,
        InvDestColor = 10,
        SrcAlphaSat = 11,
        BlendFactor = 14,
        InvBlendFactor = 15,
        Src1Color = 16,
        InvSrc1Color = 17,
        Src1Alpha = 18,
        InvSrc1Alpha = 19,
        AlphaFactor = 20,
        InvAlphaFactor = 21,
    }

    [Flags]
    public enum FxdbColorWriteEnable : byte
    {
        // same as D3D12_COLOR_WRITE_ENABLE
        Red = 1 << 0,
        Green = 1 << 1,
        Blue = 1 << 2,
        Alpha = 1 << 3,
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbBlendStateDesc : MetaNode
    {
        // rage::sga::BlendStateDesc
        // similar to D3D12_BLEND_DESC
        public const int SizeOf = 68;

        [MarshalAs(UnmanagedType.I1)] public bool AlphaToCoverageEnable;
        [MarshalAs(UnmanagedType.I1)] public bool IndependentBlendEnable;
        public byte Unknown02; // probably padding, seem unused
        public byte Unknown03;
        public FxdbBlendRenderTargetDesc RenderTarget0; // TODO: with C# 12/.NET 8 inline arrays could be used here
        public FxdbBlendRenderTargetDesc RenderTarget1;
        public FxdbBlendRenderTargetDesc RenderTarget2;
        public FxdbBlendRenderTargetDesc RenderTarget3;
        public FxdbBlendRenderTargetDesc RenderTarget4;
        public FxdbBlendRenderTargetDesc RenderTarget5;
        public FxdbBlendRenderTargetDesc RenderTarget6;
        public FxdbBlendRenderTargetDesc RenderTarget7;

        public void Read(MetaNodeReader reader)
        {
            AlphaToCoverageEnable = reader.ReadBool("AlphaToCoverageEnable");
            IndependentBlendEnable = reader.ReadBool("IndependentBlendEnable");
            Unknown02 = reader.ReadByte("Unknown02");
            Unknown03 = reader.ReadByte("Unknown03");
            var renderTargets = reader.ReadNodeArray<FxdbBlendRenderTargetDesc>("RenderTargets") ?? Array.Empty<FxdbBlendRenderTargetDesc>();
            RenderTarget0 = renderTargets.Length > 0 ? renderTargets[0] : default;
            RenderTarget1 = renderTargets.Length > 1 ? renderTargets[1] : default;
            RenderTarget2 = renderTargets.Length > 2 ? renderTargets[2] : default;
            RenderTarget3 = renderTargets.Length > 3 ? renderTargets[3] : default;
            RenderTarget4 = renderTargets.Length > 4 ? renderTargets[4] : default;
            RenderTarget5 = renderTargets.Length > 5 ? renderTargets[5] : default;
            RenderTarget6 = renderTargets.Length > 6 ? renderTargets[6] : default;
            RenderTarget7 = renderTargets.Length > 7 ? renderTargets[7] : default;
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteBool("AlphaToCoverageEnable", AlphaToCoverageEnable);
            writer.WriteBool("IndependentBlendEnable", IndependentBlendEnable);
            writer.WriteByte("Unknown02", Unknown02);
            writer.WriteByte("Unknown03", Unknown03);
            writer.WriteNodeArray("RenderTargets", new[]
            {
                RenderTarget0,
                RenderTarget1,
                RenderTarget2,
                RenderTarget3,
                RenderTarget4,
                RenderTarget5,
                RenderTarget6,
                RenderTarget7,
            });
        }
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbBlendRenderTargetDesc : MetaNode
    {
        // similar to D3D12_RENDER_TARGET_BLEND_DESC
        public const int SizeOf = 8;

        [MarshalAs(UnmanagedType.I1)] public bool BlendEnable;
        public FxdbBlendFactor SrcBlend;
        public FxdbBlendFactor DestBlend;
        public FxdbBlendOp BlendOp;
        public FxdbBlendFactor SrcBlendAlpha;
        public FxdbBlendFactor DestBlendAlpha;
        public FxdbBlendOp BlendOpAlpha;
        public FxdbColorWriteEnable RenderTargetWriteMask;

        public void Read(MetaNodeReader reader)
        {
            BlendEnable = reader.ReadBool("BlendEnable");
            SrcBlend = reader.ReadEnum<FxdbBlendFactor>("SrcBlend");
            DestBlend = reader.ReadEnum<FxdbBlendFactor>("DestBlend");
            BlendOp = reader.ReadEnum<FxdbBlendOp>("BlendOp");
            SrcBlendAlpha = reader.ReadEnum<FxdbBlendFactor>("SrcBlendAlpha");
            DestBlendAlpha = reader.ReadEnum<FxdbBlendFactor>("DestBlendAlpha");
            BlendOpAlpha = reader.ReadEnum<FxdbBlendOp>("BlendOpAlpha");
            RenderTargetWriteMask = reader.ReadEnum<FxdbColorWriteEnable>("RenderTargetWriteMask");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteBool("BlendEnable", BlendEnable);
            writer.WriteEnum("SrcBlend", SrcBlend);
            writer.WriteEnum("DestBlend", DestBlend);
            writer.WriteEnum("BlendOp", BlendOp);
            writer.WriteEnum("SrcBlendAlpha", SrcBlendAlpha);
            writer.WriteEnum("DestBlendAlpha", DestBlendAlpha);
            writer.WriteEnum("BlendOpAlpha", BlendOpAlpha);
            writer.WriteEnum("RenderTargetWriteMask", RenderTargetWriteMask);
        }
    }

    public enum FxdbTextureAddressMode : byte
    {
        // same as D3D12_TEXTURE_ADDRESS_MODE
        Wrap = 1,
        Mirror = 2,
        Clamp = 3,
        Border = 4,
        MirrorOnce = 5,
    }


    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbSamplerStateDesc : MetaNode
    {
        // rage::sga::SamplerStateDesc
        public const int SizeOf = 36;

        public byte Filter; // D3D12_FILTER
        public FxdbTextureAddressMode AddressU;
        public FxdbTextureAddressMode AddressV;
        public FxdbTextureAddressMode AddressW;
        public float MipLodBias;
        public byte MaxAnisotropy;
        public FxdbComparisonFunc ComparisonFunc;
        public byte Unknown0A; // probably padding
        public byte Unknown0B;
        public ColourF BorderColour;
        public float MinLod;
        public float MaxLod;

        public void Read(MetaNodeReader reader)
        {
            Filter = reader.ReadByte("Filter");
            AddressU = reader.ReadEnum<FxdbTextureAddressMode>("AddressU");
            AddressV = reader.ReadEnum<FxdbTextureAddressMode>("AddressV");
            AddressW = reader.ReadEnum<FxdbTextureAddressMode>("AddressW");
            MipLodBias = reader.ReadSingle("MipLodBias");
            MaxAnisotropy = reader.ReadByte("MaxAnisotropy");
            ComparisonFunc = reader.ReadEnum<FxdbComparisonFunc>("ComparisonFunc");
            Unknown0A = reader.ReadByte("Unknown0A");
            Unknown0B = reader.ReadByte("Unknown0B");
            BorderColour = reader.ReadColourF("BorderColour");
            MinLod = reader.ReadSingle("MinLod");
            MaxLod = reader.ReadSingle("MaxLod");
        }

        public void Write(MetaNodeWriter writer)
        {
            writer.WriteByte("Filter", Filter);
            writer.WriteEnum("AddressU", AddressU);
            writer.WriteEnum("AddressV", AddressV);
            writer.WriteEnum("AddressW", AddressW);
            writer.WriteSingle("MipLodBias", MipLodBias);
            writer.WriteByte("MaxAnisotropy", MaxAnisotropy);
            writer.WriteEnum("ComparisonFunc", ComparisonFunc);
            writer.WriteByte("Unknown0A", Unknown0A);
            writer.WriteByte("Unknown0B", Unknown0B);
            writer.WriteColourF("BorderColour", BorderColour);
            writer.WriteSingle("MinLod", MinLod);
            writer.WriteSingle("MaxLod", MaxLod);
        }
    }


    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbTechniqueDesc : MetaNode
    {
        public const int SizeOf = 4;

        public uint Data;

        public uint NameOffset
        {
            get => Data & 0x7FFF;
            set => Data = (uint)((Data & ~0x7FFF) | (value & 0x7FFF));
        }

        public uint RenderShaderSetStartIndex
        {
            get => (Data >> 15) & 0x1FF;
            set => Data = (uint)((Data & ~(0x1FF << 15)) | ((value & 0x1FF) << 15));
        }

        public uint RenderShaderSetCount
        {
            get => Data >> 24;
            set => Data = (uint)((Data & ~(0xFF << 24)) | ((value & 0xFF) << 24));
        }

        public void Read(MetaNodeReader reader)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter writer)
        {
            var ctx = (FxdbMetaContext)writer.CustomContext;
            var name = ctx.Effect.LookupString((int)NameOffset);
            writer.WriteString("Name", name);
            writer.WriteUInt32("RenderShaderSetStartIndex", RenderShaderSetStartIndex);
            writer.WriteUInt32("RenderShaderSetCount", RenderShaderSetCount);
        }
    }

    [Flags]
    public enum FxdbRenderShaderSetFlags : byte
    {
        HasRasterizerState = 1 << 0,
        HasDepthStencilState = 1 << 1,
        HasBlendState = 1 << 2,
        HasUnknown09 = 1 << 3,
        Unk4 = 1 << 4,
        DepthStencilStateIndexExtraBit = 1 << 5,
        BlendStateIndexExtraBit = 1 << 6,
    }

    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbRenderShaderSetDesc : MetaNode
    {
        public const int SizeOf = 20;

        public byte VertexShaderIndex;
        public byte PixelShaderIndex;
        public byte GeometryShaderIndex;
        public byte DomainShaderIndex;
        public byte HullShaderIndex;
        public byte ComputeShaderIndex;
        public byte RasterizerStateIndex;
        public byte DepthStencilStateIndex;
        public byte BlendStateIndex;
        public byte Unknown09;
        public FxdbRenderShaderSetFlags Flags;
        public byte SamplerStateCount;
        public ushort SamplerStateStartIndex; // index into SamplerStateRefs
        public ushort Unknown0E;
        public byte Unknown10;
        public byte Unknown11;
        public byte Unknown12_0; // always 0xFF, but it is two indices into the unused unkData from FxdbEffect
        public byte Unknown12_1;

        public void Read(MetaNodeReader reader)
        {
            throw new NotImplementedException();

            //Unknown12_0 = 0xFF;
            //Unknown12_1 = 0xFF;
        }

        public void Write(MetaNodeWriter writer)
        {
            var ctx = (FxdbMetaContext)writer.CustomContext;
            var db = ctx.File;
            var effect = ctx.Effect;

            (FxdbShader, uint) getShader(FxdbShader[] shaders, uint[] shaderIndices, byte index)
            {
                if (index >= (shaderIndices?.Length ?? 0))
                    return (null, 0);
                var shaderIndex = shaderIndices[index];
                if (shaderIndex >= (shaders?.Length ?? 0))
                    return (null, 0);
                return (shaders[shaderIndex], shaderIndex);
            }

            var (vertexShader, vertexShaderIdx) = getShader(db.VertexShaders, effect.VertexShaderIndices, VertexShaderIndex);
            var (pixelShader, pixelShaderIdx) = getShader(db.PixelShaders, effect.PixelShaderIndices, PixelShaderIndex);
            var (geometryShader, geometryShaderIdx) = getShader(db.GeometryShaders, effect.GeometryShaderIndices, GeometryShaderIndex);
            var (domainShader, domainShaderIdx) = getShader(db.DomainShaders, effect.DomainShaderIndices, DomainShaderIndex);
            var (hullShader, hullShaderIdx) = getShader(db.HullShaders, effect.HullShaderIndices, HullShaderIndex);
            var (computeShader, computeShaderIdx) = getShader(db.ComputeShaders, effect.ComputeShaderIndices, ComputeShaderIndex);
            
            SamplerStateXML[] samplerStates = null;
            if (SamplerStateCount != 0)
            {
                samplerStates = new SamplerStateXML[SamplerStateCount];
                for (int i = 0; i < SamplerStateCount; i++)
                {
                    var samplerStateRef = effect.SamplerStateRefs[SamplerStateStartIndex + i];
                    samplerStates[i] = new SamplerStateXML
                    {
                        Name = effect.LookupString(samplerStateRef.NameOffset),
                        Index = samplerStateRef.SamplerStateIndex
                    };
                }
            }


            // TODO: shaders can re-use names, this is no good :(
            writer.WriteString("VertexShader", vertexShader?.Name);
            writer.WriteString("PixelShader", pixelShader?.Name);
            writer.WriteString("GeometryShader", geometryShader?.Name);
            writer.WriteString("DomainShader", domainShader?.Name);
            writer.WriteString("HullShader", hullShader?.Name);
            writer.WriteString("ComputeShader", computeShader?.Name);
            writer.WriteByte("RasterizerStateIndex", RasterizerStateIndex);
            writer.WriteByte("DepthStencilStateIndex", DepthStencilStateIndex);
            writer.WriteByte("BlendStateIndex", BlendStateIndex);
            writer.WriteByte("Unknown09", Unknown09);
            writer.WriteEnum("Flags", Flags);
            writer.WriteNodeArray("SamplerStates", samplerStates);
            writer.WriteUInt16("Unknown0E", Unknown0E);
            writer.WriteByte("Unknown10", Unknown10);
            writer.WriteByte("Unknown11", Unknown11);


        }

        internal class SamplerStateXML : MetaNode
        {
            public string Name { get; set; }
            public byte Index { get; set; }
            
            public void Read(MetaNodeReader r)
            {
                throw new NotImplementedException();
            }

            public void Write(MetaNodeWriter w)
            {
                w.WriteString("@name", Name);
                w.WriteByte("@index", Index);
            }
        }
    }


    [TC(typeof(EXP)), StructLayout(LayoutKind.Sequential, Size = SizeOf)]
    public struct FxdbSamplerStateRef : MetaNode
    {
        public const int SizeOf = 2;

        public byte NameOffset;
        public byte SamplerStateIndex;

        public void Read(MetaNodeReader reader)
        {
            throw new NotImplementedException();
        }

        public void Write(MetaNodeWriter writer)
        {
            var ctx = (FxdbMetaContext)writer.CustomContext;
            var name = ctx.Effect.LookupString(NameOffset);
            writer.WriteString("Name", name);
            writer.WriteByte("SamplerStateIndex", SamplerStateIndex);
        }
    }


    /// <summary>
    /// Wrapper around FxdbEffect for exporting a self-contained effect XML file easier to read for research purposes.
    /// </summary>
    [TC(typeof(EXP))] public class FxdbEffectStandalone : MetaNode
    {
        public FxdbFile Db { get; set; }
        public FxdbEffect Effect { get; set; }

        public FxdbEffectStandalone() { }
        public FxdbEffectStandalone(FxdbFile db, FxdbEffect effect)
        {
            Db = db;
            Effect = effect;
        }

        public void Read(MetaNodeReader r)
        {
            throw new NotSupportedException("Cannot import standalone effects.");
        }

        public void Write(MetaNodeWriter w)
        {
            var ctx = (FxdbMetaContext)w.CustomContext;
            w.CustomContext = new FxdbMetaContext(Db, Effect);

            w.WriteString("Name", Effect.Name);
            if (Effect.Techniques != null)
                w.WriteNodeArray("Techniques", Effect.Techniques.Select(t => new Technique(t)).ToArray());
            w.WriteNode("ShaderData", Effect.ShaderData);
            w.WriteNode("PropertiesShaderData", Effect.PropertiesShaderData);

            w.WriteByteArray("UnkStruct", Effect.UnkStruct);
            w.WriteString("Unk1", $"0x{Effect.Unk1:X16}");
            if (Effect.Unks != null)
            {
                w.WriteStringArray("Unks", Effect.Unks.Select(arr => string.Join(" ", arr.Select(h => h.ToString()))).ToArray());
            }

            w.CustomContext = ctx;
        }

        private record Technique(FxdbTechniqueDesc Desc) : MetaNode
        {
            public Technique() : this(default(FxdbTechniqueDesc)) { }

            public void Read(MetaNodeReader r)
            {
                throw new NotImplementedException();
            }

            public void Write(MetaNodeWriter w)
            {
                var ctx = (FxdbMetaContext)w.CustomContext;

                var name = ctx.Effect.LookupString((int)Desc.NameOffset);
                var rss = new RenderShaderSet[Desc.RenderShaderSetCount];
                for (int i = 0; i < Desc.RenderShaderSetCount; i++)
                {
                    rss[i] = new(ctx.Effect.RenderShaderSets[i + Desc.RenderShaderSetStartIndex]);
                }

                w.WriteString("Name", name);
                w.WriteNodeArray("RenderShaderSets", rss);
            }
        }

        private record RenderShaderSet(FxdbRenderShaderSetDesc Desc) : MetaNode
        {
            public RenderShaderSet() : this(default(FxdbRenderShaderSetDesc)) { }

            public void Read(MetaNodeReader reader)
            {
                throw new NotImplementedException();
            }

            public void Write(MetaNodeWriter w)
            {
                var ctx = (FxdbMetaContext)w.CustomContext;
                var db = ctx.File;
                var effect = ctx.Effect;

                (FxdbShader, uint) getShader(FxdbShader[] shaders, uint[] shaderIndices, byte index)
                {
                    if (index >= (shaderIndices?.Length ?? 0))
                        return (null, 0);
                    var shaderIndex = shaderIndices[index];
                    if (shaderIndex >= (shaders?.Length ?? 0))
                        return (null, 0);
                    return (shaders[shaderIndex], shaderIndex);
                }

                var (vertexShader, vertexShaderIdx) = getShader(db.VertexShaders, effect.VertexShaderIndices, Desc.VertexShaderIndex);
                var (pixelShader, pixelShaderIdx) = getShader(db.PixelShaders, effect.PixelShaderIndices, Desc.PixelShaderIndex);
                var (geometryShader, geometryShaderIdx) = getShader(db.GeometryShaders, effect.GeometryShaderIndices, Desc.GeometryShaderIndex);
                var (domainShader, domainShaderIdx) = getShader(db.DomainShaders, effect.DomainShaderIndices, Desc.DomainShaderIndex);
                var (hullShader, hullShaderIdx) = getShader(db.HullShaders, effect.HullShaderIndices, Desc.HullShaderIndex);
                var (computeShader, computeShaderIdx) = getShader(db.ComputeShaders, effect.ComputeShaderIndices, Desc.ComputeShaderIndex);

                SamplerState[] samplerStates = null;
                if (Desc.SamplerStateCount != 0)
                {
                    samplerStates = new SamplerState[Desc.SamplerStateCount];
                    for (int i = 0; i < Desc.SamplerStateCount; i++)
                    {
                        var samplerStateRef = effect.SamplerStateRefs[Desc.SamplerStateStartIndex + i];
                        samplerStates[i] = new SamplerState(effect.LookupString(samplerStateRef.NameOffset), effect.SamplerStates[samplerStateRef.SamplerStateIndex]);
                    }
                }

                w.WriteNode("VertexShader", vertexShader);
                w.WriteNode("PixelShader", pixelShader);
                w.WriteNode("GeometryShader", geometryShader);
                w.WriteNode("DomainShader", domainShader);
                w.WriteNode("HullShader", hullShader);
                w.WriteNode("ComputeShader", computeShader);
                w.WriteEnum("Flags", Desc.Flags);
                if ((Desc.Flags & FxdbRenderShaderSetFlags.HasRasterizerState) != 0)
                    w.WriteNode("RasterizerState", effect.RasterizerStates[Desc.RasterizerStateIndex]);
                if ((Desc.Flags & FxdbRenderShaderSetFlags.HasDepthStencilState) != 0)
                    w.WriteNode("DepthStencilState", effect.DepthStencilStates[Desc.DepthStencilStateIndex]);
                if ((Desc.Flags & FxdbRenderShaderSetFlags.HasBlendState) != 0)
                    w.WriteNode("BlendState", effect.BlendStates[Desc.BlendStateIndex]);
                if ((Desc.Flags & FxdbRenderShaderSetFlags.HasUnknown09) != 0)
                    w.WriteByte("Unknown09", Desc.Unknown09);
                w.WriteNodeArray("SamplerStates", samplerStates);
                w.WriteUInt16("Unknown0E", Desc.Unknown0E);
                w.WriteByte("Unknown10", Desc.Unknown10);
                w.WriteByte("Unknown11", Desc.Unknown11);
            }
        }

        private record SamplerState(string Name, FxdbSamplerStateDesc Desc) : MetaNode
        {
            public SamplerState() : this("", default(FxdbSamplerStateDesc)) { }

            public void Read(MetaNodeReader r)
            {
                throw new NotImplementedException();
            }

            public void Write(MetaNodeWriter w)
            {
                w.WriteString("Name", Name);
                w.WriteByte("Filter", Desc.Filter);
                w.WriteEnum("AddressU", Desc.AddressU);
                w.WriteEnum("AddressV", Desc.AddressV);
                w.WriteEnum("AddressW", Desc.AddressW);
                w.WriteSingle("MipLodBias", Desc.MipLodBias);
                w.WriteByte("MaxAnisotropy", Desc.MaxAnisotropy);
                w.WriteEnum("ComparisonFunc", Desc.ComparisonFunc);
                w.WriteByte("Unknown0A", Desc.Unknown0A);
                w.WriteByte("Unknown0B", Desc.Unknown0B);
                w.WriteColourF("BorderColour", Desc.BorderColour);
                w.WriteSingle("MinLod", Desc.MinLod);
                w.WriteSingle("MaxLod", Desc.MaxLod);
            }
        }
    }


    public record FxdbMetaContext(FxdbFile File, FxdbEffect Effect);
}
