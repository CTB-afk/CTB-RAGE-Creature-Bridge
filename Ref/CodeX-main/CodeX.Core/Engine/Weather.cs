using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public class Weather
    {
        public Scene Scene;
        public Quaternion Orientation = Quaternion.Identity;//rotates from weather space (z-up) to level space
        public Quaternion OrientationInv = Quaternion.Identity;
        public float WindTime = 0;
        public float WindAnimX = 0;
        public float WindAnimY = 0;
        public float WindAngle = 2;
        public float WindStrength = 0.7f;
        public bool WindEnabled = true;

        public static Setting WindEnabledSetting = Settings.Register("Weather.EnableWind", SettingType.Bool, true);

        public Weather(Scene scene)
        {
            Scene = scene;
        }

        public void Update(float elapsed)
        {
            WindEnabled = WindEnabledSetting.GetBool();
            WindTime += elapsed;

            WindAngle += elapsed * 0.02f;
            if (WindAngle > MathF.Tau) WindAngle -= MathF.Tau;
            WindStrength = (MathF.Sin(WindTime * 0.033333f) * 0.4f) + 0.6f;


            float animSpeed = 0.5f + (WindStrength * 0.5f);
            float windDirX = MathF.Cos(WindAngle);
            float windDirY = MathF.Sin(WindAngle);
            WindAnimX -= windDirX * animSpeed * elapsed;
            WindAnimY -= windDirY * animSpeed * elapsed;


        }


    }
}
