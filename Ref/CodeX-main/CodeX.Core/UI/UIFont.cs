using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{
    public class UIFont
    {
        public string Family;
        public float Size;//point size
        public bool Bold;
        public bool Italic;
        public byte[] FileData;

        public int LogicalPixelsY;//eg 96, pixels per logical inch along the screen height
        public int DotsPerInch = 72;//default dpi setting
        public int LineHeight;//in pixels
        public int Weight;//400 normal, 700 bold
        public TEXTMETRIC TextMetrics;
        public UnicodeRange[] UnicodeRanges;
        public int UnicodeCharCount;
        public Dictionary<uint, int> KerningPairs;
        public Glyph[] Glyphs;
        public int[] GlyphIndices;//map from character code to the Glyphs array
        public byte[] SourceData;//raw glyph data extracted from GetGlyphOutline 
        public bool SourceMono;//whether to use monochrome source data, for distance fields generation
        public bool SourceCurves;//whether to use glyph curves data instead of bitmaps
        public int DistanceFieldSpread;//number of pixels range for distance fields generation
        public int TextureSize;//size of the font texture
        public Texture Texture;

        public string FullName => $"{Family} {Size}pt{(Bold ? " bold" : "")}{(Italic ? " italic" : "")}";
        public string SourceStr => (FileData == null) ? "system" : "custom";
        public string CacheFileName => $"CodeX.Fonts.{Family.Replace(" ","")}{Size}{(Bold ? " b" : "")}{(Italic ? " i" : "")}.cxf";

        public static Setting FullUnicodeSetting = Settings.Register("UI.Fonts.FullUnicode", SettingType.Bool, false, true);
        public static Setting DefaultFontSetting = Settings.Register("UI.Fonts.Default", SettingType.String, "Segoe UI", true);
        public static Setting DefaultFontSizeSetting = Settings.Register("UI.Fonts.DefaultSize", SettingType.Float, 10.0f, true);
        public static Setting DefaultFontSizeLargeSetting = Settings.Register("UI.Fonts.DefaultSizeLarge", SettingType.Float, 24.0f, true);
        public static Setting DefaultFontSizeMediumSetting = Settings.Register("UI.Fonts.DefaultSizeMedium", SettingType.Float, 16.0f, true);
        public static UIFont SmallFont = new UIFont(DefaultFontSetting.GetString(), DefaultFontSizeSetting.GetFloat());
        public static UIFont LargeFont = new UIFont(DefaultFontSetting.GetString(), DefaultFontSizeLargeSetting.GetFloat());
        public static UIFont MediumFont = new UIFont(DefaultFontSetting.GetString(), DefaultFontSizeMediumSetting.GetFloat());



        public UIFont(string family, float size, bool bold = false, bool italic = false, byte[] fileData = null)
        {
            Family = family;
            Size = size;
            Bold = bold;
            Italic = italic;
            FileData = fileData;
            Init();
        }



        private void Init()
        {
            if (LoadCXF()) return;

            var hdc = CreateCompatibleDC(0);
            if (hdc == 0) throw new Exception("Couldn't create compatible DC for loading fonts.");

            LogicalPixelsY = GetDeviceCaps(hdc, 90);//90=LOGPIXELSY
            LineHeight = -(int)Math.Round((double)(Size * LogicalPixelsY) / DotsPerInch);//MulDiv... 72dpi
            Weight = Bold ? 700 : 400;
            SourceMono = true;
            SourceCurves = true;
            DistanceFieldSpread = (int)Math.Round(LineHeight / -8.0f);

            var hfont = LoadFont(hdc);
            var ok = false;
            if (hfont != 0)
            {
                var oldfont = SelectObject(hdc, hfont);
                if (GetTextMetrics(hdc, out TextMetrics))
                {
                    if (LoadUnicodeRanges(hdc))
                    {
                        if (LoadKerningPairs(hdc))
                        {
                            ok = LoadGlyphs(hdc);
                        }
                    }
                }
                SelectObject(hdc, oldfont);//this probably isn't necessary since we're about to delete the DC
                DeleteObject(hfont);
            }

            var deletedhdc = DeleteDC(hdc);
            if (deletedhdc == false) throw new Exception("Couldn't delete compatible DC for loading fonts.");


            if (ok == false)
            {
                throw new Exception("Couldn't load " + SourceStr + " font " + FullName);
            }


            LayoutGlyphs();

            if (SourceCurves)
            {
                ProcessGlyphCurves();
            }
            else
            {
                ProcessGlyphBitmaps();
            }


            SourceData = null;//this is only used while loading.

            SaveCXF();
        }


        private bool LoadCXF()
        {
            var data = StartupUtil.LoadData(CacheFileName);
            if (data == null) return false;

            using (var ms = new MemoryStream(data))
            {
                var br = new DataReader(ms);

                var version = br.ReadUInt32();
                if (version != 0xCF000001) return false;//codex font v1
                LogicalPixelsY = br.ReadInt32();
                LineHeight = br.ReadInt32();
                Weight = br.ReadInt32();
                TextMetrics = br.ReadStruct<TEXTMETRIC>();
                UnicodeRanges = br.ReadStructArray<UnicodeRange>();
                UnicodeCharCount = br.ReadInt32();
                var kpc = br.ReadInt32();
                KerningPairs = new Dictionary<uint, int>();
                for (int i = 0; i < kpc; i++)
                {
                    var k = br.ReadUInt32();
                    var v = br.ReadInt32();
                    KerningPairs[k] = v;
                }
                Glyphs = br.ReadStructArray<Glyph>();
                GlyphIndices = br.ReadStructArray<int>();
                SourceMono = br.ReadBoolean();
                SourceCurves = br.ReadBoolean();
                DistanceFieldSpread = br.ReadInt32();
                TextureSize = br.ReadInt32();
                var texdata = br.ReadBytes(TextureSize * TextureSize);
                CreateTexture(texdata);
            }

            return true;
        }

        private void SaveCXF()
        {
            using (var ms = new MemoryStream())
            {
                var bw = new DataWriter(ms);
                
                bw.Write(0xCF000001);//codex font v1
                bw.Write(LogicalPixelsY);
                bw.Write(LineHeight);
                bw.Write(Weight);
                bw.WriteStruct(TextMetrics);
                bw.WriteStructArray(UnicodeRanges);
                bw.Write(UnicodeCharCount);
                bw.Write(KerningPairs.Count);
                foreach (var kvp in KerningPairs)
                {
                    bw.Write(kvp.Key);
                    bw.Write(kvp.Value);
                }
                bw.WriteStructArray(Glyphs);
                bw.WriteStructArray(GlyphIndices);
                bw.Write(SourceMono);
                bw.Write(SourceCurves);
                bw.Write(DistanceFieldSpread);
                bw.Write(TextureSize);
                bw.Write(Texture.Data);

                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);

                StartupUtil.SaveData(CacheFileName, buf);
            }
        }


        private IntPtr LoadFont(IntPtr hdc)
        {
            if (FileData == null)
            {
                var outprecis = 0u;// 6u;//OUT_RASTER_PRECIS
                var quality = 0u;// 3u;//NONANTIALIASED_QUALITY
                return CreateFont(LineHeight, 0, 0, 0, Weight, Italic ? 1u : 0, 0, 0, 0, outprecis, 0, quality, 0, Family);
            }
            else
            {
                //TODO: load font from FileData
                return IntPtr.Zero;
            }
        }

        private bool LoadUnicodeRanges(IntPtr hdc)
        {
            var urdatasize = GetFontUnicodeRanges(hdc, IntPtr.Zero);
            var urglyphset = Marshal.AllocHGlobal((int)urdatasize);
            var urglyphsok = GetFontUnicodeRanges(hdc, urglyphset);
            var ursetcount = Marshal.ReadInt32(urglyphset, 12);
            UnicodeCharCount = 0;
            UnicodeRanges = new UnicodeRange[ursetcount];
            for (var i = 0; i < ursetcount; i++)
            {
                ref var u = ref UnicodeRanges[i];
                u.Low = (ushort)Marshal.ReadInt16(urglyphset, 16 + i * 4);
                u.Count = (ushort)Marshal.ReadInt16(urglyphset, 18 + i * 4);
                u.High = (ushort)(u.Low + u.Count - 1);
                UnicodeCharCount += u.Count;
            }
            Marshal.FreeHGlobal(urglyphset);
            return (urglyphsok == urdatasize);
        }

        private bool LoadKerningPairs(IntPtr hdc)
        {
            var kpcount = GetKerningPairs(hdc, 0, null);
            var kparray = new KERNINGPAIR[kpcount];
            var kpsetok = GetKerningPairs(hdc, kpcount, kparray);

            KerningPairs = new Dictionary<uint, int>();
            for (var i = 0; i < kpcount; i++)
            {
                ref var kp = ref kparray[i];
                if (kp.KernAmount != 0)
                {
                    KerningPairs[kp.Key] = kp.KernAmount;
                }
            }

            return (kpsetok == kpcount);
        }

        private bool LoadGlyphs(IntPtr hdc)
        {
            var ok = true;
            var maxchar = FullUnicodeSetting.GetBool() ? 0xFFFF : 0x4FF;// 0x1FFF;//optimise this?
            var format = SourceCurves ? 2u : SourceMono ? 1u : 6u;//GGO_BITMAP=1, GGO_NATIVE=2, GGO_GRAY8_BITMAP=6
            var mat = new MAT2();
            mat.eM11.value = 1;
            mat.eM22.value = 1;
            var totalsize = 0u;
            var glyphs = new List<Glyph>();
            foreach (var ur in UnicodeRanges)
            {
                if (ur.Low > maxchar) continue;
                for (var i = ur.Low; i <= ur.High; i++)
                {
                    var g = new Glyph();
                    var size = GetGlyphOutline(hdc, i, format, out g.Metrics, 0, 0, ref mat);
                    g.Index = i;
                    g.Char = (char)i;
                    g.Width = g.Metrics.gmBlackBoxX;
                    g.Height = g.Metrics.gmBlackBoxY;
                    g.Origin = g.Metrics.gmptGlyphOrigin.Vector * new Vector2(-1, 1);
                    g.DataSize = size;
                    g.DataOffset = totalsize;
                    glyphs.Add(g);
                    totalsize += size;
                    if (i >= maxchar) break;
                }
            }
            Glyphs = glyphs.ToArray();
            GlyphIndices = new int[0x10000];//[maxchar + 1];
            Array.Fill(GlyphIndices, -1);
            var srcdata = Marshal.AllocHGlobal((int)totalsize);
            for (var n = 0; n < Glyphs.Length; n++)
            {
                ref var g = ref Glyphs[n];
                var i = g.Index;
                GlyphIndices[i] = n;
                if (g.DataSize > 0)
                {
                    var dptr = srcdata + (nint)g.DataOffset;
                    var size = GetGlyphOutline(hdc, i, format, out _, g.DataSize, dptr, ref mat);
                    if (size != g.DataSize)
                    { ok = false; break; }
                }
            }
            SourceData = new byte[totalsize];
            Marshal.Copy(srcdata, SourceData, 0, (int)totalsize);
            Marshal.FreeHGlobal(srcdata);

            return ok;
        }

        private void LayoutGlyphs()
        {
            //find positions in the texture for each glyph, and determine the required texture size

            var gc = Glyphs.Length;
            var order = new List<int>(gc);
            for (int i = 0; i < gc; i++) order.Add(i);
            order.Sort((a, b) => Glyphs[b].Height.CompareTo(Glyphs[a].Height));//put big glyphs first

            var pad1 = DistanceFieldSpread;
            var pad2 = pad1 * 2;
            var pad21 = pad2 + 1;//includes extra 1px spacing between glyphs
            var s = 512;
            while (true)
            {
                var sizeok = true;
                var rowheight = 0;
                var cursorx = 1;//start with a 1px border
                var cursory = 1;
                for (int i = 0; i < gc; i++)
                {
                    ref var g = ref Glyphs[order[i]];
                    var gwidth = g.Width + pad21;
                    var gheight = g.Height + pad21;
                    if ((cursorx + gwidth) > s)//no room on this row, start a new row
                    {
                        cursory += rowheight;
                        cursorx = 1;
                        rowheight = 0;
                    }
                    if (gheight > rowheight)
                    {
                        rowheight = gheight;
                        if ((cursory + rowheight) > s)//can't fit all the glyphs in this texture. need to try again with a bigger size!
                        {
                            s *= 2;
                            sizeok = false;
                            break;
                        }
                    }
                    g.PosX = cursorx;
                    g.PosY = cursory;
                    g.SizeX = g.Width + pad2;
                    g.SizeY = g.Height + pad2;
                    cursorx += gwidth;
                }
                if (sizeok) break;
            }

            var si = 1.0f / s;
            for (int i = 0; i < gc; i++)
            {
                ref var g = ref Glyphs[i];
                g.PosUV = new Vector2(si * g.PosX, si * g.PosY);
                g.SizeUV = new Vector2(si * g.SizeX, si * g.SizeY);
            }

            TextureSize = s;

        }

        private void ProcessGlyphBitmaps()
        {
            var size = TextureSize;
            var datasize = size * size;

            var data1 = new byte[datasize];//convert the source data into A8 format
            var pad1 = DistanceFieldSpread;
            for (int i = 0; i < Glyphs.Length; i++)
            {
                ref var g = ref Glyphs[i];
                if (g.DataSize <= 0) continue;
                var x = g.PosX + pad1;
                var y = g.PosY + pad1;
                var w = g.Width;
                var h = g.Height;
                var o = (int)g.DataOffset;
                var strpad = SourceMono ? 32 : 4;//how many pixels to pad out to
                var strdiv = SourceMono ? 8 : 1;//how many pixels per byte
                var stride = (w + ((strpad - (w % strpad)) % strpad)) / strdiv;
                for (var py = 0; py < h; py++)
                {
                    var doff = (y + py) * size + x;
                    var soff = o + (py * stride);
                    for (var px = 0; px < w; px++)
                    {
                        var od = doff + px;
                        var os = soff + (SourceMono ? (px / 8) : px);
                        var pb = SourceData[os];
                        var pv = SourceMono ?
                            (byte)(((pb >> (7 - (px % 8))) & 1) * 255) :
                            (byte)((pb / 64.0f) * 255.0f);
                        //var pv = (byte)(pb > 32 ? 255 : 0);//turn 8bpp greyscale into mono
                        data1[od] = pv;
                    }
                }
            }

            var data2 = new byte[datasize];//generate the distance field data
            var maxp = size - 1;
            var maxd = pad1 + 1.0f;
            var k = new Vector2I[pad1][];//pixel offset to each sampling point
            var kd = new float[pad1][];//distance to each sampling point
            for (int i = 0; i < pad1; i++)//generate a sampling kernel (x/y offsets from center pixel)
            {
                var j = i + 1;
                var n = j * 8;
                var a = new Vector2I[n];
                var ad = new float[n];
                k[i] = a;
                kd[i] = ad;
                var nj = -j;
                var kx = nj;
                var ky = nj;
                for (int l = 0; l < n; l++)
                {
                    a[l] = new Vector2I(kx, ky);
                    ad[l] = a[l].ToVector2().Length();
                    if (ky == nj)
                    {
                        if (kx < j) kx++;
                        else ky++;
                    }
                    else if (kx == j)
                    {
                        if (ky < j) ky++;
                        else kx--;
                    }
                    else if (ky == j)
                    {
                        if (kx > nj) kx--;
                        else ky--;
                    }
                    else if (kx == nj)
                    {
                        if (ky > nj) ky--;
                    }
                }
            }
            for (int i = 0; i < datasize; i++)//use the generated kernel to find the distance to the nearest opposite
            {
                var src = data1[i];
                var x = (i % size);
                var y = (i / size);
                var nearest = maxd;
                for (var ki = 0; ki < pad1; ki++)
                {
                    var a = k[ki];
                    var ad = kd[ki];
                    if (nearest <= (ki + 1)) break;//don't continue with another ring if a closer hit was found
                    for (var kj = 0; kj < a.Length; kj++)
                    {
                        var d = ad[kj];
                        if (d > nearest) continue;
                        ref var ko = ref a[kj];
                        var kx = x + ko.X;
                        if (kx < 0) continue;
                        if (kx > maxp) continue;
                        var ky = y + ko.Y;
                        if (ky < 0) continue;
                        if (ky > maxp) continue;
                        var o = ky * size + kx;
                        var smp = data1[o];
                        var hit = smp != src;
                        if (hit)
                        {
                            nearest = d;
                        }
                    }
                }
                if (nearest <= pad1)
                {
                    var d = (src != 0) ? nearest : -nearest;
                    var dn = FloatUtil.Saturate((d + pad1) / (pad1 * 2));
                    data2[i] = (byte)(dn * 255.0f);
                }
                else
                {
                    data2[i] = (src != 0) ? (byte)255 : (byte)0;
                }
            }



            //CreateTexture(data1);
            CreateTexture(data2);

        }

        private void ProcessGlyphCurves()
        {
            int phsize = BufferUtil.GetStructSize<TTPOLYGONHEADER>();
            int chsize = BufferUtil.GetStructSize<TTPOLYCURVEHEADER>();
            int pfsize = BufferUtil.GetStructSize<POINTFX>();

            var polygons = new List<GlyphPolygon>();
            var lines = new List<GlyphLine>();

            for (int i = 0; i < Glyphs.Length; i++)//extract native glyph data into a more readable format
            {
                ref var g = ref Glyphs[i];
                if (g.DataSize <= 0) continue;

                g.PolygonIndex = polygons.Count;
                g.PolygonCount = 0;

                var offset = (int)g.DataOffset;
                var endoff = offset + (int)g.DataSize;
                while (offset < endoff)
                {
                    var ph = BufferUtil.ReadStruct<TTPOLYGONHEADER>(SourceData, offset);
                    var polyend = offset + ph.cb;
                    offset += phsize;
                    if (ph.dwType != 24) { }//TT_POLYGON_TYPE

                    var poly = new GlyphPolygon();
                    poly.LineIndex = lines.Count;

                    var startpos = ph.pfxStart.Vector;
                    var curpos = startpos;
                    while (offset < polyend)
                    {
                        var ch = BufferUtil.ReadStruct<TTPOLYCURVEHEADER>(SourceData, offset);
                        offset += chsize;
                        switch (ch.wType)
                        {
                            case 1: //TT_PRIM_LINE
                                for (var p = 0; p < ch.cpfx; p++)
                                {
                                    var pf = BufferUtil.ReadStruct<POINTFX>(SourceData, offset);
                                    offset += pfsize;
                                    var pv = pf.Vector;
                                    if (pv != curpos)
                                    {
                                        lines.Add(new GlyphLine() { P1 = curpos, P2 = pv });
                                        poly.LineCount++;
                                        curpos = pv;
                                    }
                                }
                                break;
                            case 2: //TT_PRIM_QSPLINE
                                var pmax = ch.cpfx - 2;
                                for (var p = 0; p <= pmax; p++)
                                {
                                    var pfc = BufferUtil.ReadStruct<POINTFX>(SourceData, offset).Vector;
                                    var pfn = BufferUtil.ReadStruct<POINTFX>(SourceData, offset + pfsize).Vector;
                                    offset += pfsize;
                                    var polydetail = 1.0f;
                                    var p1 = curpos;
                                    var p2 = pfc;
                                    var p3 = (p < pmax) ? ((pfc + pfn) * 0.5f) : pfn;
                                    var clen = (p2 - p1).Length() + (p3 - p2).Length();
                                    var lc = Math.Max((int)(clen * polydetail), 1);
                                    for (var l = 1; l <= lc; l++)
                                    {
                                        var t = (float)l / lc;
                                        var pv = LineMath.QuadraticBezier(t, p1, p2, p3);
                                        if (pv != curpos)
                                        {
                                            lines.Add(new GlyphLine() { P1 = curpos, P2 = pv });
                                            poly.LineCount++;
                                            curpos = pv;
                                        }
                                    }
                                }
                                offset += pfsize;
                                break;
                            case 3: break;//TT_PRIM_CSPLINE - not used?
                            default: break;
                        }
                    }

                    if (startpos != curpos)
                    {
                        lines.Add(new GlyphLine() { P1 = curpos, P2 = startpos });//close the loop
                        poly.LineCount++;
                    }

                    polygons.Add(poly);
                    g.PolygonCount++;
                }
            }


            var size = TextureSize;
            var datasize = size * size;
            var data = new byte[datasize];
            var pad1 = DistanceFieldSpread;
            var pad2 = pad1 * 2;
            var maxd = pad2 + 1.0f;
            Parallel.For(0, Glyphs.Length, i => 
            { 
                //create distance field from glyph polygons
                ref var g = ref Glyphs[i];
                if (g.DataSize <= 0) return;// continue;
                if (g.PolygonCount <= 0) return;// continue;

                var pc = g.PolygonCount;
                var pi = g.PolygonIndex;
                var gx = g.PosX;
                var gy = g.PosY;
                var gox = g.Metrics.gmptGlyphOrigin.x;
                var goy = g.Metrics.gmptGlyphOrigin.y;
                var w = g.Width + pad2;
                var h = g.Height + pad2;
                for (var y = 0; y < h; y++)
                {
                    var py = goy - y - 1 + pad1;
                    var ty = y + gy;
                    for (var x = 0; x < w; x++)
                    {
                        var px = x + gox - pad1;
                        var tx = x + gx;
                        var s = new Vector2(px + 0.5f, py + 0.5f);//sample coord in glyph space, offset by half pixel to make small fonts crisp
                        var o = ty * size + tx;//texture data offset for this pixel
                        var d = maxd;
                        var winding = 0;//to determine if this point is inside or outside the glyph, nonzero winding is inside
                        for (var p = 0; p < pc; p++)
                        {
                            var poly = polygons[pi + p];
                            var lc = poly.LineCount;
                            var li = poly.LineIndex;
                            for (var l = 0; l < lc; l++)
                            {
                                var line = lines[li + l];
                                d = Math.Min(d, LineMath.DistanceFieldTest(s, line.P1, line.P2, out var wind));
                                winding += wind;
                            }
                        }

                        d = (winding != 0) ? d : -d;
                        var dn = FloatUtil.Saturate((d + pad1) / pad2);
                        data[o] = (byte)(dn * 255.0f);
                    }
                }
            });

            CreateTexture(data);

        }

        private void CreateTexture(byte[] data)
        {
            var size = (ushort)TextureSize;
            var t = new Texture();
            t.Sampler = TextureSampler.LinearClamp;
            t.Format = TextureFormat.A8;
            t.Width = size;
            t.Height = size;
            t.Stride = size;
            t.MipLevels = 1;
            t.Data = data;
            t.Name = FullName;
            Texture = t;

        }


        private int GetGlyphIndex(int ci)
        {
            if (ci < 0) return -1;
            if (ci >= GlyphIndices.Length)
            {
                ci = TextMetrics.tmDefaultChar;
                if (ci >= GlyphIndices.Length) return -1;
            }
            var gi = GlyphIndices[ci];
            if (gi < 0) return -1;
            if (gi >= Glyphs.Length) return -1;
            return gi;
        }

        public int GetBaselineOffset(UIFont relativeTo)
        {
            //returns an offset (from the top) for this font to use relative to another, to align baselines of different fonts
            return relativeTo.TextMetrics.tmAscent - TextMetrics.tmAscent;
        }


        public int GetChars(UIText control, UIChar[] output)
        {
            var r = LayoutChars(control.Text, output, control.TextAlign, control.Size.XY() - control.TextOffset - control.TextRightPadding, control.TextWrap, control.TextOverflow, control.TextAutoEllipsis);
            return r.CharCount;
        }


        public Mesh GetText3D(string text, Colour colour, float shadow, Vector2? maxsize = null, Matrix3x4? xform = null, float scale = 1.0f, Vector2? textThresh = null)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var buf = new UIChar[text.Length];
            var align = maxsize.HasValue ? UITextAlign.Center : UITextAlign.Left;
            var maxvec = maxsize.HasValue ? maxsize.Value : Vector2.Zero;
            var wrapping = maxsize.HasValue;
            var overflow = !maxsize.HasValue;
            var autoellipsis = false;
            var r = LayoutChars(text, buf, align, maxvec, wrapping, overflow, autoellipsis);

            var scaling = scale * 0.01f;//assume 1px=1cm by default
            var thresh = textThresh.HasValue ? textThresh.Value : new Vector2(0.45f, 0.55f);//default thresholds
            var sthresh = new Vector2(0.25f, 0.45f);//default shadow thresholds
            var soff = new Vector2(1.0f, -1.0f) * scaling;//default offset for shadow
            var scol = new Colour(0, 0, 0, FloatUtil.Saturate(shadow));//colour to use for shadow chars
            var szbias = -0.01f;//shadow depth bias, avoid zfighting shadow with text

            var cc = r.CharCount;
            var vc = cc * 4;
            var verts = new Text3DVertex[vc];
            for (int i = 0; i < cc; i++)
            {
                ref var c = ref buf[i];
                var vi = i * 4;
                var p0 = c.PosXY;
                var p1 = c.PosXY + new Vector2(0, c.SizeXY.Y);
                var p2 = c.PosXY + new Vector2(c.SizeXY.X, 0);
                var p3 = c.PosXY + c.SizeXY;
                var u0 = c.PosUV;
                var u1 = c.PosUV + new Vector2(0, c.SizeUV.Y);
                var u2 = c.PosUV + new Vector2(c.SizeUV.X, 0);
                var u3 = c.PosUV + c.SizeUV;
                verts[vi + 0] = new Text3DVertex(new Vector4(p0 * scaling, 0, 1), Vector3.UnitZ, colour, u0, thresh);
                verts[vi + 1] = new Text3DVertex(new Vector4(p1 * scaling, 0, 1), Vector3.UnitZ, colour, u1, thresh);
                verts[vi + 2] = new Text3DVertex(new Vector4(p2 * scaling, 0, 1), Vector3.UnitZ, colour, u2, thresh);
                verts[vi + 3] = new Text3DVertex(new Vector4(p3 * scaling, 0, 1), Vector3.UnitZ, colour, u3, thresh);
            }
            for (int i = 0; i < vc; i++)
            {
                ref var v = ref verts[i];
                v.Position.Y = -v.Position.Y;
            }
            if (shadow > 0.0f)
            {
                var svc = vc * 2;
                var sverts = new Text3DVertex[svc];
                Array.Copy(verts, 0, sverts, 0, vc); 
                Array.Copy(verts, 0, sverts, vc, vc); 
                for (int i = 0; i < vc; i++)
                {
                    ref var v = ref sverts[i];
                    v.Position += new Vector4(soff, szbias, 0);
                    v.Colour = scol;
                    v.TextThresh = sthresh;
                }
                cc *= 2;
                vc = svc;
                verts = sverts;
            }
            if (xform.HasValue)
            {
                for (int i = 0; i < vc; i++)
                {
                    ref var v = ref verts[i];
                    var p = v.Position.XYZ();
                    var w = v.Position.W;
                    var n = v.Normal;
                    v.Position = new Vector4(xform.Value.Transform(p), w);
                    v.Normal = xform.Value.Rotate(n);
                }
            }

            var ic = cc * 6;
            var inds = new ushort[ic];
            for (var i = 0; i < cc; i++)
            {
                var i4 = i * 4;
                var i6 = i * 6;
                inds[i6 + 0] = (ushort)(i4 + 0);
                inds[i6 + 1] = (ushort)(i4 + 1);
                inds[i6 + 2] = (ushort)(i4 + 2);
                inds[i6 + 3] = (ushort)(i4 + 2);
                inds[i6 + 4] = (ushort)(i4 + 1);
                inds[i6 + 5] = (ushort)(i4 + 3);
            }

            var mesh = new Mesh();
            mesh.Name = text;
            mesh.SetCoreShader<Text3DShader>(ShaderBucket.Alpha1);
            mesh.VertexLayout = new VertexLayout("PNCTT");
            mesh.VertexStride = mesh.VertexLayout.Stride;
            mesh.VertexData = BufferUtil.GetByteArray(verts);
            mesh.VertexCount = vc;
            mesh.Indices = inds;
            mesh.Textures = new[] { Texture };
            mesh.UpdateBounds();
            var inputs = mesh.Shader.CreateShaderInputs();
            inputs.SetFloat4(0x25E1FDAD, new Vector4(1, 1, 1, 1));//"TextColourTint"
            inputs.SetFloat4(0xB7683B34, new Vector4(0, 0, 1, 0));//"TextSurfaceParams"//smoothness, metallicity, AO
            inputs.SetFloat4(0x6ECE3A2B, new Vector4(1, 0, 0.8f, 0));//"TextSurfaceIrradiance"//ambient 1, ambient 2, emissive
            mesh.ShaderInputs = inputs;

            return mesh;
        }

        public TextLayoutResult LayoutChars(string t, UIChar[] output, UITextAlign align, Vector2 maxsize, bool usewrapping, bool canoverflow, bool autoellipsis, UICharLayoutInfo[] outinfo = null)
        {
            var result = new TextLayoutResult();
            if (string.IsNullOrEmpty(t)) return result;
            if (GlyphIndices == null) return result;
            if (Glyphs == null) return result;
            var maxc = output?.Length ?? t.Length;
            var pad1 = DistanceFieldSpread;
            var posOffset = new Vector2(-pad1);
            var p = new Vector2(0, TextMetrics.tmAscent);
            var pmin = p;//used to calculate the final layout size
            var pmax = p;
            var n = 0;//output index
            var lastci = 0;//previous character index, for kerning purposes
            var spacei = 0;//input index of char after last space char
            var spacen = 0;//output index of char after last space char
            var spacex = 0f;//x position of start of last space char
            var linen = 0;//output index of char after last line break
            var linewc = 0;//line word count, to avoid infinite loops on wrapping
            var lineidx = 0;//index of current line
            var dotgi = Math.Max(0, GetGlyphIndex('.'));
            var dotw = Glyphs[dotgi].Metrics.gmCellIncX;
            var ellipsw = dotw * 3;//total width of ellipsis
            var ellipi = 0;//input index of last possible ellipsis position
            var ellipn = 0;//output index of last possible ellipsis position
            var ellipx = 0f;//x position of last possible ellipsis position
            var ellipy = p.Y;//y position of last possible ellipsis position
            var elliplinen = 0;//linen value at last possible ellipsis position (needed for alignment!)
            var elliph = TextMetrics.tmDescent + TextMetrics.tmHeight;//extra y-value for auto-ellipsis tests
            void emitChar(int i, ref Glyph g)
            {
                if (output != null)
                {
                    ref var c = ref output[n];
                    c.PosXY = p + posOffset - g.Origin;
                    c.SizeXY = new Vector2(g.SizeX, g.SizeY);
                    c.PosUV = g.PosUV;
                    c.SizeUV = g.SizeUV;
                }
                if (outinfo != null)
                {
                    ref var oi = ref outinfo[i];
                    oi.OffsetX = p.X;
                    oi.CellIncrement = g.Metrics.gmCellIncX;
                    oi.WasOutput = true;
                }
            }
            void alignLine()
            {
                if (output == null) return;
                if (align == UITextAlign.Left) return;
                var shift = 0;
                var remainder = maxsize.X - p.X;
                if (align == UITextAlign.Right) shift = (int)remainder;
                if (align == UITextAlign.Center) shift = (int)(remainder * 0.5f);
                if (shift == 0) return;
                for (var j = linen; j < n; j++)
                {
                    output[j].PosXY.X += shift;
                }
            }
            void newLine()
            {
                alignLine();
                p.X = 0;
                p.Y += TextMetrics.tmHeight;
                linen = n;
                linewc = 0;
                lineidx++;
                lastci = 0;
            }
            void addEllipsis()
            {
                var i = ellipi;//go back to last index where an ellipsis was possible
                n = ellipn;
                p.X = ellipx;
                p.Y = ellipy;
                linen = elliplinen;
                ref var dotg = ref Glyphs[dotgi];
                emitChar(i, ref dotg); p.X += dotw; i++; n++;
                emitChar(i, ref dotg); p.X += dotw; i++; n++;
                emitChar(i, ref dotg); p.X += dotw; i++; n++;
            }
            for (var i = 0; i < t.Length; i++)
            {
                if (outinfo != null)
                {
                    ref var oi = ref outinfo[i];
                    oi.OffsetX = p.X;
                    oi.LineIndex = lineidx;
                    oi.BufferIndex = n;
                }
                if ((canoverflow == false) && ((p.Y + TextMetrics.tmDescent) > maxsize.Y)) break;
                if (i >= maxc) break;
                var ch = t[i];
                if (ch == '\n')
                {
                    newLine();
                    continue;
                }
                var ci = (int)ch;
                var gi = GetGlyphIndex(ci);
                if (char.IsWhiteSpace(ch))//don't emit a glyph for whitespace, just increment the position
                {
                    if (spacen != n) linewc++;
                    spacei = i;
                    spacen = n;
                    spacex = p.X;
                    lastci = ci;
                    var cellinc = 1;//at least move somewhere if no whitespace glyph!
                    if (gi >= 0)
                    {
                        cellinc = Glyphs[gi].Metrics.gmCellIncX;
                    }
                    else if (ch == '\t')//special case for missing tab, just use 4x space width
                    {
                        var sgi = GetGlyphIndex(' ');
                        if (sgi >= 0)
                        {
                            cellinc = Glyphs[sgi].Metrics.gmCellIncX * 4;
                        }
                    }
                    p.X += cellinc;
                    if (outinfo != null)
                    {
                        ref var oi = ref outinfo[i];
                        oi.CellIncrement = cellinc;
                        oi.WhiteSpace = true;
                    }
                    continue;
                }

                if (gi < 0) continue;
                ref var g = ref Glyphs[gi];

                if (p.X > 0)
                {
                    var kpkey = ((uint)lastci << 16) + (uint)ci;
                    if (KerningPairs.TryGetValue(kpkey, out var kern))
                    {
                        p.X += kern;
                    }
                }

                emitChar(i, ref g);

                p += new Vector2(g.Metrics.gmCellIncX, g.Metrics.gmCellIncY);
                n++;
                lastci = ci;



                if (p.X > maxsize.X)//overflowed the line. what to do?
                {
                    if (usewrapping)//back up to the last whitespace char and start a new line.
                    {
                        if (autoellipsis && ((p.Y + elliph) > maxsize.Y))
                        {
                            addEllipsis();
                            break;
                        }
                        if (linewc > 0)//only linebreak at a space if at least one word was output this line (otherwise it could be an infinite loop!)
                        {
                            i = spacei;
                            n = spacen;
                            p.X = spacex;//this allows the line width to be measured for alignment.
                        }
                        else //otherwise just linebreak before the current char
                        {
                            i--;
                            n--;
                            p -= new Vector2(g.Metrics.gmCellIncX, g.Metrics.gmCellIncY);
                        }
                        pmin = Vector2.Min(pmin, p);
                        pmax = Vector2.Max(pmax, p);
                        newLine();
                        continue;
                    }
                    else if (autoellipsis && (canoverflow == false))
                    {
                        addEllipsis();
                        break;
                    }
                }
                else if (autoellipsis && ((p.X + ellipsw) <= maxsize.X))
                {
                    ellipi = i;//ellipsis is possible at this position, so mark it
                    ellipn = n;
                    ellipx = p.X;
                    ellipy = p.Y;
                    elliplinen = linen;
                }
                pmin = Vector2.Min(pmin, p);
                pmax = Vector2.Max(pmax, p);
            }

            alignLine();


            result.CharCount = n;
            result.LineCount = lineidx + 1;
            result.BoxMin = pmin - new Vector2(0, TextMetrics.tmAscent);
            result.BoxMax = pmax + new Vector2(0, TextMetrics.tmDescent);

            return result;
        }

        public Vector2 MeasureText(string t, UITextAlign align, Vector2 maxsize, bool usewrapping, bool canoverflow, bool autoellipsis)
        {
            var r = LayoutChars(t, null, align, maxsize, usewrapping, canoverflow, autoellipsis);
            return r.BoxMax - r.BoxMin;
        }



        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern IntPtr CreateCompatibleDC([In] IntPtr hdc);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern bool DeleteDC([In] IntPtr hdc);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern IntPtr CreateFont(int nHeight, int nWidth, int nEscapement, int nOrientation, int fnWeight, uint fdwItalic, uint fdwUnderline, uint fdwStrikeOut, uint fdwCharSet, uint fdwOutputPrecision, uint fdwClipPrecision, uint fdwQuality, uint fdwPitchAndFamily, string lpszFace);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern IntPtr SelectObject([In] IntPtr hdc, [In] IntPtr hgdiobj);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern bool DeleteObject([In] IntPtr hObject);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern bool GetTextMetrics(IntPtr hdc, out TEXTMETRIC lptm);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern uint GetFontUnicodeRanges(IntPtr hdc, IntPtr lpgs);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern uint GetKerningPairs(IntPtr hdc, uint nNumPairs, [Out] KERNINGPAIR [] lpkrnpair);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto)] private static extern uint GetGlyphOutline(IntPtr hdc, uint uChar, uint uFormat, out GLYPHMETRICS lpgm, uint cbBuffer, IntPtr lpvBuffer, ref MAT2 lpmat2);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct TEXTMETRIC
        {
            public int tmHeight;
            public int tmAscent;
            public int tmDescent;
            public int tmInternalLeading;
            public int tmExternalLeading;
            public int tmAveCharWidth;
            public int tmMaxCharWidth;
            public int tmWeight;
            public int tmOverhang;
            public int tmDigitizedAspectX;
            public int tmDigitizedAspectY;
            public char tmFirstChar;
            public char tmLastChar;
            public char tmDefaultChar;
            public char tmBreakChar;
            public byte tmItalic;
            public byte tmUnderlined;
            public byte tmStruckOut;
            public byte tmPitchAndFamily;
            public byte tmCharSet;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct GLYPHMETRICS
        {
            public int gmBlackBoxX;
            public int gmBlackBoxY;
            [MarshalAs(UnmanagedType.Struct)] public POINT gmptGlyphOrigin;
            public short gmCellIncX;
            public short gmCellIncY;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct POINT
        {
            public int x;
            public int y;
            public Vector2 Vector => new Vector2(x, y);
            public override string ToString()
            {
                return $"POINT: {Vector}";
            }
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct POINTFX
        {
            [MarshalAs(UnmanagedType.Struct)] public FIXED x;
            [MarshalAs(UnmanagedType.Struct)] public FIXED y;
            public Vector2 Vector => new Vector2(x.Float, y.Float);
            public override string ToString()
            {
                return $"POINTFX: {Vector}";
            }
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct FIXED
        {
            public ushort fract;
            public short value;
            public float Float => value + (fract * 1.52590219e-5f); // / 65535.0f);
            public override string ToString()
            {
                return $"FIXED: {Float}";
            }
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct MAT2
        {
            [MarshalAs(UnmanagedType.Struct)] public FIXED eM11;
            [MarshalAs(UnmanagedType.Struct)] public FIXED eM12;
            [MarshalAs(UnmanagedType.Struct)] public FIXED eM21;
            [MarshalAs(UnmanagedType.Struct)] public FIXED eM22;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct TTPOLYGONHEADER
        {
            public int cb;
            public int dwType;
            [MarshalAs(UnmanagedType.Struct)] public POINTFX pfxStart;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct TTPOLYCURVEHEADER
        {
            public short wType;
            public short cpfx;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)] public struct KERNINGPAIR
        {
            public ushort First;
            public ushort Second;
            public int KernAmount;
            public uint Key => ((uint)First << 16) + Second;
            public override string ToString()
            {
                return $"{(char)First} {(char)Second} {KernAmount}";
            }
        }

        public struct UnicodeRange
        {
            public ushort Low;
            public ushort High;
            public ushort Count;
            public override string ToString()
            {
                return $"{Low} - {High}   ({Count})";
            }
        }

        public struct Glyph
        {
            public ushort Index;
            public char Char;
            public GLYPHMETRICS Metrics;
            public int Width;//size of the actual glyph, not including padding
            public int Height;
            public int PosX;//pixel position of the top left corner in the texture (includes padding for distance field spread)
            public int PosY;
            public int SizeX;//size including padding
            public int SizeY;
            public Vector2 PosUV;//UV of top left corner
            public Vector2 SizeUV;//UV size of the glyph
            public Vector2 Origin;//0,0 location in the glyph
            public uint DataSize;
            public uint DataOffset;
            public int PolygonIndex;
            public int PolygonCount;
            public override string ToString()
            {
                return $"{Char}   ({Width}x{Height}, {DataSize} bytes)";
            }
        }
        private struct GlyphPolygon
        {
            public int LineIndex;
            public int LineCount;
        }
        private struct GlyphLine
        {
            public Vector2 P1;
            public Vector2 P2;
        }

        public struct TextLayoutResult
        {
            public int CharCount;
            public int LineCount;
            public Vector2 BoxMin;
            public Vector2 BoxMax;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct UIChar //sent to GPU, represents a single character to be drawn
    {
        public Vector2 PosXY;
        public Vector2 PosUV;
        public Vector2 SizeXY;
        public Vector2 SizeUV;
        //public ColourF Colour;
        //public Colour Colour1;
        //public Colour Colour2;
        //public float PosZ;
        //public float SizeZ;
    }

    public struct UICharLayoutInfo //extended info output for layout operation, one per input text char
    {
        public float OffsetX;//position offset to the start of this char
        public int LineIndex;//including wrapping
        public int BufferIndex;//index in the output buffer
        public int CellIncrement;//offset to the next char.
        public bool WasOutput;//could be whitespace or missing glyph
        public bool WhiteSpace;//whether or not the char is whitespace
        public override string ToString()
        {
            return $"{BufferIndex} : {LineIndex} : {OffsetX} : {WasOutput}";
        }
    }

}
