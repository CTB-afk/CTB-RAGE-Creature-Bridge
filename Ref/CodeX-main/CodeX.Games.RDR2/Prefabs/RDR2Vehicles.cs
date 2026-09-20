using CodeX.Core.Engine;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.Prefabs
{
    public class RDR2Vehicles
    {

        public string[] VehicleNames;

        public void Init(Rpf8FileManager fman)
        {
        }


        public RDR2VehiclePrefab GetPrefab(string name)
        {
            return null;
            //Prefabs.TryGetValue(name, out var prefab);
            //return prefab;
        }

    }

    public class RDR2VehiclePrefab : Prefab
    {
        public override Entity CreateInstance(string preset = null)
        {
            return null;
        }
    }
}
