using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

namespace CodeX.Core
{
    public class CodeXCore
    {
        public DXForm Form;
        public SceneManager SceneMan = new SceneManager();
        public InputManager InputMan = new InputManager();
        public Renderer Renderer = new Renderer();
        public Console Console = new Console();

        public volatile bool FormOpen = false;
        public volatile bool PauseRendering = false;
        public volatile bool Initialised = false;


        public CodeXCore(DXForm form)
        {
            Commands.Register("Quit", "", Quit);
            Console.Write(this, null, "CodeX by dexyfex");
            Console.Write(this, "LoadSettings", Settings.Load());
            Form = form;
            Renderer.Init(this);
            SceneMan.Init(this);
            InputMan.Init(this);
            Initialised = true;
        }

        public bool Start(bool useMainMenu)
        {
            if (!Renderer.InitedOk)
            {
                return false;
            }

            Renderer.Start();

            if (useMainMenu)
            {
                SceneMan.InitMainMenu();
            }

            return true;
        }


        public void InitScene(Device device)
        {
            var size = Form.GetSize();
            FormOpen = true;
            Renderer.DeviceCreated(device, size.Width, size.Height);
            SceneMan.Start(size.Width, size.Height);
        }
        public void CleanupScene()
        {
            FormOpen = false;
            Renderer.DeviceDestroyed();
            SceneMan.Stop();
            Command.Execute(this, "SaveSettings");
            Console.Write(this, null, "Shutting down");
        }
        public void RenderScene(DeviceContext context)
        {
            if (PauseRendering) return;

            if (!Monitor.TryEnter(Renderer.RenderSyncRoot, 50))
            { return; } //couldn't get a lock, try again next time

            SceneMan.RenderThreadSync(Renderer);
            Renderer.Render(context);

            Monitor.Exit(Renderer.RenderSyncRoot);
        }
        public void BuffersResized(int w, int h)
        {
            SceneMan.BuffersResized(w, h);
            Renderer.BuffersResized(w, h);
        }
        public void Quit()
        {
            Form.Quit();
        }

        public static List<Game> GetGames(bool enabledOnly = true)
        {
            var games = new List<Game>();
            var dir = StartupUtil.GetFolder();
            var files = Directory.GetFileSystemEntries(dir, "Codex.Games.*.dll", SearchOption.TopDirectoryOnly);
            foreach (var file in files)
            {
                var f = Path.GetFileNameWithoutExtension(file);
                var n = f.Replace("CodeX.Games.", "");
                var a = Assembly.LoadFile(file);
                var g = a.CreateInstance(f + "." + n + "Game") as Game;
                if (g != null)
                {
                    if (g.Enabled || (enabledOnly == false))
                    {
                        games.Add(g);
                    }
                }
            }
            return games;
        }
    }
}
