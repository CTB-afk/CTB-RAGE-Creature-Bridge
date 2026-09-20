using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace CodeX.Core.Engine
{
    public class BackgroundBox : Entity
    {
        //this allows a level to be captured from a particular viewpoint, and then drawn as a textured box
        //in addition to some LOD entities.

        public SceneView View;
        public Texture Texture;
        public Shape Box;
        public float ActiveRadius;
        public bool IsActive;
        public bool NeedsUpdate = true;
        public bool ShouldRender;

        public static Setting SizeSetting = Settings.Register("Render.BackgroundBox.Size", SettingType.Int, 2048);

        public BackgroundBox(Level level, float activeRadius) 
        {
            Name = "BackgroundBox";
            Level = level;
            ActiveRadius = activeRadius;

            View = SceneView.CreateCubemap(level.Scene, SizeSetting.GetInt());
            View.EnvLevel = level;
            View.EnvLevelPos64 = Vector3L.Zero;
            View.EnvLevelOri = Quaternion.Identity;
            View.EnvLevelRel = Quaternion.Identity;

            Texture = new Texture();
            Texture.SourceView = View;
            Texture.Sampler = TextureSampler.LinearClamp;

            Box = Shape.CreateCube(true, true);
            Box.SetCoreShader<BackgroundShader>(ShaderBucket.Galactic1);
            Box.Textures = new[] { Texture };

            Piece = new Piece(Box, 1e30f);

        }

        public void Update()
        {
            if (Level == null) return;
            var crad = 1e30f;
            if (Level is StreamingLevelBase sl)
            {
                crad = (sl.Use64bitCoords ? sl.StreamPosition64.ToVector3() : sl.StreamPosition).Length();
            }
            else
            {
                var cam = Level.Scene?.Camera;
                if (cam?.CurrentLevel == Level)
                {
                    crad = cam.Position.Length();
                }
            }
            IsActive = (crad < ActiveRadius);
            RequireRenderThreadSync = true;
        }

        public override void RenderThreadSync()
        {
            ShouldRender = IsActive;
        }

        public void GetSceneView(List<SceneView> views)
        {
            if (NeedsUpdate == false) return;

            views.Add(View);

            NeedsUpdate = false;

        }

        public void GetEntities(SceneViewProjection proj)
        {
            //if (IsActive == false) return;
            if (proj.View.Type == SceneViewType.ShadowMap) return;
            if (proj.View.Type == SceneViewType.CubeMap) return;//don't render background to itself

            proj.Entities.Add(this);
            
            //(background local entities are handled by the Level itself)
        }

    }
}
