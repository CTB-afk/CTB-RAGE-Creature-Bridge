using System;
using System.Collections.Generic;
using SharpDX.DXGI;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using Device = SharpDX.Direct3D11.Device;
using Buffer = SharpDX.Direct3D11.Buffer;
using MapFlags = SharpDX.Direct3D11.MapFlags;
using CodeX.Core.Numerics;

namespace CodeX.Core.Rendering.DirectX
{

    public abstract class GpuBuffer
    {
        public int StructSize;
        public int StructCount;
        public int BufferSize;
        public Buffer Buffer;
        public ShaderResourceView SRV;
        public UnorderedAccessView UAV;


        public void Dispose()
        {
            if (UAV != null)
            {
                UAV.Dispose();
                UAV = null;
            }
            if (SRV != null)
            {
                SRV.Dispose();
                SRV = null;
            }
            if (Buffer != null)
            {
                Buffer.Dispose();
                Buffer = null;
            }
        }

        public void Update(DeviceContext context, byte[] data, int structCount)
        {
            if (structCount == 0) return;
            var length = structCount * StructSize;
            var dataBox = context.MapSubresource(Buffer, 0, MapMode.WriteDiscard, MapFlags.None);
            SharpDX.Utilities.Write(dataBox.DataPointer, data, 0, length);
            context.UnmapSubresource(Buffer, 0);
        }


        public void SetVSCBuffer(DeviceContext context, int slot)
        {
            context.VertexShader.SetConstantBuffer(slot, Buffer);
        }
        public void SetPSCBuffer(DeviceContext context, int slot)
        {
            context.PixelShader.SetConstantBuffer(slot, Buffer);
        }
        public void SetVSResource(DeviceContext context, int slot)
        {
            context.VertexShader.SetShaderResource(slot, SRV);
        }
        public void SetPSResource(DeviceContext context, int slot)
        {
            context.PixelShader.SetShaderResource(slot, SRV);
        }
    }

    public class GpuVBuffer<T> : GpuBuffer where T : struct //shader vars buffer helper!
    {
        public T Vars;
        public bool Flag;//for external use
        public GpuVBuffer(Device device)
        {
            BufferSize = System.Runtime.InteropServices.Marshal.SizeOf<T>();// (sizeof(T));
            Buffer = new Buffer(device, BufferSize, ResourceUsage.Dynamic, BindFlags.ConstantBuffer, CpuAccessFlags.Write, ResourceOptionFlags.None, 0);// //DXUtility::CreateShaderVarsBuffer(Size, name);
        }
        public void Update(DeviceContext context)
        {
            try
            {
                var dataBox = context.MapSubresource(Buffer, 0, MapMode.WriteDiscard, MapFlags.None);
                SharpDX.Utilities.Write(dataBox.DataPointer, ref Vars);
                context.UnmapSubresource(Buffer, 0);
            }
            catch { } //not much we can do about this except ignore it..
        }
    }

    public class GpuABuffer<T> : GpuBuffer where T : struct //Dynamic GPU buffer of items updated by CPU, for array of structs used as a constant buffer
    {
        public GpuABuffer(Device device, int count)
        {
            StructCount = count;
            StructSize = System.Runtime.InteropServices.Marshal.SizeOf<T>();
            BufferSize = StructCount * StructSize;
            Buffer = new Buffer(device, BufferSize, ResourceUsage.Dynamic, BindFlags.ConstantBuffer, CpuAccessFlags.Write, ResourceOptionFlags.None, 0);
        }
        public void Update(DeviceContext context, T[] data)
        {
            var dataBox = context.MapSubresource(Buffer, 0, MapMode.WriteDiscard, MapFlags.None);
            SharpDX.Utilities.Write(dataBox.DataPointer, data, 0, Math.Min(data.Length, StructCount));
            context.UnmapSubresource(Buffer, 0);
        }
    }

    public class GpuSBuffer<T> : GpuBuffer where T : struct //for static struct data as resource view
    {
        public GpuSBuffer(Device device, T[] data)
        {
            StructCount = data.Length;
            StructSize = System.Runtime.InteropServices.Marshal.SizeOf<T>();// (sizeof(T));
            BufferSize = StructCount * StructSize;
            Buffer = Buffer.Create<T>(device, BindFlags.ShaderResource, data, BufferSize, ResourceUsage.Default, CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, StructSize);
            SRV = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
        }
        public GpuSBuffer(Device device, T[] data, int structSize, int structCount)
        {
            StructCount = structCount;
            StructSize = structSize;
            BufferSize = StructCount * StructSize;
            Buffer = Buffer.Create(device, BindFlags.ShaderResource, data, BufferSize, ResourceUsage.Default, CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, StructSize);
            SRV = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
        }
    }

    public class GpuCBuffer<T> : GpuBuffer where T : struct //Dynamic GPU buffer of items updated by CPU
    {
        public int Count;
        public T[] DataArray;

        public GpuCBuffer(Device device, int count)
        {
            StructCount = count;
            StructSize = System.Runtime.InteropServices.Marshal.SizeOf<T>();// (sizeof(T));
            BufferSize = StructCount * StructSize;
            //Buffer = Buffer.Create<T>(device, BindFlags.ShaderResource, null, BufferSize, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.BufferStructured, StructSize);
            Buffer = new Buffer(device, BufferSize, ResourceUsage.Dynamic, BindFlags.ShaderResource, CpuAccessFlags.Write, ResourceOptionFlags.BufferStructured, StructSize);
            SRV = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
            Count = 0;
            DataArray = new T[count];
        }
        public GpuCBuffer(Device device, int structSize, int structCount)
        {
            StructCount = structCount;
            StructSize = structSize;
            BufferSize = StructCount * StructSize;
            Buffer = new Buffer(device, BufferSize, ResourceUsage.Dynamic, BindFlags.ShaderResource, CpuAccessFlags.Write, ResourceOptionFlags.BufferStructured, StructSize);
            SRV = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
        }

        public void Clear()
        {
            Count = 0;
        }
        public bool Add(in T item)
        {
            if (Count < StructCount)
            {
                DataArray[Count] = item;
                Count++;
                return true;
            }
            return false;
        }

        public void Update(DeviceContext context)
        {
            var dataBox = context.MapSubresource(Buffer, 0, MapMode.WriteDiscard, MapFlags.None);
            SharpDX.Utilities.Write(dataBox.DataPointer, DataArray, 0, Count);
            context.UnmapSubresource(Buffer, 0);
        }
        public void Update(DeviceContext context, T[] data)
        {
            var dataBox = context.MapSubresource(Buffer, 0, MapMode.WriteDiscard, MapFlags.None);
            SharpDX.Utilities.Write(dataBox.DataPointer, data, 0, data.Length);
            context.UnmapSubresource(Buffer, 0);
        }

    }

    public class GpuDBuffer<T> : GpuBuffer where T : struct //Dynamic GPU buffer of items updated by compute shader
    {
        public GpuDBuffer(Device device, int count, T[] data = null)
        {
            StructSize = System.Runtime.InteropServices.Marshal.SizeOf<T>();
            StructCount = count;
            BufferSize = StructSize * count;
            if (data != null)
            {
                Buffer = Buffer.Create(device, BindFlags.ShaderResource | BindFlags.UnorderedAccess, data, BufferSize, ResourceUsage.Default, CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, StructSize);
            }
            else
            {
                Buffer = DXUtility.CreateBuffer(device, BufferSize, ResourceUsage.Default, BindFlags.ShaderResource | BindFlags.UnorderedAccess, 0, ResourceOptionFlags.BufferStructured, StructSize);
            }
            SRV = DXUtility.CreateShaderResourceView(device, Buffer, Format.Unknown, ShaderResourceViewDimension.Buffer, 0, 0, StructCount, 0);
            UAV = DXUtility.CreateUnorderedAccessView(device, Buffer, Format.Unknown, UnorderedAccessViewDimension.Buffer, 0, StructCount, 0, 0);
        }
    }


    public class GpuTexture //texture and render targets (depth, MS).
    {
        public Texture2D Texture;
        public Texture2D TextureMS;
        public Texture2D Depth;
        public Texture2D DepthMS;
        public RenderTargetView RTV;
        public DepthStencilView DSV;
        public RenderTargetView MSRTV;
        public DepthStencilView MSDSV;
        public RenderTargetView[] MipRTVs;
        public ShaderResourceView[] MipSRVs;
        public ShaderResourceView MSSRV;
        public ShaderResourceView SRV;
        public ShaderResourceView DepthSRV; //possibly causing crash on DX10 hardware when multisampled
        public Format Format;
        public int VramUsage;
        public int Width;
        public int Height;
        public int Mips;
        public bool Multisampled;
        public bool UseDepth;

        public void Init(Device device, int w, int h, Format f, int sc, int sq, bool depth, Format df, bool msonly, int mips)
        {
            Format = f;
            VramUsage = 0;
            Width = w;
            Height = h;
            Mips = mips;
            Multisampled = (sc > 1);
            UseDepth = depth;
            ResourceUsage u = ResourceUsage.Default;
            BindFlags b = BindFlags.RenderTarget | BindFlags.ShaderResource;
            RenderTargetViewDimension rtvd = RenderTargetViewDimension.Texture2D;
            ShaderResourceViewDimension srvd = ShaderResourceViewDimension.Texture2D;// D3D11_SRV_DIMENSION_TEXTURE2D;
            int fs = DXUtility.ElementSize(f);
            int wh = w * h;
            BindFlags db = BindFlags.DepthStencil | BindFlags.ShaderResource;// D3D11_BIND_DEPTH_STENCIL;
            DepthStencilViewDimension dsvd = DepthStencilViewDimension.Texture2D;
            Format dtexf = GetDepthTexFormat(df);
            Format dsrvf = GetDepthSrvFormat(df);

            if (msonly == false)
            {
                Texture = DXUtility.CreateTexture2D(device, w, h, mips, 1, f, 1, 0, u, b, 0, 0);
                RTV = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, 0, 0, 0);
                SRV = DXUtility.CreateShaderResourceView(device, Texture, f, srvd, mips, 0, 0, 0);
                VramUsage += (wh * fs);
                if (mips > 1)
                {
                    VramUsage += ((wh * fs) / 2);//maybe not accurate for incomplete mip chains, but meh
                    MipRTVs = new RenderTargetView[mips];
                    MipRTVs[0] = RTV;
                    for (int i = 1; i < mips; i++)
                    {
                        MipRTVs[i] = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, i, 0, 0);
                    }
                    MipSRVs = new ShaderResourceView[mips];
                    for (int i = 0; i < mips; i++)
                    {
                        MipSRVs[i] = DXUtility.CreateShaderResourceView(device, Texture, f, srvd, 1, i, 0, 0);
                    }
                }
            }

            if (Multisampled)
            {
                rtvd = RenderTargetViewDimension.Texture2DMultisampled;
                dsvd = DepthStencilViewDimension.Texture2DMultisampled;
                srvd = ShaderResourceViewDimension.Texture2DMultisampled;

                TextureMS = DXUtility.CreateTexture2D(device, w, h, 1, 1, f, sc, sq, u, b, 0, 0);
                MSRTV = DXUtility.CreateRenderTargetView(device, TextureMS, f, rtvd, 0, 0, 0);
                MSSRV = DXUtility.CreateShaderResourceView(device, TextureMS, f, srvd, 1, 0, 0, 0);
                VramUsage += (wh * fs) * sc;

                if (depth)
                {
                    DepthMS = DXUtility.CreateTexture2D(device, w, h, 1, 1, dtexf, sc, sq, u, db, 0, 0);
                    MSDSV = DXUtility.CreateDepthStencilView(device, DepthMS, df, dsvd);
                    DepthSRV = DXUtility.CreateShaderResourceView(device, DepthMS, dsrvf, srvd, 1, 0, 0, 0);
                    VramUsage += (wh * DXUtility.ElementSize(df)) * sc;
                }
            }
            else if (msonly == false)
            {
                if (depth)
                {
                    Depth = DXUtility.CreateTexture2D(device, w, h, 1, 1, dtexf, sc, sq, u, db, 0, 0);
                    DSV = DXUtility.CreateDepthStencilView(device, Depth, df, dsvd);
                    DepthSRV = DXUtility.CreateShaderResourceView(device, Depth, dsrvf, srvd, 1, 0, 0, 0);
                    VramUsage += (wh * DXUtility.ElementSize(df));
                }
            }
        }
        public void Dispose()
        {
            if (SRV != null)
            {
                SRV.Dispose();
                SRV = null;
            }
            if (DepthSRV != null)
            {
                DepthSRV.Dispose();
                DepthSRV = null;
            }
            if (MSDSV != null)
            {
                MSDSV.Dispose();
                MSDSV = null;
            }
            if (MSRTV != null)
            {
                MSRTV.Dispose();
                MSRTV = null;
            }
            if (MSSRV != null)
            {
                MSSRV.Dispose();
                MSSRV = null;
            }
            if (DSV != null)
            {
                DSV.Dispose();
                DSV = null;
            }
            if (RTV != null)
            {
                RTV.Dispose();
                RTV = null;
            }
            if (MipRTVs != null)
            {
                for (int i = 0; i < MipRTVs.Length; i++)
                {
                    MipRTVs[i]?.Dispose();
                }
                MipRTVs = null;
            }
            if (MipSRVs != null)
            {
                for (int i = 0; i < MipSRVs.Length; i++)
                {
                    MipSRVs[i]?.Dispose();
                }
                MipSRVs = null;
            }
            if (DepthMS != null)
            {
                DepthMS.Dispose();
                DepthMS = null;
            }
            if (Depth != null)
            {
                Depth.Dispose();
                Depth = null;
            }
            if (TextureMS != null)
            {
                TextureMS.Dispose();
                TextureMS = null;
            }
            if (Texture != null)
            {
                Texture.Dispose();
                Texture = null;
            }
            VramUsage = 0;
        }
        public GpuTexture(Device device, int w, int h, Format f, int sc, int sq, bool depth, Format df, bool msonly = false, int mips = 1)
        {
            Init(device, w, h, f, sc, sq, depth, df, msonly, mips);
        }
        public GpuTexture(Device device, int w, int h, Format f, int sc, int sq)
        {
            Init(device, w, h, f, sc, sq, false, Format.Unknown, false, 1);
        }
        public GpuTexture(Device device, int w, int h, Format f)
        {
            Init(device, w, h, f, 1, 0, false, Format.Unknown, false, 1);
        }

        public void Clear(DeviceContext context, ColourF colour)
        {
            if (Multisampled)
            {
                context.ClearRenderTargetView(MSRTV, colour);
                if (UseDepth)
                {
                    context.ClearDepthStencilView(MSDSV, DepthStencilClearFlags.Depth, 0.0f, 0);
                }
            }
            else
            {
                context.ClearRenderTargetView(RTV, colour);
                if (UseDepth)
                {
                    context.ClearDepthStencilView(DSV, DepthStencilClearFlags.Depth, 0.0f, 0);
                }
            }
        }

        public void ClearDepth(DeviceContext context)
        {
            if (!UseDepth) return;
            if (Multisampled)
            {
                context.ClearDepthStencilView(MSDSV, DepthStencilClearFlags.Depth, 0.0f, 0);
            }
            else
            {
                context.ClearDepthStencilView(DSV, DepthStencilClearFlags.Depth, 0.0f, 0);
            }
        }

        public void SetRenderTarget(DeviceContext context)
        {
            if (Multisampled)
            {
                context.OutputMerger.SetRenderTargets(UseDepth ? MSDSV : null, MSRTV);
            }
            else
            {
                context.OutputMerger.SetRenderTargets(UseDepth ? DSV : null, RTV);
            }
        }

        public void SetMipRenderTarget(DeviceContext context, int mip)
        {
            if (MipRTVs == null) return;//maybe should do something here in fail case
            if (MipRTVs.Length <= mip) return;
            context.OutputMerger.SetRenderTargets(MipRTVs[mip]);
        }

        public void ResolveMS(DeviceContext context)
        {
            int sr = 0;// D3D11CalcSubresource(0, 0, 1);
            context.ResolveSubresource(TextureMS, sr, Texture, sr, Format);
        }


        public static Format GetDepthTexFormat(Format df)
        {
            Format dtexf = Format.R32_Typeless;
            switch (df)
            {
                case Format.D16_UNorm:
                    dtexf = Format.R16_Typeless;
                    break;
                case Format.D24_UNorm_S8_UInt:
                    dtexf = Format.R24G8_Typeless;
                    break;
                case Format.D32_Float:
                    dtexf = Format.R32_Typeless;
                    break;
                case Format.D32_Float_S8X24_UInt:
                    dtexf = Format.R32G8X24_Typeless;//is this right? who uses this anyway??
                    break;
            }
            return dtexf;
        }
        public static Format GetDepthSrvFormat(Format df)
        {
            Format dsrvf = Format.R32_Float;
            switch (df)
            {
                case Format.D16_UNorm:
                    dsrvf = Format.R16_UNorm;
                    break;
                case Format.D24_UNorm_S8_UInt:
                    dsrvf = Format.R24_UNorm_X8_Typeless;
                    break;
                case Format.D32_Float:
                    dsrvf = Format.R32_Float;
                    break;
                case Format.D32_Float_S8X24_UInt:
                    dsrvf = Format.R32_Float_X8X24_Typeless;
                    break;
            }
            return dsrvf;
        }

        public static long EstimateVramUsage(int w, int h, Format f, int sc = 1, bool depth = false, Format df = Format.Unknown, bool msonly = false, int mips = 1)
        {
            int fs = DXUtility.ElementSize(f);
            int wh = w * h;
            long r = 0;
            if (msonly == false)
            {
                r += (wh * fs);
                if (mips > 1)
                {
                    r += (wh * fs) / 2;
                }
            }
            if (sc > 1)
            {
                r += (wh * fs) * sc;
                if (depth)
                {
                    r += (wh * DXUtility.ElementSize(df)) * sc;
                }
            }
            else if (msonly == false)
            {
                if (depth)
                {
                    r += (wh * DXUtility.ElementSize(df));
                }
            }
            return r;
        }

        public static int GetMipChainSize(int w, int h, int minSize = 1)
        {
            var x = Math.Min(w, h);
            var mips = 1;
            while (x > minSize)
            {
                mips++;
                x /= 2;
            }
            return mips;
        }

    }


    public class GpuMultiTexture //multiple texture and render targets (depth).
    {
        public Texture2D[] Textures;
        public Texture2D Depth;
        public RenderTargetView[] RTVs;
        public DepthStencilView DSV;
        public ShaderResourceView[] SRVs;
        public ShaderResourceView DepthSRV;
        public long VramUsage;
        public bool UseDepth;
        public int Count;
        public bool Multisampled;
        public int MultisampleCount;

        public static long EstimateVramUsage(int w, int h, Format[] formats, bool depth, Format df, int multisamplecount)
        {
            long r = 0;
            int wh = w * h;
            for (int i = 0; i < formats.Length; i++)
            {
                int fs = DXUtility.ElementSize(formats[i]);
                r += (wh * fs) * multisamplecount;
            }
            if (depth)
            {
                r += (wh * DXUtility.ElementSize(df)) * multisamplecount;
            }
            return r;
        }


        public void Init(Device device, int w, int h, Format[] formats, bool depth, Format df, int multisamplecount)
        {
            Count = formats.Length;
            VramUsage = 0;
            UseDepth = depth;
            MultisampleCount = multisamplecount;
            Multisampled = (multisamplecount > 1);
            ResourceUsage u = ResourceUsage.Default;
            BindFlags b = BindFlags.RenderTarget | BindFlags.ShaderResource;
            int wh = w * h;
            BindFlags db = BindFlags.DepthStencil | BindFlags.ShaderResource;// D3D11_BIND_DEPTH_STENCIL;
            RenderTargetViewDimension rtvd = RenderTargetViewDimension.Texture2D;
            ShaderResourceViewDimension srvd = ShaderResourceViewDimension.Texture2D;// D3D11_SRV_DIMENSION_TEXTURE2D;
            DepthStencilViewDimension dsvd = DepthStencilViewDimension.Texture2D;

            if (Multisampled)
            {
                rtvd = RenderTargetViewDimension.Texture2DMultisampled;
                srvd = ShaderResourceViewDimension.Texture2DMultisampled;
                dsvd = DepthStencilViewDimension.Texture2DMultisampled;
            }

            Textures = new Texture2D[Count];
            RTVs = new RenderTargetView[Count];
            SRVs = new ShaderResourceView[Count];

            for (int i = 0; i < Count; i++)
            {
                var f = formats[i];
                int fs = DXUtility.ElementSize(f);
                Textures[i] = DXUtility.CreateTexture2D(device, w, h, 1, 1, f, multisamplecount, 0, u, b, 0, 0);
                RTVs[i] = DXUtility.CreateRenderTargetView(device, Textures[i], f, rtvd, 0, 0, 0);
                SRVs[i] = DXUtility.CreateShaderResourceView(device, Textures[i], f, srvd, 1, 0, 0, 0);
                VramUsage += (wh * fs) * multisamplecount;
            }
            if (depth)
            {
                Format dtexf = GpuTexture.GetDepthTexFormat(df);
                Format dsrvf = GpuTexture.GetDepthSrvFormat(df);
                Depth = DXUtility.CreateTexture2D(device, w, h, 1, 1, dtexf, multisamplecount, 0, u, db, 0, 0);
                DSV = DXUtility.CreateDepthStencilView(device, Depth, df, dsvd);
                DepthSRV = DXUtility.CreateShaderResourceView(device, Depth, dsrvf, srvd, 1, 0, 0, 0);
                VramUsage += (wh * DXUtility.ElementSize(df)) * multisamplecount;
            }
        }
        public void Dispose()
        {
            for (int i = 0; i < Count; i++)
            {
                SRVs[i].Dispose();
                RTVs[i].Dispose();
                Textures[i].Dispose();
            }
            SRVs = null;
            RTVs = null;
            Textures = null;

            if (DSV != null)
            {
                DSV.Dispose();
                DSV = null;
            }
            if (DepthSRV != null)
            {
                DepthSRV.Dispose();
                DepthSRV = null;
            }
            if (Depth != null)
            {
                Depth.Dispose();
                Depth = null;
            }
            VramUsage = 0;
        }
        public GpuMultiTexture(Device device, int w, int h, Format[] formats, bool depth, Format df, int msc = 1)
        {
            Init(device, w, h, formats, depth, df, msc);
        }
        public GpuMultiTexture(Device device, int w, int h, Format[] formats, int msc = 1)
        {
            Init(device, w, h, formats, false, Format.Unknown, msc);
        }

        public void Clear(DeviceContext context, ColourF colour)
        {
            for (int i = 0; i < Count; i++)
            {
                context.ClearRenderTargetView(RTVs[i], colour);
            }
            if (UseDepth)
            {
                context.ClearDepthStencilView(DSV, DepthStencilClearFlags.Depth, 0.0f, 0);
            }
        }

        public void ClearDepth(DeviceContext context)
        {
            if (!UseDepth) return;
            context.ClearDepthStencilView(DSV, DepthStencilClearFlags.Depth, 0.0f, 0);
        }

        public void SetRenderTargets(DeviceContext context)
        {
            context.OutputMerger.SetRenderTargets(UseDepth ? DSV : null, RTVs);
        }

    }


    public class GpuCubeTexture //cubemap texture and render targets
    {
        public Texture2D Texture;
        public RenderTargetView[] RTVs;
        public RenderTargetView[][] MipRTVs;
        public ShaderResourceView SRV;
        public long VramUsage;

        public static long EstimateVramUsage(int s, Format f, int mips = 1)
        {
            long fs = DXUtility.ElementSize(f);
            return s * s * fs * 6 * (mips > 1 ? 2 : 1);
        }

        public void Init(Device device, int s, Format f, int mips = 1)
        {
            VramUsage = 0;

            ResourceUsage u = ResourceUsage.Default;
            BindFlags b = BindFlags.RenderTarget | BindFlags.ShaderResource;
            long fs = DXUtility.ElementSize(f);
            RenderTargetViewDimension rtvd = RenderTargetViewDimension.Texture2DArray;
            ShaderResourceViewDimension srvd = ShaderResourceViewDimension.TextureCube;

            Texture = DXUtility.CreateTexture2D(device, s, s, mips, 6, f, 1, 0, u, b, 0, ResourceOptionFlags.TextureCube);
            SRV = DXUtility.CreateShaderResourceView(device, Texture, f, srvd, mips, 0, 0, 0);
            RTVs = new RenderTargetView[6];
            for (int i = 0; i < 6; i++)
            {
                RTVs[i] = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, 0, 1, i);
            }
            if (mips > 1)
            {
                MipRTVs = new RenderTargetView[mips][];
                MipRTVs[0] = RTVs;
                for (int mip = 1; mip < mips; mip++)
                {
                    MipRTVs[mip] = new RenderTargetView[6];
                    for (int i = 0; i < 6; i++)
                    {
                        MipRTVs[mip][i] = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, mip, 1, i);
                    }
                }
            }

            VramUsage = s * s * fs * 6 * (mips > 1 ? 2 : 1);

        }
        public void Dispose()
        {
            if (RTVs != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    RTVs[i].Dispose();
                }
                RTVs = null;
            }
            if (MipRTVs != null)
            {
                for (int mip = 0; mip < MipRTVs.Length; mip++)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        MipRTVs[mip][i].Dispose();
                    }
                }
                MipRTVs = null;
            }
            if (SRV != null)
            {
                SRV.Dispose();
                SRV = null;
            }
            if (Texture != null)
            {
                Texture.Dispose();
                Texture = null;
            }
            VramUsage = 0;
        }

        public GpuCubeTexture(Device device, int s, Format f, int mips = 1)
        {
            Init(device, s, f, mips);
        }

        public void Clear(DeviceContext context, int i, ColourF colour)
        {
            context.ClearRenderTargetView(RTVs[i], colour);
        }
        public void Clear(DeviceContext context, ColourF colour)
        {
            for (int i = 0; i < 6; i++)
            {
                Clear(context, i, colour);
            }
        }
        public void SetRenderTarget(DeviceContext context, int i)
        {
            context.OutputMerger.SetRenderTargets(null, RTVs[i]);
        }
        public void SetRenderTarget(DeviceContext context, int i, int mip)
        {
            context.OutputMerger.SetRenderTargets(null, MipRTVs[mip][i]);
        }

    }


    public class GpuTextureArray //texture array and render targets
    {
        public Texture2D Texture;
        public RenderTargetView[] RTVs;
        public RenderTargetView[][] MipRTVs;
        public ShaderResourceView SRV;
        public long VramUsage;

        public static long EstimateVramUsage(int w, int h, int count, Format f, int mips = 1)
        {
            long fs = DXUtility.ElementSize(f);
            return w * h * fs * count * (mips > 1 ? 2 : 1);
        }

        public void Init(Device device, int w, int h, int count, Format f, int mips = 1)
        {
            VramUsage = 0;

            ResourceUsage u = ResourceUsage.Default;
            BindFlags b = BindFlags.RenderTarget | BindFlags.ShaderResource;
            long fs = DXUtility.ElementSize(f);
            RenderTargetViewDimension rtvd = RenderTargetViewDimension.Texture2DArray;
            ShaderResourceViewDimension srvd = ShaderResourceViewDimension.Texture2DArray;

            Texture = DXUtility.CreateTexture2D(device, w, h, mips, count, f, 1, 0, u, b, 0, ResourceOptionFlags.None);
            SRV = DXUtility.CreateShaderResourceView(device, Texture, f, srvd, mips, 0, count, 0);
            RTVs = new RenderTargetView[count];
            for (int i = 0; i < count; i++)
            {
                RTVs[i] = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, 0, 1, i);
            }
            if (mips > 1)
            {
                MipRTVs = new RenderTargetView[mips][];
                MipRTVs[0] = RTVs;
                for (int mip = 1; mip < mips; mip++)
                {
                    MipRTVs[mip] = new RenderTargetView[count];
                    for (int i = 0; i < count; i++)
                    {
                        MipRTVs[mip][i] = DXUtility.CreateRenderTargetView(device, Texture, f, rtvd, mip, 1, i);
                    }
                }
            }

            VramUsage = w * h * fs * count * (mips > 1 ? 2 : 1);

        }
        public void Dispose()
        {
            if (RTVs != null)
            {
                for (int i = 0; i < RTVs.Length; i++)
                {
                    RTVs[i].Dispose();
                }
                RTVs = null;
            }
            if (MipRTVs != null)
            {
                for (int mip = 0; mip < MipRTVs.Length; mip++)
                {
                    for (int i = 0; i < MipRTVs[mip].Length; i++)
                    {
                        MipRTVs[mip][i].Dispose();
                    }
                }
                MipRTVs = null;
            }
            if (SRV != null)
            {
                SRV.Dispose();
                SRV = null;
            }
            if (Texture != null)
            {
                Texture.Dispose();
                Texture = null;
            }
            VramUsage = 0;
        }

        public GpuTextureArray(Device device, int w, int h, int count, Format f, int mips = 1)
        {
            Init(device, w, h, count, f, mips);
        }

        public void Clear(DeviceContext context, int i, ColourF colour)
        {
            context.ClearRenderTargetView(RTVs[i], colour);
        }
        public void Clear(DeviceContext context, ColourF colour)
        {
            for (int i = 0; i < RTVs.Length; i++)
            {
                Clear(context, i, colour);
            }
        }
        public void SetRenderTarget(DeviceContext context, int i)
        {
            context.OutputMerger.SetRenderTargets(null, RTVs[i]);
        }
        public void SetRenderTarget(DeviceContext context, int i, int mip)
        {
            context.OutputMerger.SetRenderTargets(null, MipRTVs[mip][i]);
        }

    }

}
