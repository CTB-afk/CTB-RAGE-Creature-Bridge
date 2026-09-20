using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Editor
{
    public class BuildSystem
    {
        public EditorScene Editor;
        public Player Player;
        public Level Level;//Level that entities will be added to
        public AssetBrowser AssetBrowser;
        public BuildSystemMode Mode;

        public bool AssetBrowserVisible
        {
            get => AssetBrowser?.Parent != null;
            set
            {
                if (AssetBrowser == null) return;
                if ((AssetBrowser.Parent != null) == value) return;
                if (value) AssetBrowser.Show(Editor.EditorUI);
                else AssetBrowser.Close(false);
            }
        }


        public BuildSystem(EditorScene editor)
        {
            Editor = editor;
            AssetBrowser = new AssetBrowser(Editor);
            AssetBrowser.OnAddedToParent += AssetBrowser_OnAddedToParent;
            AssetBrowser.OnRemovedFromParent += AssetBrowser_OnRemovedFromParent;

            Editor.GameChanged += Editor_GameChanged;
        }

        private void AssetBrowser_OnAddedToParent(UI.UIControl control)
        {
            Editor.RaiseAssetBrowserVisibilityChanged();
        }
        private void AssetBrowser_OnRemovedFromParent(UI.UIControl control)
        {
            Editor.RaiseAssetBrowserVisibilityChanged();
        }

        private void Editor_GameChanged(object sender, EventArgs e)
        {
            Level = Editor?.CurrentLevel;
            Player = Editor?.CurrentPlayer;
        }

        public void Update(InputManager input, float elapsed)
        {
            if (input.IsButtonJustPressed("ToggleBuild"))
            {
                AssetBrowserVisible = !AssetBrowserVisible;//for now, this just toggles the asset browser.
            }

            //global:
            // - switch modes
            // - select/deselect

            //placement:
            // - select asset
            // - ray intersection (visible or collision)
            // - show (ghost?) preview for placement
            // - rotate, pos offset
            // - add shape control points (multiple points placement)
            // - snapping
            // - instancing / combine shape meshes (auto lod?)

            //editing: (for selected object)
            // - pickup/move (then revert to placement mode?)
            // - edit shape control points
            // - materials


            //shapes:
            // - positional control points (eg radius, length - confine to planes/lines)
            // - draw custom shape outlines? (2D CAD style)
            // - boolean operations?

        }


    }

    public enum BuildSystemMode
    {
        None = 0,
        Placement = 1,
        Editing = 2,
    }










}
