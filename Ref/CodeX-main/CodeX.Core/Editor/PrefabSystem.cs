using CodeX.Core.Engine;
using CodeX.Core.Menus;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Editor
{

    public class PrefabSystem
    {
        public EditorScene Editor;
        public Player Player;
        public Level Level;
        public PrefabSystemUI UI;
        public bool Enabled;
        public Entity CurrentInstance;
        public float SpawnDistanceFactor = 1.5f;//multiple of instance's radius  TODO: make this a setting
        public bool LockInstanceToCamera = true;


        public bool EditorVisible
        {
            get => Enabled;
            set
            {
                if (Enabled == value) return;
                Enabled = value;
                if (Enabled)
                {
                    Editor.EditorUI?.Add(UI);
                    if (CurrentInstance != null)
                    {
                        Level?.Add(CurrentInstance, true);
                    }
                }
                else
                {
                    Editor.EditorUI?.Remove(UI);
                    if (CurrentInstance != null)
                    {
                        Level?.Remove(CurrentInstance);
                    }
                }
                Editor.RaisePrefabEditorVisibilityChanged();
            }
        }


        public PrefabSystem(EditorScene editor)
        {
            Editor = editor;
            UI = new PrefabSystemUI(this);
        }

        public void Update(InputManager input, float elapsed)
        {
            if (input.IsButtonJustPressed("TogglePrefabs"))
            {
                EditorVisible = !EditorVisible;
            }
            if (Enabled == false) return;

            EnsureLevel();


            if (LockInstanceToCamera)
            {
                CurrentInstance?.SetPosition(GetInstanceSpawnPos());
            }

            CurrentInstance?.Animator?.Update(elapsed);

            ////DEBUG MAKE ALL BONES ROTATE
            //var skel = CurrentInstance?.Skeleton;
            //var bones = skel?.Bones;
            //var rot = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1, 1, 0.3f)), 0.1f * elapsed);
            //if (bones != null)
            //{
            //    foreach (var bone in bones)
            //    {
            //        if (bone == null) continue;
            //        bone.Rotation = rot * bone.Rotation;
            //        bone.ResetAnimTransform();
            //    }
            //}
            //skel?.ResetBoneTransforms();
            //CurrentInstance?.Piece?.UpdateRigs();

        }


        private void EnsureLevel()
        {
            var l = Editor?.CurrentLevel;
            if (Level != l)
            {
                Level = l;
                Player = Editor?.CurrentPlayer;
                UI?.SetGame(Editor?.Game);
            }
        }

        public void SetPrefabInstance(Entity inst)
        {
            var curTime = 0.0;
            if (CurrentInstance == inst) return;
            if ((CurrentInstance != null) && (CurrentInstance.Level == Level))
            {
                curTime = CurrentInstance.Animator?.CurrentTime ?? curTime;
                Level?.Remove(CurrentInstance);
            }
            CurrentInstance = inst;
            if (CurrentInstance != null)
            {
                if (CurrentInstance.Animator != null) CurrentInstance.Animator.CurrentTime = curTime;
                CurrentInstance.SetPosition(GetInstanceSpawnPos());
                CurrentInstance.PhysicsType = Physics.PhysicsObjectType.Static;//don't let physics take over this instance
                Level?.Add(CurrentInstance, true);
            }
        }


        public Vector3 GetInstanceSpawnPos()
        {
            var pp = Player.Position;
            var vd = Player.Camera.ViewDirection;
            if (CurrentInstance == null)
            {
                return pp + vd * SpawnDistanceFactor;
            }
            else
            {
                return pp + vd * (CurrentInstance.BoundingSphere.Radius * SpawnDistanceFactor);
            }
        }

    }


    public class PrefabSystemUI : UIControl
    {
        public Game Game;
        public PrefabSystem PrefabSystem;
        public PrefabManager PrefabManager;
        public Prefab Prefab;
        public Entity PrefabInstance;
        public object InstanceSyncRoot = new();

        public enum PrefabSystemUIMode
        {
            SelectGame = 0,
            SelectType = 1,
            SelectName = 2,
        }
        public PrefabSystemUIMode Mode;
        public string SelectedType;
        public string SelectedName;
        public object SelectedSlotOption;
        public UIText StatusLabel;
        public SideMenuButtons TypeMenu;
        public UIScrollbox ItemScrollbox;
        public SideMenuDropdown NameDropdown;
        public List<SideMenuDropdown> SlotDropdowns = new();
        public UICheckbox LockCheckbox;//TODO: put this in an options UI?



        public PrefabSystemUI(PrefabSystem system)
        {
            PrefabSystem = system;

            SetDesignSize(1920, 1080);
            Anchor = UIAnchor.All;

            StatusLabel = new UIText("[No game selected]");
            StatusLabel.SetDesignPosition(10, 10);
            StatusLabel.SetDesignSize(400, 20);
            StatusLabel.TextOverflow = true;
            StatusLabel.TextShadow = true;
            Add(StatusLabel);

            TypeMenu = new SideMenuButtons();
            TypeMenu.SetDesignPosition(10, 40);
            TypeMenu.SetDesignSize(220, 500);
            TypeMenu.Anchor = UIAnchor.Left | UIAnchor.Top;
            TypeMenu.OnSideMenuClick += TypeMenu_OnSideMenuClick;
            Add(TypeMenu);

            ItemScrollbox = new UIScrollbox();
            ItemScrollbox.SetDesignPosition(10, 80);
            ItemScrollbox.SetDesignSize(210, 980);
            ItemScrollbox.Anchor = UIAnchor.Top | UIAnchor.Bottom | UIAnchor.Left;
            ItemScrollbox.CanFocus = false;
            ItemScrollbox.Visible = false;
            Add(ItemScrollbox);

            NameDropdown = new SideMenuDropdown(0);
            NameDropdown.Anchor = UIAnchor.Top | UIAnchor.Left;
            NameDropdown.SetDesignPosition(0, 0);
            NameDropdown.OnSelectedItemChanged += NameDropdown_OnSelectedItemChanged;
            ItemScrollbox.ContentArea.Add(NameDropdown);

            LockCheckbox = new UICheckbox("Lock to camera");
            LockCheckbox.SetDesignPosition(0, 40);
            LockCheckbox.Checked = true;
            LockCheckbox.OnClick += LockCheckbox_OnClick;
            ItemScrollbox.ContentArea.Add(LockCheckbox);

            ItemScrollbox.ContentArea.ResizeToFitChildren();
            ItemScrollbox.UpdateContentPosition();
            ItemScrollbox.UpdateScrollBars();
        }

        private void ResetMenu()
        {
            TypeMenu.ShowMenu(null, false);
            ItemScrollbox.Visible = false;
            NameDropdown.ClearItems();
        }

        public void SetGame(Game game)
        {
            if (Game == game) return;
            Game = game;

            if (Game == null)
            {
                ResetMenu();
                return;
            }

            StatusLabel.SetText($"Loading {Game.Name} prefabs...");

            Task.Run(() => 
            {
                var pfm = Game.GetPrefabManager();
                var ptl = pfm?.GetTypeList();
                Canvas?.Invoke(() => 
                {
                    PrefabManager = pfm;
                    Mode = PrefabSystemUIMode.SelectType;
                    TypeMenu.ShowMenu(ptl, false);
                    StatusLabel.SetText(Game.Name);
                    ItemScrollbox.Visible = false;
                });
            });

        }

        public void ShowTypeSelect()
        {
            Task.Run(() =>
            {
                var ptl = PrefabManager?.GetTypeList();
                Canvas?.Invoke(() =>
                {
                    Mode = PrefabSystemUIMode.SelectType;
                    TypeMenu.ShowMenu(ptl, false);
                    ItemScrollbox.Visible = false;
                });
            });
        }

        public void SelectType(string type)
        {
            if (string.IsNullOrEmpty(type) || (type == "[Select type]") || (PrefabManager == null) || (Game == null))
            {
                ResetMenu();
                return;
            }

            StatusLabel.SetText($"Loading {Game.Name} {type} list...");

            Mode = PrefabSystemUIMode.SelectName;
            TypeMenu.ShowMenu(new[] { type }, false);
            SelectedType = type;

            Task.Run(() =>
            {
                var pfl = PrefabManager.GetPrefabList(type);
                Canvas?.Invoke(() =>
                {
                    var list = (pfl != null) ? new List<string>(pfl) : new();
                    list.Sort();
                    NameDropdown.SelectItem(null);
                    NameDropdown.ClearItems();
                    NameDropdown.AddItem($"[Select...]", true);
                    NameDropdown.AddItems(list.ToArray());
                    ItemScrollbox.Visible = true;
                    StatusLabel.SetText(Game.Name);
                });
            });
        }

        public void SelectName(string name)
        {
            if (string.IsNullOrEmpty(name) || name == $"[Select...]" || (PrefabManager == null) || (Game == null))
            {
                LoadPrefabInstance(null, null);
                return;
            }

            StatusLabel.SetText($"Loading {Game.Name} {name}...");

            SelectedName = name;
            Task.Run(() =>
            {
                var p = PrefabManager.GetPrefab(SelectedType, name);
                var e = p?.CreateInstance();
                Canvas?.Invoke(() =>
                {
                    if (name != SelectedName) return;
                    LoadPrefabInstance(p, e);
                });
            });
        }

        public void SelectSlotOption(PrefabSlot slot, object option)
        {
            if (slot == null) return;

            var i = PrefabInstance as PrefabInstance;
            if (i == null) return;

            SelectedSlotOption = option;

            Task.Run(() =>
            {
                lock (InstanceSyncRoot)
                {
                    i.SetSlotOption(slot, option);
                }
                Canvas?.Invoke(() =>
                {
                    if (option != SelectedSlotOption) return;

                    var slots = Prefab?.Slots;
                    foreach (var oslot in slots)
                    {
                        if (oslot.DependentOnSlot == slot)
                        {
                            RefreshSlotDropdown(oslot);
                        }
                    }

                });
            });

        }


        private void LoadPrefabInstance(Prefab p, Entity e)
        {
            Prefab = p;
            PrefabInstance = e;
            PrefabSystem.SetPrefabInstance(e);
            StatusLabel.SetText(Game?.Name ?? "[No game selected]");

            if (SlotDropdowns.Count > 0) ItemScrollbox.ContentArea.Remove(SlotDropdowns);
            SlotDropdowns.Clear();

            var inst = e as PrefabInstance;
            var slots = p?.Slots;
            if (slots != null)
            {
                foreach (var slot in slots)
                {
                    inst.GetSlotOptions(slot, out var options, out var defaultOption);
                    var hasOptions = (options != null) && (options.Length > 0);
                    var slotdd = new SideMenuDropdown(0);
                    slotdd.Tag = slot;
                    slotdd.FieldNameText = slot.ShowFieldName ? slot.Name : null;
                    slotdd.OnSelectedItemChanged += SlotDropdown_OnSelectedItemChanged;
                    if (hasOptions)
                    {
                        slotdd.AddItems(options);
                        slotdd.SelectItem(defaultOption, false);
                    }
                    SlotDropdowns.Add(slotdd);
                }
            }

            LayoutSlotDropdowns();

            if (SlotDropdowns.Count > 0) ItemScrollbox.ContentArea.Add(SlotDropdowns);

        }
        private void RefreshSlotDropdown(PrefabSlot slot)
        {
            var inst = PrefabInstance as PrefabInstance;
            if (inst == null) return;

            SideMenuDropdown dd = null;
            foreach (var slotdd in SlotDropdowns)
            {
                if (slotdd.Tag == slot)
                {
                    dd = slotdd;
                    break;
                }
            }
            if (dd == null) return;

            dd.ClearItems(false);

            inst.GetSlotOptions(slot, out var options, out var defaultOption);
            var hasOptions = (options != null) && (options.Length > 0);
            if (hasOptions)
            {
                dd.AddItems(options);
                dd.SelectItem(defaultOption, false);
            }

            LayoutSlotDropdowns();

            var slots = Prefab?.Slots;
            foreach (var oslot in slots)
            {
                if (oslot.DependentOnSlot == slot)
                {
                    RefreshSlotDropdown(oslot);
                }
            }

        }
        private void LayoutSlotDropdowns()
        {
            var voffset = 40.0f;
            foreach (var slotdd in SlotDropdowns)
            {
                if (slotdd.Items.Count == 0)
                {
                    slotdd.Visible = false;
                }
                else
                {
                    slotdd.SetDesignPosition(0, voffset);
                    slotdd.Visible = true;
                    voffset += slotdd.DesignSize.Y + 2.0f;
                }
            }
            if (SlotDropdowns.Count > 0)
            {
                voffset += 8.0f;
            }
            LockCheckbox.SetDesignPosition(0, voffset);

            ItemScrollbox.ContentArea.ResizeToFitChildren();
            ItemScrollbox.UpdateContentPosition();
            ItemScrollbox.UpdateScrollBars();
        }


        private void TypeMenu_OnSideMenuClick(UIControl control, object option)
        {
            var str = option as string;
            switch (Mode)
            {
                case PrefabSystemUIMode.SelectType:
                    SelectType(str);
                    break;
                case PrefabSystemUIMode.SelectName:
                    ShowTypeSelect();//"back" button
                    break;
            }
        }

        private void NameDropdown_OnSelectedItemChanged(UIControl control)
        {
            var name = NameDropdown.SelectedItem as string;
            SelectName(name);
        }

        private void SlotDropdown_OnSelectedItemChanged(UIControl control)
        {
            var slotdd = control as SideMenuDropdown;
            var slot = slotdd?.Tag as PrefabSlot;
            if (slot == null) return;
            var option = slotdd.SelectedItem;
            SelectSlotOption(slot, option);
        }

        private void LockCheckbox_OnClick(UIControl control, int button)
        {
            if (PrefabSystem == null) return;
            PrefabSystem.LockInstanceToCamera = LockCheckbox.Checked;
        }

    }



}
