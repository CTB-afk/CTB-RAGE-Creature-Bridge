using CodeX.Core.Engine;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.GTA5.Prefabs
{
    public class GTA5Weapons
    {

        public string[] WeaponNames;

        public void Init(Rpf7FileManager fman)
        {
        }


        public GTA5WeaponPrefab GetPrefab(string name)
        {
            return null;
            //Prefabs.TryGetValue(name, out var prefab);
            //return prefab;
        }

    }

    public class GTA5WeaponPrefab : Prefab
    {
        public override Entity CreateInstance(string preset = null)
        {
            return null;
        }
    }

}
