using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace CodeX.Core.Utilities
{
    public static class Xml
    {
        public const string Header = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>";


        public static void Indent(StringBuilder sb, int indent)
        {
            for (int i = 0; i < indent; i++)
            {
                sb.Append(" ");
            }
        }
        public static void ErrorXml(StringBuilder sb, int indent, string msg)
        {
            Indent(sb, indent);
            sb.Append("<error>");
            sb.Append(msg);
            sb.Append("</error>");
            sb.AppendLine();
        }
        public static void OpenTag(StringBuilder sb, int indent, string name, bool appendLine = true, string metaName = "")
        {
            Indent(sb, indent);
            sb.Append("<");
            sb.Append(name);
            if (string.IsNullOrWhiteSpace(metaName))
            {
                sb.Append(">");
            }
            else
            {
                sb.Append(" name=\"" + metaName + "\">");
            }
            if (appendLine) sb.AppendLine();
        }
        public static void CloseTag(StringBuilder sb, int indent, string name, bool appendLine = true)
        {
            Indent(sb, indent);
            sb.Append("</");
            sb.Append(name);
            sb.Append(">");
            if (appendLine) sb.AppendLine();
        }
        public static void ValueTag(StringBuilder sb, int indent, string name, string val, string attr = "value")
        {
            Indent(sb, indent);
            sb.Append("<");
            sb.Append(name);
            sb.Append(" ");
            sb.Append(attr);
            sb.Append("=\"");
            sb.Append(val);
            sb.Append("\" />");
            sb.AppendLine();
        }
        public static void OneLineTag(StringBuilder sb, int indent, string name, string text, string attrstr = "")
        {
            Indent(sb, indent);
            sb.Append("<");
            sb.Append(name);
            sb.Append(attrstr);
            sb.Append(">");
            sb.Append(text);
            sb.Append("</");
            sb.Append(name);
            sb.Append(">");
            sb.AppendLine();
        }
        public static void SelfClosingTag(StringBuilder sb, int indent, string val)
        {
            Indent(sb, indent);
            sb.Append("<");
            sb.Append(val);
            sb.Append(" />");
            sb.AppendLine();
        }
        public static void StringTag(StringBuilder sb, int indent, string name, string text, string attrstr = "")
        {
            if (!string.IsNullOrEmpty(text))
            {
                if (text.EndsWith('\n'))
                {
                    OpenTag(sb, indent, name);
                    sb.Append(text);
                    CloseTag(sb, indent, name);
                }
                else
                {
                    OneLineTag(sb, indent, name, text, attrstr);
                }
            }
            else SelfClosingTag(sb, indent, name + attrstr);
        }

        public static void WriteRawArrayContent<T>(StringBuilder sb, int ind, T[] arr, Func<T, string> formatter = null, int arrRowSize = 10) where T : struct
        {
            var aCount = arr?.Length ?? 0;
            for (int n = 0; n < aCount; n++)
            {
                var col = n % arrRowSize;
                if (col == 0) Indent(sb, ind);
                if (col > 0) sb.Append(" ");
                string str = formatter != null ? formatter(arr[n]) : arr[n].ToString();
                sb.Append(str);
                bool lastcol = col == arrRowSize - 1;
                bool lastn = n == aCount - 1;
                if (lastcol || lastn) sb.AppendLine();
            }
        }
        public static void WriteRawArray<T>(StringBuilder sb, int ind, string name, T[] arr, Func<T, string> formatter = null, int arrRowSize = 10, string attributes = "", bool forcemultiline = false) where T : struct
        {
            var aCount = arr?.Length ?? 0;
            //var arrRowSize = 10;
            var aind = ind + 1;
            var arrTag = name + attributes;
            if (aCount > 0)
            {
                if ((aCount <= arrRowSize) && (forcemultiline == false))
                {
                    OpenTag(sb, ind, arrTag, false);
                    for (int n = 0; n < aCount; n++)
                    {
                        if (n > 0) sb.Append(" ");
                        string str = formatter != null ? formatter(arr[n]) : arr[n].ToString();
                        sb.Append(str);
                    }
                    CloseTag(sb, 0, name);
                }
                else
                {
                    OpenTag(sb, ind, arrTag);
                    for (int n = 0; n < aCount; n++)
                    {
                        var col = n % arrRowSize;
                        if (col == 0) Indent(sb, aind);
                        if (col > 0) sb.Append(" ");
                        string str = formatter != null ? formatter(arr[n]) : arr[n].ToString();
                        sb.Append(str);
                        bool lastcol = col == arrRowSize - 1;
                        bool lastn = n == aCount - 1;
                        if (lastcol || lastn) sb.AppendLine();
                    }
                    CloseTag(sb, ind, name);
                }
            }
            else
            {
                SelfClosingTag(sb, ind, arrTag);
            }
        }
        public static void WriteItemArray<T>(StringBuilder sb, int ind, string name, T[] arr, Func<T, string> formatter) where T : struct
        {
            var aCount = arr?.Length ?? 0;
            var arrTag = name;// + " itemType=\"Hash\"";
            var aind = ind + 1;
            if (aCount > 0)
            {
                OpenTag(sb, ind, arrTag);
                for (int n = 0; n < aCount; n++)
                {
                    Indent(sb, aind);
                    sb.Append("<Item>");
                    sb.Append(formatter(arr[n]));
                    sb.AppendLine("</Item>");
                }
                CloseTag(sb, ind, name);
            }
            else
            {
                SelfClosingTag(sb, ind, arrTag);
            }
        }
        public static void WriteHashItemArray(StringBuilder sb, int ind, string name, JenkHash[] arr)
        {
            var itemCount = arr?.Length ?? 0;
            if (itemCount > 0)
            {
                OpenTag(sb, ind, name);
                var cind = ind + 1;
                for (int i = 0; i < itemCount; i++)
                {
                    var iname = arr[i].ToString();// HashString(arr[i]);
                    StringTag(sb, cind, "Item", iname);
                }
                CloseTag(sb, ind, name);
            }
            else
            {
                SelfClosingTag(sb, ind, name);
            }
        }
        public static void WriteStringItemArray(StringBuilder sb, int ind, string name, string[] arr)
        {
            var itemCount = arr?.Length ?? 0;
            if (itemCount > 0)
            {
                OpenTag(sb, ind, name);
                var cind = ind + 1;
                for (int i = 0; i < itemCount; i++)
                {
                    var iname = arr[i];
                    StringTag(sb, cind, "Item", iname);
                }
                CloseTag(sb, ind, name);
            }
            else
            {
                SelfClosingTag(sb, ind, name);
            }
        }

        public static string FormatHash(JenkHash h) //for use with WriteItemArray
        {
            var str = JenkIndex.TryGetString(h);
            if (!string.IsNullOrEmpty(str)) return str;
            return h.ToString();
        }
        public static string FormatVector2(Vector2 v) //for use with WriteItemArray
        {
            return FloatUtil.GetVector2String(v);
        }
        public static string FormatVector3(Vector3 v) //for use with WriteItemArray
        {
            return FloatUtil.GetVector3String(v);
        }
        public static string FormatVector4(Vector4 v) //for use with WriteItemArray
        {
            return FloatUtil.GetVector4String(v);
        }
        public static string FormatHexByte(byte b)
        {
            return Convert.ToString(b, 16).ToUpperInvariant().PadLeft(2, '0'); //hex byte array
        }
        public static string FormatHexULong(ulong u)
        {
            return "0x" + u.ToString("X").PadLeft(16, '0');
        }


        public static string Escape(string unescaped)
        {
            if (unescaped == null) return null;
            XmlDocument doc = new XmlDocument();
            XmlNode node = doc.CreateElement("root");
            node.InnerText = unescaped;
            var escaped = node.InnerXml;//.Replace("\"", "&quot;");
            if (escaped != unescaped)
            { }
            return escaped;
        }



        public static XmlDocument TryLoadXmlDocument(string xml)
        {
            var doc = new XmlDocument();
            if (!string.IsNullOrEmpty(xml))
            {
                try
                {
                    doc.LoadXml(xml);
                }
                catch
                {
                    xml = xml.Trim();
                    if (!xml.Substring(0, Header.Length).ToLowerInvariant().StartsWith(Header.ToLowerInvariant()))
                    {
                        xml = Header + "\r\n" + xml;
                    }
                    if (xml.Contains("<xi:include")) //try inject XInclude definition if one isn't present in the xml...
                    {
                        if (!xml.Contains("xmlns:xi=\"http://www.w3.org/2001/XInclude\""))
                        {
                            var idx = 0;
                            idx = xml.IndexOf('>', 0);
                            if (idx != -1) idx = xml.IndexOf('>', idx + 1);
                            if (idx != -1)
                            {
                                var x1 = xml.Substring(0, idx);
                                var x2 = xml.Substring(idx);
                                xml = x1 + " xmlns:xi=\"http://www.w3.org/2001/XInclude\"" + x2;
                            }
                            else
                            { }
                        }
                        else
                        { }
                    }
                    try
                    {
                        doc.LoadXml(xml);
                    }
                    catch //just fail silently for now and return null - calling code can check XML further if it wants
                    {
                        return null;
                    }
                }
            }
            return doc;
        }








        public static string GetStringAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return null;
            return node.Attributes[attribute]?.InnerText;
        }
        public static char GetCharAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return (char)0;
            string val = node.Attributes[attribute]?.InnerText;
            char c = (char)0;
            if (!string.IsNullOrEmpty(val))
            {
                c = val[0];
            }
            return c;
        }
        public static bool GetBoolAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return false;
            string val = node.Attributes[attribute]?.InnerText;
            bool b;
            bool.TryParse(val, out b);
            return b;
        }
        public static int GetIntAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            int i;
            int.TryParse(val, out i);
            return i;
        }
        public static long GetLongAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            long i;
            if (val?.StartsWith("0x") ?? false)
            {
                var subs = val.Substring(2);
                i = Convert.ToInt64(subs, 16);
            }
            else
            {
                long.TryParse(val, out i);
            }
            return i;
        }
        public static uint GetUIntAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            uint i;
            if (val?.StartsWith("0x") ?? false)
            {
                var subs = val.Substring(2);
                i = Convert.ToUInt32(subs, 16);
            }
            else
            {
                uint.TryParse(val, out i);
            }
            return i;
        }
        public static ulong GetULongAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            ulong i;
            if (val?.StartsWith("0x") ?? false)
            {
                var subs = val.Substring(2);
                i = Convert.ToUInt64(subs, 16);
            }
            else
            {
                ulong.TryParse(val, out i);
            }
            return i;
        }
        public static double GetDoubleAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            double d;
            double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out d);
            return d;
        }
        public static float GetFloatAttribute(XmlNode node, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.Attributes[attribute]?.InnerText;
            float f;
            FloatUtil.TryParse(val, out f);
            return f;
        }
        public static Vector2 GetVector2Attributes(XmlNode node, string x = "x", string y = "y")
        {
            float fx = GetFloatAttribute(node, x);
            float fy = GetFloatAttribute(node, y);
            return new Vector2(fx, fy);
        }
        public static Vector3 GetVector3Attributes(XmlNode node, string x = "x", string y = "y", string z = "z")
        {
            float fx = GetFloatAttribute(node, x);
            float fy = GetFloatAttribute(node, y);
            float fz = GetFloatAttribute(node, z);
            return new Vector3(fx, fy, fz);
        }
        public static Vector4 GetVector4Attributes(XmlNode node, string x = "x", string y = "y", string z = "z", string w = "w")
        {
            float fx = GetFloatAttribute(node, x);
            float fy = GetFloatAttribute(node, y);
            float fz = GetFloatAttribute(node, z);
            float fw = GetFloatAttribute(node, w);
            return new Vector4(fx, fy, fz, fw);
        }

        public static string GetChildInnerText(XmlNode node, string name)
        {
            if (node == null) return null;
            return node.SelectSingleNode(name)?.InnerText;
        }
        public static bool GetChildBoolInnerText(XmlNode node, string name)
        {
            if (node == null) return false;
            string val = node.SelectSingleNode(name)?.InnerText;
            bool b;
            bool.TryParse(val, out b);
            return b;
        }
        public static int GetChildIntInnerText(XmlNode node, string name)
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.InnerText;
            int i;
            int.TryParse(val, out i);
            return i;
        }
        public static float GetChildFloatInnerText(XmlNode node, string name)
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.InnerText;
            float f;
            FloatUtil.TryParse(val, out f);
            return f;
        }
        public static T GetChildEnumInnerText<T>(XmlNode node, string name) where T : struct
        {
            if (node == null) return new T();
            string val = node.SelectSingleNode(name)?.InnerText;
            return GetEnumValue<T>(val);
        }
        public static T GetEnumValue<T>(string val) where T : struct
        {
            if (string.IsNullOrEmpty(val))
            {
                return default;
            }
            //if (val.StartsWith("hash_"))
            //{
            //    //convert hash_12ABC to Unk_12345
            //    var substr = val.Substring(5);
            //    var uval = Convert.ToUInt32(substr, 16);
            //    val = "Unk_" + uval.ToString();
            //}
            T enumval;
            Enum.TryParse(val, out enumval);
            return enumval;
        }


        public static bool GetChildBoolAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return false;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            bool b;
            bool.TryParse(val, out b);
            return b;
        }
        public static int GetChildIntAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            int i;
            int.TryParse(val, out i);
            return i;
        }
        public static long GetChildLongAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            long i;
            long.TryParse(val, out i);
            return i;
        }
        public static uint GetChildUIntAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            uint i;
            if (val?.StartsWith("0x") ?? false)
            {
                var subs = val.Substring(2);
                i = Convert.ToUInt32(subs, 16);
            }
            else
            {
                uint.TryParse(val, out i);
            }
            return i;
        }
        public static ulong GetChildULongAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            ulong i;
            if (val?.StartsWith("0x") ?? false)
            {
                var subs = val.Substring(2);
                i = Convert.ToUInt64(subs, 16);
            }
            else
            {
                ulong.TryParse(val, out i);
            }
            return i;
        }
        public static float GetChildFloatAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            float f;
            FloatUtil.TryParse(val, out f);
            return f;
        }
        public static double GetChildDoubleAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return 0;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            double d;
            double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out d);
            return d;
        }
        public static string GetChildStringAttribute(XmlNode node, string name, string attribute = "value")
        {
            if (node == null) return string.Empty;
            string val = node.SelectSingleNode(name)?.Attributes[attribute]?.InnerText;
            return val;
        }
        public static Vector2 GetChildVector2Attributes(XmlNode node, string name, string x = "x", string y = "y")
        {
            float fx = GetChildFloatAttribute(node, name, x);
            float fy = GetChildFloatAttribute(node, name, y);
            return new Vector2(fx, fy);
        }
        public static Vector3 GetChildVector3Attributes(XmlNode node, string name, string x = "x", string y = "y", string z = "z")
        {
            float fx = GetChildFloatAttribute(node, name, x);
            float fy = GetChildFloatAttribute(node, name, y);
            float fz = GetChildFloatAttribute(node, name, z);
            return new Vector3(fx, fy, fz);
        }
        public static Vector4 GetChildVector4Attributes(XmlNode node, string name, string x = "x", string y = "y", string z = "z", string w = "w")
        {
            float fx = GetChildFloatAttribute(node, name, x);
            float fy = GetChildFloatAttribute(node, name, y);
            float fz = GetChildFloatAttribute(node, name, z);
            float fw = GetChildFloatAttribute(node, name, w);
            return new Vector4(fx, fy, fz, fw);
        }

        public static XmlElement GetChild(XmlElement element, string name)
        {
            return element.SelectSingleNode(name) as XmlElement;
        }

        public static XmlElement AddChild(XmlDocument doc, XmlNode node, string name)
        {
            XmlElement child = doc.CreateElement(name);
            node.AppendChild(child);
            return child;
        }
        public static XmlElement AddChildWithInnerText(XmlDocument doc, XmlNode node, string name, string innerText)
        {
            XmlElement child = AddChild(doc, node, name);
            child.InnerText = innerText;
            return child;
        }
        public static XmlElement AddChildWithAttribute(XmlDocument doc, XmlNode node, string name, string attributeName, string attributeValue)
        {
            XmlElement child = AddChild(doc, node, name);
            child.SetAttribute(attributeName, attributeValue);
            return child;
        }




        public static byte[] GetRawByteArray(XmlNode node, int fromBase = 16)
        {
            if (node == null) return new byte[0];
            var data = new List<byte>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = Convert.ToByte(str, fromBase);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static byte[] GetChildRawByteArray(XmlNode node, string name, int fromBase = 16)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawByteArray(cnode, fromBase);
        }
        public static byte[] GetChildRawByteArrayNullable(XmlNode node, string name, int fromBase = 16)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawByteArray(cnode, fromBase);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static ushort[] GetRawUshortArray(XmlNode node)
        {
            if (node == null) return new ushort[0];
            var data = new List<ushort>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = (ushort)0;
                    ushort.TryParse(str, out val);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static ushort[] GetChildRawUshortArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawUshortArray(cnode);
        }
        public static ushort[] GetChildRawUshortArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawUshortArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static uint[] GetRawUintArray(XmlNode node)
        {
            if (node == null) return new uint[0];
            var data = new List<uint>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = 0u;
                    uint.TryParse(str, out val);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static uint[] GetChildRawUintArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawUintArray(cnode);
        }
        public static uint[] GetChildRawUintArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawUintArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static ulong[] GetRawUlongArray(XmlNode node)
        {
            if (node == null) return new ulong[0];
            var data = new List<ulong>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    ulong val = 0u;
                    if (str?.StartsWith("0x") ?? false)
                    {
                        var subs = str.Substring(2);
                        val = Convert.ToUInt64(subs, 16);
                    }
                    else
                    {
                        var ok = ulong.TryParse(str, out val);
                        if (!ok)
                        { }
                    }
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static ulong[] GetChildRawUlongArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawUlongArray(cnode);
        }
        public static ulong[] GetChildRawUlongArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawUlongArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static sbyte[] GetRawSByteArray(XmlNode node, int fromBase = 16)
        {
            if (node == null) return new sbyte[0];
            var data = new List<sbyte>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = Convert.ToSByte(str, fromBase);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static sbyte[] GetChildRawSByteArray(XmlNode node, string name, int fromBase = 16)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawSByteArray(cnode, fromBase);
        }
        public static sbyte[] GetChildRawSByteArrayNullable(XmlNode node, string name, int fromBase = 16)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawSByteArray(cnode, fromBase);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static short[] GetRawShortArray(XmlNode node)
        {
            if (node == null) return new short[0];
            var data = new List<short>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = (short)0;
                    short.TryParse(str, out val);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static short[] GetChildRawShortArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawShortArray(cnode);
        }
        public static short[] GetChildRawShortArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawShortArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static int[] GetRawIntArray(XmlNode node)
        {
            if (node == null) return new int[0];
            var data = new List<int>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = 0;
                    int.TryParse(str, out val);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static int[] GetChildRawIntArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawIntArray(cnode);
        }
        public static int[] GetChildRawIntArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawIntArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static long[] GetRawLongArray(XmlNode node)
        {
            if (node == null) return new long[0];
            var data = new List<long>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    long val = 0;
                    //if (str?.StartsWith("0x") ?? false)
                    //{
                    //    var subs = str.Substring(2);
                    //    val = Convert.ToInt64(subs, 16);
                    //}
                    //else
                    {
                        var ok = long.TryParse(str, out val);
                        if (!ok)
                        { }
                    }
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static long[] GetChildRawLongArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawLongArray(cnode);
        }
        public static long[] GetChildRawLongArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawLongArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static bool[] GetRawBoolArray(XmlNode node)
        {
            if (node == null) return new bool[0];
            var data = new List<bool>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                if (!string.IsNullOrEmpty(split[i]))
                {
                    var str = split[i];
                    if (string.IsNullOrEmpty(str)) continue;
                    var val = false;
                    bool.TryParse(str, out val);
                    data.Add(val);
                }
            }
            return data.ToArray();
        }
        public static bool[] GetChildRawBoolArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawBoolArray(cnode);
        }
        public static bool[] GetChildRawBoolArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawBoolArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static double[] GetRawDoubleArray(XmlNode node)
        {
            if (node == null) return new double[0];
            var items = new List<double>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");//node.InnerText.Split('\n');// 
            for (int i = 0; i < split.Length; i++)
            {
                var s = split[i]?.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                //var f = FloatUtil.Parse(s);
                if (!double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
                { }
                items.Add(d);
            }
            return items.ToArray();
        }
        public static double[] GetChildRawDoubleArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawDoubleArray(cnode);
        }
        public static double[] GetChildRawDoubleArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawDoubleArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static float[] GetRawFloatArray(XmlNode node)
        {
            if (node == null) return new float[0];
            var items = new List<float>();
            var split = Regex.Split(node.InnerText, @"[\s\r\n\t]");//node.InnerText.Split('\n');// 
            for (int i = 0; i < split.Length; i++)
            {
                var s = split[i]?.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                var f = FloatUtil.Parse(s);
                items.Add(f);
            }
            return items.ToArray();
        }
        public static float[] GetChildRawFloatArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawFloatArray(cnode);
        }
        public static float[] GetChildRawFloatArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawFloatArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static Vector2[] GetRawVector2Array(XmlNode node)
        {
            if (node == null) return new Vector2[0];
            float x = 0f;
            float y = 0f;
            var items = new List<Vector2>();
            var split = node.InnerText.Split('\n');// Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                var s = split[i]?.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                var split2 = s.Split(',');// Regex.Split(s, @"[\s\t]");
                int c = 0;
                x = 0f; y = 0f;
                for (int n = 0; n < split2.Length; n++)
                {
                    var ts = split2[n]?.Trim();
                    if (string.IsNullOrEmpty(ts)) continue;
                    var f = FloatUtil.Parse(ts);
                    switch (c)
                    {
                        case 0: x = f; break;
                        case 1: y = f; break;
                            //case 2: z = f; break;
                    }
                    c++;
                }
                if (c >= 2)
                {
                    var val = new Vector2(x, y);
                    items.Add(val);
                }
            }

            return items.ToArray();
        }
        public static Vector2[] GetChildRawVector2Array(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawVector2Array(cnode);
        }

        public static Vector3[] GetRawVector3Array(XmlNode node)
        {
            if (node == null) return new Vector3[0];
            float x = 0f;
            float y = 0f;
            float z = 0f;
            var items = new List<Vector3>();
            var split = node.InnerText.Split('\n');// Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                var s = split[i]?.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                var split2 = s.Split(',');// Regex.Split(s, @"[\s\t]");
                int c = 0;
                x = 0f; y = 0f;
                for (int n = 0; n < split2.Length; n++)
                {
                    var ts = split2[n]?.Trim();
                    if (string.IsNullOrEmpty(ts)) continue;
                    var f = FloatUtil.Parse(ts);
                    switch (c)
                    {
                        case 0: x = f; break;
                        case 1: y = f; break;
                        case 2: z = f; break;
                    }
                    c++;
                }
                if (c >= 3)
                {
                    var val = new Vector3(x, y, z);
                    items.Add(val);
                }
            }

            return items.ToArray();
        }
        public static Vector3[] GetChildRawVector3Array(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawVector3Array(cnode);
        }
        public static Vector3[] GetChildRawVector3ArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawVector3Array(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static Vector4[] GetRawVector4Array(XmlNode node)
        {
            if (node == null) return new Vector4[0];
            float x = 0f;
            float y = 0f;
            float z = 0f;
            float w = 0f;
            var items = new List<Vector4>();
            var split = node.InnerText.Split('\n');// Regex.Split(node.InnerText, @"[\s\r\n\t]");
            for (int i = 0; i < split.Length; i++)
            {
                var s = split[i]?.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                var split2 = s.Split(',');// Regex.Split(s, @"[\s\t]");
                int c = 0;
                x = 0f; y = 0f;
                for (int n = 0; n < split2.Length; n++)
                {
                    var ts = split2[n]?.Trim();
                    if (string.IsNullOrEmpty(ts)) continue;
                    var f = FloatUtil.Parse(ts);
                    switch (c)
                    {
                        case 0: x = f; break;
                        case 1: y = f; break;
                        case 2: z = f; break;
                        case 3: w = f; break;
                    }
                    c++;
                }
                if (c >= 4)
                {
                    var val = new Vector4(x, y, z, w);
                    items.Add(val);
                }
            }

            return items.ToArray();
        }
        public static Vector4[] GetChildRawVector4Array(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetRawVector4Array(cnode);
        }
        public static Vector4[] GetChildRawVector4ArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            var arr = GetRawVector4Array(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }

        public static Matrix4x4 GetMatrix(XmlNode node)
        {
            if (node == null) return Matrix4x4.Identity;
            var arr = GetRawFloatArray(node);
            if (arr == null || arr.Length != 16) return Matrix4x4.Identity;
            return Matrix4x4Ext.FromArray(arr);
        }
        public static Matrix4x4 GetChildMatrix(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetMatrix(cnode);
        }


        public static JenkHash[] GetHashItemArray(XmlNode node)
        {
            var inodes = node.SelectNodes("Item");
            if (inodes.Count == 0) inodes = node.SelectNodes("item");
            var hashlist = new List<JenkHash>();
            foreach (XmlNode inode in inodes)
            {
                if (inode is XmlElement ielem)
                {
                    hashlist.Add(new JenkHash(ielem.InnerText));
                    JenkIndex.Ensure(ielem.InnerText, "XML");
                }
            }
            return hashlist.ToArray();
        }
        public static string[] GetStringItemArray(XmlNode node)
        {
            var inodes = node.SelectNodes("Item");
            if (inodes.Count == 0) inodes = node.SelectNodes("item");
            var strlist = new List<string>();
            foreach (XmlNode inode in inodes)
            {
                if (inode is XmlElement ielem)
                {
                    strlist.Add(ielem.InnerText);
                }
            }
            return strlist.ToArray();
        }
        public static string[] GetChildStringItemArray(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            return GetStringItemArray(cnode);
        }
        public static string[] GetChildStringItemArrayNullable(XmlNode node, string name)
        {
            var cnode = node.SelectSingleNode(name);
            if (cnode == null) return null;
            var arr = GetStringItemArray(cnode);
            return arr != null && arr.Length > 0 ? arr : null;
        }


    }
}
