using CodeX.Core.Numerics;
using CodeX.Core.Rendering.DirectX;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using System;
using System.Numerics;
using Device = SharpDX.Direct3D11.Device;

namespace CodeX.Core.Rendering
{
    public class CubeMap
    {
        public Device Device;
        public long VramUsage = 0;
        public uint CubeFaceFlags = 0;
        public bool AllFacesCompleted => (CubeFaceFlags == 0x3F);

        public SamplerState PrimarySampler;
        public GpuCubeTexture PrimaryCube;
        public Viewport PrimaryViewport;
        public Format PrimaryFormat;
        public int PrimarySize;



        public static readonly Vector3[] CubemapFwd = { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ };
        public static readonly Vector3[] CubemapUp = { Vector3.UnitY, Vector3.UnitY, -Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY };

        public static long EstimateVramUsage(int size, Format format)
        {
            long r = 0;
            r += GpuCubeTexture.EstimateVramUsage(size, format, 1);
            return r;
        }




        public CubeMap(Device device, int size, Format format)
        {
            Device = device;
            PrimarySize = size;
            PrimaryFormat = format;

            CreateBuffers();
        }
        public void Dispose()
        {
            DisposeBuffers();
        }



        public virtual void CreateBuffers()
        {
            DisposeBuffers();

            ColourF b = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Comparison c = Comparison.Always;

            PrimarySampler = DXUtility.CreateSamplerState(Device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipLinear, 0, float.MaxValue, 0.0f, 0.0f);
            PrimaryViewport = new Viewport(0, 0, PrimarySize, PrimarySize, 0, 1);
            PrimaryCube = new GpuCubeTexture(Device, PrimarySize, PrimaryFormat, 1);
            VramUsage += PrimaryCube.VramUsage;

        }
        public virtual void DisposeBuffers()
        {
            if (PrimarySampler != null)
            {
                PrimarySampler.Dispose();
                PrimarySampler = null;
            }
            if (PrimaryCube != null)
            {
                PrimaryCube.Dispose();
                PrimaryCube = null;
            }
            VramUsage = 0;
        }



        public virtual void Clear(DeviceContext context)
        {
            PrimaryCube.Clear(context, new ColourF(0, 0, 0, 0));
        }


        public virtual void BeginFrame()
        {
            CubeFaceFlags = 0;
        }

        public virtual void CubeMapFaceCompleted(Renderer renderer, DeviceContext context, RenderableSceneView face)
        {
            var f = face.Params.Cascade;

            //copy the result from the view into the corresponding cubemap face
            PrimaryCube.SetRenderTarget(context, f);
            context.Rasterizer.SetViewport(PrimaryViewport);
            renderer.CopyDirect(context, face.GetSceneColourSRV());
            context.OutputMerger.SetRenderTargets((RenderTargetView)null);

            CubeFaceFlags |= (1u << f);

        }

    }
}
