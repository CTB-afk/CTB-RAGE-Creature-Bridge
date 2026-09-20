using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using System;
using System.Collections.Generic;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public class VertexLayout : MetaNode
    {
        public ulong Formats;
        public ulong Semantics;

        public bool NonInterleaved
        {
            get
            {
                return BitUtil.IsBitSet(Semantics, 3);
            }
            set
            {
                Semantics = BitUtil.UpdateBit(Semantics, 3, value);
            }
        }
        public int ElementCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < 16; i++)
                {
                    if (((Formats >> (i * 4)) & 0xF) == 0) break;
                    c++;
                }
                return c;
            }
        }
        public int Stride
        {
            get
            {
                var s = 0;
                for (int i = 0; i < 16; i++)
                {
                    var f = (VertexElementFormat)((Formats >> (i * 4)) & 0xF);
                    if (f == VertexElementFormat.None) break;
                    s += VertexElementFormats.GetSizeInBytes(f);
                }
                return s;
            }
        }
        public VertexElement[] Elements
        {
            get
            {
                int c = ElementCount;
                var a = new VertexElement[c];
                var ls = -1;
                var lsi = 0;
                var o = 0;
                var ni = NonInterleaved;
                for (int i = 0; i < c; i++)
                {
                    var i4 = i * 4;
                    var s = (int)((Semantics >> i4) & 0x7);
                    if (s == ls) lsi++;
                    else lsi = 0;
                    ls = s;
                    var f = (VertexElementFormat)((Formats >> i4) & 0xF);
                    var e = new VertexElement(f, SemanticNames[s], lsi, ni ? 0 : o, ni ? i : 0);
                    a[i] = e;
                    o += VertexElementFormats.GetSizeInBytes(f);
                }
                return a;
            }
        }
        public string FormatsString
        {
            get
            {
                var c = ElementCount;
                var s = new char[c];
                for (int i = 0; i < c; i++)
                {
                    s[i] = FormatCodes[((Formats >> (i * 4)) & 0xF)];
                }
                return new string(s);
            }
            set
            {
                Formats = 0;
                var l = value.Length;
                for (int i = 0; (i < l) && (i < 16); i++)
                {
                    var i4 = i * 4;
                    var f = GetFormatIndex(value[i]);
                    Formats += (((ulong)f) & 0xF) << i4;
                }
            }
        }
        public string SemanticsString
        {
            get
            {
                var c = ElementCount;
                var s = new char[c];
                for (int i = 0; i < c; i++)
                {
                    s[i] = SemanticCodes[((Semantics >> (i * 4)) & 0x7)];
                }
                return new string(s);
            }
            set
            {
                Semantics = 0;
                var l = value.Length;
                for (int i = 0; (i < l) && (i < 16); i++)
                {
                    var i4 = i * 4;
                    var s = GetSemanticIndex(value[i]);
                    Semantics += (((ulong)s) & 0x7) << i4;
                }
            }
        }

        private static char[] FormatCodes = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F' };
        private static char[] SemanticCodes = { 'P', 'W', 'I', 'N', 'C', 'T', 'X', 'Y' };
        private static string[] SemanticNames =
        {
            "POSITION",
            "BLENDWEIGHTS",
            "BLENDINDICES",
            "NORMAL",
            "COLOR",
            "TEXCOORD",
            "TANGENT",
            "BINORMAL",
        };
        public static int GetFormatIndex(char code)
        {
            switch (code)
            {
                case '0': return 0;
                case '1': return 1;
                case '2': return 2;
                case '3': return 3;
                case '4': return 4;
                case '5': return 5;
                case '6': return 6;
                case '7': return 7;
                case '8': return 8;
                case '9': return 9;
                case 'A': return 10;
                case 'B': return 11;
                case 'C': return 12;
                case 'D': return 13;
                case 'E': return 14;
                case 'F': return 15;
                default: return 0;
            }
        }
        public static int GetSemanticIndex(string name)
        {
            switch (name)
            {
                case "POSITION": return 0;
                case "BLENDWEIGHTS": return 1;
                case "BLENDINDICES": return 2;
                case "NORMAL": return 3;
                case "COLOR": return 4;
                case "TEXCOORD": return 5;
                case "TANGENT": return 6;
                case "BINORMAL": return 7;
                default: return 0;
            }
        }
        public static int GetSemanticIndex(char code)
        {
            switch (code)
            {
                case 'P': return 0;
                case 'W': return 1;
                case 'I': return 2;
                case 'N': return 3;
                case 'C': return 4;
                case 'T': return 5;
                case 'X': return 6;
                case 'Y': return 7;
                default: return 0;
            }
        }
        private VertexElementFormat GetDefaultSemanticFormat(char code)
        {
            switch (code)
            {
                case 'P': return VertexElementFormat.Float4;
                case 'W': return VertexElementFormat.Colour;
                case 'I': return VertexElementFormat.Colour;
                case 'N': return VertexElementFormat.Float3;
                case 'C': return VertexElementFormat.Colour;
                case 'T': return VertexElementFormat.Float2;
                case 'X': return VertexElementFormat.Float3;
                case 'Y': return VertexElementFormat.Float3;
                default: return VertexElementFormat.None;
            }
        }


        public VertexLayout() { }
        public VertexLayout(ulong types, ulong semantics)
        {
            Formats = types;
            Semantics = semantics;
        }
        public VertexLayout(VertexElement[] elements)
        {
            Formats = 0;
            Semantics = 0;
            for (int i = 0; (i < elements.Length) && (i < 16); i++)
            {
                var i4 = i * 4;
                var e = elements[i];
                var s = GetSemanticIndex(e.SemanticName);
                var f = e.Format;
                Formats += (((ulong)f) & 0xF) << i4;
                Semantics += (((ulong)s) & 0x7) << i4;
            }
        }
        public VertexLayout(string semantics)
        {
            Formats = 0;
            Semantics = 0;
            var l = semantics.Length;
            for (int i = 0; (i < l) && (i < 16); i++)
            {
                var i4 = i * 4;
                var c = semantics[i];
                var s = GetSemanticIndex(c);
                var f = GetDefaultSemanticFormat(c);
                Formats += (((ulong)f) & 0xF) << i4;
                Semantics += (((ulong)s) & 0x7) << i4;
            }
        }
        public VertexLayout(string semantics, string formats)
        {
            Formats = 0;
            Semantics = 0;
            var l = Math.Min(semantics.Length, formats.Length);
            for (int i = 0; (i < l) && (i < 16); i++)
            {
                var i4 = i * 4;
                var s = GetSemanticIndex(semantics[i]);
                var f = GetFormatIndex(formats[i]);
                Formats += (((ulong)f) & 0xF) << i4;
                Semantics += (((ulong)s) & 0x7) << i4;
            }
        }

        public void Read(MetaNodeReader reader)
        {
            SemanticsString = reader.ReadString("Semantics");
            FormatsString = reader.ReadString("Formats");
            if (reader.ReadBool("NonInterleaved")) NonInterleaved = true;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Semantics", SemanticsString);
            writer.WriteString("Formats", FormatsString);
            if (NonInterleaved) writer.WriteBool("NonInterleaved", true);
        }


        public int GetPositionOffset()
        {
            int o = 0;
            for (int i = 0; i < 16; i++)
            {
                var i4 = i * 4;
                var semantic = (Semantics >> i4) & 0x7;
                if (semantic == 0)//Position
                {
                    return o;
                }
                var format = (Formats >> i4) & 0xF;
                o += VertexElementFormats.GetSizeInBytes((VertexElementFormat)format);
            }
            return o;//shouldn't get here?
        }
        public int GetPositionStride()
        {
            for (int i = 0; i < 16; i++)
            {
                int i4 = i * 4;
                var semantic = (Semantics >> i4) & 0x7;
                if (semantic == 0)//Position
                {
                    var format = (Formats >> i4) & 0xF;
                    return VertexElementFormats.GetSizeInBytes((VertexElementFormat)format);
                }
            }
            return 12;//just a default value - shouldn't really get here!
        }
        public VertexElementFormat GetPositionFormat()
        {
            for (int i = 0; i < 16; i++)
            {
                int i4 = i * 4;
                var semantic = (Semantics >> i4) & 0x7;
                if (semantic == 0)//Position
                {
                    var format = (Formats >> i4) & 0xF;
                    return (VertexElementFormat)format;
                }
            }
            return VertexElementFormat.Float3;//just a default value - shouldn't really get here!
        }

        public int GetElementOffset(int e)
        {
            int o = 0;
            for (int i = 0; i < 16; i++)
            {
                var i4 = i * 4;
                if (i == e)
                {
                    return o;
                }
                var format = (Formats >> i4) & 0xF;
                o += VertexElementFormats.GetSizeInBytes((VertexElementFormat)format);
            }
            return o;//shouldn't get here?
        }
        public int GetElementStride(int e)
        {
            if (e < 16)
            {
                int i4 = e * 4;
                var format = (Formats >> i4) & 0xF;
                return VertexElementFormats.GetSizeInBytes((VertexElementFormat)format);
            }
            return 12;//just a default value - shouldn't really get here!
        }
        public VertexElementFormat GetElementFormat(int e)
        {
            if (e < 16)
            {
                int i4 = e * 4;
                var format = (Formats >> i4) & 0xF;
                return (VertexElementFormat)format;
            }
            return VertexElementFormat.Float3;//just a default value - shouldn't really get here!
        }

        public override bool Equals(object obj)
        {
            if (obj == this) return true;
            if (obj is VertexLayout l) return (l.Formats == Formats) && (l.Semantics == Semantics);
            return false;
        }
        public override int GetHashCode()
        {
            return (Formats, Semantics).GetHashCode();
        }

        public override string ToString()
        {
            return SemanticsString;
        }
    }

    [TC(typeof(EXP))] public class VertexElement
    {
        public VertexElementFormat Format { get; set; }
        public string SemanticName { get; set; }
        public int SemanticIndex { get; set; }
        public int Offset { get; set; }
        public int Slot { get; set; }

        public VertexElement(VertexElementFormat format, string semantic, int semanticIndex, int offset, int slot)
        {
            Format = format;
            SemanticName = semantic;
            SemanticIndex = semanticIndex;
            Offset = offset;
            Slot = slot;
        }

        public InputElement GetInputElement()
        {
            return new InputElement(SemanticName, SemanticIndex, VertexElementFormats.GetDXGIFormat(Format), Offset, Slot);
        }

        public override string ToString()
        {
            return string.Format("{0}{1}:{2}:{3}:{4}", SemanticName, SemanticIndex, Slot, Offset, Format);
        }
    }

    public enum VertexElementFormat : byte
    {
        None = 0,
        Float = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Colour = 5,
        UByte4 = 6,
        Half2 = 7,
        Half4 = 8,
        Dec3N = 9,
        Short4N = 10,//signed, normalized
        UShort2 = 11,//integer format for eg bone indices
        UShort2N = 12,//unsigned, normalized
    }

    public static class VertexElementFormats
    {
        public static int GetSizeInBytes(VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.None: return 0;
                case VertexElementFormat.Float: return 4;
                case VertexElementFormat.Float2: return 8;
                case VertexElementFormat.Float3: return 12;
                case VertexElementFormat.Float4: return 16;
                case VertexElementFormat.Colour: return 4;
                case VertexElementFormat.UByte4: return 4;
                case VertexElementFormat.Half2: return 4;
                case VertexElementFormat.Half4: return 8;
                case VertexElementFormat.Dec3N: return 4;
                case VertexElementFormat.Short4N: return 8;
                case VertexElementFormat.UShort2: return 4;
                case VertexElementFormat.UShort2N: return 4;
                default: return 0;
            }
        }

        public static int GetComponentCount(VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.None: return 0;
                case VertexElementFormat.Float: return 1;
                case VertexElementFormat.Float2: return 2;
                case VertexElementFormat.Float3: return 3;
                case VertexElementFormat.Float4: return 4;
                case VertexElementFormat.Colour: return 4;
                case VertexElementFormat.UByte4: return 4;
                case VertexElementFormat.Half2: return 2;
                case VertexElementFormat.Half4: return 4;
                case VertexElementFormat.Dec3N: return 3;
                case VertexElementFormat.Short4N: return 4;
                case VertexElementFormat.UShort2: return 2;
                case VertexElementFormat.UShort2N: return 2;
                default: return 0;
            }
        }

        public static Format GetDXGIFormat(VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.Float: return Format.R32_Float;
                case VertexElementFormat.Float2: return Format.R32G32_Float;
                case VertexElementFormat.Float3: return Format.R32G32B32_Float;
                case VertexElementFormat.Float4: return Format.R32G32B32A32_Float;
                case VertexElementFormat.Colour: return Format.R8G8B8A8_UNorm;
                case VertexElementFormat.UByte4: return Format.R8G8B8A8_UNorm;// UInt; //is this ok to keep as UNorm? it makes life easier for the DefaultShader..
                case VertexElementFormat.Half2: return Format.R16G16_Float;
                case VertexElementFormat.Half4: return Format.R16G16B16A16_Float;
                case VertexElementFormat.Dec3N: return Format.R10G10B10A2_UNorm;
                case VertexElementFormat.Short4N: return Format.R16G16B16A16_SNorm;
                case VertexElementFormat.UShort2: return Format.R16G16_UInt;
                case VertexElementFormat.UShort2N: return Format.R16G16_UNorm;
                default: return Format.Unknown;
            }
        }
    }
}
