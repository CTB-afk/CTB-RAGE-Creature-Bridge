using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Explorer
{
    public partial class PreviewForm : SceneForm
    {
        public ExploreForm ExploreForm;
        public bool PreviewMode;
        public Scene Scene;
        public Level Level;
        public GameArchiveFileInfo FileEntry;
        public FileManager FileManager;
        public PiecePack PiecePack;

        public override bool UseFormBorderSetting => false;
        public override bool UseMaximisedSetting => false;
        public override bool UseLocationSetting => (PreviewMode ? false : true);
        public override bool UseSizeSetting => (PreviewMode ? false : true);
        public override bool UseMainMenu => false;
        public override bool UseLoadingScene => false;
        public override bool UseProjectPanel => false;



        public PreviewForm(ExploreForm exploreForm, bool previewMode = true)
        {
            ExploreForm = exploreForm;
            PreviewMode = previewMode;

            InitializeComponent();
        }


        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            InitScene();
        }

        private void InitScene()
        {
            var scene = Scenes.CreateEarthScene(Core.SceneMan);
            var level = scene.Camera.FollowEntity.Level;

            var pos = Vector3.Zero;
            var rad = 0.0f;
            scene.Camera.FollowEntity.Position = pos;
            scene.Camera.TargetDistance = rad * 1.6f;
            scene.Camera.CurrentDistance = rad * 1.6f;
            scene.Player.FirstPersonMode = false;

            Core.SceneMan.AddScene(scene);

            Scene = scene;
            Level = level;
        }

        protected override void SetExportSelection(List<EditorSelectionItem> items)
        {
            //allow for direct exporting of previewed piece pack
            if ((items == null) || (items.Count == 0))
            {
                ExportWindow?.SetSelection(PiecePack, FileManager);
            }
            else
            {
                base.SetExportSelection(items);
            }
        }



        public void LoadPiecePack(PiecePack pcp, FileManager fman)
        {
            var fi = pcp?.FileInfo as GameArchiveFileInfo;
            Text = (fi?.Name ?? (PreviewMode ? "Piece Preview" : "Piece Editor")) + " - CodeX by dexyfex";
            FileEntry = fi;
            FileManager = fman;
            PiecePack = pcp;


            Level.Entities.Clear();
            Level.RootEntities.Clear();


            var pos = Vector3.Zero;
            var rad = 0.0f;
            if (pcp?.Pieces != null)
            {
                foreach (var kvp in pcp.Pieces)
                {
                    var piece = kvp.Value;
                    var ent = new Entity(piece);
                    ent.Scale = new Vector3(piece.MetersPerUnit);
                    ent.UpdateBounds();
                    Level.Add(ent);
                    var prad = piece.BoundingSphere.Radius * piece.MetersPerUnit;
                    if (prad > rad)
                    {
                        pos = piece.BoundingSphere.Center * piece.MetersPerUnit;
                        rad = prad;
                    }
                }
            }

            Scene.Camera.FollowEntity.Position = pos;
            Scene.Camera.TargetDistance = rad * 1.6f;
            Scene.Camera.CurrentDistance = rad * 1.6f;
            Scene.Player.FirstPersonMode = false;

            InfoPanel.SetSelection((object)pcp?.Pieces?.Values.ToArray() ?? pcp);

            MainToolbar?.PiecePackLoaded(pcp);

            ExportWindow?.SetSelection(PiecePack, FileManager);
        }


        public void LoadTexturePack(TexturePack txp)
        {
            var fi = txp?.FileInfo as GameArchiveFileInfo;
            Text = (fi?.Name ?? "Texture Preview") + " - CodeX by dexyfex";
            FileEntry = fi;

            InfoPanel.SetSelection(txp?.Textures?.Values.ToArray());
        }

        private void PreviewForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (PreviewMode)
            {
                ExploreForm?.SelectionPreviewClosed();
            }
        }
    }
}
