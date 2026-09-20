using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Menus
{
    public class MainMenu : UIControl
    {
        public SceneManager SceneManager;
        public UIScene UIScene;

        public MainMenuAnimation Animation;

        public UIControl LeftPanel;
        public UIControl LeftPanelLogo;
        public UIButton ResumeButton;
        public UIButton GameButton;
        public UIButton SettingsButton;
        public UIButton TutorialButton;
        public UIButton AboutButton;
        public UIButton QuitButton;

        public List<MainMenuPanel> MainPanels = new();
        public MainMenuGamesPanel GamesPanel;
        public MainMenuSettingsPanel SettingsPanel;
        public MainMenuTutorialPanel TutorialPanel;
        public MainMenuAboutPanel AboutPanel;

        public static Setting AutoStartGameSetting = Settings.Register("AutoStartGame", SettingType.String, "");


        public MainMenu(SceneManager sceneManager, UIScene uiScene)
        {
            SceneManager = sceneManager;
            UIScene = uiScene;
            SetDesignSize(1920, 1080);
            Anchor = UIAnchor.All;
            SortOrder = 1000000;
            UIScene.Control.Add(this);

            CreateAnimation();

            CreateLeftPanel();

            CreateMainPanels();

            AutoStartGame();
        }


        protected virtual void CreateAnimation()
        {
            Animation = new MainMenuAnimation(this);
            SetAnims(Animation);
        }

        protected virtual void CreateLeftPanel()
        {
            LeftPanel = new UIControl();
            LeftPanel.SetDesignSize(250, 1080);
            LeftPanel.SetDesignPosition(0, 0);
            LeftPanel.Anchor = UIAnchor.Left | UIAnchor.Top | UIAnchor.Bottom;
            LeftPanel.DrawBacking = true;
            LeftPanel.BackColour = new ColourF(0, 0, 0, 0.8f);
            LeftPanel.GradColourX = new ColourF(0, 0, 0, -0.6f);
            LeftPanel.CanFocus = true;
            Add(LeftPanel);

            LeftPanelLogo = CreateLeftPanelLogo();
            ResumeButton = CreateLeftPanelButton("Resume", 80, ResumeButton_Click);
            GameButton = CreateLeftPanelButton("Game: None", 140, GameButton_Click);
            SettingsButton = CreateLeftPanelButton("Settings", 200, SettingsButton_Click);
            TutorialButton = CreateLeftPanelButton("Tutorial", 260, TutorialButton_Click);
            AboutButton = CreateLeftPanelButton("About CodeX", 300, AboutButton_Click);
            QuitButton = CreateLeftPanelButton("Quit", 360, QuitButton_Click);

        }
        protected virtual UIControl CreateLeftPanelLogo()
        {
            var title = new UIText();
            title.SetDesignSize(200, 50);
            title.SetDesignPosition(20, 20);
            title.Anchor = UIAnchor.Top | UIAnchor.Left;
            title.ForeColour = new ColourF(1.0f);
            title.Font = UIFont.LargeFont;
            title.Text = "CodeX";
            title.TextShadow = true;
            title.TextOverflow = true;
            LeftPanel.Add(title);
            return title;
        }
        protected virtual UIButton CreateLeftPanelButton(string text, int y, Action<UIControl, int> onclick)
        {
            var b = new MainMenuButton(text);
            b.SetDesignPosition(25, y);
            b.OnClick += new UIControlClickHandler(onclick);
            LeftPanel.Add(b);
            return b;
        }

        protected virtual void CreateMainPanels()
        {

            GamesPanel = CreateMainPanel<MainMenuGamesPanel>();
            SettingsPanel = CreateMainPanel<MainMenuSettingsPanel>();
            TutorialPanel = CreateMainPanel<MainMenuTutorialPanel>();
            AboutPanel = CreateMainPanel<MainMenuAboutPanel>();

            //ShowMainPanel(GamesPanel);
        }
        protected virtual T CreateMainPanel<T>() where T : MainMenuPanel, new()
        {
            var p = new T();
            p.MainMenu = this;
            MainPanels.Add(p);
            Add(p);
            return p;
        }
        protected virtual void ShowMainPanel(MainMenuPanel panel)
        {
            foreach (var p in MainPanels)
            {
                p.ShowMenu(p == panel);
            }
        }

        protected void ResumeButton_Click(UIControl control, int button)
        {
            ShowMenu(false);
        }
        protected void GameButton_Click(UIControl control, int button)
        {
            ShowMainPanel(GamesPanel);
        }
        protected void SettingsButton_Click(UIControl control, int button)
        {
            ShowMainPanel(SettingsPanel);
        }
        protected void TutorialButton_Click(UIControl control, int button)
        {
            ShowMainPanel(TutorialPanel);
        }
        protected void AboutButton_Click(UIControl control, int button)
        {
            ShowMainPanel(AboutPanel);
        }
        protected void QuitButton_Click(UIControl control, int button)
        {
            SceneManager?.Core?.Quit();
        }



        public void ShowMenu(bool show)
        {
            Visible = show;
            if (show == false)
            {
                if (GamesPanel.Visible)
                {
                    ShowMainPanel(null);
                }
            }
            else
            {
                ResumeButton.Focus();
                Canvas.Control.Visible = true;//make sure everything is visible in case user manually hid the UI
            }
        }
        public void ToggleMenu()
        {
            ShowMenu(!Visible);
        }



        public void UpdateSelectedGame(Game game)
        {
            GameButton.SetText("Game: " + ((game == null) ? "None" : game.ShortName));
        }


        public void StartGame(Game game, Game galaxia = null, bool collectGarbage = true)
        {
            UpdateSelectedGame(game);

            Task.Run(() =>
            {
                Engine.Console.Clear();
                Engine.Commands.CleanupGameCommands();

                if (game == null)
                {
                    var scene = Scenes.CreateTestScene(SceneManager, galaxia?.GetMapLevel());
                    SceneManager.LoadScene(scene);
                }
                else
                {
                    var scene = game.GetScene(SceneManager);

                    scene.DontRender = true;//show loading screen until map is loaded

                    SceneManager.LoadScene(scene);
                }

                if (collectGarbage)
                {
                    //should be able to free up a lot of memory here, and the stutter won't be such a problem
                    System.Threading.Thread.Sleep(2000);//default renderable cache time is 1 sec, so try to wait for that
                    GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
                }
            });

        }

        public void AutoStartGame()
        {
            var autostartstr = AutoStartGameSetting.GetString();
            Game autostartgame = null;
            Game galaxiagame = null;
            var games = CodeXCore.GetGames();
            foreach (var game in games)
            {
                if (game.ShortName == autostartstr)
                {
                    autostartgame = game;
                }
                //if (game.ShortName == "Galaxia")
                //{
                //    galaxiagame = game;
                //}
            }

            StartGame(autostartgame, galaxiagame, false);

            if ((autostartgame == null) && string.IsNullOrEmpty(autostartstr))
            {
                ShowMenu(true);
                GamesPanel.ShowMenu(true);
            }
            else
            {
                ShowMenu(false);
            }
        }

    }

    public class MainMenuAnimation : UIAnim
    {
        public MainMenu Menu;

        public MainMenuAnimation(MainMenu menu) : base(menu)
        {
            Menu = menu;
        }

        public override void Update()
        {

        }
    }



    public class MainMenuPanel : UIControl
    {
        public MainMenu MainMenu;
        public UIText TitleLabel;
        public UIButton BackButton;
        public UIButton OkButton;

        public MainMenuPanel(string title)
        {
            SetDesignSize(1630, 1040);
            SetDesignPosition(270, 20);
            Anchor = UIAnchor.All;
            DrawBacking = true;
            CanFocus = true;
            BackColour = new ColourF(0, 0, 0, 0.8f);
            GradColourX = new ColourF(0, 0, 0, -0.2f);
            GradColourY = new ColourF(0, 0, 0, -0.2f);
            Visible = false;

            if (!string.IsNullOrEmpty(title))
            {
                CreateTitleLabel(title);
            }
        }

        protected virtual void CreateTitleLabel(string title)
        {
            TitleLabel = new UIText();
            TitleLabel.SetDesignSize(200, 50);
            TitleLabel.SetDesignPosition(10, 10);
            TitleLabel.Anchor = UIAnchor.Top | UIAnchor.Left;
            TitleLabel.ForeColour = new ColourF(1.0f);
            TitleLabel.Font = UIFont.MediumFont;
            TitleLabel.Text = title;
            TitleLabel.TextShadow = true;
            TitleLabel.TextOverflow = true;
            Add(TitleLabel);
        }

        protected virtual void CreateBackButton(string text = "Back", Action<UIControl, int> click = null)
        {
            BackButton = new MainMenuButton(text);
            BackButton.SetDesignPosition(100, 900);
            BackButton.Anchor = UIAnchor.BottomFrac | UIAnchor.LeftFrac;
            BackButton.OnClick += new UIControlClickHandler((click != null) ? click : ((c, b) => ShowMenu(false)));
            Add(BackButton);
        }

        protected virtual void CreateOkButton(string text = "Ok", Action<UIControl, int> click = null)
        {
            OkButton = new MainMenuButton(text);
            OkButton.SetDesignPosition(800, 900);
            OkButton.Anchor = UIAnchor.BottomFrac | UIAnchor.LeftFrac;
            OkButton.OnClick += new UIControlClickHandler((click != null) ? click : ((c, b) => ShowMenu(false)));
            Add(OkButton);
        }

        public virtual void ShowMenu(bool show)
        {
            Visible = show;
        }
    }


    public class MainMenuGamesPanel : MainMenuPanel
    {
        public UIListbox GamesListbox;
        public UIButton ConfigureButton;
        public UICheckbox AutoStartCheckbox;
        public MainMenuSettingsList SettingsList;

        public Game SelectedGame;


        public MainMenuGamesPanel() : base("Select Game")
        {
            CreateBackButton("Cancel");
            CreateOkButton("Start", StartButton_Click);

            GamesListbox = new UIListbox();
            GamesListbox.SetDesignPosition(100, 80);
            GamesListbox.SetDesignSize(800, 350);
            GamesListbox.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac | UIAnchor.BottomFrac;
            GamesListbox.OnSelectedItemChanged += GamesListbox_OnSelectedItemChanged;
            Add(GamesListbox);

            ConfigureButton = new MainMenuButton("Configure...");
            ConfigureButton.SetDesignPosition(920, 80);
            ConfigureButton.SetDesignSize(150, 29);
            ConfigureButton.Anchor = UIAnchor.LeftFrac | UIAnchor.TopFrac;
            ConfigureButton.OnClick += ConfigureButton_OnClick;
            Add(ConfigureButton);

            AutoStartCheckbox = new UICheckbox("Auto Start");
            AutoStartCheckbox.SetDesignPosition(920, 150);
            AutoStartCheckbox.Anchor = UIAnchor.LeftFrac | UIAnchor.TopFrac;
            Add(AutoStartCheckbox);

            SettingsList = new MainMenuSettingsList(800, 350, 0.5f);
            SettingsList.SetDesignPosition(100, 450);
            SettingsList.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac | UIAnchor.BottomFrac;
            Add(SettingsList);
        }

        public override void ShowMenu(bool show)
        {
            if (show)
            {
                LoadGames();
            }
            base.ShowMenu(show);
        }

        private void LoadGames()
        {
            GamesListbox.ClearItems();
            GamesListbox.AddItem("None");

            var autostartstr = MainMenu.AutoStartGameSetting.GetString();
            Game autostartgame = null;
            var games = CodeXCore.GetGames(false);
            foreach (var game in games)
            {
                if (game.EnableMapView && game.GameFolderOk)
                {
                    GamesListbox.AddItem(game);
                    if (game.ShortName == autostartstr)
                    {
                        autostartgame = game;
                    }
                }
            }

            GamesListbox.SelectItemByValue((object)autostartgame ?? "None");

            AutoStartCheckbox.Checked = !string.IsNullOrEmpty(autostartstr);

        }

        private void SelectGame(Game g)
        {
            SelectedGame = g;
            SettingsList.ShowItems(g?.GetMapSettings());
        }

        private void SaveSelectedSettings()
        {
            bool savesettings = false;
            var autostartstr = "";
            if (AutoStartCheckbox.Checked)
            {
                autostartstr = SelectedGame?.ShortName ?? "None";
            }
            if (autostartstr != MainMenu.AutoStartGameSetting.GetString())
            {
                MainMenu.AutoStartGameSetting.Set(autostartstr);
                savesettings = true;
            }

            foreach (var item in SettingsList.Items)
            {
                item.ApplySetting();
                savesettings = true;
            }

            if (savesettings)
            {
                Settings.Save();
            }

        }

        private void StartSelectedGame()
        {
            MainMenu.StartGame(SelectedGame);
            MainMenu.ShowMenu(false);
        }


        private void GamesListbox_OnSelectedItemChanged(UIControl control)
        {
            SelectGame(GamesListbox.SelectedValue as Game);
        }

        private void ConfigureButton_OnClick(UIControl control, int button)
        {
            MainMenu?.SceneManager?.Core?.Form?.ShowGamesConfig(() =>
            {
                Canvas?.Invoke(LoadGames);
            });
        }

        private void StartButton_Click(UIControl control, int button)
        {
            SaveSelectedSettings();
            StartSelectedGame();
        }

    }


    public class MainMenuSettingsPanel : MainMenuPanel
    {
        public MainMenuTabs Tabs;
        public MainMenuSettingsGraphicsTab GraphicsTab;
        public MainMenuSettingsControlsTab ControlsTab;
        public MainMenuSettingsAllTab AllSettingsTab;
        public MainMenuButton ResetButton;

        public MainMenuSettingsPanel() : base("Settings")
        {
            CreateBackButton("Cancel");
            CreateOkButton("Apply Settings", ApplyButton_OnClick);


            GraphicsTab = new MainMenuSettingsGraphicsTab();
            ControlsTab = new MainMenuSettingsControlsTab();
            AllSettingsTab = new MainMenuSettingsAllTab();

            Tabs = new MainMenuTabs();
            Tabs.SetDesignSize(1550, 770);
            Tabs.SetDesignPosition(40, 80);
            Tabs.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac | UIAnchor.BottomFrac;
            Tabs.AddTab(GraphicsTab);
            Tabs.AddTab(ControlsTab);
            Tabs.AddTab(AllSettingsTab);
            Tabs.OnTabChanged += Tabs_OnTabChanged;
            Add(Tabs);

            ResetButton = new MainMenuButton("Reset Settings");
            ResetButton.SetDesignSize(110, 29);
            ResetButton.SetDesignPosition(1480, 80);
            ResetButton.Anchor = UIAnchor.TopFrac | UIAnchor.RightFrac;
            ResetButton.OnClick += ResetButton_OnClick;
            Add(ResetButton);

        }

        public override void ShowMenu(bool show)
        {
            if (show)
            {
                LoadSettings();
            }
            base.ShowMenu(show);
        }

        public void LoadSettings()
        {
            if (GraphicsTab.Visible)
            {
                GraphicsTab.LoadSettings();
            }
            if (ControlsTab.Visible)
            {
                ControlsTab.LoadSettings();
            }
            if (AllSettingsTab.Visible)
            {
                AllSettingsTab.LoadSettings();
            }
        }

        public void ApplySettings()
        {
            if (GraphicsTab.Visible)
            {
                GraphicsTab.ApplySettings();
            }
            if (ControlsTab.Visible)
            {
                ControlsTab.ApplySettings();
            }
            if (AllSettingsTab.Visible)
            {
                AllSettingsTab.ApplySettings();
            }
            Settings.Save();
        }

        public void ResetSettings()
        {
            void warn(string type, Action<UIDialog> callback)
            {
                UIDialog.Show(Canvas, "Warning!", $"Are you sure you want to reset {type} to their defaults?", UIDialogButtons.YesNo, callback);
            }
            void finish(bool requireRestart)
            {
                Settings.Save();
                if (requireRestart == false) return;
                UIDialog.Show(Canvas, "Restart Required", "Please restart CodeX to finish resetting settings to defaults.", UIDialogButtons.Ok, null);
            }
            if (GraphicsTab.Visible)
            {
                warn("graphics settings", d => 
                {
                    if (d.Result == UIDialogResult.Yes)
                    {
                        GraphicsTab.ResetSettings();
                        finish(false);//has its own restart warning
                    }
                });
            }
            else if (ControlsTab.Visible)
            {
                warn("control settings", d =>
                {
                    if (d.Result == UIDialogResult.Yes)
                    {
                        ControlsTab.ResetSettings();
                        finish(false);
                    }
                });
            }
            else if (AllSettingsTab.Visible)
            {
                warn("all settings", d =>
                {
                    if (d.Result == UIDialogResult.Yes)
                    {
                        AllSettingsTab.ResetSettings();
                        finish(true);
                    }
                });
            }
        }

        private void ApplyButton_OnClick(UIControl control, int button)
        {
            ApplySettings();
        }

        private void ResetButton_OnClick(UIControl control, int button)
        {
            ResetSettings();
        }

        private void Tabs_OnTabChanged(UIControl control)
        {
            LoadSettings();
        }

    }

    public class MainMenuSettingsGraphicsTab : MainMenuTab
    {
        public UIText AdapterLabel;
        public UIDropdown AdapterDropdown;
        public UIText WindowModeLabel;
        public UIDropdown WindowModeDropdown;
        public UIText UpscalingLabel;
        public UIDropdown UpscalingDropdown;
        public UIText UpscalingWidthLabel;
        public UINumEdit UpscalingWidthNumEdit;
        public UIText UpscalingFactorLabel;
        public UINumEdit UpscalingFactorNumEdit;
        public UIText AntialiasingLabel;
        public UIDropdown AntialiasingDropdown;
        public UICheckbox BloomCheckbox;
        public UICheckbox FlaresCheckbox;
        public UICheckbox ShadowsCheckbox;
        public UICheckbox SSAOCheckbox;
        public UICheckbox SSRCheckbox;


        public MainMenuSettingsGraphicsTab() : base("Graphics")
        {
            SetDesignSize(1500, 710);

            //TODO: ??? Quality Preset: high/low/potato?

            AdapterLabel = new UIText("Adapter");
            AdapterLabel.SetDesignSize(150, 30);
            AdapterLabel.SetDesignPosition(20, 21);
            Add(AdapterLabel);
            AdapterDropdown = new UIDropdown();
            AdapterDropdown.SetDesignSize(250, 20);
            AdapterDropdown.SetDesignPosition(170, 20);
            Add(AdapterDropdown);

            WindowModeLabel = new UIText("Window Mode");
            WindowModeLabel.SetDesignSize(150, 30);
            WindowModeLabel.SetDesignPosition(20, 51);
            Add(WindowModeLabel);
            WindowModeDropdown = new UIDropdown();
            WindowModeDropdown.SetDesignSize(250, 20);
            WindowModeDropdown.SetDesignPosition(170, 50);
            WindowModeDropdown.AddItems("Windowed", "Borderless", "Fullscreen Borderless");
            Add(WindowModeDropdown);

            UpscalingLabel = new UIText("Upscaling");
            UpscalingLabel.SetDesignSize(150, 30);
            UpscalingLabel.SetDesignPosition(20, 81);
            Add(UpscalingLabel);
            UpscalingDropdown = new UIDropdown();
            UpscalingDropdown.SetDesignSize(250, 20);
            UpscalingDropdown.SetDesignPosition(170, 80);
            UpscalingDropdown.AddItems("Off", "Auto", "Manual");
            UpscalingDropdown.OnSelectedItemChanged += UpscalingDropdown_OnSelectedItemChanged;
            Add(UpscalingDropdown);

            UpscalingWidthLabel = new UIText("Upscaling Max Width");
            UpscalingWidthLabel.SetDesignSize(150, 30);
            UpscalingWidthLabel.SetDesignPosition(20, 111);
            Add(UpscalingWidthLabel);
            UpscalingWidthNumEdit = new UINumEdit(UINumEditStyle.Buttons, 0);
            UpscalingWidthNumEdit.SetDesignSize(250, 20);
            UpscalingWidthNumEdit.SetDesignPosition(170, 110);
            UpscalingWidthNumEdit.SliderMin = 640;
            UpscalingWidthNumEdit.SliderMax = 2560;
            Add(UpscalingWidthNumEdit);

            UpscalingFactorLabel = new UIText("Upscaling Factor");
            UpscalingFactorLabel.SetDesignSize(150, 30);
            UpscalingFactorLabel.SetDesignPosition(20, 111);
            UpscalingFactorLabel.Visible = false;
            Add(UpscalingFactorLabel);
            UpscalingFactorNumEdit = new UINumEdit(UINumEditStyle.Slider, 0);
            UpscalingFactorNumEdit.SetDesignSize(250, 20);
            UpscalingFactorNumEdit.SetDesignPosition(170, 110);
            UpscalingFactorNumEdit.SliderMin = 1;
            UpscalingFactorNumEdit.SliderMax = 4;
            UpscalingFactorNumEdit.Visible = false;
            Add(UpscalingFactorNumEdit);

            AntialiasingLabel = new UIText("Antialiasing");
            AntialiasingLabel.SetDesignSize(150, 30);
            AntialiasingLabel.SetDesignPosition(20, 141);
            Add(AntialiasingLabel);
            AntialiasingDropdown = new UIDropdown();
            AntialiasingDropdown.SetDesignSize(250, 20);
            AntialiasingDropdown.SetDesignPosition(170, 140);
            AntialiasingDropdown.AddItems("None", "MSAA 4x", "SSAA 2x", "Custom");
            Add(AntialiasingDropdown);

            BloomCheckbox = new UICheckbox("Enable Bloom");
            BloomCheckbox.SetDesignPosition(170, 180);
            Add(BloomCheckbox);

            FlaresCheckbox = new UICheckbox("Enable Lens Flares");
            FlaresCheckbox.SetDesignPosition(170, 210);
            Add(FlaresCheckbox);

            ShadowsCheckbox = new UICheckbox("Enable Shadows");
            ShadowsCheckbox.SetDesignPosition(170, 240);
            Add(ShadowsCheckbox);

            SSAOCheckbox = new UICheckbox("Enable Screen Space Ambient Occlusion");
            SSAOCheckbox.SetDesignPosition(170, 270);
            Add(SSAOCheckbox);

            SSRCheckbox = new UICheckbox("Enable Screen Space Reflections");
            SSRCheckbox.SetDesignPosition(170, 300);
            SSRCheckbox.Visible = false;//TODO...
            Add(SSRCheckbox);

        }

        public void LoadSettings()
        {
            var adapters = Rendering.DirectX.DXManager.GetAvailableAdapters();
            var adapter = adapters.FirstOrDefault() ?? "<None!>";
            AdapterDropdown.ClearItems();
            AdapterDropdown.AddItem(adapter, true);//TODO: actually allow adapter selection...

            WindowModeDropdown.SelectItem(GetWindowModeSettingValue());

            var upscalemode = GetUpscalingSettingValue();
            UpscalingDropdown.SelectItem(upscalemode);
            UpscalingWidthNumEdit.SetValue(GetUpscalingWidthSettingValue());
            UpscalingWidthNumEdit.Visible = (upscalemode == "Auto");
            UpscalingWidthLabel.Visible = UpscalingWidthNumEdit.Visible;
            UpscalingFactorNumEdit.SetValue(GetUpscalingFactorSettingValue());
            UpscalingFactorNumEdit.Visible = (upscalemode == "Manual");
            UpscalingFactorLabel.Visible = UpscalingFactorNumEdit.Visible;

            AntialiasingDropdown.SelectItem(GetAntialiasingSettingValue());

            BloomCheckbox.Checked = Rendering.HDRScene.EnableBloom.GetBool();
            FlaresCheckbox.Checked = Rendering.HDRScene.EnableFlares.GetBool();
            ShadowsCheckbox.Checked = Rendering.Renderer.EnableShadows.GetBool();
            SSAOCheckbox.Checked = Rendering.DeferredScene.SSAOEnable.GetBool();
            SSRCheckbox.Checked = Rendering.DeferredScene.SSREnable.GetBool();
        }
        public void ApplySettings()
        {
            var needsrestart = false;

            var windowmode = WindowModeDropdown.SelectedText;
            if (windowmode != GetWindowModeSettingValue())
            {
                var maximised = false;
                var formborder = true;
                switch (windowmode)
                {
                    case "Borderless":
                        formborder = false;
                        break;
                    case "Fullscreen Borderless":
                        formborder = false;
                        maximised = true;
                        break;
                }
                Canvas?.Scene?.SceneMan?.Core?.Form?.SetWindowState(maximised, formborder);
            }

            var upscalemode = UpscalingDropdown.SelectedText;
            var upscalewidth = (int)UpscalingWidthNumEdit.Value;
            var upscalefactor = (float)UpscalingFactorNumEdit.Value;
            if (upscalemode != GetUpscalingSettingValue())
            {
                var upscaleauto = false;
                switch (upscalemode)
                {
                    case "Off":
                        upscalefactor = 1;
                        break;
                    case "Auto":
                        upscaleauto = true;
                        break;
                }
                Rendering.Upscaler.AutoSizeSetting.Set(upscaleauto);
                needsrestart = true;
            }
            if (upscalewidth != GetUpscalingWidthSettingValue())
            {
                Rendering.Upscaler.MaxWidthSetting.Set(upscalewidth);
                needsrestart = true;
            }
            if (upscalefactor != GetUpscalingFactorSettingValue())
            {
                Rendering.Upscaler.ScalingFactorSetting.Set(upscalefactor);
                needsrestart = true;
            }

            var aamode = AntialiasingDropdown.SelectedText;
            if (aamode != GetAntialiasingSettingValue())
            {
                var msaa = Rendering.Renderer.MultiSampleCount.GetInt();
                var ssaa = Rendering.Renderer.SuperSampleCount.GetInt();
                switch (aamode)
                {
                    case "None":
                        msaa = 1;
                        ssaa = 1;
                        break;
                    case "MSAA 4x":
                        msaa = 4;
                        ssaa = 1;
                        break;
                    case "SSAA 2x":
                        msaa = 1;
                        ssaa = 2;
                        break;
                    case "Custom":
                        break;
                }
                Rendering.Renderer.MultiSampleCount.Set(msaa);
                Rendering.Renderer.SuperSampleCount.Set(ssaa);
                needsrestart = true;
            }

            Rendering.HDRScene.EnableBloom.Set(BloomCheckbox.Checked);
            Rendering.HDRScene.EnableFlares.Set(FlaresCheckbox.Checked);
            Rendering.Renderer.EnableShadows.Set(ShadowsCheckbox.Checked);
            Rendering.DeferredScene.SSAOEnable.Set(SSAOCheckbox.Checked);
            Rendering.DeferredScene.SSREnable.Set(SSRCheckbox.Checked);

            if (needsrestart)
            {
                UIDialog.Show(Canvas, "Restart Required", "Please restart CodeX to finish applying these settings.", UIDialogButtons.Ok, null);
            }
        }
        public void ResetSettings()
        {
            WindowModeDropdown.SelectItem("Windowed");
            UpscalingDropdown.SelectItem("Auto");
            UpscalingWidthNumEdit.SetValue(1920);
            UpscalingFactorNumEdit.SetValue(1);
            AntialiasingDropdown.SelectItem("MSAA 4x");
            BloomCheckbox.Checked = true;
            FlaresCheckbox.Checked = true;
            ShadowsCheckbox.Checked = true;
            SSAOCheckbox.Checked = true;
            SSRCheckbox.Checked = true;
            ApplySettings();
        }

        private void UpscalingDropdown_OnSelectedItemChanged(UIControl control)
        {
            var mode = UpscalingDropdown.SelectedText;
            UpscalingWidthLabel.Visible = (mode == "Auto");
            UpscalingWidthNumEdit.Visible = UpscalingWidthLabel.Visible;
            UpscalingFactorLabel.Visible = (mode == "Manual");
            UpscalingFactorNumEdit.Visible = UpscalingFactorLabel.Visible;
        }


        private string GetWindowModeSettingValue()
        {
            var maximised = Settings.TryGetSetting("SceneForm.Maximised");
            var formborder = Settings.TryGetSetting("SceneForm.FormBorder");
            var windowmode = "Windowed";
            if (formborder == "None")
            {
                windowmode = (maximised == "True") ? "Fullscreen Borderless" : "Borderless";
            }
            return windowmode;
        }
        private string GetUpscalingSettingValue()
        {
            var upscaleauto = Rendering.Upscaler.AutoSizeSetting.GetBool();
            var upscalefactor = Rendering.Upscaler.ScalingFactorSetting.GetFloat();
            var upscalemode = upscaleauto ? "Auto" : (upscalefactor == 1) ? "Off" : "Manual";
            return upscalemode;
        }
        private int GetUpscalingWidthSettingValue()
        {
            return Rendering.Upscaler.MaxWidthSetting.GetInt();
        }
        private float GetUpscalingFactorSettingValue()
        {
            return Rendering.Upscaler.ScalingFactorSetting.GetFloat();
        }
        private string GetAntialiasingSettingValue()
        {
            var msaa = Rendering.Renderer.MultiSampleCount.GetInt();
            var ssaa = Rendering.Renderer.SuperSampleCount.GetInt();
            var aa = "None";
            if (msaa != 1) aa = (msaa == 4) ? "MSAA 4x" : "Custom";
            if (ssaa != 1) aa = (ssaa == 2) ? "SSAA 2x" : "Custom";
            return aa;
        }

    }

    public class MainMenuSettingsControlsTab : MainMenuTab
    {
        public MainMenuSettingsList BindingsList;

        public MainMenuSettingsControlsTab() : base("Controls")
        {
            SetDesignSize(1500, 710);

            var labelbox = new UIControl();
            labelbox.SetDesignSize(1450, 20);
            labelbox.SetDesignPosition(20, 10);
            labelbox.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            Add(labelbox);
            var label1 = new UIText("Control", true);
            label1.SetDesignPosition(0, 0);
            label1.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            labelbox.Add(label1);
            var label2 = new UIText("Mouse", true);
            label2.SetDesignPosition(0.25f * 1450, 0);
            label2.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            labelbox.Add(label2);
            var label3 = new UIText("Keyboard", true);
            label3.SetDesignPosition(0.5f * 1450, 0);
            label3.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            labelbox.Add(label3);
            var label4 = new UIText("Gamepad", true);
            label4.SetDesignPosition(0.75f * 1450, 0);
            label4.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            labelbox.Add(label4);

            BindingsList = new MainMenuSettingsList(1450, 670, 0.7f);
            BindingsList.RightPadding = 30;
            BindingsList.SetDesignPosition(20, 40);
            BindingsList.Anchor = UIAnchor.All;
            BindingsList.SplitFrac = 0.75f;
            Add(BindingsList);


        }

        public void LoadSettings()
        {
            var items = new List<MainMenuSettingsItem>();
            var bindings = InputBindings.AllBindings;
            if (bindings != null)
            {
                items.Add(new MainMenuSettingsControlsSensitivityItem(BindingsList));
                items.Add(new MainMenuSettingsControlsInvertItem(BindingsList));
                foreach (var kvp in bindings)
                {
                    items.Add(new MainMenuSettingsControlsItem(BindingsList, kvp.Value));
                }
            }
            //items.Sort((a, b) => a.TitleText.CompareTo(b.TitleText));
            BindingsList.ShowItems(items);
        }
        public void ApplySettings()
        {
            foreach (var item in BindingsList.Items)
            {
                item.ApplySetting();
            }
        }
        public void ResetSettings()
        {
            foreach (var item in BindingsList.Items)
            {
                item.ResetSetting();
            }
        }

    }

    public class MainMenuSettingsAllTab : MainMenuTab
    {
        public MainMenuSettingsList SettingsList;

        public MainMenuSettingsAllTab() : base("All Settings")
        {
            SetDesignSize(1500, 710);

            var label = new UIText("Settings are a work in progress. Edit the raw values here at your own risk!");
            label.SetDesignSize(1450, 30);
            label.SetDesignPosition(20, 10);
            label.Anchor = UIAnchor.Left | UIAnchor.Right | UIAnchor.Top;
            Add(label);

            SettingsList = new MainMenuSettingsList(1450, 670, 0.7f);
            SettingsList.RightPadding = 30;
            SettingsList.SetDesignPosition(20, 40);
            SettingsList.Anchor = UIAnchor.All;
            Add(SettingsList);

        }

        public void LoadSettings()
        {
            var items = new List<MainMenuSettingsItem>();
            foreach (var kvp in Settings.AllSettings)
            {
                items.Add(new MainMenuSettingsItem(SettingsList, kvp.Value));
            }
            items.Sort((a, b) => a.TitleText.CompareTo(b.TitleText));
            SettingsList.ShowItems(items);
        }
        public void ApplySettings()
        {
            foreach (var item in SettingsList.Items)
            {
                item.ApplySetting();
            }
        }
        public void ResetSettings()
        {
            foreach (var kvp in Settings.AllSettings)
            {
                kvp.Value.Reset();
            }
        }


    }


    public class MainMenuTutorialPanel : MainMenuPanel
    {
        public UIText TutorialText;

        public MainMenuTutorialPanel() : base("Tutorial")
        {
            CreateBackButton();

            TutorialText = new UIText();
            TutorialText.SetDesignPosition(100, 80);
            TutorialText.SetDesignSize(1200, 750);
            TutorialText.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac | UIAnchor.BottomFrac;
            TutorialText.TextAlign = UITextAlign.Center;
            TutorialText.TextWrap = true;
            TutorialText.TextShadow = true;
            TutorialText.Text = 
@"CodeX is a constant work in progress, and as such many features are temporary and/or incomplete.

T - Show/hide Toolbar
I - Show/hide Information panel
G - Show/hide Prefab Editor
B - Show/hide Asset Browser
W/A/S/D - Movement
Mouse wheel - Change movement speed
Alt - Toggle mouse cursor
C - Toggle mouse select
Left mouse (drag) - Rotate view (when mouse cursor visible)
Right mouse (drag) - Change time of day
Right mouse (click) - Select highlighted object
Middle mouse (click) - Toggle character mode

While in character mode, CodeX allows walking around in physics-enabled levels as a player would in a game.

Space - Jump
Shift - Sprint/Boost
Left mouse (click) - Fire random projectile
E - Pick up/drop targeted object
E - Enter/exit targeted vehicle
1 - Spawn a vehicle
2 - Reset current vehicle";
            Add(TutorialText);

        }

    }


    public class MainMenuAboutPanel : MainMenuPanel
    {
        public UIText AboutText1;
        public UIText AboutText2;
        public UIText AboutText3;
        public UIText AboutText4;
        public UIText AboutText5;

        public MainMenuAboutPanel() : base("CodeX by dexyfex")
        {
            CreateBackButton();

            var patrons = string.Join(" - ", Utilities.Patrons.UberTier);
            var contributors = string.Join(" - ", Utilities.Patrons.CodeContributors);

            AboutText1 = new UIText();
            AboutText1.SetDesignPosition(100, 80);
            AboutText1.SetDesignSize(1400, 100);
            AboutText1.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac;
            AboutText1.TextAlign = UITextAlign.Center;
            AboutText1.TextAutoEllipsis = true;
            AboutText1.TextWrap = true;
            AboutText1.TextShadow = true;
            AboutText1.ForeColour = new ColourF(0.5f, 1.0f, 0.0f, 1.0f);
            AboutText1.Text =
@"CodeX is developed and maintained thanks to community support.
It is a constant work-in-progress and has many bugs and missing features.
Please donate to dexyfex on Patreon or PayPal to ensure work can continue!";
            Add(AboutText1);

            AboutText2 = new UIText();
            AboutText2.SetDesignPosition(100, 180);
            AboutText2.SetDesignSize(1400, 200);
            AboutText2.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac;
            AboutText2.TextAlign = UITextAlign.Center;
            AboutText2.TextAutoEllipsis = true;
            AboutText2.TextWrap = true;
            AboutText2.TextShadow = true;
            AboutText2.Text =
@"Started in April 2022, CodeX is the spiritual successor to CodeWalker, map viewer and editor for Grand Theft Auto 5.
CodeX is designed as a more general purpose game modding engine with support for multiple games, featuring PBR rendering and BepuPhysics2. Many improvements have been made over CodeWalker.";
            Add(AboutText2);

            AboutText3 = new UIText();
            AboutText3.SetDesignPosition(100, 300);
            AboutText3.SetDesignSize(1400, 100);
            AboutText3.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac;
            AboutText3.TextAlign = UITextAlign.Center;
            AboutText3.TextAutoEllipsis = true;
            AboutText3.TextWrap = true;
            AboutText3.TextShadow = true;
            AboutText3.ForeColour = new ColourF(0.5f, 1.0f, 0.0f, 1.0f);
            AboutText3.Font = UIFont.MediumFont;
            AboutText3.Text =
@"Special thanks to contributors:
" + contributors;
            Add(AboutText3);

            AboutText4 = new UIText();
            AboutText4.SetDesignPosition(100, 450);
            AboutText4.SetDesignSize(1400, 280);
            AboutText4.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac | UIAnchor.BottomFrac;
            AboutText4.TextAlign = UITextAlign.Center;
            AboutText4.TextAutoEllipsis = true;
            AboutText4.TextWrap = true;
            AboutText4.TextShadow = true;
            AboutText4.Text =
@"Patrons Include:
" + patrons;
            Add(AboutText4);

            AboutText5 = new UIText();
            AboutText5.SetDesignPosition(100, 700);
            AboutText5.SetDesignSize(1400, 100);
            AboutText5.Anchor = UIAnchor.LeftFrac | UIAnchor.RightFrac | UIAnchor.TopFrac;
            AboutText5.TextAlign = UITextAlign.Center;
            AboutText5.TextAutoEllipsis = true;
            AboutText5.TextWrap = true;
            AboutText5.TextShadow = true;
            AboutText5.ForeColour = new ColourF(0.5f, 1.0f, 0.0f, 1.0f);
            AboutText5.Text =
@"Thanks to everyone that has donated for making this all possible. <3
-dexyfex

(if your name should be on this list or you want it removed, please contact me)";
            Add(AboutText5);

        }

    }



    public class MainMenuButton : UIButton
    {

        public MainMenuButton(string text) : base(text)
        {
            SetDesignSize(200, 29);
            TextAlign = UITextAlign.Left;
            TextOffset = new Vector2(10, 5);
            TextShadow = true;
            TextShadowOffset = new Vector2(11, 6);
            TextShadowColour = new ColourF(0, 0, 0, 0.2f);
        }

    }

    public class MainMenuTabs : UIControl
    {
        public List<MainMenuTab> Tabs = new();
        public List<UIButton> Buttons = new();
        public MainMenuTab CurrentTab;
        public event UIControlEventHandler OnTabChanged;
        public static readonly ColourF TabOffColour = new ColourF(0.5f, 0.5f, 0.5f, 0.75f);
        public static readonly ColourF TabOnColour = new ColourF(0.8f, 0.8f, 0.8f, 0.75f);


        public void AddTab(MainMenuTab tab)
        {
            var selected = (Tabs.Count == 0);
            tab.Visible = selected;
            Tabs.Add(tab);
            Add(tab);

            var b = new UIButton(tab.Name);
            b.SetButtonColour(selected ? TabOnColour : TabOffColour);
            b.TextShadow = true;
            b.TextShadowOffset = new Vector2(11, 6);
            b.TextShadowColour = new ColourF(0, 0, 0, 0.2f);
            b.TextAlign = UITextAlign.Left;
            b.TextOffset = new Vector2(10, 5);
            b.TextAutoSizePadding = new Vector2(10, 7);
            b.TextAutoSize = true;
            b.AutoSizeForText();
            b.OnClick += Button_OnClick;
            b.Tag = tab;
            Buttons.Add(b);
            Add(b);

            if (selected)
            {
                CurrentTab = tab;
            }
        }

        protected override void AnchorChildren()
        {
            var p = Vector3.Zero;
            foreach (var b in Buttons)
            {
                b.SetPosition(p);
                p.X += b.Size.X + 5;
            }
            p = new Vector3(0, 30, 0);
            var s = Size - p;
            foreach (var t in Tabs)
            {
                t.SetPosition(p);
                t.SetSize(s);
            }
            //base.AnchorChildren();
        }

        private void Button_OnClick(UIControl control, int button)
        {
            var tab = control.Tag as MainMenuTab;
            foreach (var t in Tabs)
            {
                t.Visible = (t == tab);
            }
            foreach (var b in Buttons)
            {
                var selected = (b == control);
                b.SetButtonColour(selected ? TabOnColour : TabOffColour);
            }
            if (CurrentTab != tab)
            {
                CurrentTab = tab;
                if (OnTabChanged != null)
                {
                    OnTabChanged(this);
                }
            }
        }

    }

    public class MainMenuTab : UIControl
    {
        public string Name;

        public MainMenuTab(string name)
        {
            Name = name;
        }
    }


    public class MainMenuSettingsList : UIScrollbox
    {
        public List<MainMenuSettingsItem> Items = new();
        public float SplitFrac = 0.7f;
        public float RightPadding = 10;
        public float ItemSpacing = 2;

        public MainMenuSettingsList(float designSizeX, float designSizeY, float splitFrac)
        {
            SplitFrac = splitFrac;
            DrawBacking = true;
            BackColour = new ColourF(0, 0, 0, 0.2f);
            ContentAutoResize = false;
            ContentArea.SetDesignSize(designSizeX, 30);
            SetDesignSize(designSizeX, designSizeY);
            SetScrollIncrements(64);
        }

        protected override void AnchorChildren()
        {
            var y = 0f;
            for (int i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                if (item == null) continue;
                y += item.DesignSize.Y + ItemSpacing;
            }
            ContentArea.SetSize(new Vector3(Size.X, y, 0));
            base.AnchorChildren();
        }

        public void ShowItems(IEnumerable<MainMenuSettingsItem> items)
        {
            Items.Clear();
            if (items != null)
            {
                var y = 0f;
                foreach (var item in items)
                {
                    item.SetDesignPosition(0, y);
                    item.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
                    y += item.DesignSize.Y + ItemSpacing;
                    Items.Add(item);
                }
            }

            ContentArea.ClearChildren();
            ContentArea.Add(Items);
            AnchorChildren();
        }
        public void ShowItems(IEnumerable<Setting> settings)
        {
            List<MainMenuSettingsItem> items = null;
            if (settings != null)
            {
                items = new List<MainMenuSettingsItem>();
                foreach (var setting in settings)
                {
                    items.Add(new MainMenuSettingsItem(this, setting));
                }
            }
            ShowItems(items);
        }

    }

    public class MainMenuSettingsItem : UIControl
    {
        public MainMenuSettingsList List;
        public float ControlWidth;
        public float ControlX;
        public string TitleText;
        public UIText TitleLabel;
        public UITextEdit ValueTextbox;
        public UICheckbox ValueCheckbox;
        public UIDropdown ValueDropdown;
        public Setting Setting;

        protected MainMenuSettingsItem(MainMenuSettingsList list)
        {
            List = list;
            DrawBacking = true;
            BackColour = new ColourF(0, 0, 0, 0.9f);

            var lw = list.DesignSize.X;
            SetDesignSize(lw, 30);
            ControlWidth = (lw * list.SplitFrac);// 200;
            ControlX = lw - ControlWidth - list.RightPadding;
        }
        public MainMenuSettingsItem(MainMenuSettingsList list, Setting setting) : this(list)
        {
            Setting = setting;

            AddTitle(setting.Name);//TODO: setting titles!

            if (setting.Type == SettingType.Bool)
            {
                AddCheckbox(setting.GetBool());
            }
            else if (setting.DropDownOptions != null)
            {
                AddDropdown(setting.DropDownOptions, setting.ToString());
            }
            else
            {
                AddTextbox(setting.ToString());
            }
        }

        protected void AddTitle(string text)
        {
            TitleText = text;
            TitleLabel = new UIText(text);
            TitleLabel.SetDesignPosition(5, 5);
            TitleLabel.SetDesignSize(ControlX, 30);
            TitleLabel.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            TitleLabel.TextAutoEllipsis = true;
            TitleLabel.TextOffset = new Vector2(3, 0);
            Add(TitleLabel);

        }
        protected void AddTextbox(string text)
        {
            ValueTextbox = new UITextEdit();
            ValueTextbox.SetDesignPosition(ControlX, 5);
            ValueTextbox.SetDesignSize(ControlWidth, 20);
            ValueTextbox.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            ValueTextbox.SetText(text);
            Add(ValueTextbox);
        }
        protected void AddCheckbox(bool check)
        {
            ValueCheckbox = new UICheckbox("Enable");
            ValueCheckbox.SetDesignPosition(ControlX, 5);
            ValueCheckbox.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            ValueCheckbox.Checked = check;
            Add(ValueCheckbox);
        }
        protected void AddDropdown(string[] options, string selected)
        {
            ValueDropdown = new UIDropdown();
            ValueDropdown.SetDesignPosition(ControlX, 5);
            ValueDropdown.SetDesignSize(Math.Min(ControlWidth, 300), 20);
            ValueDropdown.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            ValueDropdown.AddItems(options);
            ValueDropdown.SelectItem(selected);
            Add(ValueDropdown);
        }

        public virtual void ApplySetting()
        {
            if (ValueCheckbox != null)
            {
                var val = ValueCheckbox.Checked;
                Setting.Set(val);
            }
            else if (ValueDropdown != null)
            {
                var val = ValueDropdown.SelectedText;
                Setting.Parse(val);
            }
            else
            {
                var val = ValueTextbox.Text;
                Setting.Parse(val);
            }
        }
        public virtual void ResetSetting()
        {
            Setting?.Reset();
        }
    }

    public class MainMenuSettingsControlsItem : MainMenuSettingsItem
    {
        public InputBinding Binding;
        public InputMouseAxes MouseAxes;
        public InputMouseButtons MouseButtons;
        public InputKeys[] Keys;
        public InputGamepadAxes GamepadAxes;
        public SharpDX.XInput.GamepadButtonFlags GamepadButtons;
        public UIButton MouseButton;
        public UIButton KeysButton;
        public UIButton GamepadButton;

        public MainMenuSettingsControlsItem(MainMenuSettingsList list, InputBinding binding) : base(list)
        {
            Binding = binding;
            MouseAxes = binding.MouseAxes;
            MouseButtons = binding.MouseButtons;
            Keys = binding.Keys;
            GamepadAxes = binding.GamepadAxes;
            GamepadButtons = binding.GamepadButtons;

            AddTitle(binding.Name);

            var cx = ControlX;
            MouseButton = new UIButton(GetMouseButtonText(MouseAxes, MouseButtons));
            MouseButton.SetDesignSize(100, 24);
            MouseButton.SetDesignPosition(cx, 3);
            MouseButton.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            MouseButton.OnClick += MouseButton_OnClick;
            Add(MouseButton);

            cx = (list.DesignSize.X * 0.5f) - list.RightPadding;
            KeysButton = new UIButton(GetKeysButtonText(Keys));
            KeysButton.SetDesignSize(100, 24);
            KeysButton.SetDesignPosition(cx, 3);
            KeysButton.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            KeysButton.OnClick += KeyboardButton_OnClick;
            Add(KeysButton);

            cx = (list.DesignSize.X * 0.75f) - list.RightPadding;
            GamepadButton = new UIButton(GetGamepadButtonText(GamepadAxes, GamepadButtons));
            GamepadButton.SetDesignSize(100, 24);
            GamepadButton.SetDesignPosition(cx, 3);
            GamepadButton.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            GamepadButton.OnClick += GamepadButton_OnClick;
            Add(GamepadButton);
        }


        private void MouseButton_OnClick(UIControl control, int button)
        {
            var box = new UIControl();
            box.SetDesignSize(300, 150);
            var nameLabel = new UIText("Binding: " + Binding.Name, true);
            nameLabel.SetDesignPosition(20, 5);
            box.Add(nameLabel);
            var axisLabel = new UIText("Mouse Axis:", true);
            axisLabel.SetDesignPosition(20, 35);
            box.Add(axisLabel);
            var axisDropdown = new UIDropdown();
            axisDropdown.SetDesignSize(140, 20);
            axisDropdown.SetDesignPosition(130, 34);
            axisDropdown.AddItems(InputBinding.MouseAxesOptions);
            axisDropdown.SelectItem(InputBinding.GetMouseAxesString(MouseAxes));
            box.Add(axisDropdown);
            var buttonLabel = new UIText("Mouse Button:", true);
            buttonLabel.SetDesignPosition(20, 70);
            box.Add(buttonLabel);
            var buttonDropdown = new UIDropdown();
            buttonDropdown.SetDesignSize(140, 20);
            buttonDropdown.SetDesignPosition(130, 69);
            buttonDropdown.AddItems(InputBinding.MouseButtonsOptions);
            buttonDropdown.SelectItem(InputBinding.GetMouseButtonsString(MouseButtons));
            box.Add(buttonDropdown);

            UIDialog.Show(Canvas, "Edit Mouse Binding: " + Binding.Name, box, UIDialogButtons.OkCancel, d =>
            {
                if (d.Result == UIDialogResult.Ok)
                {
                    MouseAxes = InputBinding.GetMouseAxesValue(axisDropdown.SelectedText);
                    MouseButtons = InputBinding.GetMouseButtonsValue(buttonDropdown.SelectedText);
                    MouseButton.SetText(GetMouseButtonText(MouseAxes, MouseButtons));
                }
                MouseButton.Focus();
            });
        }
        private void KeyboardButton_OnClick(UIControl control, int button)
        {
            var box = new UIControl();
            box.SetDesignSize(300, 180);
            var nameLabel = new UIText("Binding: " + Binding.Name, true);
            nameLabel.SetDesignPosition(20, 5);
            box.Add(nameLabel);
            var keysLabel = new UIText("Key(s):", true);
            keysLabel.SetDesignPosition(20, 35);
            box.Add(keysLabel);
            var keysDropdown = new UIDropdown(true);
            keysDropdown.SetDesignSize(150, 20);
            keysDropdown.SetDesignPosition(120, 34);
            keysDropdown.AddItems(InputBinding.KeysOptions);
            keysDropdown.SelectItem(InputBinding.GetKeysString(Keys));
            box.Add(keysDropdown);
            var infoLabel = new UIText("Select a key to bind from the drop down list, or type in the box. Multiple bindings can be separated by a space.");
            infoLabel.TextWrap = true;
            infoLabel.SetDesignSize(260, 60);
            infoLabel.SetDesignPosition(20, 70);
            box.Add(infoLabel);

            UIDialog.Show(Canvas, "Edit Keyboard Binding: " + Binding.Name, box, UIDialogButtons.OkCancel, d =>
            {
                if (d.Result == UIDialogResult.Ok)
                {
                    Keys = InputBinding.GetKeysValue(keysDropdown.SelectedText);
                    KeysButton.SetText(GetKeysButtonText(Keys));
                }
                KeysButton.Focus();
            });
        }
        private void GamepadButton_OnClick(UIControl control, int button)
        {
            var box = new UIControl();
            box.SetDesignSize(300, 150);
            var nameLabel = new UIText("Binding: " + Binding.Name, true);
            nameLabel.SetDesignPosition(20, 5);
            box.Add(nameLabel);
            var axisLabel = new UIText("Gamepad Axis:", true);
            axisLabel.SetDesignPosition(20, 35);
            box.Add(axisLabel);
            var axisDropdown = new UIDropdown();
            axisDropdown.SetDesignSize(140, 20);
            axisDropdown.SetDesignPosition(130, 34);
            axisDropdown.AddItems(InputBinding.GamepadAxesOptions);
            axisDropdown.SelectItem(InputBinding.GetGamepadAxesString(GamepadAxes));
            box.Add(axisDropdown);
            var buttonLabel = new UIText("Gamepad Button:", true);
            buttonLabel.SetDesignPosition(20, 70);
            box.Add(buttonLabel);
            var buttonDropdown = new UIDropdown();
            buttonDropdown.SetDesignSize(140, 20);
            buttonDropdown.SetDesignPosition(130, 69);
            buttonDropdown.AddItems(InputBinding.GamepadButtonsOptions);
            buttonDropdown.SelectItem(InputBinding.GetGamepadButtonsString(GamepadButtons));
            box.Add(buttonDropdown);

            UIDialog.Show(Canvas, "Edit Gamepad Binding: " + Binding.Name, box, UIDialogButtons.OkCancel, d =>
            {
                if (d.Result == UIDialogResult.Ok)
                {
                    GamepadAxes = InputBinding.GetGamepadAxesValue(axisDropdown.SelectedText);
                    GamepadButtons = InputBinding.GetGamepadButtonsValue(buttonDropdown.SelectedText);
                    GamepadButton.SetText(GetGamepadButtonText(GamepadAxes, GamepadButtons));
                }
                GamepadButton.Focus();
            });
        }


        public override void ApplySetting()
        {
            Binding.MouseAxes = MouseAxes;
            Binding.MouseButtons = MouseButtons;
            Binding.Keys = Keys;
            Binding.GamepadAxes = GamepadAxes;
            Binding.GamepadButtons = GamepadButtons;
            Binding.UpdateSetting();
        }

        public override void ResetSetting()
        {
            Binding.ResetToDefault();
            MouseAxes = Binding.MouseAxes;
            MouseButtons = Binding.MouseButtons;
            Keys = Binding.Keys;
            GamepadAxes = Binding.GamepadAxes;
            GamepadButtons = Binding.GamepadButtons;
            MouseButton.SetText(GetMouseButtonText(MouseAxes, MouseButtons));
            KeysButton.SetText(GetKeysButtonText(Keys));
            GamepadButton.SetText(GetGamepadButtonText(GamepadAxes, GamepadButtons));
        }


        private string GetMouseButtonText(InputMouseAxes ma, InputMouseButtons mb)
        {
            var mt = "";
            if (ma != InputMouseAxes.None) mt = InputBinding.GetMouseAxesString(ma);
            if (mb != InputMouseButtons.None) mt = InputBinding.GetMouseButtonsString(mb);
            return mt;
        }
        private string GetKeysButtonText(InputKeys[] keys)
        {
            return InputBinding.GetKeysString(keys);
        }
        private string GetGamepadButtonText(InputGamepadAxes ga, SharpDX.XInput.GamepadButtonFlags gb)
        {
            var gt = "";
            if (ga != InputGamepadAxes.None) gt = InputBinding.GetGamepadAxesString(ga);
            if (gb != SharpDX.XInput.GamepadButtonFlags.None) gt = InputBinding.GetGamepadButtonsString(gb);
            return gt;
        }

    }
    public class MainMenuSettingsControlsSensitivityItem : MainMenuSettingsItem
    {
        public UINumEdit MouseXYNumEdit;
        public UINumEdit MouseWheelNumEdit;
        public UINumEdit GamepadLNumEdit;
        public UINumEdit GamepadRNumEdit;
        public UIText MouseXYLabel;
        public UIText MouseWheelLabel;
        public UIText GamepadLLabel;
        public UIText GamepadRLabel;

        public MainMenuSettingsControlsSensitivityItem(MainMenuSettingsList list) : base(list)
        {
            AddTitle("Sensitivity");

            var cx = ControlX;
            MouseXYLabel = new UIText("XY");
            MouseXYLabel.SetDesignSize(40, 20);
            MouseXYLabel.SetDesignPosition(cx, 5);
            MouseXYLabel.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            MouseXYLabel.TextAlign = UITextAlign.Right;
            MouseXYLabel.TextRightPadding = new Vector2(5, 0);
            Add(MouseXYLabel);
            MouseXYNumEdit = new UINumEdit(UINumEditStyle.Buttons, 2);
            MouseXYNumEdit.SetDesignSize(80, 20);
            MouseXYNumEdit.SetDesignPosition(cx + 40, 4);
            MouseXYNumEdit.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            MouseXYNumEdit.SetValue(InputManager.MouseSensitivity.GetFloat() * 1000.0f);
            Add(MouseXYNumEdit);

            cx += 180;
            MouseWheelLabel = new UIText("Wheel");
            MouseWheelLabel.SetDesignSize(80, 20);
            MouseWheelLabel.SetDesignPosition(cx, 5);
            MouseWheelLabel.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            MouseWheelLabel.TextAlign = UITextAlign.Right;
            MouseWheelLabel.TextRightPadding = new Vector2(5, 0);
            Add(MouseWheelLabel);
            MouseWheelNumEdit = new UINumEdit(UINumEditStyle.Buttons, 2);
            MouseWheelNumEdit.SetDesignSize(80, 20);
            MouseWheelNumEdit.SetDesignPosition(cx + 80, 4);
            MouseWheelNumEdit.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            MouseWheelNumEdit.SetValue(InputManager.MouseWheelSensitivity.GetFloat() * 10.0f);
            Add(MouseWheelNumEdit);


            cx = (list.DesignSize.X * 0.7f) - list.RightPadding;
            GamepadLLabel = new UIText("L");
            GamepadLLabel.SetDesignSize(40, 20);
            GamepadLLabel.SetDesignPosition(cx, 5);
            GamepadLLabel.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            GamepadLLabel.TextAlign = UITextAlign.Right;
            GamepadLLabel.TextRightPadding = new Vector2(5, 0);
            Add(GamepadLLabel);
            GamepadLNumEdit = new UINumEdit(UINumEditStyle.Buttons, 2);
            GamepadLNumEdit.SetDesignSize(80, 20);
            GamepadLNumEdit.SetDesignPosition(cx + 40, 4);
            GamepadLNumEdit.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            GamepadLNumEdit.SetValue(InputManager.LThumbSensitivity.GetFloat());
            Add(GamepadLNumEdit);

            cx += 150;
            GamepadRLabel = new UIText("R");
            GamepadRLabel.SetDesignSize(80, 20);
            GamepadRLabel.SetDesignPosition(cx, 5);
            GamepadRLabel.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            GamepadRLabel.TextAlign = UITextAlign.Right;
            GamepadRLabel.TextRightPadding = new Vector2(5, 0);
            Add(GamepadRLabel);
            GamepadRNumEdit = new UINumEdit(UINumEditStyle.Buttons, 2);
            GamepadRNumEdit.SetDesignSize(80, 20);
            GamepadRNumEdit.SetDesignPosition(cx + 80, 4);
            GamepadRNumEdit.Anchor = UIAnchor.Top | UIAnchor.LeftFrac | UIAnchor.RightFrac;
            GamepadRNumEdit.SetValue(InputManager.RThumbSensitivity.GetFloat());
            Add(GamepadRNumEdit);

        }
        
        public override void ApplySetting()
        {
            InputManager.MouseSensitivity.Set((float)(MouseXYNumEdit.Value * 0.001m));
            InputManager.MouseWheelSensitivity.Set((float)(MouseWheelNumEdit.Value * 0.1m));
            InputManager.LThumbSensitivity.Set((float)GamepadLNumEdit.Value);
            InputManager.RThumbSensitivity.Set((float)GamepadRNumEdit.Value);
        }
        public override void ResetSetting()
        {
            InputManager.MouseSensitivity.Reset();
            InputManager.MouseWheelSensitivity.Reset();
            InputManager.LThumbSensitivity.Reset();
            InputManager.RThumbSensitivity.Reset();
            MouseXYNumEdit.SetValue(InputManager.MouseSensitivity.GetFloat() * 1000.0f);
            MouseWheelNumEdit.SetValue(InputManager.MouseWheelSensitivity.GetFloat() * 10.0f);
            GamepadLNumEdit.SetValue(InputManager.LThumbSensitivity.GetFloat());
            GamepadRNumEdit.SetValue(InputManager.RThumbSensitivity.GetFloat());
        }
    }
    public class MainMenuSettingsControlsInvertItem : MainMenuSettingsItem
    {
        public UICheckbox MouseCheckbox;
        public UICheckbox LThumbCheckbox;
        public UICheckbox RThumbCheckbox;

        public MainMenuSettingsControlsInvertItem(MainMenuSettingsList list) : base(list)
        {
            AddTitle("Invert Y");

            var cx = ControlX;
            MouseCheckbox = new UICheckbox("Invert Mouse Y");
            MouseCheckbox.SetDesignPosition(cx, 5);
            MouseCheckbox.Anchor = UIAnchor.Top | UIAnchor.LeftFrac;
            MouseCheckbox.Checked = InputManager.MouseInvert.GetBool();
            Add(MouseCheckbox);

            cx = list.DesignSize.X - list.RightPadding - 250;
            var thumbs = new UIControl();//align the checkboxes a bit better
            thumbs.SetDesignPosition(cx, 0);
            thumbs.SetDesignSize(240, 20);
            thumbs.Anchor = UIAnchor.Top | UIAnchor.RightFrac;
            Add(thumbs);

            LThumbCheckbox = new UICheckbox("Invert L Thumb");
            LThumbCheckbox.SetDesignPosition(0, 5);
            LThumbCheckbox.Anchor = UIAnchor.Top | UIAnchor.Left;
            LThumbCheckbox.Checked = InputManager.LThumbInvert.GetBool();
            thumbs.Add(LThumbCheckbox);

            RThumbCheckbox = new UICheckbox("Invert R Thumb");
            RThumbCheckbox.SetDesignPosition(120, 5);
            RThumbCheckbox.Anchor = UIAnchor.Top | UIAnchor.Left;
            RThumbCheckbox.Checked = InputManager.RThumbInvert.GetBool();
            thumbs.Add(RThumbCheckbox);

        }

        public override void ApplySetting()
        {
            InputManager.MouseInvert.Set(MouseCheckbox.Checked);
            InputManager.LThumbInvert.Set(LThumbCheckbox.Checked);
            InputManager.RThumbInvert.Set(RThumbCheckbox.Checked);
        }
        public override void ResetSetting()
        {
            InputManager.MouseInvert.Reset();
            InputManager.LThumbInvert.Reset();
            InputManager.RThumbInvert.Reset();
            MouseCheckbox.Checked = InputManager.MouseInvert.GetBool();
            LThumbCheckbox.Checked = InputManager.LThumbInvert.GetBool();
            RThumbCheckbox.Checked = InputManager.RThumbInvert.GetBool();
        }
    }

}
