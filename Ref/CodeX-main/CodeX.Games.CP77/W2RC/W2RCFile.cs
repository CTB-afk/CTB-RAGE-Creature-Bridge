using System;
using System.Collections.Generic;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.CP77.RED4;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.CP77.W2RC
{
    [TC(typeof(EXP))] public class W2RCFile : DataBagPack
    {
        public const uint MAGIC = 0x57325243; // "W2RC"
        public string Name { get; set; }
        public string Path { get; set; }
        public PiecePack PiecePack { get; set; }
        public TexturePack TexturePack { get; set; }

        public W2RCFileHeader Header;
        public W2RCTableHeader[] TableHeaders;
        public W2RCNameInfo[] NameInfo;
        public W2RCImportInfo[] ImportInfo;
        public W2RCPropertyInfo[] PropertyInfo;
        public W2RCExportInfo[] ExportInfo;
        public W2RCBufferInfo[] BufferInfo;
        public W2RCEmbeddedInfo[] EmbeddedInfo;
        public Dictionary<uint, string> Strings;
        public string[] Names;

        public string[] Imports { get; set; }
        public DataBag2[] Exports { get; set; }
        public object[] Buffers { get; set; }
        public Dictionary<string, DataBag2> Embeds { get; set; }

        private Dictionary<string, W2RCSchemaClass> LocalSchema;//temporary while loading
        private List<W2RCResourceRef> ResourceRefs;//temporary while loading
        private List<W2RCHandleRef> HandleRefs;//temporary while loading
        private uint[] BufferOffsets;//temporary while loading
        private uint LoadedLength;//total number of bytes consumed by this


        public W2RCFile(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(Path);
        }
        public W2RCFile(RED4FileEntry e) : base(e)
        {
            if (e != null)
            {
                Name = e.Name;
                Path = e.Path;
            }
        }

        public void Load(byte[] data, int start = 0, int length = 0)
        {
            if (data == null) return;
            if (length == 0) length = data.Length - start;
            if (length < 160) return;

            LocalSchema = new Dictionary<string, W2RCSchemaClass>();
            ResourceRefs = new List<W2RCResourceRef>();
            HandleRefs = new List<W2RCHandleRef>();

            Header = BufferUtil.ReadStruct<W2RCFileHeader>(data, start);

            if (Header.Magic != MAGIC) throw new Exception("Invalid W2RC Magic!");
            if (Header.Version > 195) throw new Exception("Unsupported W2RC Version!");
            if (Header.Version < 163) throw new Exception("Unsupported W2RC Version!");

            TableHeaders = BufferUtil.ReadArray<W2RCTableHeader>(data, start + 40, 10);

            Strings = new Dictionary<uint, string>();
            var sth = TableHeaders[0];
            var off = sth.Offset;
            var pos = 0u;
            var cnt = sth.ItemCount;
            var off2 = TableHeaders[1].Offset;
            if (off2 >= length) return;//sometimes files embedded in DataBuffer hit here
            if (off2 == 0) return;//sometimes they also hit here
            if (off >= length) return;
            while (pos < cnt)
            {
                var str = BufferUtil.ReadStringNullTerminated(data, start + (int)(off + pos));
                Strings[pos] = str;
                pos += (uint)(str.Length + 1);
                FnvIndex.Ensure(str, "W2RC");
            }

            var th = TableHeaders;
            NameInfo = BufferUtil.ReadArray<W2RCNameInfo>(data, start + (int)th[1].Offset, (int)th[1].ItemCount);
            ImportInfo = BufferUtil.ReadArray<W2RCImportInfo>(data, start + (int)th[2].Offset, (int)th[2].ItemCount);
            PropertyInfo = BufferUtil.ReadArray<W2RCPropertyInfo>(data, start + (int)th[3].Offset, (int)th[3].ItemCount);
            ExportInfo = BufferUtil.ReadArray<W2RCExportInfo>(data, start + (int)th[4].Offset, (int)th[4].ItemCount);
            BufferInfo = BufferUtil.ReadArray<W2RCBufferInfo>(data, start + (int)th[5].Offset, (int)th[5].ItemCount);
            EmbeddedInfo = BufferUtil.ReadArray<W2RCEmbeddedInfo>(data, start + (int)th[6].Offset, (int)th[6].ItemCount);

            LoadedLength = Header.ObjectsEnd;
            if (BufferInfo != null)
            {
                Buffers = new object[BufferInfo.Length];
                BufferOffsets = new uint[BufferInfo.Length];//need this because we already decompressed the whole file
                var actualOffset = Header.ObjectsEnd + (uint)start;
                for (int i = 0; i < BufferInfo.Length; i++)
                {
                    var bi = BufferInfo[i];
                    BufferOffsets[i] = actualOffset;
                    var boff = (int)actualOffset;
                    actualOffset += bi.MemSize;
                    LoadedLength += bi.MemSize;

                    var hdr = BufferUtil.ReadUint(data, boff);
                    if (hdr == 0x4B52414B)//"KRAK"
                    {
                        var size = BufferUtil.ReadUint(data, boff + 4);
                        var cdata = BufferUtil.ReadArray<byte>(data, boff + 8, (int)bi.MemSize);
                        var ddata = RED4Compression.DecompressOodle(cdata, (int)size);
                        Buffers[i] = ddata;
                    }
                    switch (bi.Flags)//(flags discovery)
                    {
                        case 0:
                        case 0x00020000://used by .mesh
                        case 0x003e0000://used by .mesh
                        case 0x000e0000://used by .gidata
                            break;
                        default:
                            break;
                    }

                }
            }
            if (NameInfo != null)
            {
                Names = new string[NameInfo.Length];
                for (int i = 0; i < NameInfo.Length; i++)
                {
                    Strings.TryGetValue(NameInfo[i].Offset, out Names[i]);
                }
            }
            if (ImportInfo != null)
            {
                Imports = new string[ImportInfo.Length];
                for (int i = 0; i < ImportInfo.Length; i++)
                {
                    var ii = ImportInfo[i];
                    var cname = GetName(ii.ClassName);//this doesn't seem to ever do anything, is it correct?
                    if (!Strings.TryGetValue(ii.Offset, out var dpath))
                    { }
                    Imports[i] = dpath;//TODO: include ClassName and Flags in this...
                }
            }
            if (PropertyInfo != null)
            {
                //what to do with this?
                if (PropertyInfo.Length > 1)
                { }
            }
            if (ExportInfo != null)
            {
                Exports = new DataBag2[ExportInfo.Length];
                for (int i = 0; i < ExportInfo.Length; i++)
                {
                    var ei = ExportInfo[i];
                    var cname = GetName(ei.ClassName);
                    var coffs = (int)ei.DataOffset + start;
                    var csize = (int)ei.DataSize;
                    var dbag = ReadObject(data, cname, coffs, csize);
                    Exports[i] = dbag;
                }
                foreach (var h in HandleRefs)
                {
                    if (h.Bag == null) continue;
                    if (h.Handles != null)
                    {
                        var bags = new DataBag2[h.Handles.Length];
                        for (int i = 0; i < bags.Length; i++)
                        {
                            var hi = h.Handles[i] - 1;
                            if (hi >= Exports.Length) continue;
                            bags[i] = Exports[hi];
                        }
                        h.Bag.SetArray(h.Field, bags);
                    }
                    else if (h.Handles2 != null)
                    {
                        var bags = new DataBag2[h.Handles2.Length][];
                        for (int i = 0; i < bags.Length; i++)
                        {
                            var handles = h.Handles2[i] as uint[];
                            if (handles == null) continue;
                            var bags2 = new DataBag2[handles.Length];
                            for (int j = 0; j < handles.Length; j++)
                            {
                                var hj = handles[j] - 1;
                                if (hj >= Exports.Length) continue;
                                bags2[j] = Exports[hj];
                            }
                            bags[i] = bags2;
                        }
                        h.Bag.SetArray(h.Field, bags);
                    }
                    else
                    {
                        if (h.Handle >= Exports.Length)
                        { continue; }
                        h.Bag.SetObject(h.Field, Exports[h.Handle]);
                    }
                }
                if (Exports.Length > 0)
                {
                    Bag = Exports[0];

                    //var testxml = DataBag.ToXml();
                }
            }
            if (EmbeddedInfo != null)
            {
                Embeds = new Dictionary<string, DataBag2>();
                for (int i = 0; i < EmbeddedInfo.Length; i++)
                {
                    var ei = EmbeddedInfo[i];
                    var import = Imports[ei.ImportIndex-1];
                    var export = Exports[ei.ExportIndex];
                    if (Embeds.ContainsKey(import))
                    { }
                    Embeds[import] = export;
                }

            }
            if (Imports != null)
            {
                foreach (var h in ResourceRefs)
                {
                    if (h.Bag == null) continue;
                    if (h.Handles != null)
                    {
                        var bags = new string[h.Handles.Length];// KeyValuePair<string, DataBag2>[h.Handles.Length];
                        for (int i = 0; i < bags.Length; i++)
                        {
                            var hi = h.Handles[i] - 1u;
                            if (hi == 0xFFFFFFFF) continue;
                            if (hi >= Imports.Length) continue;
                            var import = Imports[hi];
                            //DataBag2 obj = null;
                            //if ((Embeds != null) && (Embeds.TryGetValue(import, out var bag)))
                            //{
                            //    obj = bag;
                            //}
                            bags[i] = import;// new KeyValuePair<string, DataBag2>(import, obj);
                        }
                        h.Bag.SetArray(h.Field, bags);
                    }
                    else if (h.Handles2 != null)
                    {
                        var bags = new object[h.Handles2.Length][];
                        for (int i = 0; i < bags.Length; i++)
                        {
                            var handles = h.Handles2[i] as ushort[];
                            if (handles == null) continue;
                            var bags2 = new string[handles.Length];// object[handles.Length];
                            for (int j = 0; j < handles.Length; j++)
                            {
                                var hj = handles[j] - 1u;
                                if (hj == 0xFFFFFFFF) continue;
                                if (hj >= Imports.Length) continue;
                                var import = Imports[hj];
                                //DataBag2 obj = null;
                                //if ((Embeds != null) && (Embeds.TryGetValue(import, out var bag)))
                                //{
                                //    obj = bag;
                                //}
                                bags2[j] = import;// new KeyValuePair<string, DataBag2>(import, obj);
                            }
                            bags[i] = bags2;
                        }
                        h.Bag.SetArray(h.Field, bags);
                    }
                    else
                    {
                        if (h.Handle >= Imports.Length) continue;
                        var import = Imports[h.Handle];
                        //DataBag2 obj = null;
                        //if ((Embeds != null) && (Embeds.TryGetValue(import, out var bag)))
                        //{
                        //    obj = bag;
                        //}
                        //if (obj != null)
                        //{
                        //    h.Bag.SetObject(h.Field, new KeyValuePair<string, DataBag2>(import, obj));
                        //}
                        //else
                        //{
                            h.Bag.SetObject(h.Field, import);
                        //}
                    }
                }
            }




            PiecePack = W2RCPiecePack.Get(this);
            TexturePack = W2RCTexturePack.Get(this);

            LocalSchema = null;
            HandleRefs = null;
            BufferOffsets = null;
            ResourceRefs = null;
        }


        public string GetName(ushort index)
        {
            if (Names == null) return null;
            if (index >= Names.Length) return null;
            return Names[index];
        }

        private W2RCSchemaClass GetClass(byte[] data, string cname, int offset)
        {
            var zero = data[offset];
            if (zero != 0)
            { return null; }


            var dend = data.Length;
            var cpos = offset + 1;

            LocalSchema.TryGetValue(cname, out var scls);
            if (scls?.Fields != null)
            {
                //test to see if this class is a match for this data

                var ok = true;
                var sfldcnt = scls.Fields.Length;
                var cfldi = 0;
                while (cpos < dend)
                {
                    var nameid = BufferUtil.ReadUshort(data, cpos);
                    if (nameid == 0) break;
                    var name = GetName(nameid);
                    var typeid = BufferUtil.ReadUshort(data, cpos + 2);
                    var type = GetName(typeid);
                    var size = BufferUtil.ReadUint(data, cpos + 4);//this value includes its own length, so datasize is size-4
                    var asize = size - 4;
                    var cposrel = (cpos - offset) + 8;
                    var sfld = (cfldi < sfldcnt) ? scls.Fields[cfldi] as W2RCSchemaField : null;
                    if (sfld == null) { ok = false; break; }
                    if (sfld.DataType == DataBagValueType.Array) cposrel += 4;
                    if (sfld.Offset != cposrel) { ok = false; break; }
                    if (sfld.NameString != name) { ok = false; break; }
                    if (sfld.FullTypeName != type) { ok = false; break; }
                    if (sfld.ActualSize != asize) { ok = false; break; }
                    cfldi++;
                    cpos += (int)size + 4;
                }
                cpos += 2;
                //ReadAppendixFields(data, cname, offset, cpos, null, null);

                if (ok)
                {
                    var clen = cpos - offset;
                    if (clen == scls.DataSize)
                    {
                        return scls;
                    }
                    else
                    { }
                }
            }

            //existing class wasn't a match for this data - make a new one
            var fldlist = new List<W2RCSchemaField>();
            var schema = W2RCSchema.Instance;
            var ncls = new W2RCSchemaClass();
            ncls.Schema = schema;
            ncls.NameString = cname;
            ncls.Name = JenkHash.GenHash(cname);
            JenkIndex.Ensure(cname, "CP77");
            cpos = offset + 1;
            while (cpos < dend)
            {
                var nameid = BufferUtil.ReadUshort(data, cpos);
                if (nameid == 0) break;
                var name = GetName(nameid);
                var typeid = BufferUtil.ReadUshort(data, cpos + 2);
                var type = GetName(typeid);
                var size = BufferUtil.ReadUint(data, cpos + 4);//this value includes its own length, so datasize is size-4
                var cposrel = (cpos - offset) + 8;

                var nfld = new W2RCSchemaField(type, schema);
                if (nfld.DataType == DataBagValueType.Array)
                {
                    switch (nfld.ArrayType)
                    {
                        case DataBagValueType.None:
                        case DataBagValueType.Struct:
                        case DataBagValueType.Object:
                        case DataBagValueType.Array:
                            break;
                        default:
                            var count = BufferUtil.ReadUint(data, cpos + 8);
                            if ((nfld.ArraySize != 0) && (nfld.ArraySize != count))
                            { }
                            nfld.ArraySize = count;
                            break;
                    }
                    cposrel += 4;
                }
                nfld.NameString = name;
                nfld.Name = JenkHash.GenHash(name);
                nfld.Offset = (int)cposrel;
                nfld.ActualSize = size - 4;

                JenkIndex.Ensure(name, "CP77");

                fldlist.Add(nfld);

                cpos += (int)size + 4;
            }
            cpos += 2;
            ReadAppendixFields(data, cname, offset, cpos - offset, fldlist, null);
            ncls.DataSize = (uint)(cpos - offset);
            ncls.Fields = fldlist.ToArray();
            ncls.BuildFieldsLookup(schema);

            LocalSchema[cname] = ncls;

            return ncls;
        }


        private DataBag2 ReadObject(byte[] data, string cname, int offset, int fieldSize = 0)
        {
            switch (cname)
            {
                case "Variant": return ReadVariant(data, offset, fieldSize);
                case "DataBuffer": return ReadDataBuffer(data, offset, fieldSize);
                case "SharedDataBuffer": return ReadSharedDataBuffer(data, offset, fieldSize);
                case "serializationDeferredDataBuffer": return ReadSerializationDeferredDataBuffer(data, offset, fieldSize);
                
                case "multiChannelCurve:Float"://TODO: curves stuff
                case "curveData:HDRColor":
                case "curveData:Float":
                case "curveData:Vector2":
                case "curveData:Vector3":
                case "curveData:Vector4":
                    return null;
                case "gameSmartObjectAnimationDatabase"://wtf?
                case "AreaShapeOutline"://wtf?
                case "gameCompiledCoverData"://wtf?
                case "gameCompiledSmartObjectData"://wtf?
                case "gameCompiledShootingSpotData"://wtf?
                case "AITrafficWorkspotCompiled"://wtf
                    return null;

                default:
                    var zero = data[offset];
                    if (zero != 0)
                    {
                        return null; 
                    }
                    break;
            }

            var ncls = GetClass(data, cname, offset);

            var bag = new DataBag2(ncls, data, offset);

            foreach (var bfld in ncls.Fields)
            {
                var wfld = bfld as W2RCSchemaField;
                if (wfld == null) continue;//don't go here really
                if (wfld.IsAppendix) continue;//these will get read by their own code
                var foff = offset + wfld.Offset;
                switch (wfld.DataType)
                {
                    case DataBagValueType.Object:
                        switch (wfld.TypePrefix)
                        {
                            case "handle":
                            case "whandle":
                                var hptr = BufferUtil.ReadUint(data, foff) - 1;//export index
                                if (hptr != 0xFFFFFFFF)
                                {
                                    if (hptr > ExportInfo.Length)
                                    { }
                                    else
                                    {
                                        HandleRefs.Add(new W2RCHandleRef() { Bag = bag, Field = wfld.Name, Handle = hptr });
                                    }
                                }
                                break;
                            case "rRef":
                            case "raRef":
                                var iind = (uint)BufferUtil.ReadUshort(data, foff) - 1;//import index
                                if (iind != 0xFFFFFFFF)
                                {
                                    if (iind > ImportInfo.Length)
                                    { }
                                    else
                                    {
                                        ResourceRefs.Add(new W2RCResourceRef() { Bag = bag, Field = wfld.Name, Handle = (ushort)iind });
                                    }
                                }
                                break;
                            default:
                                break;
                        }
                        break;
                    case DataBagValueType.Struct:
                        var sbag = ReadObject(data, wfld.TypeNameString, foff, (int)wfld.ActualSize);
                        bag.SetObject(wfld.Name, sbag);
                        break;
                    case DataBagValueType.Array:
                        ReadArray(data, foff, bag, wfld);
                        break;
                    case DataBagValueType.String:
                        switch (wfld.TypeNameString)
                        {
                            case "CName":
                                var cnami = BufferUtil.ReadUshort(data, foff);
                                var cnamv = GetName(cnami);
                                bag.SetString(wfld.Name, cnamv);
                                break;
                            case "String":
                            case "NodeRef":
                                var strv = ReadLengthPrefixedString(data, ref foff);
                                bag.SetString(wfld.Name, strv);
                                break;
                            case "LocalizationString":
                                var lsunk = BufferUtil.ReadUlong(data, foff); foff += 8;
                                var lstrv = ReadLengthPrefixedString(data, ref foff);
                                bag.SetString(wfld.Name, lstrv);
                                break;
                            default:
                                break;
                        }
                        break;
                    case DataBagValueType.Enum8:
                    case DataBagValueType.Enum16:
                    case DataBagValueType.Enum32:
                    case DataBagValueType.UInt8:
                    case DataBagValueType.UInt16:
                    case DataBagValueType.UInt32:
                    case DataBagValueType.UInt64:
                    case DataBagValueType.Int8:
                    case DataBagValueType.Int16:
                    case DataBagValueType.Int32:
                    case DataBagValueType.Int64:
                    case DataBagValueType.Boolean:
                    case DataBagValueType.Float:
                    case DataBagValueType.Flags32:
                        break;
                    default:
                        break;
                }
            }

            ReadAppendixFields(data, cname, offset, (int)ncls.DataSize, null, bag);

            ProcessBuffers(bag, cname);

            return bag;
        }

        private void ReadArray(byte[] data, int foff, DataBag2 bag, W2RCSchemaField wfld)
        {
            var count = BufferUtil.ReadInt(data, foff - 4);
            var coff = foff;// + 4;
            switch (wfld.ArrayType)
            {
                case DataBagValueType.Struct:
                    if (string.IsNullOrEmpty(wfld.TypeNameString))
                    { }
                    var structarr = new DataBag2[count];
                    for (int i = 0; i < count; i++)
                    {
                        var adbag = ReadObject(data, wfld.TypeNameString, coff);
                        if (adbag == null)
                        { break; }//TODO: when all data types are properly implemented, shouldn't hit here
                        structarr[i] = adbag;
                        var size = (int)adbag.Class.DataSize;
                        if (size == 0)
                        { }
                        coff += size;
                    }
                    bag.SetArray(wfld.Name, structarr);
                    break;
                case DataBagValueType.Object:
                    switch (wfld.TypePrefix)
                    {
                        case "handle":
                        case "whandle":
                            var ptrs = BufferUtil.ReadArray<uint>(data, coff, count);
                            if (ptrs != null)
                            {
                                HandleRefs.Add(new W2RCHandleRef() { Bag = bag, Field = wfld.Name, Handles = ptrs });
                            }
                            break;
                        case "rRef":
                        case "raRef":
                            var refs = BufferUtil.ReadArray<ushort>(data, coff, count);
                            if (refs != null)
                            {
                                ResourceRefs.Add(new W2RCResourceRef() { Bag = bag, Field = wfld.Name, Handles = refs });
                            }
                            break;
                        default:
                            break;
                    }
                    break;
                case DataBagValueType.String:
                    var tn = wfld.TypeNameString;
                    if (tn != null)
                    {
                        var tnci = tn.IndexOf(',');
                        if (tnci > 0)
                        {
                            tn = tn.Substring(tnci + 1);
                        }
                        else
                        {
                            tnci = tn.IndexOf(':');
                            if (tnci > 0)
                            {
                                tn = tn.Substring(tnci + 1);
                            }
                        }
                    }
                    switch (tn)
                    {
                        case "CName":
                            var cnamis = BufferUtil.ReadArray<ushort>(data, coff, count);
                            if (cnamis != null)
                            {
                                var cnamvs = new string[cnamis.Length];
                                for (int i = 0; i < cnamis.Length; i++)
                                {
                                    cnamvs[i] = GetName(cnamis[i]);
                                }
                                bag.SetArray(wfld.Name, cnamvs);
                            }
                            else
                            { }
                            break;
                        case "String":
                        case "NodeRef":
                            var cstrs = new string[count];
                            for (int i = 0; i < count; i++)
                            {
                                cstrs[i] = ReadLengthPrefixedString(data, ref coff);
                            }
                            bag.SetArray(wfld.Name, cstrs);
                            break;
                        default:
                            break;
                    }
                    break;
                case DataBagValueType.Array:
                    if ((wfld.ArraySize == 0) || (wfld.ArraySize == count))
                    {
                        var ishandle = false;
                        var isref = false;
                        switch (wfld.TypePrefix)
                        {
                            case "handle":
                            case "whandle":
                                ishandle = true;
                                break;
                            case "rRef":
                            case "raRef":
                                isref = true;
                                break;
                        }
                        var arr1 = new object[count];
                        for (int i = 0; i < count; i++)
                        {
                            var count2 = BufferUtil.ReadInt(data, coff); coff += 4;
                            if (count2 != 0)
                            {
                                switch (wfld.TypeNameString)
                                {
                                    case "CName":
                                        var cnamis = BufferUtil.ReadArray<ushort>(data, coff, count2); coff += count2 * 2;
                                        if (cnamis != null)
                                        {
                                            var sarr = new string[count2];
                                            for (int j = 0; j < count2; j++)
                                            {
                                                sarr[j] = GetName(cnamis[j]);
                                            }
                                            arr1[i] = sarr;
                                        }
                                        break;
                                    case "String":
                                    case "NodeRef":
                                        var sarr2 = new string[count2];
                                        for (int j = 0; j < count2; j++)
                                        {
                                            sarr2[j] = ReadLengthPrefixedString(data, ref coff);
                                        }
                                        arr1[i] = sarr2;
                                        break;
                                    case "Float":
                                        arr1[i] = BufferUtil.ReadArray<float>(data, coff, count2); coff += count2 * 4;
                                        break;
                                    case "Uint8":
                                        arr1[i] = BufferUtil.ReadArray<byte>(data, coff, count2); coff += count2;
                                        break;
                                    case "Uint16":
                                        arr1[i] = BufferUtil.ReadArray<ushort>(data, coff, count2); coff += count2 * 2;
                                        break;
                                    case "Uint32":
                                        arr1[i] = BufferUtil.ReadArray<uint>(data, coff, count2); coff += count2 * 4;
                                        break;
                                    case "Uint64":
                                        arr1[i] = BufferUtil.ReadArray<ulong>(data, coff, count2); coff += count2 * 8;
                                        break;
                                    case "Int8":
                                        arr1[i] = BufferUtil.ReadArray<sbyte>(data, coff, count2); coff += count2;
                                        break;
                                    case "Int16":
                                        arr1[i] = BufferUtil.ReadArray<short>(data, coff, count2); coff += count2 * 2;
                                        break;
                                    case "Int32":
                                        arr1[i] = BufferUtil.ReadArray<int>(data, coff, count2); coff += count2 * 4;
                                        break;
                                    case "Int64":
                                        arr1[i] = BufferUtil.ReadArray<long>(data, coff, count2); coff += count2 * 8;
                                        break;
                                    default:
                                        if (ishandle)
                                        {
                                            arr1[i] = BufferUtil.ReadArray<uint>(data, coff, count2); coff += count2 * 4;
                                        }
                                        else if (isref)
                                        {
                                            arr1[i] = BufferUtil.ReadArray<ushort>(data, coff, count2); coff += count2 * 2;
                                        }
                                        else
                                        {
                                            var arr2 = new object[count2];
                                            for (int j = 0; j < count2; j++)
                                            {
                                                var obj = ReadObject(data, wfld.TypeNameString, coff);
                                                arr2[j] = obj;
                                                var size = (int)obj.Class.DataSize;
                                                if (size == 0)
                                                { }
                                                coff += size;
                                            }
                                            arr1[i] = arr2;
                                        }
                                        break;
                                }
                            }
                        }
                        if (ishandle)
                        {
                            HandleRefs.Add(new W2RCHandleRef() { Bag = bag, Field = wfld.Name, Handles2 = arr1 });
                        }
                        else if (isref)
                        {
                            ResourceRefs.Add(new W2RCResourceRef() { Bag = bag, Field = wfld.Name, Handles2 = arr1 });
                        }
                        else
                        {
                            bag.SetObject(wfld.Name, arr1);
                        }
                    }
                    else
                    { }
                    break;
                case DataBagValueType.UInt8://no further action for these, they should get evaluated as needed
                case DataBagValueType.UInt16:
                case DataBagValueType.UInt32:
                case DataBagValueType.UInt64:
                case DataBagValueType.Int8:
                case DataBagValueType.Int16:
                case DataBagValueType.Int32:
                case DataBagValueType.Int64:
                case DataBagValueType.Enum16:
                case DataBagValueType.Boolean:
                case DataBagValueType.Float:
                    //var floats = BufferUtil.ReadArray<float>(data, coff, count);
                    //bag.SetArray(wfld.Name, floats);
                    break;
                default:
                    break;
            }

        }

        private DataBag2 ReadVariant(byte[] data, int offset, int size)
        {
            //TODO: implement variants. used types discovered below:

            var cnameid = BufferUtil.ReadUshort(data, offset);
            var cname = GetName(cnameid);

            var dfld = new W2RCSchemaField(cname, W2RCSchema.Instance);
            var dtype = dfld.DataType;
            switch (dtype)
            {
                case DataBagValueType.Float:
                case DataBagValueType.Boolean:
                case DataBagValueType.String:
                case DataBagValueType.Int32:
                case DataBagValueType.UInt64:
                case DataBagValueType.Enum8:
                case DataBagValueType.Enum32:
                case DataBagValueType.Object://handle etc
                case DataBagValueType.Struct://embedded struct eg Vector3
                    break;
                default:
                    break;
            }

            if (dtype == DataBagValueType.Object)
            {
                switch (dfld.FullTypeName)
                {
                    case "handle:ISerializable":
                    case "handle:gameObject":
                    case "whandle:gameObject":
                    case "raRef:inkTextureAtlas":
                    case "handle:AIbehaviorParameterizedBehavior":
                    case "rRef:rendFont":
                        break;
                    default:
                        break;
                }
            }
            if (dtype == DataBagValueType.Struct)
            {
                switch (dfld.FullTypeName)
                {
                    case "Vector3":
                    case "inkStylePropertyReference":
                    case "HDRColor":
                    case "AIAIBlackboardSerializableID":
                    case "Color":
                    case "gameEntityReference":
                        break;
                    default:
                        break;
                }
            }


            return null;
        }

        private DataBag2 ReadDataBuffer(byte[] data, int offset, int size)
        {
            //could be a pointer (when >0x80000000), or a length with raw embedded bytes

            var ptr = BufferUtil.ReadUint(data, offset);
            if (ptr == 0) return null;
            if (ptr == 0x80000000) return null;

            var pos = offset + 4;
            var bag = CreateBufferDataBag(data, "DataBuffer", pos);
            var cls = bag.Class as W2RCSchemaClass;
            if (ptr > 0x80000000)
            {
                ptr = ptr ^ 0x80000000;//just zeroes the high bit
                cls.DataSize = 4;//this is needed in case of reading in an array!
                ResolveBufferPointer(data, bag, ptr);
            }
            else
            {
                var fld = cls.Fields[0] as W2RCSchemaField;
                fld.ArraySize = ptr;
                cls.DataSize = ptr + 4;//this is needed in case of reading in an array!
                if ((size != 0) && (cls.DataSize != size))
                { }//shouldn't go here
            }
            return bag;
        }
        private DataBag2 ReadSharedDataBuffer(byte[] data, int offset, int size)
        {
            if (size == 0)
            { return null; }

            var val = BufferUtil.ReadUint(data, offset);
            if (val != size - 4)
            { }

            var hdr = BufferUtil.ReadUint(data, offset + 4);
            if (hdr != 0x57325243)//"W2RC" - it's always a sub W2RC file..
            { return null; }

            var w2rc = new W2RCFile(FileInfo as RED4FileEntry);
            w2rc.Load(data, offset + 4, (int)val);

            if (w2rc.Embeds != null)
            { }//nothing here

            return w2rc.Bag;
        }
        private DataBag2 ReadSerializationDeferredDataBuffer(byte[] data, int offset, int size)
        {
            //this is just a ushort pointer to a Buffer

            var ptr = BufferUtil.ReadUshort(data, offset);
            if (ptr == 0) return null;

            var bag = CreateBufferDataBag(data, "SerializationDeferredDataBuffer", offset);
            var cls = bag.Class as W2RCSchemaClass;
            cls.DataSize = 2;//this is needed in case of reading in an array!
            ResolveBufferPointer(data, bag, ptr);

            return bag;
        }

        private DataBag2 CreateBufferDataBag(byte[] data, string name, int offset)
        {
            var fld = new W2RCSchemaField("data", 0, DataBagValueType.Array, DataBagValueType.UInt8);
            var cls = new W2RCSchemaClass(name, fld);
            var bag = new DataBag2(cls, data, offset);
            return bag;
        }
        private void ResolveBufferPointer(byte[] data, DataBag2 bag, uint ptr)
        {
            if (ptr == 0) return;
            if (ptr > BufferInfo.Length) return;
            var pi = ptr - 1;
            var bi = BufferInfo[pi];
            var cls = bag.Class;
            var fld = cls.Fields[0];
            var buf = Buffers[pi];
            if (buf != null)
            {
                bag.SetObject(fld.Name, buf);
            }
            else
            {
                bag.Offset = (int)BufferOffsets[pi];
                fld.ArraySize = bi.MemSize;
                if (bag.Offset + bi.MemSize > bag.Data.Length)
                { }
            }
        }


        private void ReadAppendixFields(byte[] data, string cname, int cpos, int fpos, List<W2RCSchemaField> fldlist, DataBag2 bag)
        {
            //TODO: finish all of these!
            //add appendix fields to the list, OR read their values into the bag
            switch (cname)
            {
                case "animRig": break;
                case "C2dArray": break;
                case "CMaterialInstance": ReadAppendixCMaterialInstance(data, cpos, fpos, fldlist, bag); break;
                case "CMaterialTemplate": ReadAppendixCMaterialTemplate(data, cpos, fpos, fldlist, bag); break;
                case "CPhysicsDecorationResource": break;
                case "gameDeviceResourceData": break;
                case "gameLocationResource": break;
                case "gameLootResourceData": break;
                case "meshMeshParamSpeedTreeWind": break;
                case "physicsColliderMesh": break;
                case "physicsMaterialLibraryResource": break;
                case "scnAnimName": break;
                case "worldInstancedMeshNode": break;
                case "worldInstancedOccluderNode": break;
                case "worldStreamingSector": ReadAppendixWorldStreamingSector(data, cpos, fpos, fldlist, bag); break;
                case "worldStreamingWorld": ReadAppendixWorldStreamingWorld(data, cpos, fpos, fldlist, bag); break;
                case "worldTrafficCompiledNode": break;
                case "worldTrafficLanesSpotsResource": break;
                case "worldTrafficPersistentLaneConnectionsResource": break;
                case "worldTrafficPersistentLanePolygonResource": break;
                case "worldTrafficPersistentResource": break;
                case "worldTrafficPersistentSpatialResource": break;
            }
        }
        private void ReadAppendixCMaterialInstance(byte[] data, int cpos, int fpos, List<W2RCSchemaField> fldlist, DataBag2 bag)
        {
            if (fldlist != null)
            {
                fldlist.Add(new W2RCSchemaField("values", fpos, "Object", true));
            }
            else if (bag != null)
            {
                var fldoff = bag.GetOffset(0x33429E55);//"values"
                var count = BufferUtil.ReadUint(data, fldoff);
                var pos = fldoff + 4;
                var cfldlist = new List<W2RCSchemaField>();
                var cbag = new DataBag2(null, data, cpos);
                for (int i = 0; i < count; i++)
                {
                    var dpos = pos + 8;
                    var size = BufferUtil.ReadInt(data, pos);
                    var nameid = BufferUtil.ReadUshort(data, pos + 4);
                    var typeid = BufferUtil.ReadUshort(data, pos + 6);
                    var name = GetName(nameid);
                    var type = GetName(typeid);
                    var ifld = new W2RCSchemaField(type, W2RCSchema.Instance);
                    ifld.NameString = name;
                    ifld.Name = JenkHash.GenHash(name);
                    ifld.Offset = dpos - cpos;
                    cfldlist.Add(ifld);
                    JenkIndex.Ensure(name, "CP77");
                    if (ifld.TypePrefix == "rRef")
                    {
                        var iind = (uint)BufferUtil.ReadUshort(data, dpos) - 1;//import index
                        if (iind <= ImportInfo.Length)
                        {
                            ResourceRefs.Add(new W2RCResourceRef() { Bag = cbag, Field = ifld.Name, Handle = (ushort)iind });
                        }
                        else if (iind != 0xFFFFFFFF)
                        { }
                    }
                    else if (type == "CName")//only used once? and it's an empty string (id 0)
                    {
                        var valueid = BufferUtil.ReadUshort(data, dpos);
                        var value = GetName(valueid);
                        cbag.SetString(ifld.Name, value);
                    }
                    else if (type == "Float")
                    { }//no need to do anything for simple types... only Float seems to be used here
                    else
                    {
                        var ccbag = ReadObject(data, type, dpos, size);
                        cbag.SetObject(ifld.Name, ccbag);
                    }
                    switch (type)
                    {
                        case "Float":
                        case "Color":
                        case "Vector4":
                        case "rRef:ITexture":
                        case "rRef:Multilayer_Setup":
                        case "rRef:Multilayer_Mask":
                        case "rRef:CFoliageProfile":
                        case "rRef:CSkinProfile":
                        case "rRef:CHairProfile":
                        case "rRef:CGradient":
                        case "CName":
                            break;
                        default:
                            break;
                    }
                    pos += size;
                }
                cbag.Class = new W2RCSchemaClass("values", cfldlist.ToArray());
                cbag.Class.DataSize = (uint)(pos - fldoff);
                bag.SetObject(0x33429E55, cbag);//"values"
            }
        }
        private void ReadAppendixCMaterialTemplate(byte[] data, int cpos, int fpos, List<W2RCSchemaField> fldlist, DataBag2 bag)
        {
            if (fldlist != null)
            {

            }
            else if (bag != null)
            {

            }
        }
        private void ReadAppendixWorldStreamingSector(byte[] data, int cpos, int fpos, List<W2RCSchemaField> fldlist, DataBag2 bag)
        {
            if (fldlist != null)
            {
                fldlist.Add(new W2RCSchemaField("version", fpos, "Int32", true));
                fldlist.Add(new W2RCSchemaField("innerSize", fpos + 4, "Int32", true));
                fldlist.Add(new W2RCSchemaField("nodeData", fpos + 8, "array:worldNodeData", true));
                fldlist.Add(new W2RCSchemaField("nodes", fpos + 12, "array:handle:worldNode", true) { TypeName = 0 });
                fldlist.Add(new W2RCSchemaField("nodeRefs", fpos + 16, "array:NodeRef", true));
                fldlist.Add(new W2RCSchemaField("variantIndices", fpos + 20, "array:Int32", true));
                fldlist.Add(new W2RCSchemaField("persistentNodeIndex", fpos + 24, "Int32", true));
            }
            else if (bag != null)
            {
                var offset = cpos + fpos + 4;// bag.GetOffset(0xE492EE45);
                //var innerSize = BufferUtil.ReadInt(data, offset);
                offset += 4;
                var nodeData = ReadDataBuffer(data, offset, 0);
                var nodeDataFld = nodeData?.Class.Fields[0];
                //bag.SetObject(0xE492EE45, nodeData);//"nodeData"
                offset += (int)(nodeData?.Class?.DataSize ?? 4);
                var cnt1 = ReadVLQInt32(data, ref offset);
                if (cnt1 > 0)
                {
                    var nodePtrs = BufferUtil.ReadArray<uint>(data, offset, cnt1);
                    offset += cnt1 * 4;
                    HandleRefs.Add(new W2RCHandleRef() { Bag = bag, Field = 0x2043F8DD, Handles = nodePtrs });//"nodes"
                }
                var cnt2 = ReadVLQInt32(data, ref offset);
                if (cnt2 > 0)
                {
                    var nodeRefs = new string[cnt2];
                    for (int i = 0; i < cnt2; i++)
                    {
                        nodeRefs[i] = ReadLengthPrefixedString(data, ref offset);
                        FnvIndex.Ensure(nodeRefs[i], "CP77");
                    }
                    bag.SetArray(0xC7BBBDDC, nodeRefs);//"nodeRefs"
                }
                var cnt3 = ReadVLQInt32(data, ref offset);
                if (cnt3 > 0)
                {
                    var variantIndices = BufferUtil.ReadArray<int>(data, offset, cnt3);
                    offset += cnt3 * 4;
                    bag.SetArray(0x57090604, variantIndices);//"variantIndices"
                }
                //var persistentNodeIndex = BufferUtil.ReadInt(data, offset);
                if (bag.Class.FieldsLookup.TryGetValue(0x9C833EF7, out var pnifld))//persistentNodeIndex
                {
                    pnifld.Offset = offset - cpos;//this really isn't good if there's more than one usage of the class...
                }
                offset += 4;


                //also process the nodeData DataBuffer... could be in ProcessBuffers but easier here
                if (nodeDataFld != null)
                {
                    var nodeflds = new List<W2RCSchemaField>();//TODO: really should cache this class somewhere!
                    nodeflds.Add(new W2RCSchemaField("position", 0, DataBagValueType.Float4));
                    nodeflds.Add(new W2RCSchemaField("orientation", 16, DataBagValueType.Float4));
                    nodeflds.Add(new W2RCSchemaField("scale", 32, DataBagValueType.Float3));
                    nodeflds.Add(new W2RCSchemaField("lodPosParent", 44, DataBagValueType.Float3));//parent LOD center
                    nodeflds.Add(new W2RCSchemaField("lodPos", 56, DataBagValueType.Float3));//LOD center
                    nodeflds.Add(new W2RCSchemaField("lodPosChild", 68, DataBagValueType.Float3));//child LOD center
                    nodeflds.Add(new W2RCSchemaField("id", 80, DataBagValueType.UInt64));
                    nodeflds.Add(new W2RCSchemaField("lodHash", 88, DataBagValueType.FnvHash));
                    nodeflds.Add(new W2RCSchemaField("lodParentHash", 96, DataBagValueType.FnvHash));
                    nodeflds.Add(new W2RCSchemaField("cookedPrefabData", 104, DataBagValueType.FnvHash));
                    nodeflds.Add(new W2RCSchemaField("maxStreamingDistance", 112, DataBagValueType.Float));
                    nodeflds.Add(new W2RCSchemaField("unkFloat1", 116, DataBagValueType.Float));
                    nodeflds.Add(new W2RCSchemaField("nodeIndex", 120, DataBagValueType.UInt16));
                    nodeflds.Add(new W2RCSchemaField("unk10", 122, DataBagValueType.UInt16));
                    nodeflds.Add(new W2RCSchemaField("unk11", 124, DataBagValueType.UInt16));
                    nodeflds.Add(new W2RCSchemaField("unk12", 126, DataBagValueType.UInt16));
                    nodeflds.Add(new W2RCSchemaField("unk13", 128, DataBagValueType.UInt32));
                    nodeflds.Add(new W2RCSchemaField("unk14", 132, DataBagValueType.UInt32));
                    nodeflds.Add(new W2RCSchemaField("unk15", 136, DataBagValueType.UInt32));
                    nodeflds.Add(new W2RCSchemaField("unk16", 140, DataBagValueType.UInt32));
                    var clssiz = 144;
                    var nodecls = new W2RCSchemaClass("worldNodeData", nodeflds.ToArray());
                    nodecls.DataSize = (uint)clssiz;
                    GetBufferData(nodeData, out var nodeDataBuf, out var nodeDataOff);
                    var nodeDataSiz = nodeDataFld.ArraySize;
                    var nodeCount = nodeDataSiz / clssiz;
                    var nodeArr = new DataBag2[nodeCount];
                    for (int i = 0; i < nodeCount; i++)
                    {
                        nodeArr[i] = new DataBag2(nodecls, nodeDataBuf, nodeDataOff);
                        nodeDataOff += clssiz;
                    }
                    bag.SetObject(0xE492EE45, nodeArr);//"nodeData"
                }
                else
                { }
            }
        }
        private void ReadAppendixWorldStreamingWorld(byte[] data, int cpos, int fpos, List<W2RCSchemaField> fldlist, DataBag2 bag)
        {
            if (fldlist != null)
            {

            }
            else if (bag != null)
            {

            }
        }



        private void ProcessBuffers(DataBag2 bag, string cname)
        {
            //TODO: finish all of these!
            switch (cname)
            {
                case "animAnimDataChunk": break;//.buffer
                case "appearanceAppearanceDefinition": break;//.compiledData
                case "CGIDataResource": break;//.data
                case "entEntityTemplate": break;//.compiledData
                case "entEntityInstanceData": break;//.buffer
                case "entEntityParametersBuffer": ProcessEntEntityParametersBuffer(bag); break;//.parameterBuffers
                case "gamePersistentStateDataResource": break;//.buffer
                case "inkWidgetLibraryItem": break;//.packageData
                case "meshMeshMaterialBuffer": ProcessMeshMeshMaterialBuffer(bag); break;//.rawData
                case "physicsGeometryCache": break;//.bufferTableSectors, .alwaysLoadedSectorDDB
                case "worldNavigationTileData": break;//.tilesBuffer
                case "worldSharedDataBuffer": break;//.buffer
                case "worldStreamingSector": break;//.transforms
                case "worldCollisionNode": break;//.compiledData
            }
        }
        private void ProcessMeshMeshMaterialBuffer(DataBag2 bag)
        {
            var rawData = bag.GetBag(0x6608400F);//"rawData"
            ProcessListBuffer(rawData);//really should be using rawDataHeaders for this
        }
        private void ProcessEntEntityParametersBuffer(DataBag2 bag)
        {
            var parameterBuffers = bag.GetArray<DataBag2>(0xE811A250);//"parameterBuffers"
            if (parameterBuffers != null)
            {
                foreach (var parameterBuffer in parameterBuffers)
                {
                    ProcessListBuffer(parameterBuffer);//is this right? probably should only read one object here!
                }
            }
        }
        private void ProcessListBuffer(DataBag2 bufferBag)
        {
            //converts a DataBuffer field into DataBag array field

            if (bufferBag == null) return;

            GetBufferData(bufferBag, out var data, out var offset);
            if (data == null) return;

            var list = new List<DataBag2>();
            while (true)
            {
                if ((offset + 4) > data.Length) break;
                var hdr = BufferUtil.ReadUint(data, offset);
                if (hdr != MAGIC) break;//THIS ISN'T GREAT - must be a better way?

                var w2rc = new W2RCFile(FileInfo as RED4FileEntry);
                w2rc.Load(data, offset);
                if (w2rc.LoadedLength == 0) break;
                offset += (int)w2rc.LoadedLength;

                list.Add(w2rc.Bag);
            }

            var fld = bufferBag.Class?.Fields[0];
            if (fld == null) return;
            fld.DataType = DataBagValueType.Array;
            fld.ArrayType = DataBagValueType.Object;
            bufferBag.SetObject(fld.Name, list.ToArray());
        }

        private void GetBufferData(DataBag2 bag, out byte[] data, out int offset)
        {
            var fld = bag?.Class?.Fields[0];//"data" field
            var objs = bag?.Objects;
            if ((fld != null) && (objs != null) && objs.TryGetValue(fld.Name, out var dcobj))
            {
                data = dcobj as byte[];
                offset = 0;
            }
            else
            {
                offset = bag.Offset;
                data = bag.Data;
            }
        }



        private static int ReadVLQInt32(byte[] data, ref int o)
        {
            /// <summary>
            /// Reads a Variable-Length Quantity of bytes and return a signed 32-bit integer
            /// </summary>
            /// <remarks>
            /// CDPR seem to use a modified version of <see href="https://en.wikipedia.org/wiki/LEB128">LEB128</see>
            /// encoding to store integer values.
            /// <br/>
            /// For signed integers, instead of using two's-compliment, they use a slightly modified encoding for the first octet:<br/>
            /// - Bit 7 is used to denote sign<br/>
            /// - Bit 6 is used as the continuation bit<br/>
            /// - Bits 0-5 store the lower 6 bits of the value<br/>
            /// The remaining octets use the standard LEB128 encoding, up to a maximum total of 5 bytes
            /// <br/>
            /// This implementation seems to mirror the
            /// <see href="https://en.wikipedia.org/wiki/Variable-length_quantity#Sign_bit">Compact Indices</see>
            /// layout used by Epic Games in their old Unreal Packages format.
            /// </remarks>
            /// <returns>A signed 32-bit integer</returns>
            /// <exception cref="InvalidDataException">Thrown if continuation bit is set on the 5th byte</exception>
            
            var b = data[o]; o++;
            var isNegative = (b & 0b10000000) != 0;
            // Initial value from the lower 6 bits
            var value = b & 0b00111111;

            // First octet stores the continuation flag in the 6th bit
            // Is value larger than 6 bits?
            if ((b & 0b01000000) != 0)
            {
                b = data[o]; o++;
                // Mask and add the next 7 bits
                value |= (b & 0b01111111) << 6;

                // Is value larger than 13 bits?
                if ((b & 0b10000000) != 0)
                {
                    b = data[o]; o++;
                    value |= (b & 0b01111111) << 13;

                    // Is value larger than 20 bits?
                    if ((b & 0b10000000) != 0)
                    {
                        b = data[o]; o++;
                        value |= (b & 0b01111111) << 20;

                        // Is value larger than 27 bits?
                        if ((b & 0b10000000) != 0)
                        {
                            b = data[o]; o++;
                            value |= (b & 0b01111111) << 27;

                            // Is value larger than 34 bits? That seems bad
                            if ((b & 0b10000000) != 0)
                            {
                                throw new Exception($"ReadVLQInt32: Continuation bit set on 5th byte");
                            }
                        }
                    }
                }
            }

            return isNegative ? -value : value;
        }
        private static string ReadLengthPrefixedString(byte[] data, ref int o)
        {            
            // Prefix length is stored as a VLQ signed integer
            var prefix = ReadVLQInt32(data, ref o);
            // The string length in characters is the absolute value of the prefix
            var length = Math.Abs(prefix);

            if (length == 0)
            {
                return string.Empty;
            }

            // The character width is determined by the sign of the prefix
            string str;
            if (prefix > 0)
            {
                str = Encoding.Unicode.GetString(data, o, length * 2);
                o += length * 2;
            }
            else
            {
                str = Encoding.UTF8.GetString(data, o, length);
                o += length;
            }

            return str;
        }


        public static bool IsW2RC(byte[] data)
        {
            if (data == null) return false;
            if (data.Length < 40) return false;
            if (BufferUtil.ReadUint(data, 0) != MAGIC) return false;
            return true;
        }


        public override string ToString()
        {
            return Name;
        }
    }

    public struct W2RCFileHeader
    {
        public uint Magic;
        public uint Version;
        public uint Flags;
        public ulong TimeStamp;
        public uint ObjectsEnd;
        public uint BuffersEnd;
        public uint Crc32;
        public uint NumChunks;//is this correct?
        public uint BuildVersion;//is this correct?

        public override string ToString()
        {
            return $"{BufferUtil.GetUintString(Magic)}: {Version}: {Flags}";
        }
    }
    public struct W2RCTableHeader
    {
        public uint Offset;
        public uint ItemCount;
        public uint Crc32;

        public override string ToString()
        {
            return $"{Offset}: {ItemCount}";
        }
    }
    public struct W2RCNameInfo
    {
        public uint Offset;
        public uint Hash;

        public override string ToString()
        {
            return $"{Offset}: {Hash}";
        }
    }
    public struct W2RCImportInfo
    {
        public uint Offset;
        public ushort ClassName;
        public W2RCImportFlags Flags;

        public override string ToString()
        {
            return $"{Offset}: {ClassName}: {Flags}";
        }
    }
    public struct W2RCPropertyInfo
    {
        public ushort ClassName;
        public ushort ClassFlags;
        public ushort PropertyName;
        public ushort PropertyFlags;
        public FnvHash Hash;

        public override string ToString()
        {
            return $"{ClassName}: {ClassFlags}: {PropertyName} : {PropertyFlags}: {Hash}";
        }
    }
    public struct W2RCExportInfo
    {
        public ushort ClassName;
        public ushort ObjectFlags;
        public uint ParentID;
        public uint DataSize;
        public uint DataOffset;
        public uint Template;
        public uint Crc32;

        public override string ToString()
        {
            return $"{ClassName}: {ObjectFlags}: {ParentID} : {DataSize}: {DataOffset}: {Template}";
        }
    }
    public struct W2RCBufferInfo
    {
        public uint Flags;
        public uint Index;
        public uint Offset;
        public uint DiskSize;
        public uint MemSize;
        public uint Crc32;

        public override string ToString()
        {
            return $"{Flags}: {Index}: {Offset} : {DiskSize}: {MemSize}";
        }
    }
    public struct W2RCEmbeddedInfo
    {
        public uint ImportIndex;
        public uint ExportIndex;
        public FnvHash PathHash;

        public override string ToString()
        {
            return $"{ImportIndex}: {ExportIndex}: {PathHash}";
        }
    }


    [Flags] public enum W2RCImportFlags : ushort
    {
        Default = 0x0,
        Obligatory = 0x1,
        Template = 0x2,
        Soft = 0x4,
        Embedded = 0x8,
        Inplace = 0x10,
    };


    public struct W2RCHandleRef
    {
        public DataBag2 Bag;
        public JenkHash Field;
        public uint Handle;
        public uint[] Handles;
        public object[] Handles2;
    }
    public struct W2RCResourceRef
    {
        public DataBag2 Bag;
        public JenkHash Field;
        public ushort Handle;
        public ushort[] Handles;
        public object[] Handles2;
    }
    public struct W2RCBufferRef
    {
        public DataBag2 Bag;
        public uint Pointer;
    }

}
