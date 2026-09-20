using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Editor
{
    public class AssetBrowser : UIWindow
    {
        public EditorScene Editor;
        public Level Level;
        public UITextEdit SearchBox;//type here
        public UIDropdown SourceDropdown;//all, project, game
        public UIDropdown ViewDropdown;//small/large thumbnails, list
        public UIScrollbox ResultsBox;//search results list
        public UIText ResultsLabel;//label to show results count
        public UITextEdit SelectedItemNameText;

        public AssetBrowserScene Scene;
        public List<Asset> AssetList = new();
        public List<AssetBrowserTile> AssetsTiles = new();
        public List<AssetBrowserTile> ResultsTiles = new();
        public Vector2I TileSize = new Vector2I(100, 100);
        public string[] TileSizeOptions = new[] { "50px", "75px", "100px", "150px", "200px", "300px" };

        private bool TextChangedFlag;
        private float TextChangedTimer;
        private float TextChangedTimeout = 0.2f;//how long after editing text the search is actually performed
        private bool ResultsChangedFlag;
        private int ScrollIndexMin;
        private int ScrollIndexMax;
        private bool WasMinimised;
        private bool ForceTileRefresh;

        public AssetBrowserTile HoveredItem;
        public AssetBrowserTile SelectedItem;
        public Asset SelectedAsset => SelectedItem?.Asset;
        public event UIControlEventHandler OnSelectedItemChanged;


        public AssetBrowser(EditorScene editor, float w = 430, float h = 450) : base("Asset Browser", w, h, true, false)
        {
            Editor = editor;
            Scene = new AssetBrowserScene(editor.SceneMan);
            NeedsUpdate = true;
            FillVertical = true;
            WindowAnim.FocusOffAlpha = 0.9f;
            WindowAnim.HoverOnAlphaAdd = 0;

            SearchBox = new UITextEdit();
            SearchBox.SetDesignSize(200, 20);
            SearchBox.SetDesignPosition(10, 10);
            SearchBox.Anchor = UIAnchor.Top | UIAnchor.Left | UIAnchor.Right;
            SearchBox.OnTextChanged += SearchBox_OnTextChanged;
            ContentArea.Add(SearchBox);

            ResultsLabel = new UIText("", true);
            ResultsLabel.SetDesignPosition(220, 11);
            ResultsLabel.Anchor = UIAnchor.Top | UIAnchor.Right;
            ContentArea.Add(ResultsLabel);

            ViewDropdown = new UIDropdown(true);
            ViewDropdown.SetDesignSize(84, 20);
            ViewDropdown.SetDesignPosition(330, 10);
            ViewDropdown.Anchor = UIAnchor.Top | UIAnchor.Right;
            ViewDropdown.AddItems(TileSizeOptions);
            ViewDropdown.SelectItem("100px");
            ViewDropdown.OnSelectedItemChanged += ViewDropdown_OnSelectedItemChanged;
            ContentArea.Add(ViewDropdown);

            ResultsBox = new UIScrollbox(true, false);
            ResultsBox.SetDesignSize(404, 344);
            ResultsBox.SetDesignPosition(10, 40);
            ResultsBox.Anchor = UIAnchor.All;
            ResultsBox.DrawBacking = true;
            ResultsBox.BackColour = new ColourF(0, 0, 0, 0.2f);
            ResultsBox.CaptureKeyStrokes = true;
            ResultsBox.MinSliderSizeFraction = 0.1f;
            ResultsBox.ContentAutoResize = false;
            ResultsBox.ScrollBarV.ScrollIncrement = 100;
            ResultsBox.OnDragBegin += ResultsBox_OnDragBegin;
            ContentArea.Add(ResultsBox);

            SelectedItemNameText = new UITextEdit();
            SelectedItemNameText.SetDesignSize(404, 20);
            SelectedItemNameText.SetDesignPosition(10, 394);
            SelectedItemNameText.Anchor = UIAnchor.Bottom | UIAnchor.Left | UIAnchor.Right;
            ContentArea.Add(SelectedItemNameText);

            OnAddedToParent += AssetBrowser_OnAddedToParent;
        }

        private void AssetBrowser_OnAddedToParent(UIControl control)
        {
            ForceTileRefresh = true;
        }

        private void ResultsBox_OnDragBegin(UIControl control)
        {
            var item = GetHoveredItem();
            SelectItem(item);
        }

        private void SearchBox_OnTextChanged(UIControl control)
        {
            TextChangedTimer = 0;
            TextChangedFlag = true;
            SelectItem(null);
        }

        private void ViewDropdown_OnSelectedItemChanged(UIControl control)
        {
            var sizestr = ViewDropdown.SelectedText;
            if (string.IsNullOrEmpty(sizestr)) sizestr = "100px";
            if (sizestr.EndsWith("px", StringComparison.InvariantCultureIgnoreCase)) sizestr = sizestr.Substring(0, sizestr.Length - 2);
            int.TryParse(sizestr, out var sizeval);
            if (sizeval <= 0) sizeval = 100;
            if (sizeval > 512) sizeval = 512;//don't let this get too crazy big, user could type anything
            if (TileSize.X == sizeval) return;
            TileSize = new Vector2I(sizeval);
            BuildAssetsTiles();
            Search();
        }

        public override void Update()
        {
            if (Level != Editor.CurrentLevel)
            {
                Level = Editor.CurrentLevel;
                AssetList.Clear();
                Level?.GetAssets(0, AssetList);
                BuildAssetsTiles();
                Search();
                TextChangedFlag = false;
            }
            else if (TextChangedFlag)
            {
                if (TextChangedTimer >= TextChangedTimeout)
                {
                    TextChangedFlag = false;
                    Search();
                }
                else
                {
                    TextChangedTimer += Canvas.ElapsedTime;
                }
            }
            base.Update();
        }

        public override void RenderThreadSync()
        {
            base.RenderThreadSync();
            if (Minimised)
            {
                WasMinimised = true; 
                return;
            }
            if (WasMinimised || ForceTileRefresh)
            {
                RefreshVisibleTiles();
                WasMinimised = false;
                ForceTileRefresh = false;
            }
            var h = ResultsBox.Hovered ? GetHoveredItem() : null;
            HoverItem(h);
            var items = ResultsTiles;
            if (items == null) return;
            var ic = items.Count;
            var bs = ResultsBox.Size;
            var pmin = -ResultsBox.ContentArea.Position;
            var pmax = pmin + bs;
            var icx = Math.Max(1, (int)(bs.X / TileSize.X));
            var rowmin = (int)(pmin.Y / TileSize.Y);
            var rowmax = (int)(pmax.Y / TileSize.Y);
            var imin = Math.Max(0, rowmin * icx);
            var imax = Math.Max(0, rowmax * icx + icx);
            var moved = (imin != ScrollIndexMin) || (imax != ScrollIndexMax);
            if (moved || ResultsChangedFlag)
            {
                ResultsBox.ContentArea.ClearChildren();
                for (var i = ScrollIndexMin; i < imin; i++)
                {
                    if (i >= ic) break;
                    items[i].Clear();
                }
                for (var i = imax + 1; i <= ScrollIndexMax; i++)
                {
                    if (i >= ic) break;
                    items[i].Clear();
                }
                ScrollIndexMin = imin;
                ScrollIndexMax = imax;
                for (var i = ScrollIndexMin; i < ScrollIndexMax; i++)
                {
                    if (i >= ic) break;
                    var t = items[i];
                    ResultsBox.ContentArea.Add(t);
                    var row = i / icx;
                    var col = i % icx;
                    var px = col * TileSize.X;
                    var py = row * TileSize.Y;
                    t.SetDesignPosition(px, py);
                    t.Animate();
                }
                ResultsChangedFlag = false;
            }
            else
            {
                for (var i = ScrollIndexMin; i < ScrollIndexMax; i++)
                {
                    if (i >= ic) break;
                    var t = items[i];
                    t.EnsurePiece();
                    t.Animate();
                }
            }

        }

        protected override void AnchorChildren()
        {
            base.AnchorChildren();
            LayoutResults();
        }

        private void BuildAssetsTiles()
        {
            AssetsTiles.Clear();
            foreach (var a in AssetList)
            {
                if (a == null) continue;
                var t = new AssetBrowserTile(Scene, a, TileSize.X, TileSize.Y);
                AssetsTiles.Add(t);
            }
            AssetsTiles.Sort((a, b) => a.Name.CompareTo(b.Name));
        }

        private void Search()
        {
            var term = SearchBox.Text?.Trim();
            var all = string.IsNullOrEmpty(term);

            foreach (var t in ResultsTiles)
            {
                t.Clear();
            }
            ResultsTiles.Clear();
            foreach (var t in AssetsTiles)
            {
                var a = t?.Asset;
                if (a == null) continue;
                if (all || a.Name.Contains(term, StringComparison.InvariantCultureIgnoreCase))
                {
                    t.ResultIndex = ResultsTiles.Count;
                    ResultsTiles.Add(t);
                }
            }
            ResultsLabel.SetText($"{ResultsTiles.Count} result{(ResultsTiles.Count == 1 ? "" : "s")}");
            LayoutResults();
        }

        private void LayoutResults()
        {
            if (ResultsBox == null) return;
            var sx = ResultsBox.Size.X;
            var icx = Math.Max(1, (int)(sx / TileSize.X));
            var ic = ResultsTiles.Count;
            var rc = (ic / icx) + (((ic % icx) != 0) ? 1 : 0);
            var sy = rc * TileSize.Y;
            ResultsBox.ContentArea.SetDesignSize(sx, sy);
            ResultsBox.UpdateScrollBars();
            ResultsBox.UpdateContentPosition();
            ResultsChangedFlag = true;
            if (SelectedItem != null)
            {
                var i = SelectedItem.ResultIndex;
                var row = i / icx;
                var col = i % icx;
                var cmin = new Vector2(col * TileSize.X, row * TileSize.Y);
                var cmax = new Vector2(cmin.X + TileSize.X, cmin.Y + TileSize.Y);
                ResultsBox.ScrollIntoView(cmin, cmax);
            }
        }

        private void RefreshVisibleTiles()
        {
            //this is needed in case window was minimised and views dropped out of render cache.
            //when they become visible again, they need to be re-rendered!
            var items = ResultsTiles;
            if (items == null) return;
            var ic = items.Count;
            for (var i = ScrollIndexMin; i < ScrollIndexMax; i++)
            {
                if (i >= ic) break;
                var t = items[i];
                t.View.RenderCompleted = false;
            }
        }

        public void SelectItem(AssetBrowserTile item, bool raiseevent = true)
        {
            if (SelectedItem == item) return;
            if (SelectedItem != null)
            {
                SelectedItem.Selected = false;
            }
            if (item != null)
            {
                item.Selected = true;
                SelectedItemNameText.SetText(item.Name);
            }
            SelectedItem = item;
            if (raiseevent)
            {
                if (OnSelectedItemChanged != null) OnSelectedItemChanged(this);
            }
        }

        public void HoverItem(AssetBrowserTile item)
        {
            if (HoveredItem == item) return;
            if (HoveredItem != null)
            {
                HoveredItem.ItemHovered = false;
            }
            if (item != null)
            {
                item.ItemHovered = true;
            }
            HoveredItem = item;
        }

        public AssetBrowserTile GetHoveredItem()
        {
            var mp = new Vector3(Canvas.MousePosition, 0);
            var cp = ResultsBox.ContentArea.CanvasToClient(mp).XY();// - ResultsBox.ListPadding;
            var bs = ResultsBox.Size;
            var icx = Math.Max(1, (int)(bs.X / TileSize.X));
            var ty = (int)(cp.Y / TileSize.Y);
            var tx = (int)(cp.X / TileSize.X);
            if (tx >= icx) return null;
            var ri = (ty * icx) + tx;
            if ((ri >= 0) && (ri < ResultsTiles.Count))
            {
                return ResultsTiles[ri];
            }
            return null;
        }
        
    }
    public class AssetBrowserTile : UIControl
    {
        //control to render the asset scene texture into the UI
        public UIControl Thumbnail;
        public UIText Label;
        public bool ItemHovered;//need to use this instead of Hovered to ensure only one item can be hovered at a time
        public bool Selected;
        public int ResultIndex;
        public string Name;
        public Asset Asset;
        public AssetBrowserView View;
        public AssetBrowserTile(AssetBrowserScene s, Asset a, int w, int h)
        {
            SetDesignSize(w, h);
            Asset = a;
            Name = a?.Name ?? "NoName";
            View = new AssetBrowserView(s, a, w, h);
            NeedsUpdate = true;
            Thumbnail = new UIControl();
            Thumbnail.DrawBacking = true;
            Thumbnail.BackColour = new ColourF();
            Thumbnail.SetDesignPosition(0, 0);
            Thumbnail.SetDesignSize(w, h);
            Add(Thumbnail);
            Label = new UIText(a?.Name);
            Label.SetDesignSize(w - 2, 20);
            Label.SetDesignPosition(1, h - 20);
            Label.TextAlign = UITextAlign.Center;
            Label.TextAutoEllipsis = true;
            //Label.DrawBacking = true;
            //Label.BackColour = new ColourF(0, 0, 0, 0.2f);
            Add(Label);
            EnsureTexture();
        }

        public void Animate()
        {
            DrawBacking = Selected || ItemHovered;
            BackColour = Selected ? new ColourF(0.6f) : ItemHovered ? UIListbox.HoverColour : new ColourF();
            //Label.DrawBacking = Selected;
            //Label.BackColour = Selected ? UIListbox.SelectionColour : new ColourF();
        }

        public void Clear()
        {
            Thumbnail.TextureMode = UITextureMode.None;
            Thumbnail.Texture = null;
            View.Clear();
            if (Asset.DelayLoad) Asset.UnloadPiece();
        }
        private void EnsureTexture()
        {
            if (Asset == null) return;
            if (Asset.Piece == null) return;
            if (Thumbnail.Texture != null) return;
            var tex = new Texture();
            tex.SourceView = View;
            tex.Sampler = TextureSampler.PointClamp;
            Thumbnail.Texture = tex;
            Thumbnail.TextureMode = UITextureMode.RGBA;
            View.RenderCompleted = false;
        }
        private void EnsureEntity()
        {
            View.EnsureEntity();
        }

        public void EnsurePiece()
        {
            if (Asset == null) return;
            if (Asset.Piece != null)
            {
                EnsureEntity();
                EnsureTexture();
                return;
            }
            if (Asset.LoadRequested) return;
            if (Asset.DelayLoad) Asset.DelayLoadPiece();
        }

        public override void Update()
        {
            base.Update();
            if (View.Entity == null) return;
            if (ItemHovered)
            {
                View.Camera.TargetRotation.X += Canvas.ElapsedTime;//rotate the camera around the hovered item
                View.Camera.CurrentRotation = View.Camera.TargetRotation;
                View.Camera.Update(100);
                View.Update();
                View.RenderThisFrame = true;
            }
            if (ItemHovered || (View.RenderCompleted == false))
            {
                //View.Update();
                Canvas.AdditionalViews.Add(View);
            }
        }
    }
    public class AssetBrowserScene : Scene
    {
        //need to use this instead of the UIScene on the AssetBrowserView
        public Level Level;
        public AssetBrowserScene(SceneManager sceneMan) : base(sceneMan, "AssetBrowser")
        {
            var dir = Vector3.Normalize(new Vector3(0.2f, 0.1f, -0.3f));
            DefaultDirectionalLight = Light.CreateDirectional(dir, Vector3.One * 3, Vector3.Zero, 1.0f);
            DefaultAmbientLight = Light.CreateAmbient(false, new Vector3(0.25f), new Vector3(0.25f), Vector3.Zero, Vector3.Zero, 1.0f);
            Level = new Level("AssetBrowserLevel");
        }
    }
    public class AssetBrowserView : SceneView
    {
        //a view to draw a single asset
        public Asset Asset;
        public Entity Entity;
        public float ViewDistance = 2.6f;//multiplied by entity radius
        public Vector3 ViewRotation = new Vector3(0.6f, 0.35f, 0);
        public AssetBrowserView(AssetBrowserScene s, Asset a, int w, int h)
        {
            var pos = new Vector3(0, 0, 0);
            var ori = QuaternionExt.LookAtLH(Vector3.Zero, Vector3.UnitY, Vector3.UnitZ);
            var dist = 2.0f;
            if ((a != null) && (a.DelayLoad == false))
            {
                Entity = a.CreateEntity();
                if (Entity != null)
                {
                    LocalProjection.Entities.Add(Entity);
                    dist = Entity.BoundingSphere.Radius * ViewDistance;
                    pos = Entity.BoundingSphere.Center;
                    //TODO: make asset define its own viewpoint and direction?
                }
            }
            Asset = a;
            Scene = s;
            Camera = new Camera();
            Camera.SetWindowSize(w, h);
            Camera.FollowEntity = new Entity();
            Camera.FollowEntity.Level = s.Level;
            Camera.FollowEntity.Position = pos;
            Camera.FollowEntity.Orientation = ori;
            Camera.TargetDistance = dist;
            Camera.CurrentDistance = dist;
            Camera.TargetRotation = ViewRotation;
            Camera.CurrentRotation = Camera.TargetRotation;
            Camera.Update(100);
            Params.Type = SceneViewType.Texture;
            Params.Shading = SceneViewShading.Forward;
            Params.LodLevel = 0;
            Params.Order = 1000;
            Params.Width = w;
            Params.Height = h;
            Params.SampleCount = -1;//uses MSAA setting
            Params.SampleQuality = -1;
            LocalOnly = true;
            LocalProjection.Level = s.Level;
            Projections.Add(LocalProjection);
            Update();
        }
        public void Clear()
        {
            if (Entity != null) Entity.Piece = null;
            Entity = null;
            LocalProjection.Clear();
            RenderCompleted = false;
            Camera.TargetRotation = ViewRotation;
            Camera.CurrentRotation = Camera.TargetRotation;
        }
        public void EnsureEntity()
        {
            if (Entity != null) return;
            Entity = Asset?.CreateEntity();
            LocalProjection.Clear();
            if (Entity == null) return;
            LocalProjection.Entities.Add(Entity);
            var dist = Entity.BoundingSphere.Radius * ViewDistance;
            var pos = Entity.BoundingSphere.Center;
            Camera.FollowEntity.Position = pos;
            Camera.TargetDistance = dist;
            Camera.CurrentDistance = dist;
            Camera.Update(100);
            Update();
            RenderCompleted = false;
        }
    }

}
