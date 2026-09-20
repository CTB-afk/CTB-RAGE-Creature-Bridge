using System;
using System.Collections.Generic;
using System.IO;
using System.Json;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;

namespace CodeX.Games.CP77.W2RC
{
    public class W2RCSchema : DataSchema
    {
        public Dictionary<string, W2RCSchemaClass> W2RCClasses;
        public Dictionary<string, W2RCSchemaEnum> W2RCEnums;
        public Dictionary<string, string> W2RCAliases;


        public static W2RCSchema Instance;

        public static void Init(string jsonpath)
        {
            var inst = new W2RCSchema();

            if (File.Exists(jsonpath))
            {
                var jsonstring = File.ReadAllText(jsonpath);
                var json = JsonValue.Parse(jsonstring);
                var aliases = json["aliases"];
                var bitfields = json["bitfields"];
                var classes = json["classes"];
                var enums = json["enums"];
                var globalfuncs = json["global_functions"];
                var simpletypes = json["simple_types"];

                var fields = new List<W2RCSchemaField>();//temp list for building arrays
                var enumvals = new List<W2RCSchemaEnumValue>();

                inst.W2RCEnums = new Dictionary<string, W2RCSchemaEnum>();
                foreach (var enu in enums)
                {
                    if (enu is JsonObject eno)
                    {
                        var name = eno["name"].ToString().Replace("\"", "");
                        var size = eno["size"].ToString();
                        var options = eno["options"];

                        JenkIndex.Ensure(name, "CP77");
                        var wenum = new W2RCSchemaEnum();
                        wenum.NameString = name;
                        wenum.Name = JenkHash.GenHash(name);
                        uint.TryParse(size, out wenum.Size);
                        enumvals.Clear();
                        foreach (var option in options)
                        {
                            if (option is KeyValuePair<string, JsonValue> kvp)
                            {
                                JenkIndex.Ensure(kvp.Key, "CP77");
                                var val = new W2RCSchemaEnumValue();
                                val.NameString = kvp.Key;
                                long.TryParse(kvp.Value.ToString(), out var vall);
                                val.Value = vall;
                                enumvals.Add(val);
                            }
                            else
                            { }
                        }
                        wenum.Values = enumvals.ToArray();

                        if (inst.W2RCEnums.ContainsKey(name))
                        { }

                        inst.W2RCEnums[name] = wenum;
                    }
                    else
                    { }
                }
                foreach (var bitfield in bitfields)
                {
                    if (bitfield is JsonObject bfo)
                    {
                        var name = bfo["name"].ToString().Replace("\"", "");
                        var size = bfo["size"].ToString();
                        var bits = bfo["bits"];
                        var align = bfo["alignment"].ToString();

                        JenkIndex.Ensure(name, "CP77");
                        var wenum = new W2RCSchemaEnum();
                        wenum.IsFlags = true;
                        wenum.NameString = name;
                        wenum.Name = JenkHash.GenHash(name);
                        uint.TryParse(size, out wenum.Size);
                        uint.TryParse(align, out wenum.Align);
                        enumvals.Clear();
                        foreach (var bit in bits)
                        {
                            if (bit is KeyValuePair<string, JsonValue> kvp)
                            {
                                JenkIndex.Ensure(kvp.Key, "CP77");
                                var val = new W2RCSchemaEnumValue();
                                val.NameString = kvp.Key;
                                long.TryParse(kvp.Value.ToString(), out var vall);
                                val.Value = vall;
                                enumvals.Add(val);
                            }
                            else
                            { }
                        }
                        wenum.Values = enumvals.ToArray();

                        if (inst.W2RCEnums.ContainsKey(name))
                        { }

                        inst.W2RCEnums[name] = wenum;
                    }
                    else
                    { }
                }

                inst.W2RCAliases = new Dictionary<string, string>();
                foreach (var alias in aliases)
                {
                    if (alias is KeyValuePair<string, JsonValue> kvp)
                    {
                        inst.W2RCAliases[kvp.Value.ToString()] = kvp.Key;
                    }
                }

                inst.W2RCClasses = new Dictionary<string, W2RCSchemaClass>();
                foreach (var cls in classes)
                {
                    if (cls is JsonObject clso)
                    {
                        var name = clso["name"].ToString().Replace("\"", "");
                        var parent = clso["parent"].ToString().Replace("\"", "");
                        var flags = clso["flags"].ToString();
                        var size = clso["size"].ToString();
                        var align = clso["alignment"].ToString();
                        var properties = clso["properties"];
                        var functions = clso["functions"];
                        var staticfuncs = clso["static_functions"];

                        JenkIndex.Ensure(name, "CP77");
                        var wcls = new W2RCSchemaClass();
                        wcls.NameString = name;
                        wcls.Name = JenkHash.GenHash(name);
                        wcls.Parent = parent;
                        uint.TryParse(flags, out wcls.Flags);
                        uint.TryParse(size, out wcls.DataSize);
                        uint.TryParse(align, out wcls.Align);

                        if (properties != null)
                        {
                            fields.Clear();
                            foreach (var prop in properties)
                            {
                                if (prop is JsonObject propo)
                                {
                                    var pname = propo["name"].ToString().Replace("\"", "");
                                    var ptype = propo["type"].ToString().Replace("\"", "");
                                    var poffs = propo["offset"].ToString();
                                    var pflag = propo["flags"].ToString();

                                    JenkIndex.Ensure(pname, "CP77");
                                    var wfld = new W2RCSchemaField(ptype, inst);
                                    wfld.NameString = pname;
                                    wfld.Name = JenkHash.GenHash(pname);
                                    int.TryParse(poffs, out wfld.Offset);
                                    ulong.TryParse(pflag, out wfld.Flags);


                                    fields.Add(wfld);
                                }
                                else
                                { }
                            }
                            if (fields.Count > 0)
                            {
                                wcls.InstFields = fields.ToArray();
                            }
                        }

                        if (inst.W2RCClasses.ContainsKey(name))
                        { }

                        inst.W2RCClasses[name] = wcls;
                    }
                    else
                    { }
                }
                foreach (var kvp in inst.W2RCClasses)
                {
                    var cls = kvp.Value;
                    if (string.IsNullOrEmpty(cls.Parent))
                    {
                        cls.Fields = cls.InstFields;
                        continue;
                    }
                    fields.Clear();
                    if (cls.InstFields != null)
                    {
                        for (int i = cls.InstFields.Length - 1; i >= 0; i--)
                        {
                            fields.Add(cls.InstFields[i] as W2RCSchemaField);
                        }
                    }

                    var clsp = inst.GetClass(cls.Parent) as W2RCSchemaClass;
                    while (clsp != null)
                    {
                        if (clsp.InstFields != null)
                        {
                            for (int i = clsp.InstFields.Length - 1; i >= 0; i--)
                            {
                                fields.Add(clsp.InstFields[i] as W2RCSchemaField);
                            }
                        }
                        clsp = inst.GetClass(clsp.Parent) as W2RCSchemaClass;
                    }

                    if (fields.Count > 0)
                    {
                        fields.Reverse();
                        cls.Fields = fields.ToArray();
                        cls.BuildFieldsLookup(inst);
                        //var o = 8;
                        //foreach (var fld in cls.Fields)
                        //{
                        //    fld.Offset = o;
                        //    o += (int)DataBagValueTypes.GetLength(fld.DataType) + 8;
                        //}
                    }

                }


            }
            else
            { }



            if (inst.W2RCClasses != null)
            {
                inst.Classes = new Dictionary<uint, DataSchemaClass>();
                foreach (var kvp in inst.W2RCClasses)
                {
                    var c = kvp.Value;
                    inst.Classes[c.Name] = c;
                }
            }
            if (inst.W2RCEnums != null)
            {
                inst.Enums = new Dictionary<uint, DataSchemaEnum>();
                foreach (var kvp in inst.W2RCEnums)
                {
                    var e = kvp.Value;
                    inst.Enums[e.Name] = e;
                }
            }


            Instance = inst;
        }


        public override DataSchemaClass GetClass(string name)
        {
            if (name == null) return null;
            if (W2RCAliases != null)
            {
                if (W2RCAliases.TryGetValue(name, out var ali))
                {
                    name = ali;
                }
            }
            if (W2RCClasses != null)
            {
                if (W2RCClasses.TryGetValue(name, out var c))
                {
                    return c;
                }
            }
            return null;
        }
        public override DataSchemaEnum GetEnum(string name)
        {
            if (name == null) return null;
            if (W2RCAliases != null)
            {
                if (W2RCAliases.TryGetValue(name, out var ali))
                {
                    name = ali;
                }
            }
            if (W2RCEnums != null)
            {
                if (W2RCEnums.TryGetValue(name, out var e))
                {
                    return e;
                }
            }
            return null;
        }
    }

    public class W2RCSchemaClass : DataSchemaClass
    {
        public string NameString;
        public string Parent;
        public uint Flags;
        public uint Align;
        public W2RCSchemaField[] InstFields;

        public W2RCSchemaClass() { }
        public W2RCSchemaClass(string name, params W2RCSchemaField[] fields)
        {
            JenkIndex.Ensure(name, "CP77");
            Name = JenkHash.GenHash(name);
            NameString = name;
            Fields = fields;
            InstFields = fields;
            BuildFieldsLookup(null);
        }
        public W2RCSchemaClass(W2RCSchemaClass copy)
        {
            if (copy == null) return;
            Schema = copy.Schema;
            DataSize = copy.DataSize;
            Name = copy.Name;
            NameString = copy.NameString;
            Parent = copy.Parent;
            Flags = copy.Flags;
            Align = copy.Align;
            //don't copy fields in this case, they will be created elsewhere
        }

        public override string ToString()
        {
            var pstr = string.IsNullOrEmpty(Parent) ? "" : (" : " + Parent);
            return $"{NameString}{pstr} ({Fields?.Length ?? 0} fields, size: {DataSize})";
        }
    }
    public class W2RCSchemaField : DataSchemaField
    {
        public string NameString;
        public string FullTypeName;
        public string TypePrefix;
        public string TypeNameString;
        public ulong Flags;
        public uint ActualSize;
        public bool IsAppendix;


        public W2RCSchemaField(string name, int offset, DataBagValueType type, DataBagValueType arrType = DataBagValueType.None)
        {
            Name = JenkHash.GenHash(name);
            NameString = name;
            Offset = offset;
            DataType = type;
            ArrayType = arrType;
            JenkIndex.Ensure(name, "CP77");
        }
        public W2RCSchemaField(string name, int offset, string typeName, bool isAppendix = false) : this(typeName, W2RCSchema.Instance)
        {
            Name = JenkHash.GenHash(name);
            NameString = name;
            Offset = offset;
            IsAppendix = isAppendix;
            JenkIndex.Ensure(name, "CP77");
        }
        public W2RCSchemaField(string typeName, W2RCSchema schema)
        {
            FullTypeName = typeName;
            ParseType(typeName, out DataType, out ArrayType, out TypePrefix, out TypeNameString, out ArraySize);
            TypeName = JenkHash.GenHash(TypeNameString);

            var fenum = schema?.GetEnum(TypeNameString) as W2RCSchemaEnum;
            if (fenum != null)
            {
                if (fenum.IsFlags)
                {
                    switch (fenum.Size)
                    {
                        case 1: DataType = DataBagValueType.Enum8; break;//TODO: add Flags8/16/64 data types!
                        case 2: DataType = DataBagValueType.Enum16; break;//TODO: add Flags8/16/64 data types!
                        case 4: DataType = DataBagValueType.Flags32; break;
                        case 8: DataType = DataBagValueType.UInt64; break;//TODO: add Flags8/16/64 data types!
                        default:
                            DataType = DataBagValueType.Flags32;
                            break;
                    }
                }
                else
                {
                    switch (fenum.Size)
                    {
                        case 1: DataType = DataBagValueType.Enum8; break;
                        case 2: DataType = DataBagValueType.Enum16; break;
                        case 4: DataType = DataBagValueType.Enum32; break;
                        default:
                            DataType = DataBagValueType.Enum32;
                            break;
                    }
                }
            }

            //Enums stored as CName values! switch them over here
            switch (DataType)
            {
                case DataBagValueType.Enum8:
                case DataBagValueType.Enum16:
                case DataBagValueType.Enum32:
                case DataBagValueType.Flags32:
                    DataType = DataBagValueType.String;
                    TypeNameString = "CName";
                    break;
            }


            if (TypePrefix == "whandle")
            {
                IsLink = true;//this just prevents XML exporter getting stuck in infinite loops
            }

        }

        private static void ParseType(string typeName, out DataBagValueType type, out DataBagValueType arrType, out string typePrefix, out string typeString, out uint arraySize)
        {
            type = DataBagValueType.None;
            arrType = DataBagValueType.None;
            typePrefix = null;
            typeString = null;
            arraySize = 0;
            var cidx = typeName.IndexOf(':');
            if (cidx >= 0)
            {
                var str1 = typeName.Substring(0, cidx);
                var str2 = typeName.Substring(cidx + 1);
                switch (str1)
                {
                    case "array":
                        type = DataBagValueType.Array;
                        ParseType(str2, out arrType, out var arrarrType, out typePrefix, out typeString, out var arrarrSize);
                        break;
                    case "static"://static array
                        var iidx = str2.IndexOf(',');
                        if (iidx >= 0)
                        {
                            var str3 = str2.Substring(0, iidx);
                            var str4 = str2.Substring(iidx + 1);
                            type = DataBagValueType.Array;
                            uint.TryParse(str3, out arraySize);
                            ParseType(str4, out arrType, out var sarrarrType, out typePrefix, out typeString, out var sarrarrSize);
                        }
                        else
                        { }
                        break;
                    case "handle"://handle
                    case "whandle"://weak handle
                    case "rRef"://resource reference
                    case "raRef"://resource async reference
                        type = DataBagValueType.Object;
                        typePrefix = str1;
                        typeString = str2;
                        break;
                    case "curveData":
                    case "multiChannelCurve":
                    case "[6]curveData":
                    case "[8]curveData":
                    case "[16]curveData":
                    case "[3]array":
                        break;
                    default:
                        break;
                }
            }
            if (type == DataBagValueType.None)
            {
                if (typeName.StartsWith("["))//also a static array
                {
                    var eidx = typeName.IndexOf("]");
                    if (eidx > 1)
                    {
                        var cntstr = typeName.Substring(1, eidx - 1);
                        if (uint.TryParse(cntstr, out var cnt))
                        {
                            var typstr = typeName.Substring(eidx + 1);
                            type = DataBagValueType.Array;
                            arraySize = cnt;
                            ParseType(typstr, out arrType, out var sarrarrType, out typePrefix, out typeString, out var sarrarrSize);
                            if (sarrarrSize != 0)
                            { }
                        }
                        else
                        { }
                    }
                    else
                    { }
                }
            }
            if (type == DataBagValueType.None)
            {
                type = GetDataType(typeName);
                typeString = typeName;
            }
            if (type == DataBagValueType.None)
            {
                type = DataBagValueType.Struct;
                typeString = typeName;
            }
        }

        private static DataBagValueType GetDataType(string typeName)
        {
            switch (typeName)
            {
                case "Bool": return DataBagValueType.Boolean;
                case "Uint8": return DataBagValueType.UInt8;
                case "Uint16": return DataBagValueType.UInt16;
                case "Uint32": return DataBagValueType.UInt32;
                case "Uint64": return DataBagValueType.UInt64;
                case "Int8": return DataBagValueType.Int8;
                case "Int16": return DataBagValueType.Int16;
                case "Int32": return DataBagValueType.Int32;
                case "Int64": return DataBagValueType.Int64;
                case "Float": return DataBagValueType.Float;
                case "Double": return DataBagValueType.Double;
                case "CName": return DataBagValueType.String;//ushort index into strings array
                case "String": return DataBagValueType.String;//length prefixed string
                case "LocalizationString": return DataBagValueType.String;//8 bytes unk + length prefixed string
                case "DateTime": return DataBagValueType.UInt64;
                case "CDateTime": return DataBagValueType.UInt64;
                case "CGUID": return DataBagValueType.None;//TODO: 16 bytes
                case "CRUID": return DataBagValueType.UInt64;
                case "CRUIDRef": return DataBagValueType.UInt64;
                case "NodeRef": return DataBagValueType.String;
                case "RuntimeEntityRef": return DataBagValueType.UInt64;
                case "TweakDBID": return DataBagValueType.UInt64;
                case "DataBuffer": return DataBagValueType.None;//TODO
                case "SharedDataBuffer": return DataBagValueType.None;//TODO
                case "serializationDeferredDataBuffer": return DataBagValueType.None;//TODO: 2 bytes pointer to a Buffer (index is value-1)
                case "gamedataLocKeyWrapper": return DataBagValueType.UInt64;
                case "MessageResourcePath": return DataBagValueType.UInt64;
                case "EditorObjectID": return DataBagValueType.None;//TODO: 32 bytes?
                case "Variant": return DataBagValueType.None;//TODO: 24 bytes?
                case "multiChannelCurve:Float": return DataBagValueType.None;//TODO: curves stuff
                case "curveData:HDRColor": return DataBagValueType.None;//TODO: curves stuff
                case "curveData:Float": return DataBagValueType.None;//TODO: curves stuff
                case "curveData:Vector2": return DataBagValueType.None;//TODO: curves stuff
                case "curveData:Vector3": return DataBagValueType.None;//TODO: curves stuff
                case "curveData:Vector4": return DataBagValueType.None;//TODO: curves stuff


                case "EAIRole"://no idea why these enums are missing - manually add?
                case "EComparisonOperator"://missing enum
                case "EquipmentPriority"://another missing enum
                case "ECompareOp"://missing
                case "EOutlineType"://missing
                case "EWoundedBodyPart"://missing
                case "EAIGateSignalFlags"://missing
                case "EAIDismembermentBodyPart"://missing
                case "EHitReactionZone"://missing
                case "EHitShapeType"://missing
                case "HitShape_Type"://missing enum
                case "EGameplayChallengeLevel"://missing
                case "ETransitionMode"://missing
                case "EFocusClueInvestigationState"://missing
                case "EDoorType"://missing
                case "ESecuritySystemState"://missing
                case "ESecurityAreaType"://missing
                case "EAICombatPreset"://missing
                case "EFocusForcedHighlightType"://missing
                case "EFocusOutlineType"://missing
                case "EPriority"://missing
                case "vehicleQuestUIEnable"://missing enum
                case "EToggleOperationType"://missing
                case "EDocumentType"://missing
                case "ERevealDurationType"://missing
                case "vehicleRaceUI"://missing enum
                case "ERevealPlayerType"://missing
                case "ESecurityAccessLevel"://missing
                case "BlacklistReason"://missing enum
                case "vehicleQuestWindowDestruction"://missing enum
                case "EInkAnimationPlaybackOption"://missing
                case "EAIBackgroundCombatStep"://missing
                case "panzerBootupUI"://missing enum
                case "EPreventionHeatStage"://missing
                case "ECoverSpecialAction"://missing
                case "TransmogSlots"://missing enum
                case "ERentStatus"://missing enum
                case "EGameplayRole"://missing enum
                case "ESmartHousePreset"://missing enum
                case "DropPointPackageStatus"://missing enum
                case "WorkspotWeaponConditionEnum"://missing
                case "WorkspotConditionOperators"://missing
                case "SlotType"://missing;
                case "ECooldownGameControllerMode"://missing
                case "PerkMenuAttribute":
                    return DataBagValueType.Enum16;


                default: return DataBagValueType.None;
            }
        }

        public override string ToString()
        {
            if (!string.IsNullOrEmpty(FullTypeName)) return $"{FullTypeName} {NameString}";
            var typt = (TypeNameString != null) ? $" {TypeNameString}" : "";
            var arrt = (ArrayType != DataBagValueType.None) ? $" {ArrayType}" : "";
            return $"{Offset}: {DataType}{arrt}{typt} {NameString}";
        }
    }
    public class W2RCSchemaEnum : DataSchemaEnum
    {
        public string NameString;
        public uint Size;
        public uint Align;
        public bool IsFlags;

        public override string ToString()
        {
            return $"{NameString} ({Values?.Length ?? 0} values)";
        }
    }
    public class W2RCSchemaEnumValue : DataSchemaEnumValue
    {
        public string NameString;

        public JenkHash Name { get => new JenkHash(NameString); set => NameString = value.ToString(); }
        public long Value { get; set; }

        public override string ToString()
        {
            return NameString.ToString() + ": " + Value.ToString();
        }
    }

}
