using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;

namespace CodeX.Core.Editor
{
    public class EditorScene : Scene
    {
        public string Tool = "Default";//Move, Rotate, Scale
        public string SelectionMode = "Entity";
        public JenkHash SelectionModeHash = JenkHash.GenHash("Entity");
        public bool EnableMouseSelect = false;
        public List<EditorSelectionItem> SelectionItems = new List<EditorSelectionItem>();
        public Stack<EditorSelection> UndoStack = new Stack<EditorSelection>();
        public Stack<EditorSelection> RedoStack = new Stack<EditorSelection>();
        public EditorSelection CurrentSelection = new EditorSelection();
        public EditorTransformSpace TransformSpace = EditorTransformSpace.ObjectSpace;
        
        public SceneRayIntersection MouseRayIntersection = new SceneRayIntersection();
        private SimpleCache<EditorSelectionItem, Entity> HoveredOutlineCache = new SimpleCache<EditorSelectionItem, Entity>();
        private SimpleCache<EditorSelectionItem, Entity> SelectedOutlineCache = new SimpleCache<EditorSelectionItem, Entity>();
        public EditorOutlineType HoverOutlineType = EditorOutlineType.Shape;
        public EditorOutlineType SelectionOutlineType = EditorOutlineType.Shape;
        public static Setting HoverOutlineTypeSetting = Settings.Register("Editor.HoverOutlineType", SettingType.String, "Shape");
        public static Setting HoverOutlineColourSetting = Settings.Register("Editor.HoverOutlineColour", SettingType.Vector4, new Vector4(1, 1, 1, 0.3f));
        public static Setting SelectionOutlineTypeSetting = Settings.Register("Editor.SelectionOutlineType", SettingType.String, "Shape");
        public static Setting SelectionOutlineColourSetting = Settings.Register("Editor.SelectionOutlineColour", SettingType.Vector4, new Vector4(0, 1, 0, 0.5f));
        public static Setting HelperOverlayAlphaSetting = Settings.Register("Editor.HelperOverlayAlpha", SettingType.Float, 0.85f);
        public static Setting RotationSnappingSetting = Settings.Register("Editor.RotationSnapping", SettingType.Float, 0.0f);
        public static Setting HoverNameLabelSetting = Settings.Register("Editor.HoverNameLabel", SettingType.String, "");

        private List<Entity> HelperEntities = new List<Entity>();
        private List<EditorHelperCache> HelperCacheList = new List<EditorHelperCache>();
        private Dictionary<JenkHash, EditorHelperCache> HelperCaches = new Dictionary<JenkHash, EditorHelperCache>();
        public Entity HelperOverlay;//used to render the final helpers view texture into the overlay view
        public Shape HelperOverlayMesh;//used to control helpers alpha blending via shader inputs
        public SceneView HelpersView;
        public SceneView OverlayView;

        public Gizmo Gizmo = new Gizmo();

        public EditorUI EditorUI;
        public ProjectManager ProjectMan;
        public BuildSystem BuildSystem;
        public PrefabSystem PrefabSystem;

        public Scene CurrentScene;
        public Level CurrentLevel;
        public Player CurrentPlayer;



        public event EventHandler GameChanged;
        public event EventHandler ToolChanged;
        public event EventHandler SelectionChanged;//when an item is selected or deselected
        public event EventHandler SelectionModified;//when an item is moved or otherwise edited
        public event EventHandler MouseSelectChanged;
        public event EventHandler SelectionModeChanged;
        public event EventHandler UndoRedoStackChanged;
        public event EventHandler TransformSpaceChanged;
        public event EventHandler SettingsPanelVisibilityChanged;
        public event EventHandler AssetBrowserVisibilityChanged;
        public event EventHandler PrefabEditorVisibilityChanged;
        public event EventHandler CreatePanelVisibilityChanged;
        public event EventHandler DeletePanelVisibilityChanged;
        public void RaiseGameChanged()
        {
            if (GameChanged == null) return;
            GameChanged(this, null);
        }
        public void RaiseToolChanged()
        {
            if (ToolChanged == null) return;
            ToolChanged(this, null);
        }
        public void RaiseSelectionChanged()
        {
            if (SelectionChanged == null) return;
            SelectionChanged(this, null);
        }
        public void RaiseSelectionModified()
        {
            if (SelectionModified == null) return;
            SelectionModified(this, null);
        }
        public void RaiseMouseSelectChanged()
        {
            if (MouseSelectChanged == null) return;
            MouseSelectChanged(this, null);
        }
        public void RaiseSelectionModeChanged()
        {
            if (SelectionModeChanged == null) return;
            SelectionModeChanged(this, null);
        }
        public void RaiseUndoRedoStackChanged()
        {
            if (UndoRedoStackChanged == null) return;
            UndoRedoStackChanged(this, null);
        }
        public void RaiseTransformSpaceChanged()
        {
            if (TransformSpaceChanged == null) return;
            TransformSpaceChanged(this, null);
        }
        public void RaiseSettingsPanelVisibilityChanged()
        {
            if (SettingsPanelVisibilityChanged == null) return;
            SettingsPanelVisibilityChanged(this, null);
        }
        public void RaiseAssetBrowserVisibilityChanged()
        {
            if (AssetBrowserVisibilityChanged == null) return;
            AssetBrowserVisibilityChanged(this, null);
        }
        public void RaisePrefabEditorVisibilityChanged()
        {
            if (PrefabEditorVisibilityChanged == null) return;
            PrefabEditorVisibilityChanged(this, null);
        }
        public void RaiseCreatePanelVisibilityChanged()
        {
            if (CreatePanelVisibilityChanged == null) return;
            CreatePanelVisibilityChanged(this, null);
        }
        public void RaiseDeletePanelVisibilityChanged()
        {
            if (DeletePanelVisibilityChanged == null) return;
            DeletePanelVisibilityChanged(this, null);
        }



        public bool SettingsPanelVisible
        {
            get => EditorUI.SettingsPanelVisible;
            set => EditorUI.SettingsPanelVisible = value;
        }
        public bool AssetBrowserVisible
        {
            get => BuildSystem.AssetBrowserVisible;
            set => BuildSystem.AssetBrowserVisible = value;
        }
        public bool PrefabEditorVisible
        {
            get => PrefabSystem.EditorVisible;
            set => PrefabSystem.EditorVisible = value;
        }
        public bool CreatePanelVisible
        {
            get => EditorUI.CreatePanelVisible;
            set => EditorUI.CreatePanelVisible = value;
        }
        public bool DeletePanelVisible
        {
            get => EditorUI.DeletePanelVisible;
            set => EditorUI.DeletePanelVisible = value;
        }




        public EditorScene(SceneManager sceneMan) : base(sceneMan, "EditorScene")
        {
            Commands.Register("Editor.SetMouseSelectEnabled", "", SetMouseSelectEnabled);
            Commands.Register("Editor.SetTransformSpace", "", SetTransformSpace);
            Commands.Register("Editor.SetTool", "", SetTool);
            Commands.Register("Editor.SetSelectionMode", "", SetSelectionMode);
            Commands.Register("Editor.SetSelectionOutlineType", "", SetSelectionOutlineType);
            Commands.Register("Editor.SetSelectionOutlineColour", "", SetSelectionOutlineColour);
            Commands.Register("Editor.SetHoverOutlineType", "", SetHoverOutlineType);
            Commands.Register("Editor.SetHoverOutlineColour", "", SetHoverOutlineColour);
            Commands.Register("Editor.SetHelperOverlayAlpha", "", SetHelperOverlayAlpha);
            Commands.Register("Editor.SetRotationSnappingDeg", "", SetRotationSnappingDeg);
            Commands.Register("Editor.Select", "", Select);
            Commands.Register("Editor.Undo", "", Undo);
            Commands.Register("Editor.Redo", "", Redo);
            Commands.Register("Editor.Save", "", Save);
            Commands.Register("Editor.SaveAs", "", SaveAs);
            Commands.Register("Editor.SaveAll", "", SaveAll);
            Commands.Register("Editor.OpenFiles", "", OpenFiles);
            Commands.Register("Editor.OpenFolder", "", OpenFolder);
            Commands.Register("Editor.NewFile", "", NewFile);
            Commands.Register("Editor.NewProject", "", NewProject);
            Commands.Register("Editor.CreateObject", "", CreateObject);
            Commands.Register("Editor.DeleteObject", "", DeleteObject);
            Commands.Register("Editor.Cut", "", Cut);
            Commands.Register("Editor.Copy", "", Copy);
            Commands.Register("Editor.Paste", "", Paste);
            Commands.Register("Editor.Duplicate", "", Duplicate);
            Commands.Register("Editor.ResetPhysics", "", ResetPhysics);

            Gizmo.OperationBegin += Gizmo_OperationBegin;
            Gizmo.OperationEnd += Gizmo_OperationEnd;
            Gizmo.SnapAngleDegrees = RotationSnappingSetting.GetFloat();


            DefaultAmbientLight = Light.CreateAmbient(false, new Vector3(0.2f), new Vector3(0.4f), new Vector3(0.2f), new Vector3(0.4f), 1.0f);
            DefaultDirectionalLight = Light.CreateDirectional(new Vector3(0.0f, 0.0f, -1.0f), new Vector3(2.0f, 2.0f, 2.0f), new Vector3(0.5f, 0.5f, 0.5f), 1.0f);


            HelpersView = SceneView.CreateTexture(this, 1024, 768, -1, -1);//res gets updated from camera
            OverlayView = SceneView.CreateOverlay(this);

            var hoa = HelperOverlayAlphaSetting.GetFloat();
            var hot = new Texture();
            hot.SourceView = HelpersView;
            hot.Sampler = TextureSampler.PointClamp;
            var hom = Shape.CreateQuad(true, true, 1.0f);
            hom.SetOverlayShader<OverlayShader>(ShaderBucket.Overlay0);
            hom.ShaderInputs = hom.Shader.CreateShaderInputs();
            hom.ShaderInputs.SetUInt32(0xE1AFD0BC, 1u);//"TransformMode"
            hom.ShaderInputs.SetUInt32(0x3F492388, 0u);//"ShadingMode"
            hom.ShaderInputs.SetFloat(0x293C9122, hoa);//"AlphaMult"
            hom.Textures = new[] { hot };
            HelperOverlay = new Entity(hom);
            HelperOverlayMesh = hom;


            HoverOutlineType = GetOutlineTypeSetting(HoverOutlineTypeSetting);
            SelectionOutlineType = GetOutlineTypeSetting(SelectionOutlineTypeSetting);

            PrefabSystem = new PrefabSystem(this);
            BuildSystem = new BuildSystem(this);
            ProjectMan = new ProjectManager(this);
            EditorUI = new EditorUI(this);
        }

        public override void Update(float elapsed, InputManager input)
        {
            //base.Update(elapsed, input);
            CurrentRealTime += elapsed;
            CurrentElapsedTime = elapsed;
            CurrentInputManager = input;

            HoveredOutlineCache.BeginFrame();
            SelectedOutlineCache.BeginFrame();
            for (int i = 0; i < HelperCacheList.Count; i++)
            {
                HelperCacheList[i].BeginFrame();
            }


            var curScene = SceneMan.MainScene;
            var loadScene = SceneMan.LoadingScene;
            if ((loadScene != null) && (loadScene.DontRender == false))
            {
                curScene = loadScene;
            }
            if ((curScene != null) && (curScene.DontRender))
            {
                curScene = null;
            }
            SetCurrentScene(curScene);


            Camera = SceneMan.Camera;
            if (Camera == null) return;
            DefaultDirectionalLight.Params.Direction = Camera.CurrentLevel?.Scene?.DefaultDirectionalLight?.Params.Direction ?? -Vector3.UnitZ;
            HelpersView.Camera = Camera;
            HelpersView.Update();
            HelpersView.ClearProjections();
            OverlayView.Camera = Camera;
            OverlayView.Update();
            OverlayView.ClearProjections();
            SceneViews.Clear();
            if (SelectionMode != "Entity")
            {
                SceneViews.Add(HelpersView);//save on graphics memory when not rendering helpers
                if (OverlayView.Projections.Count > 0)
                {
                    OverlayView.Projections[0].Entities.Add(HelperOverlay);
                }
                for (int i = 0; i < HelpersView.Projections.Count; i++)
                {
                    RenderHelpers(HelpersView.Projections[i]);
                }
            }
            SceneViews.Add(OverlayView);

            DoMouseSelect(input);

            for (int i = 0; i < SelectionItems.Count; i++)
            {
                AddOutlineEntity(SelectionItems[i], true);
            }

            Gizmo.TransformSpace = TransformSpace;
            Gizmo.Tool = Tool;
            Gizmo.Update(CurrentSelection, OverlayView, input, elapsed);

            EditorUI.EditorUpdate();
            BuildSystem.Update(input, elapsed);
            PrefabSystem.Update(input, elapsed);
        }

        public override bool ContentThreadProc()
        {
            ProjectMan.ContentThreadProc();
            return base.ContentThreadProc();
        }

        private void SetCurrentScene(Scene curScene)
        {
            if (CurrentScene == curScene) return;
            CurrentScene = curScene;
            CurrentPlayer = curScene?.Player;
            CurrentLevel = CurrentPlayer?.Level;
            Game = curScene?.Game;
            RaiseGameChanged();
            ClearUndoHistory();
        }

        private void DoMouseSelect(InputManager input)
        {
            MouseRayIntersection.Reset();
            MouseRayIntersection.SetFlagsFromSelectionMode(SelectionMode);
            if ((EnableMouseSelect == false) || input.MouseControlDisabled) return;
            
            SceneMan.ForEachScene(scene =>
            {
                if (scene.DontRender) return;
                if (scene.DefaultView != null) //find mouse ray intsersections.
                {
                    var projs = scene.DefaultView.Projections;
                    for (int i = 0; i < projs.Count; i++)
                    {
                        var p = projs[i];
                        if (p.Level.Use64bitCoords) continue;//TODO: test 64bit spaces
                        MouseRayIntersection.Ray = p.GetMouseRay(input);
                        for (int n = 0; n < p.Entities.Count; n++)
                        {
                            var e = p.Entities[n];
                            if (e.DisableMouseSelect) continue;
                            if (e.RayIntersect(MouseRayIntersection))
                            {
                                MouseRayIntersection.CurrentHitProjection = p;
                            }
                        }
                    }
                }
            });
            if (SelectionMode != "Entity")
            {
                for (int i = 0; i < HelpersView.Projections.Count; i++)
                {
                    var p = HelpersView.Projections[i];
                    MouseRayIntersection.Flags = SceneRayIntersectionFlags.Entity;
                    MouseRayIntersection.Ray = p.GetMouseRay(input);
                    for (int n = 0; n < p.Entities.Count; n++)
                    {
                        var e = p.Entities[n];
                        if (e.DisableMouseSelect) continue;
                        if (e.RayIntersect(MouseRayIntersection))
                        {
                            MouseRayIntersection.CurrentHitProjection = p;
                        }
                    }
                }
            }

            if (input.MouseControlRBJustPressed)
            {
                Select();
            }

            if (MouseRayIntersection.CurrentHitEntity != null)
            {
                var item = new EditorSelectionItem(MouseRayIntersection);
                AddOutlineEntity(item, false);
            }
        }

        private void AddOutlineEntity(in EditorSelectionItem item, bool selected)
        {
            var entity = item.Entity;
            if (entity == null) return;

            var shape = selected ? SelectionOutlineType : HoverOutlineType;
            if (shape == EditorOutlineType.None) return;
            var colour = selected ? SelectionOutlineColourSetting.GetVector4() : HoverOutlineColourSetting.GetVector4();
            var cache = selected ? SelectedOutlineCache : HoveredOutlineCache;
            if (cache.TryGet(item, out var o) == false)
            {
                o = new Entity();
                o.SetShaderOverride(new ShaderConfig()
                {
                    Shader = CoreShaders.Get<OutlineShader>(),
                    ShaderBucket = selected ? ShaderBucket.Overlay1 : ShaderBucket.Overlay2,
                    ColourValue = colour,
                    Light = item.Light,
                    Bone = item.Bone
                });
                cache.Create(item, o);
            }

            o.CopyFrom(entity);
            o.Batch = null;
            o.BatchLod = null;
            if (o.ShaderOverride != null)
            {
                o.ShaderOverride.ColourValue = colour;
            }
            o.UpdateNeedsRenderable();

            if (item.Light != null)
            {
                switch (item.Light.Params.Type)
                {
                    default: return;
                    case LightType.Spot: o.Piece = Light.GetSpotPiece(); break;
                    case LightType.Point: o.Piece = Light.GetPointPiece(); break;
                    case LightType.Capsule: o.Piece = Light.GetCapsulePiece(); break;
                }
            }
            else if (item.InstanceID >= 0)
            {
                if (entity.Batch != null)
                {
                    o.WorldTransform = entity.Batch.GetInstanceTransform(item.InstanceID);
                    o.WorldTransformInv = Matrix4x4Ext.Invert(o.WorldTransform);
                }
                else if (entity.BatchLod?.Batch != null)
                {
                    o.WorldTransform = entity.BatchLod.Batch.GetInstanceTransform(item.InstanceID);
                    o.WorldTransformInv = Matrix4x4Ext.Invert(o.WorldTransform);
                }
                o.CurrentDistance = 0;
            }

            if (shape == EditorOutlineType.Box)
            {
                var usepiece = o.Piece != null;
                var box = usepiece ? o.Piece.BoundingBox : o.BoundingBox;
                var cen = box.Center;
                var siz = box.Size;
                o.Piece = EditorHelpers.GetBoxOutlinePiece();
                o.Position = o.Position + (o.Orientation.Multiply(cen * o.Scale));
                o.Scale = o.Scale * siz;
                o.UpdateWorldTransform();
            }
            else if (shape == EditorOutlineType.Sphere)
            {
                var usepiece = o.Piece != null;
                var sphere = usepiece ? o.Piece.BoundingSphere : o.BoundingSphere;
                var cen = sphere.Center;
                var rad = sphere.Radius;
                o.Piece = EditorHelpers.GetSphereOutlinePiece();
                o.Position = o.Position + (o.Orientation.Multiply(cen * o.Scale));
                o.Scale = o.Scale * rad;
                o.UpdateWorldTransform();
            }

            for (int i = 0; i < OverlayView.Projections.Count; i++)
            {
                var proj = OverlayView.Projections[i];
                if (proj.Level == item.Level)
                {
                    proj.Entities.Add(o);
                }
            }
        }

        private void RenderHelpers(SceneViewProjection proj)
        {
            var level = proj.Level;
            if (level == null) return;

            //get list of helper entities from the level
            //get cached helper display entity for each given game entity
            //frustum cull those entities and add them to the projection


            if (HelperCaches.TryGetValue(SelectionModeHash, out var cache) == false)
            {
                cache = new EditorHelperCache();
                HelperCaches[SelectionModeHash] = cache;
                HelperCacheList.Add(cache);
            }
            if (cache == null) return;
            var pcache = cache.Pieces;
            var ecache = cache.Entities;


            HelperEntities.Clear();
            level.GetHelpers(SelectionModeHash, HelperEntities);

            for (int i = 0; i < HelperEntities.Count; i++)
            {
                var entity = HelperEntities[i];
                if (entity == null) continue;
                if (entity.Piece == null) continue;
                var cullDist = 1e6f;
                switch (SelectionModeHash)//optimisation to not bother with entities that aren't needed for this mode
                {
                    case 0xE7C2FAE3://"Skeleton"
                        if (entity.Piece.Skeleton == null) continue;
                        cullDist = entity.BoundingSphere.Radius * 20.0f;//TODO: make this configurable
                        break;
                }
                if ((cullDist < 1e6f) && (entity.CurrentDistance > cullDist)) continue;

                if (pcache.TryGet(entity.Piece, out var hpiece) == false)
                {
                    hpiece = EditorHelpers.CreateHelperPiece(entity.Piece, SelectionModeHash);
                    pcache.Create(entity.Piece, hpiece);
                }
                if (hpiece == null) continue;
                if (ecache.TryGet(entity, out var h) == false)
                {
                    h = new EditorHelper();
                    h.EditorEntity = entity;
                    h.Name = entity.Name ?? entity.Piece?.Name;
                    ecache.Create(entity, h);
                }
                h.CopyFrom(entity);
                h.Lights = null;
                h.Batch = null;
                h.BatchLod = null;
                h.Piece = hpiece;
                h.UpdateNeedsRenderable();

                switch (SelectionModeHash)
                {
                    case 0xE7C2FAE3://"Skeleton"
                        hpiece?.UpdateRigs();//make sure the preview skeleton rigs get updated..
                        break;
                }

                if (proj.Frustum.ContainsAABB(ref h.BoundingBox))
                {
                    proj.Entities.Add(h);
                }
            }


        }




        public string[] GetAvailableSelectionModes()
        {
            //TODO: get game-specific modes
            //also, event to notify toolbar of available modes change!
            return new[] { "Entity", "Light", "Collision", "Skeleton" };
        }


        public void SetMouseSelectEnabled(bool enable)
        {
            EnableMouseSelect = enable;

            RaiseMouseSelectChanged();
        }
        public void SetMouseSelectEnabled(params string[] args)
        {
            var str = ((args?.Length ?? 0) > 0) ? args[0] : "false";
            if (bool.TryParse(str, out var val))
            {
                SetMouseSelectEnabled(val);
            }
        }
        public void SetTransformSpace(params string[] args)
        {
            var str = ((args?.Length ?? 0) > 0) ? args[0] : "ObjectSpace";//or WorldSpace
            if (Enum.TryParse<EditorTransformSpace>(str, out var space))
            {
                TransformSpace = space;

                RaiseTransformSpaceChanged();
            }
        }
        public void SetTool(params string[] args)
        {
            var tool = ((args?.Length ?? 0) > 0) ? args[0] : "Default";

            Tool = tool;

            RaiseToolChanged();
        }
        public void SetSelectionMode(params string[] args)
        {
            var mode = ((args?.Length ?? 0) > 0) ? args[0] : "Entity";

            SelectionMode = mode;
            SelectionModeHash = JenkHash.GenHash(mode);

            RaiseSelectionModeChanged();
        }
        public void SetSelectionOutlineType(params string[] args)
        {
            var str = ((args?.Length ?? 0) > 0) ? args[0] : "None";
            if (Enum.TryParse<EditorOutlineType>(str, out var type))
            {
                SelectionOutlineType = type;
                SetOutlineTypeSetting(SelectionOutlineTypeSetting, type);
            }
        }
        public void SetSelectionOutlineColour(params string[] args)
        {
            SetOutlineColourSetting(SelectionOutlineColourSetting, args, "Choose Selection Outline Colour", EditorUI?.SettingsPanel?.MainSubPanel?.SelectionOutlineColourButton);
        }
        public void SetHoverOutlineType(params string[] args)
        {
            var str = ((args?.Length ?? 0) > 0) ? args[0] : "None";
            if (Enum.TryParse<EditorOutlineType>(str, out var type))
            {
                HoverOutlineType = type;
                SetOutlineTypeSetting(HoverOutlineTypeSetting, type);
            }
        }
        public void SetHoverOutlineColour(params string[] args)
        {
            SetOutlineColourSetting(HoverOutlineColourSetting, args, "Choose Hover Outline Colour", EditorUI?.SettingsPanel?.MainSubPanel?.HoverOutlineColourButton);
        }
        public void SetHelperOverlayAlpha(float alpha)
        {
            if (HelperOverlayMesh?.ShaderInputs != null)
            {
                HelperOverlayMesh.ShaderInputs.SetFloat(0x293C9122, alpha);//"AlphaMult"
            }
            HelperOverlayAlphaSetting.Set(alpha);
        }
        public void SetHelperOverlayAlpha(params string[] args)
        {
            var alpha = ((args?.Length ?? 0) > 0) ? args[0] : "0.85";
            if (FloatUtil.TryParse(alpha, out var val))
            {
                SetHelperOverlayAlpha(val);
            }
        }
        public void SetRotationSnappingDeg(float deg)
        {
            Gizmo.SnapAngleDegrees = deg;
            RotationSnappingSetting.Set(deg);
        }
        public void SetRotationSnappingDeg(params string[] args)
        {
            var deg = ((args?.Length ?? 0) > 0) ? args[0] : "0";
            if (FloatUtil.TryParse(deg, out var val))
            {
                SetRotationSnappingDeg(val);
            }
        }
        public void Select(string[] args = null)
        {
            var arg0 = ((args != null) && (args.Length > 0)) ? args[0].ToLowerInvariant() : null;
            var desa = arg0 == "none";//deselect arg
            var adda = arg0 == "add";
            var add = CurrentInputManager.CtrlPressed || adda;
            var item = desa ? new EditorSelectionItem() : new EditorSelectionItem(MouseRayIntersection);
            Select(item, add);
        }
        public void Select(EditorSelectionItem item, bool add = false)
        {
            //if add is true and item already in selection, then remove it (empty item does nothing)
            //if add is false and item is empty, deselect all

            if (add)
            {
                if (item.IsEmpty()) return;//don't try to add or remove an empty selection

                var removed = false;
                for (int i = 0; i < SelectionItems.Count; i++)
                {
                    var exitem = SelectionItems[i];
                    if (exitem.IsSameAs(item))
                    {
                        SelectionItems.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
                if (removed == false)
                {
                    SelectionItems.Add(item);
                }
            }
            else
            {
                var isempty = item.IsEmpty();
                if (SelectionItems.Count == 0)
                {
                    if (isempty) return;
                }
                else if (SelectionItems.Count == 1)
                {
                    var exitem = SelectionItems[0];
                    if (exitem.IsSameAs(item)) return;//trying to select the same item
                }
                SelectionItems.Clear();
                if (isempty == false)
                {
                    SelectionItems.Add(item);
                }
            }


            CreateUndoStage("Select");

            RaiseSelectionChanged();
        }
        public void ClearSelection()
        {
            Select(new EditorSelectionItem());
        }
        public void Undo(string[] args = null)
        {
            var n = (args?.Length ?? 1);
            Undo(n);
        }
        public void Undo(int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (UndoStack.Count == 0) break;
                RedoStack.Push(CurrentSelection);
                ApplyUndoStage(UndoStack.Pop(), false);

                RaiseUndoRedoStackChanged();
            }
        }
        public void Redo(string[] args = null)
        {
            var n = (args?.Length ?? 1);
            Redo(n);
        }
        public void Redo(int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (RedoStack.Count == 0) break;
                UndoStack.Push(CurrentSelection);
                ApplyUndoStage(RedoStack.Pop(), true);

                RaiseUndoRedoStackChanged();
            }
        }
        public void ClearUndoHistory()
        {
            UndoStack.Clear();
            RedoStack.Clear();
            CurrentSelection = new EditorSelection();
            SelectionItems.Clear();

            RaiseSelectionChanged();
            RaiseUndoRedoStackChanged();
        }
        public void Save()
        {
            ProjectMan?.RaiseAction(ProjectAction.SaveFiles);
        }
        public void SaveAs()
        {
            ProjectMan?.RaiseAction(ProjectAction.SaveFilesAs);
        }
        public void SaveAll()
        {
            ProjectMan?.RaiseAction(ProjectAction.SaveAll);
        }
        public void NewFile()
        {
            ProjectMan?.RaiseAction(ProjectAction.NewFile);
        }
        public void NewProject()
        {
            ProjectMan?.RaiseAction(ProjectAction.NewProject);
        }
        public void OpenFiles()
        {
            ProjectMan?.RaiseAction(ProjectAction.OpenFiles);
        }
        public void OpenFolder()
        {
            ProjectMan?.RaiseAction(ProjectAction.OpenFolder);
        }
        public void CreateObject(string[] args = null)
        {
            CreatePanelVisible = true;
        }
        public void CreateObject(BaseObject container, BaseCreateArgs args, bool canUndo = true, bool select = true)
        {
            if (container == null) return;

            EditorSelectionItem item;
            if (args.Type.IsInstanced)
            {
                var id = container.AddObjectInstance(args);
                if (id < 0) return;
                item = new EditorSelectionItem(CurrentLevel, container, id);
            }
            else
            {
                var obj = container.CreateObject(args);
                if (obj == null) return;
                item = new EditorSelectionItem(CurrentLevel, obj);
            }

            if (canUndo)
            {
                SelectionItems.Clear();
                SelectionItems.Add(item);
                CreateUndoStage("Create");
                CurrentSelection.CreateUndoSnapshot(false);
                CurrentSelection.CreateUndoSnapshot(true);
                if (CurrentSelection.UndoStates?.Length > 0) CurrentSelection.UndoStates[0].CreateArgs = args;
                if (CurrentSelection.RedoStates?.Length > 0) CurrentSelection.RedoStates[0].CreateArgs = args;
                RaiseSelectionChanged();
            }
            else if (select)
            {
                Select(item);
            }

            RaiseSelectionModified();

        }
        public void DeleteObject()
        {
            DeletePanelVisible = true;
        }
        public void DeleteSelection(bool canUndo = true)
        {
            //immediately delete all selected objects, without confirmation
            var items = CurrentSelection.Items;
            if (items == null) return;
            if (items.Length == 0) return;

            if (canUndo)
            {
                CreateUndoStage("Delete");
                CurrentSelection.CreateUndoSnapshot(false);
                CurrentSelection.CreateUndoSnapshot(true);
            }

            RaiseSelectionModified();//need to raise selection modified before doing anything, so relevant files etc can be captured

            foreach (var item in items)
            {
                var obj = GetSelectionObject(item);
                if (obj == null) continue;
                if (item.InstanceID >= 0)
                {
                    obj.DeleteObjectInstance(item.InstanceID);
                }
                else
                {
                    obj.GetContainer()?.DeleteObject(obj);
                }
            }

            if (canUndo)
            {
                SelectionItems.Clear();
                CurrentSelection.Items = null;//ItemsBackup will be used for undo/redo purposes instead
                RaiseSelectionChanged();
            }
            else
            {
                ClearSelection();
            }

        }
        public void Cut()//TODO
        {
        }
        public void Copy()//TODO
        {
        }
        public void Paste()//TODO
        {
        }
        public void Duplicate()//TODO
        {
        }
        public void ResetPhysics()
        {
            //reset physics simulation for selected entities, or the whole sim if nothing selected
            if (SelectionItems.Count > 0)
            {
                foreach (var item in SelectionItems)
                {
                    item.ResetPhysics();
                }
            }
            else
            {
                var level = Camera.CurrentLevel;
                if (level?.PhysicsSim != null)
                {
                    level.PhysicsSim.SendCommand(PhysicsCommandType.ResetAll);
                }
            }
        }

        public void UIInvoke(Action action)
        {
            EditorUI.Canvas?.Invoke(action);
        }


        public BaseObject GetSelectionObject(in EditorSelectionItem item)
        {
            //probably need to move this to Level as virtual method...
            //TODO: handle other selection modes
            if (SelectionMode == "Entity")
            {
                return item.Entity;
            }
            return null;
        }


        private void CreateUndoStage(string tool = null)
        {
            var prevSel = CurrentSelection;
            RedoStack.Clear();
            UndoStack.Push(CurrentSelection);
            CurrentSelection = new EditorSelection();
            CurrentSelection.Items = SelectionItems.ToArray();
            CurrentSelection.Tool = tool ?? Tool;
            prevSel.ToolNext = tool ?? Tool;
            prevSel.TextNext = CurrentSelection.Title;
            RaiseUndoRedoStackChanged();
        }
        private void ApplyUndoStage(EditorSelection stage, bool redo)
        {
            (redo ? stage : CurrentSelection).ApplyUndoSnapshot(redo);
            CurrentSelection = stage;
            SelectionItems.Clear();
            if (stage.Items != null)
            {
                SelectionItems.AddRange(stage.Items);
            }
            var tool = redo ? stage.Tool : stage.ToolNext;
            switch (tool)
            {
                case "Move":
                case "Scale":
                case "Rotate":
                    break;
                default:
                    tool = "Default";
                    break;
            }
            SetTool(tool);

            RaiseSelectionChanged();
        }


        private void Gizmo_OperationBegin(object sender, EventArgs e)
        {
            CreateUndoStage();
            CurrentSelection.CreateUndoSnapshot(false);
            CurrentSelection.PausePhysics(true);
        }
        private void Gizmo_OperationEnd(object sender, EventArgs e)
        {
            CurrentSelection.CreateUndoSnapshot(true);
            CurrentSelection.PausePhysics(false);
            RaiseSelectionModified();
        }




        private EditorOutlineType GetOutlineTypeSetting(Setting s)
        {
            if (Enum.TryParse<EditorOutlineType>(s.GetString(), out var val)) return val;
            return EditorOutlineType.Shape;
        }
        private void SetOutlineTypeSetting(Setting s, EditorOutlineType val)
        {
            s.Set(val.ToString());
        }
        private void SetOutlineColourSetting(Setting s, string[] args, string formTitle, UI.UIButton button)
        {
            //if a colour value is specified in args, use that, otherwise show the colour picker dialog.
            //given button's colour will also be updated
            void setColour(string str)
            {
                var c = Colour.FromHexString(str);
                s.Set((Vector4)c);
                button?.SetButtonColour(c);
            }
            if ((args != null) && (args.Length == 1) && !string.IsNullOrEmpty(args[0]))
            {
                setColour(args[0]);
            }
            else
            {
                Task.Run(() =>
                {
                    var c = (Colour)s.GetVector4();
                    var cstr = c.ToHexString();
                    var nstr = Commands.TryExecute("PickColour", formTitle, cstr);
                    if (!string.IsNullOrEmpty(nstr))
                    {
                        setColour(nstr);
                    }
                });
            }
        }
    }




    [TypeConverter(typeof(ExpandableObjectConverter))]
    public struct EditorSelectionItem
    {
        public Level Level;
        public BaseObject Object;
        public Entity Entity;
        public Piece Piece;
        public Light Light;
        public Model Model;
        public Mesh Mesh;
        public Bone Bone;
        //public EditablePart Part;
        //public int TriangleID;
        public int InstanceID;

        public object DisplayObject //object to display in the selection info panel for this item
        {
            get
            {
                //if (Light != null) return Light;
                return Entity;
            }
        }

        public EditorSelectionItem(in SceneRayIntersection ri)
        {
            Level = ri.CurrentHitProjection?.Level;
            Object = ri.CurrentHitEntity;//TODO: correctly determine this for the current mode
            Entity = ri.CurrentHitEntity;
            Piece = ri.CurrentHitPiece;
            Light = ri.CurrentHitLight;
            Model = ri.CurrentHitModel;
            Mesh = ri.CurrentHitMesh;
            Bone = ri.CurrentHitBone;
            InstanceID = ri.CurrentHitInst;
        }
        public EditorSelectionItem(Level level, BaseObject obj, int instanceID = -1)
        {
            Level = level;
            Object = obj;
            Entity = obj as Entity;
            Piece = obj as Piece;
            Light = obj as Light;
            Model = obj as Model;
            Mesh = obj as Mesh;
            Bone = obj as Bone;
            InstanceID = instanceID;

            if (Entity != null)
            {
                Piece = Entity.Piece;
            }
        }

        public Vector3 Position
        {
            get
            {
                GetTransform(out var pos, out var ori, out var sca);
                return pos;
            }
            set
            {
                GetTransform(out var pos, out var ori, out var sca);
                SetTransform(value, ori, sca);
            }
        }
        public Quaternion Orientation
        {
            get
            {
                GetTransform(out var pos, out var ori, out var sca);
                return ori;
            }
            set
            {
                GetTransform(out var pos, out var ori, out var sca);
                SetTransform(pos, value, sca);
            }
        }
        public Vector3 Scale
        {
            get
            {
                GetTransform(out var pos, out var ori, out var sca);
                return sca;
            }
            set
            {
                GetTransform(out var pos, out var ori, out var sca);
                SetTransform(pos, ori, value);
            }
        }
        public Vector3 Velocity
        {
            set
            {
                if ((Light == null) && (Entity != null) && (InstanceID < 0))
                {
                    Entity.Velocity = value;
                }
            }
        }

        public void GetTransform(out Vector3 pos, out Quaternion ori, out Vector3 sca)
        {
            if (Light != null)
            {
                pos = Light.WorldPosition;
                ori = Light.WorldOrientation;
                sca = Light.WorldScale;
            }
            else if (Entity != null)
            {
                if (InstanceID >= 0)
                {
                    var batch = Entity.Batch ?? Entity.BatchLod?.Batch;
                    if (batch != null)
                    {
                        var m = batch.GetInstanceTransform(InstanceID);
                        m.Decompose(out sca, out ori, out pos);
                    }
                    else
                    {
                        pos = Vector3.Zero;
                        ori = Quaternion.Identity;
                        sca = Vector3.One;
                    }
                }
                else
                {
                    pos = Entity.Position;
                    ori = Entity.Orientation;
                    sca = Entity.Scale;
                }
            }
            else
            {
                pos = Vector3.Zero;
                ori = Quaternion.Identity;
                sca = Vector3.One;
            }
        }
        public void SetTransform(Vector3 pos, Quaternion ori, Vector3 sca)
        {
            if (Light != null)
            {
                //Light.SetTransform(pos, ori, sca);//TODO
            }
            else if (Entity != null)
            {
                if (InstanceID >= 0)
                {
                    var batch = Entity.Batch ?? Entity.BatchLod?.Batch;
                    if (batch != null)
                    {
                        var m = Matrix4x4Ext.Transformation(sca, ori, pos);
                        batch.SetInstanceTransform(InstanceID, m);
                    }
                }
                else
                {
                    Entity.SetTransform(pos, ori, sca);
                }
                Entity.ApplyTransforms();
            }
        }

        public bool IsSameAs(in EditorSelectionItem item)
        {
            return //TODO: handle this for different selection modes
                (Object == item.Object) &&
                (Entity == item.Entity) &&
                (InstanceID == item.InstanceID) &&
                (Light == item.Light);// &&
                //(Piece == item.Piece) &&
                //(Model == item.Model) &&
                //(Mesh == item.Mesh);
        }
        public bool IsEmpty()
        {
            return
                (Object == null) &&
                (Entity == null) &&
                (Piece == null) &&
                (Light == null) &&
                (Model == null) &&
                (Mesh == null);
        }

        public void PausePhysics(bool pause)
        {
            if (Level == null) return;
            if (Level.PhysicsSim == null) return;
            if (Entity == null) return;
            if (Entity.Piece == null) return;
            if (Entity.Piece.Collider == null) return;

            if (pause)
            {
                Level.PhysicsSim.SendCommand(PhysicsCommandType.PauseEntity, Entity);
            }
            else
            {
                Level.PhysicsSim.SendCommand(PhysicsCommandType.UpdateEntity, Entity);
                Level.PhysicsSim.SendCommand(PhysicsCommandType.ResumeEntity, Entity);
            }
        }
        public void UpdatePhysics()
        {
            if (Level == null) return;
            if (Level.PhysicsSim == null) return;
            if (Entity == null) return;
            if (Entity.Piece == null) return;
            if (Entity.Piece.Collider == null) return;

            Level.PhysicsSim.SendCommand(PhysicsCommandType.UpdateEntity, Entity);
        }
        public void ResetPhysics()
        {
            if (Level == null) return;
            if (Level.PhysicsSim == null) return;
            if (Entity == null) return;
            if (Entity.Piece == null) return;
            if (Entity.Piece.Collider == null) return;

            Level.PhysicsSim.SendCommand(PhysicsCommandType.ResetEntity, Entity);
        }

        public override string ToString()
        {
            if (Entity != null)
            {
                if (InstanceID >= 0)
                {
                    return $"{Entity.Name ?? Entity.ToString()} : {InstanceID}";
                }
                return Entity.Name ?? Entity.ToString();
            }
            if (Object != null)
            {
                return Object.ToString();
            }

            return base.ToString();
        }

        public override bool Equals(object obj)
        {
            //for dictionary lookup purposes.
            if (obj is EditorSelectionItem i)
            {
                return IsSameAs(i);
            }
            return false;
        }
        public override int GetHashCode()
        {
            //for dictionary lookup purposes.
            return (Object, Entity, InstanceID, Light).GetHashCode();
        }
    }


    public class EditorSelection
    {
        public EditorSelectionItem[] Items;
        public EditorUndoState[] UndoStates;
        public EditorUndoState[] RedoStates;
        public string Tool = "Select";
        public string ToolNext = "Select";
        public string TextNext;
        private EditorSelectionItem[] ItemsBackup;//used to change the selection after delete, and undo/redo delete

        public Vector3 Position
        {
            get
            {
                if (Items == null) return Vector3.Zero;
                if (Items.Length <= 0) return Vector3.Zero;
                if (Items.Length == 1) return Items[0].Position;
                var p = Vector3.Zero;
                var ic = Items.Length;
                for (int i = 0; i < ic; i++)
                {
                    p += Items[i].Position;
                }
                if (ic > 0)
                {
                    p *= (1.0f / ic);
                }
                return p;
            }
            set
            {
                if (Items == null) return;
                if (Items.Length <= 0) return;
                if (Items.Length == 1)
                {
                    Items[0].Position = value;
                    return;
                }
                var d = value - Position;
                for (int i = 0; i < Items.Length; i++)
                {
                    Items[i].Position += d;
                }
            }
        }
        public Quaternion Orientation
        {
            get
            {
                if (Items == null) return Quaternion.Identity;
                if (Items.Length <= 0) return Quaternion.Identity;
                return Items[0].Orientation;
            }
            set
            {
                if (Items == null) return;
                if (Items.Length <= 0) return;
                if (Items.Length == 1)
                {
                    Items[0].Orientation = value;
                    return;
                }
                var p = Position;
                var d = value * Quaternion.Inverse(Orientation);
                for (int i = 0; i < Items.Length; i++)
                {
                    Items[i].Position = p + d.Multiply(Items[i].Position - p);
                    Items[i].Orientation = d * Items[i].Orientation;
                }
            }
        }
        public Vector3 Scale
        {
            get
            {
                if (Items == null) return Vector3.One;
                if (Items.Length <= 0) return Vector3.One;
                return Items[0].Scale;
            }
            set
            {
                if (Items == null) return;
                if (Items.Length <= 0) return;
                if (Items.Length == 1)
                {
                    Items[0].Scale = value;
                    return;
                }
                var o = Orientation;
                var oi = Quaternion.Inverse(o);
                var p = Position;
                var s = Scale;
                var d = value / s;
                for (int i = 0; i < Items.Length; i++)
                {
                    Items[i].Position = p + o.Multiply(d * oi.Multiply(Items[i].Position - p));
                    Items[i].Scale = value;//not exactly correct..
                }
            }
        }
        public Level Level
        {
            get
            {
                Level l = null;
                if ((Items != null) && (Items.Length > 0))
                {
                    l = Items[0].Level;
                }
                return l;
            }
        }
        public Vector3 Velocity
        {
            set
            {
                if (Items == null) return;
                if (Items.Length <= 0) return;
                for (int i = 0; i < Items.Length; i++)
                {
                    Items[i].Velocity = value;
                }
            }
        }

        public string Title
        {
            get
            {
                if ((Items == null) || (Items.Length == 0)) return "(No selection)";
                if (Items.Length == 1) return Items[0].ToString();
                return $"({Items.Length} Items)";
            }
        }
        public string UndoText => $"{ToolNext}: {TextNext ?? Title}";
        public string RedoText => $"{Tool}: {Title}";

        public void PausePhysics(bool pause)
        {
            if (Items == null) return;
            if (Items.Length <= 0) return;
            var ic = Items.Length;
            for (int i = 0; i < ic; i++)
            {
                Items[i].PausePhysics(pause);
            }
        }

        public void CreateUndoSnapshot(bool redo)
        {
            if (Items == null) return;
            var states = new EditorUndoState[Items.Length];
            for (int i = 0; i < Items.Length; i++)
            {
                var item = Items[i];
                var s = new EditorUndoState();
                switch (Tool)
                {
                    case "Move":
                    case "Scale":
                    case "Rotate":
                    case "Create":
                        item.GetTransform(out s.Position, out s.Orientation, out s.Scale);
                        break;
                    case "Delete":
                        item.GetTransform(out s.Position, out s.Orientation, out s.Scale);
                        ItemsBackup = Items;
                        break;
                    default:
                        break;
                }
                states[i] = s;
            }
            if (redo) RedoStates = states;
            else UndoStates = states;
        }
        public void ApplyUndoSnapshot(bool redo)
        {
            if ((redo == false) && (Items == null)) Items = ItemsBackup;//allows undo delete to work properly
            var states = redo ? RedoStates : UndoStates;
            if (states == null) return;
            if (Items == null) return;
            for (int i = 0; i < Items.Length; i++)
            {
                var s = states[i];
                var item = Items[i];
                var obj = item.Object;
                var cont = obj?.GetContainer();
                switch (Tool)
                {
                    case "Move":
                    case "Scale":
                    case "Rotate":
                        item.SetTransform(s.Position, s.Orientation, s.Scale);
                        item.UpdatePhysics();
                        break;
                    case "Create":
                        if (s.CreateArgs?.Type.IsInstanced ?? false)//(item.InstanceID >= 0)//
                        {
                            if (redo) cont?.AddObjectInstance(s.CreateArgs.Value);
                            else cont?.DeleteObjectInstance(item.InstanceID);
                        }
                        else
                        {
                            if (redo) cont?.AddObject(obj);
                            else cont?.DeleteObject(obj);
                        }
                        break;
                    case "Delete":
                        if (item.InstanceID >= 0)//(s.CreateArgs?.Type.IsInstanced ?? false)
                        {
                            if (redo) cont?.DeleteObjectInstance(item.InstanceID);
                            else cont?.AddObjectInstance(new BaseCreateArgs(s.Position, s.Orientation, s.Scale, true), item.InstanceID);
                        }
                        else
                        {
                            if (redo) cont?.DeleteObject(obj);
                            else cont?.AddObject(obj, obj.Index);//make sure to insert it back at the correct index!
                        }
                        break;
                    default:
                        break;
                }
            }
            if (redo && (ItemsBackup != null)) Items = null;//allows redo delete to work properly
        }

        public override string ToString()
        {
            return Title;
        }
    }

    public struct EditorUndoState
    {
        public Vector3 Position;
        public Quaternion Orientation;
        public Vector3 Scale;
        public BaseCreateArgs? CreateArgs;
    }

    public enum EditorTransformSpace
    {
        ObjectSpace,
        WorldSpace,
    }

    public enum EditorOutlineType
    {
        None,
        Shape,
        Box,
        Sphere,
    }



    public class EditorHelper : Entity
    {
        public Entity EditorEntity { get; set; }

    }

    public class EditorHelperPiece : Piece
    {
        public Piece EditorPiece { get; set; }

        public EditorHelperPiece(Model[] models) : base(models)
        { }

    }

    public class EditorHelperCache
    {
        public SimpleCache<Piece, EditorHelperPiece> Pieces = new SimpleCache<Piece, EditorHelperPiece>();
        public SimpleCache<Entity, EditorHelper> Entities = new SimpleCache<Entity, EditorHelper>();

        public void BeginFrame()
        {
            Pieces.BeginFrame();
            Entities.BeginFrame();
        }
    }

    public static class EditorHelpers
    {
        private static Piece BoxOutlinePiece;
        private static Piece SphereOutlinePiece;

        public static Piece GetBoxOutlinePiece()
        {
            if (BoxOutlinePiece != null) return BoxOutlinePiece;
            BoxOutlinePiece = new Piece(Shape.CreateBox(Vector3.One));
            return BoxOutlinePiece;
        }
        public static Piece GetSphereOutlinePiece()
        {
            if (SphereOutlinePiece != null) return SphereOutlinePiece;
            SphereOutlinePiece = new Piece(Shape.CreateSphere());
            return SphereOutlinePiece;
        }

        public static EditorHelperPiece CreateHelperPiece(Piece orig, JenkHash mode)
        {
            switch (mode)
            {
                case 0xE7C2FAE3: return CreateSkeletonPiece(orig);//"Skeleton"
                default: return CreateEditablePartsPiece(orig, mode);
            }
        }

        public static EditorHelperPiece CreateEditablePartsPiece(Piece orig, JenkHash mode)
        {
            var hparts = new List<EditablePart>();
            orig.GetEditableParts(hparts, mode);
            if (hparts.Count == 0) return null;//nothing to see here

            for (int i = 0; i < hparts.Count; i++)//flatten the hierarchy here - maybe this isn't the best
            {
                var hpart = hparts[i];
                if (hpart.PartChildren != null)
                {
                    foreach (var child in hpart.PartChildren)
                    {
                        if (child != null) hparts.Add(child);
                    }
                }
            }

            var models = new List<Model>();
            foreach (var part in hparts)
            {
                if (part.Enabled == false) continue;
                var shape = Shape.CreatePart(part.PartShape, part.PartSize, (uint)part.PartColour.ToRgba());
                var mesh = (Mesh)shape;
                if (shape != null)
                { }
                else if (part.PartMesh != null)
                {
                    mesh = part.PartMesh;
                }
                if (mesh != null)
                {
                    mesh.Tag = part;
                    mesh.BoneIndex = part.BoneIndex;
                    if (part.PartTransform.IsIdentity() == false)
                    {
                        mesh.MeshTransformMode = 1u;
                        mesh.MeshTransform = part.PartTransform;
                        mesh.UpdateBounds();
                        mesh.BuildBVH();//need to rebuild BVH since basic shapes already have one
                    }
                    var model = new Model(mesh) { Name = mesh.Name };
                    if (part.PartInstances != null)
                    {
                        model.Batch = new ModelBatch(model, part.PartInstances);
                    }
                    models.Add(model);
                }
            }

            if (models.Count == 0) return null;//nothing to see here

            var p = new EditorHelperPiece(models.ToArray());
            p.EditorPiece = orig;
            p.Name = orig.Name;
            p.Skeleton = orig.Skeleton;
            p.Collider = orig.Collider;

            return p;

        }

        public static EditorHelperPiece CreateSkeletonPiece(Piece orig)
        {
            var skel = orig.Skeleton;
            var bones = skel?.Bones;
            if (bones == null) return null;

            var calcBoneSizes = false;
            foreach (var bone in bones)
            {
                if (bone == null) continue;
                if (bone.DisplaySize == Vector4.Zero)
                {
                    calcBoneSizes = true;
                    break;
                }
            }
            if (calcBoneSizes)
            {
                var widthfrac = 0.05f;//starting fraction of length to use for width
                var minw = orig.BoundingSphere.Radius * 0.004f;//min width value, don't let bones get too small
                var maxw = orig.BoundingSphere.Radius * 0.02f;//max width value, donlt let bones get too big
                foreach (var bone in bones)
                {
                    if (bone == null) continue;
                    if (bone.DisplaySize != Vector4.Zero) continue;//this bone already has a size...

                    var avgpos = Vector4.Zero;//find average position of all child bones
                    var maxpos = Vector4.Zero;//find furthest position of child bone
                    foreach (var cbone in bones)
                    {
                        if (cbone == null) continue;
                        if (cbone.Parent != bone) continue;
                        avgpos += new Vector4(cbone.Position, 1);
                        var l = cbone.Position.Length();
                        if (l > maxpos.W) maxpos = new Vector4(cbone.Position, l);
                    }
                    if (avgpos.W > 1) avgpos *= (1.0f / avgpos.W);
                    var cpos = (avgpos.XYZ() + maxpos.XYZ()) * 0.5f;
                    var cposabs = Vector3.Abs(cpos);//find longest axis, and the length on that axis
                    var axis = Vector3.UnitZ;
                    var length = cpos.Z;
                    if ((cposabs.X >= cposabs.Y) && (cposabs.X > cposabs.Z))
                    {
                        axis = Vector3.UnitX;
                        length = cpos.X;
                    }
                    if ((cposabs.Y >= cposabs.X) && (cposabs.Y > cposabs.Z))
                    {
                        axis = Vector3.UnitY;
                        length = cpos.Y;
                    }
                    var lengthbase = MathF.Abs(length);
                    var lengthpos = bone.Position.Length();
                    var width = Math.Max(Math.Min((lengthbase + lengthpos) * widthfrac, maxw), minw);
                    bone.DisplaySize = new Vector4(axis * length, width);
                }
                foreach (var bone in bones)
                {
                    if (bone == null) continue;
                    var size = bone.DisplaySize;
                    if ((size.W < minw) && (bone.Parent != null))
                    {
                        size.W = bone.Parent.DisplaySize.W;
                    }
                    bone.DisplaySize = size;
                }


            }


            var models = new List<Model>();
            var meshes = new List<Mesh>();
            var userig = bones.Length > 256;
            var rigis = userig ? new List<int>() : null;
            void createModel()
            {
                var model = new Model(meshes.ToArray());
                if (userig)
                {
                    model.Rig = new SkeletonRig(skel, false, rigis.ToArray());
                    rigis.Clear();
                }
                meshes.Clear();
                models.Add(model);
            }
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;

                var s = bone.DisplaySize;//make the octahedron params from given bone size vector...
                var sa = Vector3.Abs(s.XYZ());
                var axis = sa.GetSafeNormal();
                var slen = ((sa.X > sa.Y) && (sa.X > sa.Z)) ? s.X : (sa.Y > sa.Z) ? s.Y : s.Z;
                var wid = s.W;
                var side = (Vector3.One - axis) * wid;
                var len = MathF.Abs(slen);
                var lon = MathF.Max(len - wid, wid * 0.1f);
                var longv = side + (axis * lon);
                var shorv = side + (axis * MathF.Min(wid, lon));
                var gz = (slen > 0);
                var sizep = gz ? longv : shorv;
                var sizen = gz ? shorv : longv;
                var offset = axis * (gz ? wid : -wid);
                var xform = Matrix3x4.CreateTranslation(offset);

                var mesh = Shape.CreateOctahedron(sizep, sizen, 0xFFFFFFFF, xform);
                mesh.BoneIndex = userig ? rigis.Count : i;
                mesh.RigMode = userig ? MeshRigMode.ModelRig : MeshRigMode.Default;
                mesh.Tag = bone;
                meshes.Add(mesh);

                if (userig)
                {
                    rigis.Add(i);
                    if (rigis.Count == 256)
                    {
                        createModel();
                    }
                }

            }
            if (meshes.Count > 0)
            {
                createModel();
            }
            var p = new EditorHelperPiece(models.ToArray());
            p.EditorPiece = orig;
            p.Name = orig.Name;
            p.Skeleton = skel;
            p.UpdateRigs();

            return p;
        }


    }

}
