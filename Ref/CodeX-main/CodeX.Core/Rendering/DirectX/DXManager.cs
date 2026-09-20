using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using SharpDX.DXGI;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Threading;
using Device = SharpDX.Direct3D11.Device;
using Buffer = SharpDX.Direct3D11.Buffer;
using DriverType = SharpDX.Direct3D.DriverType;

namespace CodeX.Core.Rendering.DirectX
{
    public class DXManager
    {
        private CodeXCore Core;
        private DXForm Form;

        private Device Device;
        private DeviceContext Context;
        private SwapChain SwapChain;
        private Texture2D BackBuffer;
        private Texture2D DepthBuffer;
        private RenderTargetView TargetView;
        private DepthStencilView DepthView;

        private volatile bool Running = false;
        private volatile bool Resizing = false;
        private Thread RenderThread;
        private object SyncRoot = new object(); //for thread safety
        private System.Drawing.Size BeginSize;
        private Viewport Viewport;
        private bool AutoStartLoop = false;
        private bool UseDebugDevice = false;
        private bool EnableObjectTracking = false;

        public static Setting InactiveSleepTime = Settings.Register("Render.InactiveSleepTime", SettingType.Int, 50);
        public static Setting MultiSampleCount = Settings.Register("Render.MultiSampleCount", SettingType.Int, 4, true);
        public static Setting MultiSampleQuality = Settings.Register("Render.MultiSampleQuality", SettingType.Int, 0, true);
        public Colour ClearColour = Colour.Black;
        


        public bool Init(CodeXCore core, bool autostart = true)
        {
            Core = core;
            Form = core.Form;
            AutoStartLoop = autostart;

            try
            {
                CreateDevice();
                CreateBuffers();

                Form.DXFormLoaded += Form_Loaded;
                Form.DXFormClosing += Form_FormClosing;
                Form.DXFormResized += Form_Resized;
                Form.DXFormResizeBegin += Form_ResizeBegin;
                Form.DXFormResizeEnd += Form_ResizeEnd;

                if (autostart)
                {
                    Core.InitScene(Device);
                }

                return true;
            }
            catch (Exception ex)
            {
                Form.ShowErrorMessage("Unable to initialise DirectX11.", ex);
                return false;
            }
        }

        private void CreateDevice()
        {
            var size = Form.GetSize();

            SwapChainDescription scd = new SwapChainDescription()
            {
                BufferCount = 2,
                Flags = SwapChainFlags.None,
                IsWindowed = true,
                ModeDescription = new ModeDescription(
                    size.Width,
                    size.Height,
                    new Rational(0, 0),
                    Format.R8G8B8A8_UNorm),
                OutputHandle = Form.GetHandle(),
                SampleDescription = new SampleDescription(MultiSampleCount.GetInt(), MultiSampleQuality.GetInt()),
                SwapEffect = SwapEffect.Discard,
                Usage = Usage.RenderTargetOutput
            };

            FeatureLevel[] levels = new FeatureLevel[] { FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0 };

            DeviceCreationFlags flags = DeviceCreationFlags.None;
            if (UseDebugDevice)
            {
                flags = DeviceCreationFlags.Debug;
            }
            if (EnableObjectTracking)
            {
                SharpDX.Configuration.EnableObjectTracking = true;
            }
            Device dev = null;
            SwapChain sc = null;
            Exception exc = null;

            bool success = false;
            try
            {
                Device.CreateWithSwapChain(DriverType.Hardware, flags, levels, scd, out dev, out sc);
                success = true;
            }
            catch (Exception ex) { exc = ex; }

            if (!success)
            {
                MultiSampleCount.Set(1);
                MultiSampleQuality.Set(0);
                scd.SampleDescription = new SampleDescription(1, 0); //try no AA
                try
                {
                    Device.CreateWithSwapChain(DriverType.Hardware, flags, levels, scd, out dev, out sc);
                    success = true;
                }
                catch (Exception ex) { exc = ex; }
            }

            if (!success)
            {
                var msg = "Error initialising the graphics device.\nPlease ensure your system meets the minimum requirements and that your graphics drivers are up to date.\nMake sure you're not using an embedded GPU.";
                if (exc != null)
                {
                    msg += "\n\nException info: " + exc.ToString();
                }
                throw new Exception(msg);
            }

            Device = dev;
            Context = dev.ImmediateContext;
            SwapChain = sc;


            //var factory = SwapChain.GetParent<Factory>(); //ignore windows events...(not necessary?)
            //factory.MakeWindowAssociation(Form.GetHandle(), WindowAssociationFlags.IgnoreAll);

        }
        private void CreateBuffers()
        {
            DisposeBuffers();

            BackBuffer = Texture2D.FromSwapChain<Texture2D>(SwapChain, 0);
            TargetView = new RenderTargetView(Device, BackBuffer);

            DepthBuffer = new Texture2D(Device, new Texture2DDescription()
            {
                Format = Format.D32_Float,
                ArraySize = 1,
                MipLevels = 1,
                Width = BackBuffer.Description.Width,
                Height = BackBuffer.Description.Height,
                SampleDescription = new SampleDescription(MultiSampleCount.GetInt(), 0),
                Usage = ResourceUsage.Default,
                BindFlags = BindFlags.DepthStencil,
                CpuAccessFlags = CpuAccessFlags.None,
                OptionFlags = ResourceOptionFlags.None
            });

            DepthView = new DepthStencilView(Device, DepthBuffer);

            Viewport.Width = BackBuffer.Description.Width;
            Viewport.Height = BackBuffer.Description.Height;
            Viewport.MinDepth = 0.0f;
            Viewport.MaxDepth = 1.0f;
            Viewport.X = 0;
            Viewport.Y = 0;
        }
        private void DisposeBuffers()
        {
            if (TargetView != null) TargetView.Dispose();
            if (BackBuffer != null) BackBuffer.Dispose();
            if (DepthView != null) DepthView.Dispose();
            if (DepthBuffer != null) DepthBuffer.Dispose();
            TargetView = null;
            BackBuffer = null;
            DepthView = null;
            DepthBuffer = null;
        }
        private void DisposeDevice()
        {
            if (SwapChain != null) SwapChain.Dispose();
            if (Context != null) Context.Dispose();
            if (Device != null) Device.Dispose();
            SwapChain = null;
            Context = null;
            Device = null;
        }
        private void Cleanup()
        {
            Monitor.Enter(SyncRoot);
            if (Running == false)
            {
                Monitor.Exit(SyncRoot);
                return;
            }

            Running = false;

            Core.CleanupScene();

            DisposeBuffers();
            DisposeDevice();

            if (EnableObjectTracking)
            {
                var objs = SharpDX.Diagnostics.ObjectTracker.FindActiveObjects();
                if ((objs != null) && (objs?.Count > 0))
                {
                    var str = SharpDX.Diagnostics.ObjectTracker.ReportActiveObjects();
                    Form.ShowErrorMessage("Objects still live on graphics device!\n" + str);
                }
            }

            Monitor.Exit(SyncRoot);
        }
        private void Resize()
        {
            if (Resizing) return;
            Monitor.Enter(SyncRoot);

            var size = Form.GetSize();
            int width = size.Width;
            int height = size.Height;

            if (TargetView != null) TargetView.Dispose();
            if (BackBuffer != null) BackBuffer.Dispose();

            SwapChain.ResizeBuffers(1, width, height, Format.Unknown, SwapChainFlags.AllowModeSwitch);

            CreateBuffers();

            Monitor.Exit(SyncRoot);

            Core.BuffersResized(width, height);
        }

        private void Form_Loaded(object sender, EventArgs e)
        {
            if (AutoStartLoop)
            {
                StartRenderLoop();
            }
        }
        private void Form_FormClosing(object sender, EventArgs e)
        {
            Cleanup();
        }
        private void Form_Resized(object sender, EventArgs e)
        {
            Resize();
        }
        private void Form_ResizeBegin(object sender, EventArgs e)
        {
            BeginSize = Form.GetSize();
            Resizing = true;
        }
        private void Form_ResizeEnd(object sender, EventArgs e)
        {
            Resizing = false;
            if (Form.GetSize() != BeginSize)
            {
                Resize();
            }
        }


        public void Start()
        {
            Core.InitScene(Device);
            StartRenderLoop();
        }
        private void StartRenderLoop()
        {
            if (RenderThread != null) return;
            Running = true;
            RenderThread = new Thread(new ThreadStart(RenderLoop));
            RenderThread.Priority = ThreadPriority.Highest;
            RenderThread.Start();
        }
        private void RenderLoop()
        {
            while (Running)
            {
                while (Resizing)
                {
                    SwapChain.Present(1, PresentFlags.None); //just flip buffers when resizing; don't draw
                    Thread.Sleep(10); //don't hog CPU!
                }
                while (Form.GetIsMinimized())
                {
                    Thread.Sleep(10); //don't hog CPU when minimised
                    if (Form.GetIsDisposed()) return; //if closed while minimised
                }
                if (!Form.GetIsActive())
                {
                    Core.InputMan?.SetMouseCursorVisible(true);//make sure the mouse cursor is visible if the form is inactive!
                    if (InactiveSleepTime.GetInt() > 0)
                    {
                        Thread.Sleep(InactiveSleepTime.GetInt()); //reduce the FPS when the app isn't active
                    }
                    if (Context?.IsDisposed ?? true) return; //if form closed while sleeping (eg from rightclick on taskbar)
                }
                if (Form.GetIsDisposed()) //the form was closed... stop!!
                {
                    Cleanup();//probably still needs cleanup
                    return;
                }

                if (Monitor.TryEnter(SyncRoot, 100) == false)
                {
                    Thread.Sleep(100);//something else is going on... don't hog the CPU but try again later
                    continue;
                }

                if (Running == false)//perhaps cleanup happened while we weren't looking?
                {
                    Monitor.Exit(SyncRoot);
                    return;
                }


                Core.RenderScene(Context);


                try
                {
                    SwapChain.Present(1, PresentFlags.None);
                }
                catch (Exception ex)
                {
                    Form.ShowErrorMessage("Error presenting swap chain!", ex);
                    Running = false;//TODO: handle device lost etc
                }

                Monitor.Exit(SyncRoot);

            }
        }

        public bool IsFormOpen()
        {
            return Core.FormOpen && !Form.GetIsDisposed();
        }


        public void ClearRenderTarget(DeviceContext ctx)
        {
            ctx.ClearRenderTargetView(TargetView, ClearColour);
            ctx.ClearDepthStencilView(DepthView, DepthStencilClearFlags.Depth, 0.0f, 0);
        }
        public void ClearDepth(DeviceContext ctx)
        {
            ctx.ClearDepthStencilView(DepthView, DepthStencilClearFlags.Depth, 0.0f, 0);
        }
        public void SetDefaultRenderTarget(DeviceContext ctx)
        {
            ctx.OutputMerger.SetRenderTargets(DepthView, TargetView);
            ctx.Rasterizer.SetViewport(Viewport);
        }


        public static string[] GetAvailableAdapters()
        {
            using Factory1 factory = new Factory1();
            var adapters = factory.Adapters1;
            if (adapters == null) return null;
            if (adapters.Length == 0) return null;
            var names = new List<string>();
            for (var i = 0; i < adapters.Length; i++)
            {
                var adapter = adapters[i];
                if (adapter == null) continue;
                if ((adapter.Description1.Flags & AdapterFlags.Software) != 0) continue;
                names.Add(adapter.Description1.Description);
                adapter.Dispose();
            }
            return names.ToArray();
        }

    }
}
