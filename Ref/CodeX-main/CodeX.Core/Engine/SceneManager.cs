using CodeX.Core.Editor;
using CodeX.Core.Menus;
using CodeX.Core.Rendering;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public class SceneManager
    {
        public CodeXCore Core;
        private InputManager InputMan;
        private Stopwatch FrameTimer = new Stopwatch();
        private volatile bool Running = false;
        private volatile bool ContentThreadRunning = false;
        private Thread UpdateThread;
        private Thread ContentThread;
        public SemaphoreSlim UpdateSemaphore = new SemaphoreSlim(0, 1);//update thread waits on this
        public SemaphoreSlim RenderSemaphore = new SemaphoreSlim(0, 1);//render thread waits on this
        public int ScreenWidth = 0;
        public int ScreenHeight = 0;

        private List<Scene> Scenes = new List<Scene>();
        private ReaderWriterLockSlim ScenesLock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);

        public Camera Camera;
        public UIScene UIScene;
        public MainMenu MainMenu;
        public Scene MainScene;
        public Scene EditorScene;
        public Scene LoadingScene;

        private List<Scene> RenderScenes = new List<Scene>();


        private Statistic UpdateTimeStat = Statistics.Register("SceneManager.UpdateTime", StatisticType.Timer);


        public void AddScene(Scene s)
        {
            s.SetWindowSize(ScreenWidth, ScreenHeight);

            ScenesLock.EnterWriteLock();
            try
            {
                Scenes.Add(s);
            }
            finally
            {
                ScenesLock.ExitWriteLock();
            }
        }
        public void RemoveScene(Scene s)
        {
            ScenesLock.EnterWriteLock();
            try
            {
                Scenes.Remove(s);
                s.Dispose();
            }
            finally
            {
                ScenesLock.ExitWriteLock();
            }
        }
        public void ClearScenes()
        {
            ScenesLock.EnterWriteLock();
            try
            {
                for (int i = 0; i < Scenes.Count; i++)
                {
                    Scenes[i].Dispose();
                }
                Scenes.Clear();
                MainScene = null;
            }
            finally
            {
                ScenesLock.ExitWriteLock();
            }
        }
        public void LoadScene(Scene s)
        {
            ClearScenes();
            if (LoadingScene != null)
            {
                AddScene(LoadingScene);
            }
            AddScene(s);
            MainScene = s;
        }

        public void ForEachScene(Action<Scene> action)
        {
            if (action == null) return;
            if (ScenesLock.TryEnterReadLock(1000))
            {
                try
                {
                    for (int i = 0; i < Scenes.Count; i++)
                    {
                        action(Scenes[i]);
                    }
                }
                finally
                {
                    ScenesLock.ExitReadLock();
                }
            }
        }

        public bool Init(CodeXCore core)
        {
            Core = core;
            InputMan = core.InputMan;

            UIScene = new UIScene(this);
            EditorScene = new EditorScene(this);

            if (Core.Form.GetUseLoadingScene())
            {
                LoadingScene = Engine.Scenes.CreateLoadingScene(this);
            }

            return true;
        }
        public void InitMainMenu()
        {
            MainMenu = new MainMenu(this, UIScene);
        }

        public void Start(int w, int h)
        {
            if (UpdateThread != null) return;
            ScreenWidth = w;
            ScreenHeight = h;
            Running = true;
            UpdateThread = new Thread(new ThreadStart(UpdateLoop));
            UpdateThread.Priority = ThreadPriority.Highest;
            UpdateThread.Start();
            StartContentThread();
        }
        public void Stop()
        {
            Running = false;
            if (UpdateSemaphore.CurrentCount == 0) UpdateSemaphore.Release(); //signal only if UpdateLoop is waiting (potential bug?)
            WaitForContentThreadToStop();
        }

        public void BuffersResized(int w, int h)
        {
            ScreenWidth = w;
            ScreenHeight = h;
            if (ScenesLock.TryEnterReadLock(1000))
            {
                try
                {
                    for (int i = 0; i < Scenes.Count; i++)
                    {
                        Scenes[i].SetWindowSize(w, h);
                    }
                }
                finally
                {
                    ScenesLock.ExitReadLock();
                }
            }
        }

        private void UpdateLoop()
        {
            FrameTimer.Start();
            while (Running)
            {
                Update();
                RenderSemaphore.Release(); //signal for RenderThreadSync
                while (UpdateSemaphore.Wait(200) == false)//wait for RenderThreadSync
                {
                    Thread.Sleep(200);
                }
            }
        }
        private void Update()
        {
            UpdateTimeStat.StartTimer();

            float elapsed = (float)FrameTimer.Elapsed.TotalSeconds;
            if (elapsed > 0.2f)
            {
                //Form.UpdateStatus("SceneManager hitch warning: " + FloatUtil.ToString(elapsed * 1000.0f) + "ms");
                elapsed = 0.2f;
            }
            FrameTimer.Restart();

            InputMan.Update(elapsed);

            if (ScenesLock.TryEnterReadLock(1000))
            {
                try
                {
                    Camera = FindCamera();
                    for (int i = 0; i < Scenes.Count; i++)
                    {
                        Scenes[i].Update(elapsed, InputMan); //process inputs, do physics updates, stream levels in/out, update views, etc
                    }
                    EditorScene?.Update(elapsed, InputMan);//always update editor scene last - it's not in the Scenes list
                    UIScene?.Update(elapsed, InputMan);//actually, update the UI scene last
                    if ((MainScene != null) && (LoadingScene != null))
                    {
                        LoadingScene.DontRender = !MainScene.DontRender;
                    }
                }
                finally
                {
                    ScenesLock.ExitReadLock();
                }
            }

            UpdateTimeStat.StopTimer();
        }

        public void RenderThreadSync(Renderer renderer)
        {
            while (RenderSemaphore.Wait(200) == false) //wait until a previous update has finished
            {
                Thread.Sleep(200);
            }

            //copy enqueued stuff to the renderer here.
            if (ScenesLock.TryEnterReadLock(1000))
            {
                try
                {
                    RenderScenes.Clear();
                    if (Scenes.Count > 0)
                    {
                        RenderScenes.AddRange(Scenes);
                        RenderScenes.Add(EditorScene);
                        RenderScenes.Add(UIScene);
                    }
                }
                finally
                {
                    ScenesLock.ExitReadLock();
                }
            }

            renderer.SceneThreadSync(RenderScenes);

            UpdateSemaphore.Release();//signal to the UpdateLoop to begin working on a new frame.
        }


        private bool ContentThreadProc()
        {
            bool r = false;
            if (ScenesLock.TryEnterReadLock(1000))
            {
                try
                {
                    UIScene?.ContentThreadProc();
                    EditorScene?.ContentThreadProc();
                    for (int i = 0; i < Scenes.Count; i++)
                    {
                        var b = Scenes[i].ContentThreadProc();
                        r = r || b;
                    }
                }
#if !DEBUG
                catch
                { }
#endif
                finally
                {
                    ScenesLock.ExitReadLock();
                }
            }
            return r;
        }
        private void StartContentThread()
        {
            if (ContentThread != null) return;
            ContentThread = new Thread(new ThreadStart(() => 
            {
                ContentThreadRunning = true;

                while (Running) //main asset loop
                {
                    bool itemsPending = ContentThreadProc();
                    if (!itemsPending)
                    {
                        Thread.Sleep(1); //sleep if there's nothing to do
                    }
                }

                ContentThreadRunning = false;
            }));
            ContentThread.Priority = ThreadPriority.BelowNormal;
            ContentThread.Start();
        }
        private void WaitForContentThreadToStop()
        {
            int count = 0;
            while (ContentThreadRunning && (count < 5000))
            {
                Thread.Sleep(1);
                count++;
            }
        }




        private Camera FindCamera()
        {
            for (int i = 0; i < Scenes.Count; i++)
            {
                var scene = Scenes[i];
                if (scene.DontRender) continue;
                return scene.Camera;
            }
            return null;
        }

    }
}
