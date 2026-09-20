using CodeX.Core.Engine;
using CodeX.Games.GTA5.Prefabs;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.GTA5
{
    public class GTA5Prefabs : PrefabManager
    {
        public Rpf7FileManager FileManager;
        public GTA5Peds Peds;
        public GTA5Weapons Weapons;
        public GTA5Vehicles Vehicles;

        public GTA5Prefabs(GTA5Game game)
        {
            Game = game;
        }

        public override bool Init()
        {
            FileManager = Game.GetFileManager() as Rpf7FileManager;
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
            Peds = new GTA5Peds();
            Peds.Init(FileManager);
        }
        private void EnsureVehicles()
        {
            if (Vehicles != null) return;
            Vehicles = new GTA5Vehicles();
            Vehicles.Init(FileManager);
        }
        private void EnsureWeapons()
        {
            if (Weapons != null) return;
            Weapons = new GTA5Weapons();
            Weapons.Init(FileManager);
        }

    }
}
