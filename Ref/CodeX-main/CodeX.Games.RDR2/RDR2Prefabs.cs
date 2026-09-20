using CodeX.Core.Engine;
using CodeX.Games.RDR2.Prefabs;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2
{
    public class RDR2Prefabs : PrefabManager
    {
        public Rpf8FileManager FileManager;
        public RDR2Peds Peds;
        public RDR2Weapons Weapons;
        public RDR2Vehicles Vehicles;

        public RDR2Prefabs(RDR2Game game)
        {
            Game = game;
        }

        public override bool Init()
        {
            FileManager = Game.GetFileManager() as Rpf8FileManager;
            if (FileManager == null) return false;

            return true;
        }
        public override string[] GetTypeList()
        {
            return new[] { "Peds", "Vehicles", "Weapons" };
        }
        public override string[] GetPrefabList(string type)
        {
            switch (type)
            {
                case "Peds":
                    EnsurePeds();
                    return Peds?.PedNames;
                case "Vehicles":
                    EnsureVehicles();
                    return Vehicles?.VehicleNames;
                case "Weapons":
                    EnsureWeapons();
                    return Weapons?.WeaponNames;
            }
            return null;
        }
        public override Prefab GetPrefab(string type, string id)
        {
            switch (type)
            {
                case "Peds":
                    EnsurePeds();
                    return Peds?.GetPrefab(id);
                case "Vehicles":
                    EnsureVehicles();
                    return Vehicles?.GetPrefab(id);
                case "Weapons":
                    EnsureWeapons();
                    return Weapons?.GetPrefab(id);
            }
            return null;
        }


        private void EnsurePeds()
        {
            if (Peds != null) return;
            Peds = new RDR2Peds();
            Peds.Init(FileManager);
        }
        private void EnsureVehicles()
        {
            if (Vehicles != null) return;
            Vehicles = new RDR2Vehicles();
            Vehicles.Init(FileManager);
        }
        private void EnsureWeapons()
        {
            if (Weapons != null) return;
            Weapons = new RDR2Weapons();
            Weapons.Init(FileManager);
        }
    }
}
