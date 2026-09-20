using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics.Vehicles;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.Files;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.GTA5.Prefabs
{
    public class GTA5Vehicles
    {
        public Rpf7FileManager FileManager;

        //vehicles.meta data
        public HashSet<JenkHash> ResidentTxds = new();
        public Dictionary<JenkHash, JenkHash> TxdHierarchy = new();
        public Dictionary<string, CVehicleModelInfo__InitData> InitDatas = new();
        
        //carcols data
        public CVehicleModelInfoPlates VehiclePlates;
        public Dictionary<JenkHash, CVehicleModelInfoPlateTextureSet> VehiclePlatesTextures = new();
        public CVehicleModelColor[] Colors;
        public CVehicleMetallicSetting[] MetallicSettings;//indexed by EVehicleModelColorMetallicID
        public Dictionary<JenkHash, uint> WindowColors = new();
        public vehicleLightSettings[] Lights = new vehicleLightSettings[256];//indexed by light.id
        public sirenSettings[] Sirens = new sirenSettings[256];//indexed by siren.id
        public CVehicleKit[] Kits = new CVehicleKit[65536];//indexed by kit.id
        public Dictionary<JenkHash, CVehicleKit> KitsDict = new();//indexed by kitName
        public Dictionary<JenkHash, CVehicleWheel>[] Wheels = new Dictionary<JenkHash, CVehicleWheel>[16];//array of wheel categories, using wheelName key within each
        public Dictionary<JenkHash, CVehicleWheel> WheelsDict = new();//indexed by wheelName
        public CVehicleVariationGlobalData GlobalVariationData;
        public CVehicleXenonLightColor[] XenonLightColors;

        //carmodcols data
        public CVehicleModColors ModColors;

        //carvariations data
        public Dictionary<JenkHash, CVehicleVariationData> VariationData = new();

        //CodeX stuff
        public string[] VehicleNames; //(model names)
        public Dictionary<string, GTA5VehiclePrefab> Prefabs = new();
        public SimpleCache<JenkHash, YtdFile> YtdCache = new();
        public object YtdCacheSyncRoot = new();


        public void Init(Rpf7FileManager fman)
        {
            Core.Engine.Console.Write("GTA5Vehicles", "Initialising Vehicles...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            FileManager = fman;
            var dfm = fman?.DataFileMgr;
            var edf = dfm?.EnabledDataFiles;
            if (edf == null) return;

            //load vehicles.meta
            Core.Engine.Console.Write("GTA5Vehicles", "Loading Vehicles...");
            edf.TryGetValue("VEHICLE_METADATA_FILE", out var vehiclesfiles);
            var initlists = new CVehicleModelInfo__InitDataList[vehiclesfiles?.Count ?? 0];
            if (initlists.Length > 0)
            {
                Parallel.For(0, initlists.Length, i =>
                {
                    var entry = vehiclesfiles[i];
                    if (entry == null) return;
                    var idl = FileManager.LoadMetaNode<CVehicleModelInfo__InitDataList>(entry);
                    initlists[i] = idl;
                });
                foreach (var idl in initlists)
                {
                    if (idl == null) continue;
                    if (!string.IsNullOrEmpty(idl.residentTxd))
                    {
                        ResidentTxds.Add(new(idl.residentTxd.ToLowerInvariant()));
                    }
                    if (idl.txdRelationships != null)
                    {
                        foreach (var txdRelationship in idl.txdRelationships)
                        {
                            if (txdRelationship == null) continue;
                            if (string.IsNullOrEmpty(txdRelationship.child)) continue;
                            if (string.IsNullOrEmpty(txdRelationship.parent)) continue;
                            TxdHierarchy[new(txdRelationship.child.ToLowerInvariant())] = new(txdRelationship.parent.ToLowerInvariant());
                        }
                    }
                    if (idl.InitDatas != null)
                    {
                        foreach (var initData in idl.InitDatas)
                        {
                            if (initData == null) continue;
                            if (string.IsNullOrEmpty(initData.modelName)) continue;
                            InitDatas[initData.modelName.ToLowerInvariant()] = initData;
                        }
                    }
                }
            }

            //load carcols.ymt/meta
            Core.Engine.Console.Write("GTA5Vehicles", "Loading CarCols...");
            edf.TryGetValue("CARCOLS_FILE", out var carcolsfiles);
            var infovargs = new CVehicleModelInfoVarGlobal[(carcolsfiles?.Count ?? 0) + 1];
            if (infovargs.Length > 0)
            {
                var carcolssch = (DataSchema)null;
                Parallel.For(0, infovargs.Length, i =>
                {
                    if (i == 0)
                    {
                        var bag = dfm.MetaLoad("platform:/data/carcols.ymt");
                        carcolssch = bag?.Class?.Schema;
                        infovargs[i] = MetaNodeAuto.Create<CVehicleModelInfoVarGlobal>(bag);
                    }
                    else
                    {
                        var entry = carcolsfiles[i - 1];
                        if (entry == null) return;
                        infovargs[i] = FileManager.LoadMetaNode<CVehicleModelInfoVarGlobal>(entry);
                    }
                });
                foreach (var info in infovargs)
                {
                    if (info == null) continue;

                    if (info.VehiclePlates != null)
                    {
                        if (VehiclePlates == null) VehiclePlates = info.VehiclePlates;
                        else { }
                        if (info.VehiclePlates.Textures != null)
                        {
                            foreach (var plateTex in info.VehiclePlates.Textures)
                            {
                                if (plateTex == null) continue;
                                VehiclePlatesTextures[plateTex.TextureSetName] = plateTex;
                            }
                        }
                    }
                    if (info.Colors != null)
                    {
                        if (Colors == null) Colors = info.Colors;
                        else { }
                    }
                    if (info.MetallicSettings != null)
                    {
                        if (MetallicSettings == null) MetallicSettings = info.MetallicSettings;
                        else { }
                    }
                    if (info.WindowColors != null)
                    {
                        foreach (var windowCol in info.WindowColors)
                        {
                            if (windowCol == null) continue;
                            WindowColors[windowCol.name] = windowCol.color;
                        }
                    }
                    if (info.Lights != null)
                    {
                        foreach (var light in info.Lights)
                        {
                            if (light == null) continue;
                            Lights[light.id] = light;
                        }
                    }
                    if (info.Sirens != null)
                    {
                        foreach (var siren in info.Sirens)
                        {
                            if (siren == null) continue;
                            Sirens[siren.id] = siren;
                        }
                    }
                    if (info.Kits != null)
                    {
                        foreach (var kit in info.Kits)
                        {
                            if (kit == null) continue;
                            Kits[kit.id] = kit;
                            KitsDict[new(kit.kitName)] = kit;
                            if (kit.liveryNames != null)
                            { }
                            if (kit.livery2Names != null)
                            { }
                        }
                    }
                    if (info.Wheels != null)
                    {
                        for (int i = 0; i < info.Wheels.Length; i++)
                        {
                            if (i >= Wheels.Length) break;
                            var wheels = info.Wheels[i];
                            if (wheels == null) continue;
                            var dict = Wheels[i];
                            if (dict == null)
                            {
                                dict = new Dictionary<JenkHash, CVehicleWheel>();
                                Wheels[i] = dict;
                            }
                            foreach (var wheel in wheels)
                            {
                                if (wheel == null) continue;
                                dict[wheel.wheelName] = wheel;
                                WheelsDict[wheel.wheelName] = wheel;
                            }
                        }
                    }
                    if (info.GlobalVariationData != null)
                    {
                        if (GlobalVariationData == null) GlobalVariationData = info.GlobalVariationData;
                        else { }
                    }
                    if (info.XenonLightColors != null)
                    {
                        if (XenonLightColors == null) XenonLightColors = info.XenonLightColors;
                        else { }
                    }

                }


                //if (carcolssch != null)
                //{
                //    var sb = new StringBuilder();
                //    var enu = carcolssch.GetEnum("eVehicleModType");//"CVehicleModVisible__eVehicleModBone");
                //    if (enu?.Values != null)
                //    {
                //        foreach (var ev in enu.Values)
                //        {
                //            sb.AppendLine($"        {ev.Name} = {ev.Value},");
                //        }
                //        var strv = sb.ToString();
                //    }
                //}

            }

            //load carmodcols.ymt/meta
            Core.Engine.Console.Write("GTA5Vehicles", "Loading CarModCols...");
            edf.TryGetValue("CARMODCOLS_FILE", out var carmodcolsfiles);//empty
            var carmodcolsbag = dfm.MetaLoad("platform:/data/carmodcols.ymt");//just use this one
            ModColors = MetaNodeAuto.Create<CVehicleModColors>(carmodcolsbag);

            //load carvariations.ymt/meta
            Core.Engine.Console.Write("GTA5Vehicles", "Loading CarVariations...");
            edf.TryGetValue("VEHICLE_VARIATION_FILE", out var carvarsfiles);
            var infovars = new CVehicleModelInfoVariation[(carvarsfiles?.Count ?? 0) + 1];
            if (infovars.Length > 0)
            {
                //var bag = dfm.MetaLoad("platform:/data/carvariations.ymt");
                //infovars[0] = MetaNodeAuto.Create<CVehicleModelInfoVariation>(bag);
                //for (int i = 1; i < infovars.Length; i++)
                //{
                //    var entry = carvarsfiles[i - 1];
                //    if (entry == null) continue;
                //    infovars[i] = FileManager.LoadMetaNode<CVehicleModelInfoVariation>(entry);
                //}
                Parallel.For(0, infovars.Length, i =>
                {
                    if (i == 0)
                    {
                        var bag = dfm.MetaLoad("platform:/data/carvariations.ymt");
                        infovars[i] = MetaNodeAuto.Create<CVehicleModelInfoVariation>(bag);
                    }
                    else
                    {
                        var entry = carvarsfiles[i - 1];
                        if (entry == null) return;
                        infovars[i] = FileManager.LoadMetaNode<CVehicleModelInfoVariation>(entry);
                    }
                });
                foreach (var infovar in infovars)
                {
                    if (infovar == null) continue;
                    if (infovar.variationData == null) continue;
                    foreach (var vardata in infovar.variationData)
                    {
                        if (vardata == null) continue;
                        var key = new JenkHash(vardata.modelName?.ToLowerInvariant());
                        //if (VariationData.TryGetValue(key, out var exval))
                        //{ }//test
                        VariationData[key] = vardata;
                    }
                }
            }

            ////TODO: load vehiclelayouts.meta
            //Core.Engine.Console.Write("GTA5Vehicles", "Loading VehicleLayouts...");
            //edf.TryGetValue("VEHICLE_LAYOUTS_FILE", out var layoutsfiles);

            Core.Engine.Console.Write("GTA5Vehicles", "Building Prefabs...");
            VehicleNames = InitDatas.Keys.ToArray();
            foreach (var name in VehicleNames)
            {
                Prefabs[name] = new GTA5VehiclePrefab(this, name);
            }

            stopwatch.Stop();
            var totaltime = stopwatch.Elapsed.TotalMilliseconds;
            Core.Engine.Console.Write("GTA5Vehicles", $"Vehicles intialised. Total time: {totaltime} ms");
        }


        public GTA5VehiclePrefab GetPrefab(string name)
        {
            Prefabs.TryGetValue(name, out var prefab);
            return prefab;
        }



        public Rsc7Fragment LoadFragment(Rpf7FileEntry entry, GTA5Vehicle forVehicle)
        {
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Vehicles", entry.Name);
            var yft = FileManager.LoadPiecePack(entry) as YftFile;
            var frag = yft?.Fragment;
            if (frag == null) return null;

            var ytdlist = LoadYtds(entry.ShortNameHash, forVehicle);

            //replace textures on meshes with loaded ones
            void applyTextures(Piece piece)
            {
                if (piece == null) return;
                if (piece.AllModels == null) return;
                foreach (var model in piece.AllModels)
                {
                    if (model.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh.Textures == null) continue;
                        for (int i = 0; i < mesh.Textures.Length; i++)
                        {
                            var texture = mesh.Textures[i];
                            if (texture == null) continue;
                            //if (texture.Data != null) continue; //already loaded or embedded

                            var texnamel = texture.Name.ToLowerInvariant();
                            bool found = false;
                            foreach (var txd in ytdlist)
                            {
                                if (txd.Textures == null) continue;
                                if (txd.Textures.TryGetValue(texnamel, out var txdtex))
                                {
                                    found = true;
                                    mesh.Textures[i] = txdtex;
                                    break;
                                }
                            }
                            if (!found && (texnamel != "givemechecker"))
                            { }
                        }
                    }
                }
            }
            applyTextures(frag.Drawable.Item);
            if (frag.DrawableArray.Items != null)
            {
                foreach (var item in frag.DrawableArray.Items) applyTextures(item);
            }
            var pl1 = frag.PhysicsLODGroup.Item?.PhysicsLOD1.Item;
            if (pl1 != null)
            {
                if (pl1.Children.Items != null)
                {
                    foreach (var child in pl1.Children.Items)
                    {
                        if (child == null) continue;
                        applyTextures(child.Drawable1.Item);
                        applyTextures(child.Drawable2.Item);
                    }
                }
            }

            return frag;
        }

        public List<YtdFile> LoadYtds(JenkHash fragHash, GTA5Vehicle forVehicle)
        {
            //load required ytd's for this vehicle and yft
            var hdTxdTxd = FileManager.DataFileMgr.HDTxdBindings[0];//AT_TXD
            var hdTxdFrg = FileManager.DataFileMgr.HDTxdBindings[3];//AT_FRG
            var ytdlist = new List<YtdFile>();
            void tryLoadYtd(JenkHash hash)
            {
                var ytd = LoadYtd(hash);
                if (ytd != null) ytdlist.Add(ytd);
            }
            if ((hdTxdFrg != null) && hdTxdFrg.TryGetValue(fragHash, out var hdTxdFrgHash))
            {
                tryLoadYtd(hdTxdFrgHash);
            }
            tryLoadYtd(fragHash);
            var txdHash = new JenkHash(forVehicle?.Prefab?.InitData?.txdName?.ToLowerInvariant());
            while (txdHash != 0)
            {
                if ((hdTxdTxd != null) && hdTxdTxd.TryGetValue(txdHash, out var hdTxdTxdHash))
                {
                    tryLoadYtd(hdTxdTxdHash);
                }
                tryLoadYtd(txdHash);
                if (TxdHierarchy == null) break;
                if (TxdHierarchy.TryGetValue(txdHash, out txdHash) == false) break;
            }
            foreach (var residentHash in ResidentTxds)
            {
                tryLoadYtd(residentHash);
            }
            return ytdlist;
        }

        public YtdFile LoadYtd(JenkHash hash)
        {
            if (hash == 0) return null;

            lock (YtdCacheSyncRoot)
            {
                if (YtdCache.TryGet(hash, out var exytd))
                {
                    return exytd;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf7FileExt.ytd);
            if (entry == null) return null;

            Core.Engine.Console.Write("GTA5Vehicles", entry.Name);
            var ytd = FileManager.LoadTexturePack(entry) as YtdFile;

            lock (YtdCacheSyncRoot)
            {
                YtdCache.Create(hash, ytd);
            }

            return ytd;
        }

        public void BeginYtdCacheFrame()
        {
            lock (YtdCacheSyncRoot)
            {
                YtdCache.BeginFrame();
            }
        }

    }



    public class GTA5VehiclePrefab : Prefab
    {
        public JenkHash NameHash;
        public GTA5Vehicles Vehicles;
        public CVehicleModelInfo__InitData InitData;
        public CVehicleVariationData VariationData;
        public CVehicleKit[] Kits;
        public CVehicleKit Kit;
        public Rpf7FileEntry YftEntry;
        public Rpf7FileEntry YftHiEntry;

        public GTA5VehiclePrefab(GTA5Vehicles vehicles, string name)
        {
            Name = name;
            NameHash = new(name);
            Type = "Vehicle";
            Vehicles = vehicles;
            var dfman = Vehicles?.FileManager?.DataFileMgr;
            if (dfman == null) return;
            Vehicles.InitDatas?.TryGetValue(name, out InitData);
            Vehicles.VariationData?.TryGetValue(NameHash, out VariationData);

            if (VariationData != null)
            {
                if (VariationData.kits != null)
                {
                    Kits = new CVehicleKit[VariationData.kits.Length];
                    for (int i = 0; i < Kits.Length; i++)
                    {
                        Vehicles.KitsDict?.TryGetValue(VariationData.kits[i], out Kits[i]);
                        var vm = Kits[i]?.visibleMods;
                        if (vm != null)
                        {
                            for (int j = 0; j < vm.Length; j++)
                            {
                                var km = vm[j];
                                if (km == null) continue;
                                //if (km.modelName == "dummy_mod_frag_model") continue;
                                //if (km.modelName == "dDvxOHA_0x8941AF77") continue;//collision of "dummy_mod_frag_model"
                                var kh = new JenkHash(km.modelName?.ToLowerInvariant());//hash collisions will break this!
                                var ke = dfman.TryGetStreamEntry(kh, Rpf7FileExt.yft);
                                if (ke == null)
                                { }//shouldn't go here except for dummy models
                            }
                        }
                    }
                    Kit = ((Kits != null) && (Kits.Length > 0)) ? Kits[0] : null;
                    if ((Kit == null) && (Kits != null) && (Kits.Length > 1)) Kit = Kits[1];
                    if ((Kits != null) && (Kits.Length > 1))
                    { }
                }
            }
            else
            { }

            var hihash = new JenkHash(name + "_hi");
            YftEntry = dfman.TryGetStreamEntry(NameHash, Rpf7FileExt.yft);
            YftHiEntry = dfman.TryGetStreamEntry(hihash, Rpf7FileExt.yft);

            if (YftEntry == null)
            { }
            if (YftHiEntry == null)
            { }


            var slots = new List<PrefabSlot>();
            for (int i = 0; i < 50; i++)
            {
                var vmt = (eVehicleModType)i;
                var slotname = vmt.ToString().Replace("VMT_", "");
                slots.Add(new PrefabSlot(slotname, PrefabSlotType.String, "ModKit"));
            }
            if (Kit != null)
            {
                if (Kit.liveryNames != null)
                {
                    slots.Add(new PrefabSlot("livery", PrefabSlotType.String, "Livery"));
                }
                if (Kit.livery2Names != null)//NOT USED?
                {
                    slots.Add(new PrefabSlot("livery2", PrefabSlotType.String, "Livery"));
                }
            }
            Slots = slots.ToArray();


        }

        public override Entity CreateInstance(string preset = null)
        {
            return new GTA5Vehicle(this);
        }
    }

    public class GTA5Vehicle : Vehicle, PrefabInstance
    {
        public GTA5VehiclePrefab Prefab;
        public PieceLod[] Lods;
        public Rsc7Fragment Frag { get; set; }
        public Rsc7Fragment FragHi { get; set; }
        public Rsc7FragDrawable Drawable;
        public Rsc7FragDrawable DrawableHi;
        public HashSet<CVehicleModVisible__eVehicleModBone> TurnOffBones;
        public HashSet<int> TurnOffBoneIndexes;
        public CVehicleModVisible[] SelectedMods { get; set; }
        public Rpf7FileEntry[] SelectedModEntries { get; set; }
        public Rsc7Fragment[] SelectedModFrags { get; set; }
        public string SelectedLivery { get; set; }
        public Texture SelectedLiveryTex { get; set; }
        public bool SelectedModLivery;

        public GTA5Vehicle(GTA5VehiclePrefab prefab, bool buildPiece = true)
        {
            Prefab = prefab;
            Name = prefab.Name;

            //CreateCar();
            if (buildPiece)
            {
                BuildPiece();
            }
        }

        public void BuildPiece()
        {
            var vehicles = Prefab?.Vehicles;
            if (vehicles == null) return;

            vehicles.BeginYtdCacheFrame();
            Frag = vehicles.LoadFragment(Prefab.YftEntry, this);
            FragHi = vehicles.LoadFragment(Prefab.YftHiEntry, this);
            DrawableHi = FragHi?.Drawable.Item;
            Drawable = Frag?.Drawable.Item;
            SetSkeleton(Drawable?.Skeleton);

            BuildCustomisedPiece();
        }
        public void BuildCustomisedPiece()
        {
            InitLods();

            bool updateSkel = UpdateTurnOffBones();

            AttachDrawable(DrawableHi, 0);
            AttachDrawable(Drawable, 1);
            AttachWheelDrawables(FragHi, 0);
            AttachWheelDrawables(Frag, 1);

            AttachVisibleMods();
            AttachSelectedLivery();

            var piece = new Piece();
            piece.Name = Prefab.Name;
            piece.Lods = Lods;
            piece.Skeleton = Skeleton;
            piece.ImmediateLoad = true;
            piece.UpdateAllModels();
            piece.UpdateBounds();

            SetPiece(piece);
            UpdateBounds();

            if (updateSkel)
            {
                Piece?.UpdateRigs();
            }
        }

        public void InitLods()
        {
            Lods = new PieceLod[5];
            var loddistdefs = new[] { 10f, 25f, 50f, 100f, 200f };
            var loddists = Prefab.InitData?.lodDistances ?? loddistdefs;
            for (int i = 0; i < 5; i++)
            {
                var lod = new PieceLod();
                lod.LodDist = (i < loddists.Length) ? loddists[i] : loddistdefs[i];
                Lods[i] = lod;
            }
        }

        public void AttachDrawable(Rsc7DrawableBase dwbl, int lod, int boneindex = -1, bool turnOffBones = true)
        {
            if (dwbl == null) return;
            if (dwbl.Lods == null) return;
            if (turnOffBones && (boneindex >= 0) && (TurnOffBoneIndexes != null) && TurnOffBoneIndexes.Contains(boneindex)) return;

            for (int i = 0; i < dwbl.Lods.Length; i++)
            {
                var vlodi = i + lod;
                if (vlodi >= Lods.Length) break;
                var vlod = Lods[vlodi];
                var dlod = dwbl.Lods[i];
                if (dlod == null) break;
                var arr = vlod.Models;
                BufferUtil.ArrayAppend(ref arr, dlod.Models);
                vlod.Models = arr;
            }

            dwbl.SetSkeleton(Skeleton as Rsc7Skeleton);

            if ((boneindex >= 0) && (dwbl.AllModels != null))
            {
                foreach (var model in dwbl.AllModels)
                {
                    if (model?.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        mesh.BoneIndex = boneindex;
                    }
                }
            }
            if (turnOffBones && (dwbl.AllModels != null))
            {
                foreach (var model in dwbl.AllModels)
                {
                    if (model?.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        mesh.Enabled = !((mesh.BoneIndex >= 0) && (TurnOffBoneIndexes != null) && TurnOffBoneIndexes.Contains(mesh.BoneIndex));
                        if (mesh.Rig == null) continue;
                        mesh.Rig.DisableBoneIndexes = TurnOffBoneIndexes;
                    }
                }
            }
        }

        public void AttachWheelDrawables(Rsc7Fragment frag, int lod)
        {
            var pl1 = frag?.PhysicsLODGroup.Item?.PhysicsLOD1.Item;
            var physgroups = pl1?.Groups.Items;
            var physchilds = pl1?.Children.Items;
            if (physchilds == null) return;

            Rsc7FragDrawable wheelf = null;
            Rsc7FragDrawable wheelr = null;
            foreach (var physchild in physchilds)
            {
                if (physchild == null) continue;
                var dwbl1 = physchild.Drawable1.Item;
                if (dwbl1?.AllModels == null) continue;
                IsWheel(physchild.BoneTag, out var iswheelf, out var iswheelr);
                if (iswheelf) wheelf = dwbl1;
                if (iswheelr) wheelr = dwbl1;
            }
            foreach (var physchild in physchilds)
            {
                if (physchild == null) continue;
                var dwbl1 = physchild.Drawable1.Item;
                IsWheel(physchild.BoneTag, out var iswheelf, out var iswheelr);
                if (iswheelf || iswheelr)
                {
                    var source = iswheelf ? (wheelf ?? wheelr) : (wheelr ?? wheelf);
                    AttachWheelDrawable(dwbl1, source, lod, physchild.BoneTag);
                }
            }

        }

        public void AttachWheelDrawable(Rsc7FragDrawable dwbl, Rsc7FragDrawable source, int lod, ushort bonetag)
        {
            if (dwbl.AllModels == null) //have to duplicate most wheels from the source drawable...
            {
                var invert = ShouldInvertWheel(bonetag);
                var srcrad = source?.Bounds.Item?.SphereRadius ?? 1;
                var dstrad = dwbl?.Bounds.Item?.SphereRadius ?? 1;
                var scalerad = dstrad / srcrad;
                var srclods = source?.Lods;
                if (srclods == null) return;
                var dstlods = new PieceLod[srclods.Length];
                for (int l = 0; l < srclods.Length; l++)
                {
                    var srclod = srclods[l];
                    if (srclod == null) continue;
                    if (srclod.Models == null) continue;
                    var models = new Model[srclod.Models.Length];
                    for (int i = 0; i < models.Length; i++)
                    {
                        var srcmodel = srclod.Models[i] as Rsc7DrawableModel;
                        if (srcmodel == null) continue;
                        if (srcmodel.Meshes == null) continue;
                        var dstmodel = new Rsc7DrawableModel();
                        dstmodel.RenderInMainView = srcmodel.RenderInMainView;
                        dstmodel.RenderInEnvmapView = srcmodel.RenderInEnvmapView;
                        dstmodel.RenderInShadowView = srcmodel.RenderInShadowView;
                        var meshes = new Mesh[srcmodel.Meshes.Length];
                        for (int j = 0; j < meshes.Length; j++)
                        {
                            var srcmesh = srcmodel.Meshes[j] as Rsc7DrawableGeometry;
                            if (srcmesh == null) continue;
                            var dstmesh = new Rsc7DrawableGeometry();
                            dstmesh.VertexLayout = srcmesh.VertexLayout;
                            dstmesh.VertexStride = srcmesh.VertexStride;
                            dstmesh.VertexCount = srcmesh.VertexCount;
                            dstmesh.VertexData = srcmesh.VertexData;
                            dstmesh.Indices = srcmesh.Indices;
                            dstmesh.Textures = srcmesh.Textures;
                            dstmesh.Shader = srcmesh.Shader;
                            dstmesh.ShaderState = srcmesh.ShaderState;
                            dstmesh.ShaderBucket = srcmesh.ShaderBucket;
                            dstmesh.ShaderInputs = srcmesh.ShaderInputs;
                            if (invert)//have to flip wheels on the right hand side...
                            {
                                dstmesh.MeshTransformMode = 1;
                                dstmesh.MeshTransform = Matrix3x4.CreateScale(new Vector3(-1, 1, -1));
                            }
                            meshes[j] = dstmesh;
                        }
                        dstmodel.Meshes = meshes;
                        models[i] = dstmodel;
                    }
                    var dstlod = new PieceLod() { Models = models, LodDist = srclod.LodDist };
                    dstlods[l] = dstlod;
                }
                dwbl.Lods = dstlods;
                dwbl.UpdateAllModels();
                dwbl.BoundingBox = source.BoundingBox;
                dwbl.BoundingSphere = source.BoundingSphere;
            }

            AttachDrawable(dwbl, lod, GetBoneIndex(bonetag));

        }

        public void IsWheel(ushort bonetag, out bool iswheelf, out bool iswheelr)
        {
            switch (bonetag)
            {
                case 27922: //wheel_lf
                case 26418: //wheel_rf
                    iswheelf = true;
                    iswheelr = false;
                    break;
                case 29921: //wheel_lm1
                case 29922: //wheel_lm2
                case 29923: //wheel_lm3
                case 27902: //wheel_lr
                case 5857:  //wheel_rm1
                case 5858:  //wheel_rm2
                case 5859:  //wheel_rm3
                case 26398: //wheel_rr
                    iswheelr = true;
                    iswheelf = false;
                    break;
                default:
                    iswheelf = false;
                    iswheelr = false;
                    break;
            }
        }
        public bool ShouldInvertWheel(ushort bonetag)
        {
            switch (bonetag)
            {
                case 26418: //wheel_rf
                case 5857:  //wheel_rm1
                case 5858:  //wheel_rm2
                case 5859:  //wheel_rm3
                case 26398: //wheel_rr
                    return true;
            }
            return false;
        }

        public int GetBoneIndex(ushort bonetag)
        {
            var skel = Skeleton as Rsc7Skeleton;
            int boneindex = -1;
            if (skel?.BonesMap != null)
            {
                skel.BonesMap.TryGetValue(bonetag, out var bone);
                if (bone != null)
                {
                    boneindex = bone.Index;
                }
            }
            return boneindex;
        }
        public int GetBoneIndex(CVehicleModVisible__eVehicleModBone bonetag)
        {
            var skel = Skeleton as Rsc7Skeleton;
            if (skel == null) return -1;
            int boneindex = -1;
            var bonename = bonetag.ToString();
            if (skel.BonesDictionary == null) skel.BuildBonesDictionary();
            if (skel.BonesDictionary != null)
            {
                skel.BonesDictionary.TryGetValue(bonename, out var bone);
                if (bone != null)
                {
                    boneindex = bone.Index;
                }
            }
            return boneindex;
        }


        public bool UpdateTurnOffBones()
        {
            if (SelectedMods == null) return false;

            var updateSkel = false;
            TurnOffBones?.Clear();
            TurnOffBoneIndexes?.Clear();
            foreach (var selmod in SelectedMods)
            {
                if (selmod == null) continue;
                if (selmod.turnOffBones != null)
                {
                    foreach (var turnOffBone in selmod.turnOffBones)
                    {
                        if (turnOffBone == CVehicleModVisible__eVehicleModBone.none) continue;
                        if (TurnOffBones == null) TurnOffBones = new HashSet<CVehicleModVisible__eVehicleModBone>();
                        TurnOffBones.Add(turnOffBone);
                    }
                }
            }
            if ((TurnOffBones != null) && (Skeleton?.Bones != null))
            {
                if (TurnOffBoneIndexes == null) TurnOffBoneIndexes = new HashSet<int>();
                if (Skeleton.BonesDictionary == null) Skeleton.BuildBonesDictionary();
                foreach (var turnoff in TurnOffBones)
                {
                    Skeleton.BonesDictionary.TryGetValue(turnoff.ToString(), out var bone);
                    if (bone != null)
                    {
                        TurnOffBoneIndexes.Add(bone.Index);
                    }
                    else
                    { }
                }
                updateSkel = true;
            }

            return updateSkel;
        }

        public void AttachVisibleMods()
        {
            if (SelectedMods == null) return;
            var vehicles = Prefab?.Vehicles;
            var dfman = vehicles?.FileManager?.DataFileMgr;
            if (dfman == null) return;

            if (SelectedModEntries == null) SelectedModEntries = new Rpf7FileEntry[50];
            if (SelectedModFrags == null) SelectedModFrags = new Rsc7Fragment[50];

            for (int i = 0; i < 50; i++)
            {
                var selmod = SelectedMods[i];
                if (selmod == null) continue;
                var kh = new JenkHash(selmod.modelName?.ToLowerInvariant());//hash collisions will break this!
                var ke = dfman.TryGetStreamEntry(kh, Rpf7FileExt.yft);
                if (ke == null) continue;
                
                var modfrag = (ke == SelectedModEntries[i]) ? SelectedModFrags[i] : vehicles.LoadFragment(ke, this);
                SelectedModEntries[i] = ke;
                SelectedModFrags[i] = modfrag;
                if (modfrag == null) continue;

                var moddrawbl = modfrag.Drawable.Item;
                if (moddrawbl == null) continue;

                var modbone = GetBoneIndex(selmod.bone);

                if (selmod.type == eVehicleModType.VMT_LIVERY_MOD)
                {
                    AttachModLivery(selmod, moddrawbl, modbone);
                    SelectedModLivery = true;
                }
                else
                {
                    AttachDrawable(moddrawbl, 0, modbone, false);
                }

            }
            if (SelectedModLivery)//this just allows changing back to no livery after changing it
            {
                var liveryslot = SelectedMods[(int)eVehicleModType.VMT_LIVERY_MOD];
                if (liveryslot == null)
                {
                    AttachModLivery(null, null, -1);
                }
            }
        }
        public void AttachLivery(Texture tex)
        {
            foreach (var lod in Lods)
            {
                if (lod == null) continue;
                if (lod.Models == null) continue;
                foreach (var model in lod.Models)
                {
                    if (model == null) continue;
                    if (model.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        if (mesh.Textures == null) continue;
                        if (mesh.Textures.Length < 6) continue;
                        var tex5 = mesh.Textures[5];
                        if (tex5 == null)
                        { }
                        mesh.Textures[5] = tex;
                    }
                }
            }
        }
        public void AttachModLivery(CVehicleModVisible mod, Rsc7FragDrawable moddrawbl, int modbone)
        {
            var txd = moddrawbl?.TexturePack;
            var tex = (Texture)null;
            if (txd?.Textures != null)
            {
                foreach (var t in txd.Textures)
                {
                    tex = t.Value;
                    break;
                }
            }
            AttachLivery(tex);
        }
        public void AttachSelectedLivery()
        {
            var vehicles = Prefab?.Vehicles;
            if (vehicles == null) return;

            Texture findExistingLivery()
            {
                //total hack used to figure out the texture name to use for this
                foreach (var lod in Lods)
                {
                    if (lod == null) continue;
                    if (lod.Models == null) continue;
                    foreach (var model in lod.Models)
                    {
                        if (model == null) continue;
                        if (model.Meshes == null) continue;
                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh == null) continue;
                            if (mesh.Textures == null) continue;
                            if (mesh.Textures.Length < 6) continue;
                            var tex5 = mesh.Textures[5];
                            if (tex5 != null)
                            {
                                return tex5;
                            }
                        }
                    }
                }
                return null;
            }
            int getSelectedLiveryIndex()
            {
                var names = Prefab?.Kit?.liveryNames;
                if (names != null)
                {
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i] == SelectedLivery)
                        {
                            return i + 1;
                        }
                    }
                }
                return 0;
            }

            if (!string.IsNullOrEmpty(SelectedLivery))
            {
                if ((SelectedLiveryTex == null) || (SelectedLiveryTex.Name != SelectedLivery))
                {
                    var idx = getSelectedLiveryIndex();
                    var livname = "";
                    var extex = findExistingLivery();//hackityhack
                    if (extex?.Name != null)
                    {
                        var parts = extex.Name.ToLowerInvariant().Split("_sign_");
                        if (parts.Length > 1)
                        {
                            livname = $"{parts[0]}_sign_{idx}";
                        }
                    }
                    if (string.IsNullOrEmpty(livname))
                    {
                        livname = $"{(Prefab?.InitData?.txdName?.ToLowerInvariant() ?? "")}_sign_{idx}";
                    }

                    var ytds = vehicles.LoadYtds(0, this);
                    var tex = (Texture)null;
                    if (ytds != null)
                    {
                        foreach (var ytd in ytds)
                        {
                            if (ytd.Textures == null) continue;
                            if (ytd.Textures.TryGetValue(livname, out tex))
                            {
                                break;
                            }
                        }
                    }

                    SelectedLiveryTex = tex;
                    AttachLivery(tex);
                }

            }

        }


        public Prefab GetPrefab()
        {
            return Prefab;
        }
        public void GetSlotOptions(PrefabSlot slot, out object[] options, out object defaultOption)
        {
            options = null;
            defaultOption = null;
            if (slot == null) return;
            if (slot.Group == "ModKit")
            {
                options = GetModKitOptions(slot);
                defaultOption = (options != null) ? "" : null;
            }
            else if (slot.Group == "Livery")
            {
                options = GetLiveryOptions(slot);
                defaultOption = (options != null) ? "" : null;
            }
        }
        public void SetSlotOption(PrefabSlot slot, object option)
        {
            if (slot == null) return;
            if (slot.Group == "ModKit")
            {
                SetModKitOption(slot, option as string);
            }
            else if (slot.Group == "Livery")
            {
                SetLiveryOption(slot, option as string);
            }
        }

        public string[] GetModKitOptions(PrefabSlot slot)
        {
            var kit = Prefab?.Kit;
            if (kit == null) return null;
            if (Enum.TryParse<eVehicleModType>("VMT_" + slot.Name, out var modtype) == false) return null;
            var list = new List<string>() { "" };
            if (kit.visibleMods != null)
            {
                foreach (var vismod in kit.visibleMods)
                {
                    if (vismod == null) continue;
                    if (vismod.type != modtype) continue;
                    list.Add($"{vismod.modShopLabel} | {vismod.modelName}");
                }
            }
            if (list.Count <= 1) return null;
            return list.ToArray();
        }
        public void SetModKitOption(PrefabSlot slot, string option)
        {
            var kit = Prefab?.Kit;
            if (kit == null) return;
            if (Enum.TryParse<eVehicleModType>("VMT_" + slot.Name, out var modtype) == false) return;
            if (SelectedMods == null) SelectedMods = new CVehicleModVisible[50];
            var match = (CVehicleModVisible)null;
            if (kit.visibleMods != null)
            {
                foreach (var vismod in kit.visibleMods)
                {
                    if (vismod == null) continue;
                    if (vismod.type != modtype) continue;
                    var lbl = $"{vismod.modShopLabel} | {vismod.modelName}";
                    if (lbl == option)
                    {
                        match = vismod;
                        break;
                    }
                }
            }
            SelectedMods[(int)modtype] = match;

            BuildCustomisedPiece();
        }

        public string[] GetLiveryOptions(PrefabSlot slot)
        {
            var kit = Prefab?.Kit;
            if (slot.Name == "livery")
            {
                var optionstrs = new[] { "" };
                BufferUtil.ArrayAppend(ref optionstrs, kit?.liveryNames);
                return optionstrs;
            }
            else if (slot.Name == "livery2")
            {
                var optionstrs = new[] { "" };
                BufferUtil.ArrayAppend(ref optionstrs, kit?.livery2Names);
                return optionstrs;
            }
            return null;
        }
        public void SetLiveryOption(PrefabSlot slot, string option)
        {
            if (slot.Name == "livery")
            {
                SelectedLivery = option;
            }
            else if (slot.Name == "livery2")
            {
                SelectedLivery = option;
            }
            BuildCustomisedPiece();
        }

    }




    public class CVehicleModelInfo__InitDataList : MetaNodeAuto
    {
        public string residentTxd;
        public string[] residentAnims;
        public CVehicleModelInfo__InitData[] InitDatas;
        public CTxdRelationship[] txdRelationships;
    }
    public class CVehicleModelInfo__InitData : MetaNodeAuto
    {
        public string modelName;                   //<modelName>impaler3</modelName>
        public string txdName;                     //<txdName>impaler3</txdName>
        public string handlingId;                  //<handlingId>IMPALER3</handlingId>
        public string gameName;                    //<gameName>IMPALER3</gameName>
        public string vehicleMakeName;             //<vehicleMakeName>DECLASSE</vehicleMakeName>
        public string expressionDictName;          //<expressionDictName>null</expressionDictName>
        public string expressionName;              //<expressionName>null</expressionName>
        public string animConvRoofDictName;        //<animConvRoofDictName>null</animConvRoofDictName>
        public string animConvRoofName;            //<animConvRoofName>null</animConvRoofName>
        public string animConvRoofWindowsAffected; //<animConvRoofWindowsAffected />
        public string ptfxAssetName;               //<ptfxAssetName>weap_xs_vehicle_weapons</ptfxAssetName>
        public string audioNameHash;               //<audioNameHash />
        public string layout;                      //<layout>LAYOUT_STD_ARENA_1HONLY</layout>
        public string coverBoundOffsets;           //<coverBoundOffsets>IMPALER_COVER_OFFSET_INFO</coverBoundOffsets>
        public string explosionInfo;               //<explosionInfo>EXPLOSION_INFO_DEFAULT</explosionInfo>
        public string scenarioLayout;              //<scenarioLayout />
        public string cameraName;                  //<cameraName>FOLLOW_CHEETAH_CAMERA</cameraName>
        public string aimCameraName;               //<aimCameraName>DEFAULT_THIRD_PERSON_VEHICLE_AIM_CAMERA</aimCameraName>
        public string bonnetCameraName;            //<bonnetCameraName>VEHICLE_BONNET_CAMERA_STANDARD_LONG_DEVIANT</bonnetCameraName>
        public string povCameraName;               //<povCameraName>REDUCED_NEAR_CLIP_POV_CAMERA</povCameraName>
        public Vector3 FirstPersonDriveByIKOffset;                     //<FirstPersonDriveByIKOffset x="0.020000" y="-0.065000" z="-0.050000" />
        public Vector3 FirstPersonDriveByUnarmedIKOffset;              //<FirstPersonDriveByUnarmedIKOffset x="0.000000" y="-0.100000" z="0.000000" />
        public Vector3 FirstPersonProjectileDriveByIKOffset;           //<FirstPersonProjectileDriveByIKOffset x="0.000000" y="-0.130000" z="-0.050000" />
        public Vector3 FirstPersonProjectileDriveByPassengerIKOffset;  //<FirstPersonProjectileDriveByPassengerIKOffset x="0.000000" y="-0.100000" z="0.000000" />
        public Vector3 FirstPersonDriveByRightPassengerIKOffset;       //<FirstPersonDriveByRightPassengerIKOffset x="-0.020000" y="-0.065000" z="-0.050000" />
        public Vector3 FirstPersonDriveByRightPassengerUnarmedIKOffset;//<FirstPersonDriveByRightPassengerUnarmedIKOffset x="0.000000" y="-0.100000" z="0.000000" />
        public Vector3 FirstPersonMobilePhoneOffset;                   //<FirstPersonMobilePhoneOffset x="0.146000" y="0.220000" z="0.510000" />
        public Vector3 FirstPersonPassengerMobilePhoneOffset;          //<FirstPersonPassengerMobilePhoneOffset x="0.234000" y="0.169000" z="0.395000" />
        public Vector3 PovCameraOffset;                                //<PovCameraOffset x="0.000000" y="-0.195000" z="0.640000" />
        public Vector3 PovCameraVerticalAdjustmentForRollCage;         //<PovCameraVerticalAdjustmentForRollCage value="0.000000" />
        public Vector3 PovPassengerCameraOffset;                       //<PovPassengerCameraOffset x="0.000000" y="0.000000" z="0.000000" />
        public Vector3 PovRearPassengerCameraOffset;                   //<PovRearPassengerCameraOffset x="0.000000" y="0.000000" z="0.000000" />
        public string vfxInfoName;                         //<vfxInfoName>VFXVEHICLEINFO_CAR_GENERIC</vfxInfoName>
        public bool shouldUseCinematicViewMode;            //<shouldUseCinematicViewMode value="true" />
        public bool shouldCameraTransitionOnClimbUpDown;   //<shouldCameraTransitionOnClimbUpDown value="false" />
        public bool shouldCameraIgnoreExiting;             //<shouldCameraIgnoreExiting value="false" />
        public bool AllowPretendOccupants;                 //<AllowPretendOccupants value="true" />
        public bool AllowJoyriding;                        //<AllowJoyriding value="true" />
        public bool AllowSundayDriving;                    //<AllowSundayDriving value="true" />
        public bool AllowBodyColorMapping;                 //<AllowBodyColorMapping value="true" />
        public float wheelScale;                           //<wheelScale value="0.202300" />
        public float wheelScaleRear;                       //<wheelScaleRear value="0.0.201800" />
        public float dirtLevelMin;                         //<dirtLevelMin value="0.000000" />
        public float dirtLevelMax;                         //<dirtLevelMax value="0.450000" />
        public float envEffScaleMin;                       //<envEffScaleMin value="0.000000" />
        public float envEffScaleMax;                       //<envEffScaleMax value="1.000000" />
        public float envEffScaleMin2;                      //<envEffScaleMin2 value="0.000000" />
        public float envEffScaleMax2;                      //<envEffScaleMax2 value="1.000000" />
        public float damageMapScale;                       //<damageMapScale value="0.000000" />
        public float damageOffsetScale;                    //<damageOffsetScale value="0.100000" />
        public Colour diffuseTint;                         //<diffuseTint value="0x00FFFFFF" />
        public float steerWheelMult;                       //<steerWheelMult value="0.700000" />
        public float HDTextureDist;                        //<HDTextureDist value="5.000000" />
        public float[] lodDistances;                       //<lodDistances content="float_array">//  10.000000//  25.000000//  60.000000//  120.000000//  500.000000//  500.000000//</lodDistances>
        public float minSeatHeight;                        //<minSeatHeight value="0.844" />
        public float identicalModelSpawnDistance;          //<identicalModelSpawnDistance value="20" />
        public int maxNumOfSameColor;                      //<maxNumOfSameColor value="1" />
        public float defaultBodyHealth;                    //<defaultBodyHealth value="1000.000000" />
        public float pretendOccupantsScale;                //<pretendOccupantsScale value="1.000000" />
        public float visibleSpawnDistScale;                //<visibleSpawnDistScale value="1.000000" />
        public float trackerPathWidth;                     //<trackerPathWidth value="2.000000" />
        public float weaponForceMult;                      //<weaponForceMult value="1.000000" />
        public float frequency;                            //<frequency value="30" />
        public string swankness;                           //<swankness>SWANKNESS_4</swankness>
        public int maxNum;                                 //<maxNum value="10" />
        public string flags;                               //<flags>FLAG_RECESSED_HEADLIGHT_CORONAS FLAG_EXTRAS_STRONG FLAG_AVERAGE_CAR FLAG_HAS_INTERIOR_EXTRAS FLAG_CAN_HAVE_NEONS FLAG_HAS_JUMP_MOD FLAG_HAS_NITROUS_MOD FLAG_HAS_RAMMING_SCOOP_MOD FLAG_USE_AIRCRAFT_STYLE_WEAPON_TARGETING FLAG_HAS_SIDE_SHUNT FLAG_HAS_WEAPON_SPIKE_MODS FLAG_HAS_SUPERCHARGER FLAG_INCREASE_CAMBER_WITH_SUSPENSION_MOD FLAG_DISABLE_DEFORMATION</flags>
        public string type;                                //<type>VEHICLE_TYPE_CAR</type>
        public string plateType;                           //<plateType>VPT_FRONT_AND_BACK_PLATES</plateType>
        public string dashboardType;                       //<dashboardType>VDT_DUKES</dashboardType>
        public string vehicleClass;                        //<vehicleClass>VC_MUSCLE</vehicleClass>
        public string wheelType;                           //<wheelType>VWT_MUSCLE</wheelType>
        public string[] trailers;                          //<trailers />
        public string[] additionalTrailers;                //<additionalTrailers />
        public VehicleDriver[] drivers;                    //<drivers />
        public string[] extraIncludes;                     //<extraIncludes />
        public string[] doorsWithCollisionWhenClosed;      //<doorsWithCollisionWhenClosed />
        public string[] driveableDoors;                    //<driveableDoors />
        public bool bumpersNeedToCollideWithMap;           //<bumpersNeedToCollideWithMap value="false" />
        public bool needsRopeTexture;                      //<needsRopeTexture value="false" />
        public string[] requiredExtras;                    //<requiredExtras>EXTRA_1 EXTRA_2 EXTRA_3</requiredExtras>
        public string[] rewards;                           //<rewards />
        public string[] cinematicPartCamera;               //<cinematicPartCamera>//  <Item>WHEEL_FRONT_RIGHT_CAMERA</Item>//  <Item>WHEEL_FRONT_LEFT_CAMERA</Item>//  <Item>WHEEL_REAR_RIGHT_CAMERA</Item>//  <Item>WHEEL_REAR_LEFT_CAMERA</Item>//</cinematicPartCamera>
        public string NmBraceOverrideSet;                  //<NmBraceOverrideSet />
        public Vector3 buoyancySphereOffset;               //<buoyancySphereOffset x="0.000000" y="0.000000" z="0.000000" />
        public float buoyancySphereSizeScale;              //<buoyancySphereSizeScale value="1.000000" />
        public VehicleOverrideRagdollThreshold pOverrideRagdollThreshold;  //<pOverrideRagdollThreshold type="NULL" />
        public string[] firstPersonDrivebyData;            //<firstPersonDrivebyData>//  <Item>STD_IMPALER2_FRONT_LEFT</Item>//  <Item>STD_IMPALER2_FRONT_RIGHT</Item>//</firstPersonDrivebyData>
    }
    public class VehicleDriver : MetaNodeAuto
    {
        public string driverName;
        public string npcName;

        public override string ToString()
        {
            return driverName + ", " + npcName;
        }
    }
    public class VehicleOverrideRagdollThreshold : MetaNodeAuto
    {
        public int MinComponent;
        public int MaxComponent;
        public float ThresholdMult;

        public override string ToString()
        {
            return MinComponent.ToString() + ", " + MaxComponent.ToString() + ", " + ThresholdMult.ToString();
        }
    }





    public class CVehicleModelInfoVarGlobal : MetaNodeAuto
    {
        public CVehicleModelInfoPlates VehiclePlates;
        public CVehicleModelColor[] Colors;
        public CVehicleMetallicSetting[] MetallicSettings;
        public CVehicleWindowColor[] WindowColors;
        public vehicleLightSettings[] Lights;
        public sirenSettings[] Sirens;
        public CVehicleKit[] Kits;
        public CVehicleWheel[][] Wheels;
        public CVehicleVariationGlobalData GlobalVariationData;
        public CVehicleXenonLightColor[] XenonLightColors;
    }
    public class CVehicleModelInfoPlates : MetaNodeAuto
    {
        public CVehicleModelInfoPlateTextureSet[] Textures;
        public int DefaultTexureIndex;
        public byte NumericOffset;
        public byte AlphabeticOffset;
        public byte SpaceOffset;
        public byte RandomCharOffset;
        public byte NumRandomChar;

        public override string ToString()
        {
            return (Textures?.Length ?? 0).ToString() + " Textures";
        }
    }
    public class CVehicleModelInfoPlateTextureSet : MetaNodeAuto
    {
        public JenkHash TextureSetName;
        public JenkHash DiffuseMapName;
        public JenkHash NormalMapName;
        public Vector4 FontExtents;
        public Vector2 MaxLettersOnPlate;
        public uint FontColor;
        public uint FontOutlineColor;
        public bool IsFontOutlineEnabled;
        public Vector2 FontOutlineMinMaxDepth;

        public override string ToString()
        {
            return TextureSetName.ToString() + ", " + DiffuseMapName.ToString() + ", " + NormalMapName.ToString();
        }
    }
    public class CVehicleModelColor : MetaNodeAuto
    {
        public uint color;
        public EVehicleModelColorMetallicID metallicID;
        public EVehicleModelAudioColor audioColor;
        public EVehicleModelAudioPrefix audioPrefix;
        public JenkHash audioColorHash;
        public JenkHash audioPrefixHash;
        public string colorName;

        public override string ToString()
        {
            return colorName;
        }
    }
    public class CVehicleMetallicSetting : MetaNodeAuto
    {
        public float specInt;
        public float specFalloff;
        public float specFresnel;

        public override string ToString()
        {
            return specInt.ToString() + ", " + specFalloff.ToString() + ", " + specFresnel.ToString();
        }
    }
    public class CVehicleWindowColor : MetaNodeAuto
    {
        public uint color;
        public JenkHash name;

        public override string ToString()
        {
            return name.ToString();
        }
    }
    public class vehicleLightSettings : MetaNodeAuto
    {
        public byte id;
        public vehicleLight indicator;
        public vehicleCorona rearIndicatorCorona;
        public vehicleCorona frontIndicatorCorona;
        public vehicleLight tailLight;
        public vehicleCorona tailLightCorona;
        public vehicleCorona tailLightMiddleCorona;
        public vehicleLight headLight;
        public vehicleCorona headLightCorona;
        public vehicleLight reversingLight;
        public vehicleCorona reversingLightCorona;
        public string name;

        public override string ToString()
        {
            return id.ToString() + ": " + name;
        }
    }
    public class vehicleLight : MetaNodeAuto
    {
        public float intensity;
        public float falloffMax;
        public float falloffExponent;
        public float innerConeAngle;
        public float outerConeAngle;
        public bool emmissiveBoost;
        public uint color;
        public JenkHash textureName;
        public bool mirrorTexture;
    }
    public class vehicleCorona : MetaNodeAuto
    {
        public float size;
        public float size_far;
        public float intensity;
        public float intensity_far;
        public uint color;
        public byte numCoronas;
        public byte distBetweenCoronas;
        public byte distBetweenCoronas_far;
        public float xRotation;
        public float yRotation;
        public float zRotation;
        public float zBias;
        public bool pullCoronaIn;
    }
    public class sirenSettings : MetaNodeAuto
    {
        public byte id;
        public string name;
        public float timeMultiplier;
        public float lightFalloffMax;
        public float lightFalloffExponent;
        public float lightInnerConeAngle;
        public float lightOuterConeAngle;
        public float lightOffset;
        public JenkHash textureName;
        public uint sequencerBpm;
        public sirenSettings__sequencerData leftHeadLight;
        public sirenSettings__sequencerData rightHeadLight;
        public sirenSettings__sequencerData leftTailLight;
        public sirenSettings__sequencerData rightTailLight;
        public byte leftHeadLightMultiples;
        public byte rightHeadLightMultiples;
        public byte leftTailLightMultiples;
        public byte rightTailLightMultiples;
        public bool useRealLights;
        public sirenLight[] sirens;

        public override string ToString()
        {
            return id.ToString() + ": " + name;
        }
    }
    public class sirenSettings__sequencerData : MetaNodeAuto
    {
        public uint sequencer;
    }
    public class sirenLight : MetaNodeAuto
    {
        public sirenRotation rotation;
        public sirenRotation flashiness;
        public sirenCorona corona;
        public uint color;
        public float intensity;
        public byte lightGroup;
        public bool rotate;
        public bool scale;
        public byte scaleFactor;
        public bool flash;
        public bool light;
        public bool spotLight;
        public bool castShadows;
    }
    public class sirenRotation : MetaNodeAuto
    {
        public float delta;
        public float start;
        public float speed;
        public uint sequencer;
        public byte multiples;
        public bool direction;
        public bool syncToBpm;
    }
    public class sirenCorona : MetaNodeAuto
    {
        public float intensity;
        public float size;
        public float pull;
        public bool faceCamera;
    }
    public class CVehicleKit : MetaNodeAuto
    {
        public string kitName;
        public ushort id;
        public eModKitType kitType;
        public CVehicleModVisible[] visibleMods;
        public CVehicleModLink[] linkMods;
        public CVehicleModStat[] statMods;
        public CVehicleKit__sSlotNameOverride[] slotNames;
        public string[] liveryNames;
        public string[] livery2Names;

        public override string ToString()
        {
            return id.ToString() + ": " + kitName.ToString();
        }
    }
    public class CVehicleModVisible : MetaNodeAuto
    {
        public string modelName;
        public string modShopLabel;
        public string[] linkedModels;
        public CVehicleModVisible__eVehicleModBone[] turnOffBones;
        public eVehicleModType type;
        public CVehicleModVisible__eVehicleModBone bone;
        public CVehicleModVisible__eVehicleModBone collisionBone;
        public eVehicleModCameraPos cameraPos;
        public float audioApply;
        public byte weight;
        public bool turnOffExtra;
        public bool disableBonnetCamera;
        public bool allowBonnetSlide;
        public sbyte weaponSlot;
        public sbyte weaponSlotSecondary;
        public bool disableProjectileDriveby;
        public bool disableDriveby;
        public int disableDrivebySeat;
        public int disableDrivebySeatSecondary;

        public override string ToString()
        {
            return modelName.ToString() + ": " + modShopLabel + ": " + type.ToString() + ": " + bone.ToString();
        }
    }
    public class CVehicleModLink : MetaNodeAuto
    {
        public JenkHash modelName;
        public CVehicleModVisible__eVehicleModBone bone;
        public bool turnOffExtra;

        public override string ToString()
        {
            return modelName.ToString() + ": " + bone.ToString();
        }
    }
    public class CVehicleModStat : MetaNodeAuto
    {
        public JenkHash identifier;
        public uint modifier;
        public float audioApply;
        public byte weight;
        public eVehicleModType type;

        public override string ToString()
        {
            return identifier.ToString() + ": " + type.ToString();
        }
    }
    public class CVehicleKit__sSlotNameOverride : MetaNodeAuto
    {
        public eVehicleModType slot;
        public string name;

        public override string ToString()
        {
            return name + ": " + slot.ToString();
        }
    }
    public class CVehicleWheel : MetaNodeAuto
    {
        public JenkHash wheelName;
        public JenkHash wheelVariation;
        public string modShopLabel;
        public float rimRadius;
        public bool rear;

        public override string ToString()
        {
            return wheelName.ToString() + ": " + wheelVariation.ToString() + ": " + modShopLabel;
        }
    }
    public class CVehicleVariationGlobalData : MetaNodeAuto
    {
        public uint xenonLightColor;
        public uint xenonCoronaColor;
        public float xenonLightIntensityModifier;
        public float xenonCoronaIntensityModifier;
    }
    public class CVehicleXenonLightColor : MetaNodeAuto
    {
        public uint lightColor;
        public uint coronaColor;
        public float lightIntensityModifier;
        public float coronaIntensityModifier;
    }

    public enum EVehicleModelColorMetallicID : int
    {
        none = -1,
        EVehicleModelColorMetallic_normal = 0,
        EVehicleModelColorMetallic_1 = 1,
        EVehicleModelColorMetallic_2 = 2,
        EVehicleModelColorMetallic_3 = 3,
        EVehicleModelColorMetallic_4 = 4,
        EVehicleModelColorMetallic_5 = 5,
        EVehicleModelColorMetallic_6 = 6,
        EVehicleModelColorMetallic_7 = 7,
        EVehicleModelColorMetallic_8 = 8,
        EVehicleModelColorMetallic_9 = 9
    }
    public enum EVehicleModelAudioColor : int
    {
        POLICE_SCANNER_COLOUR_black = 0,
        POLICE_SCANNER_COLOUR_blue = 1,
        POLICE_SCANNER_COLOUR_brown = 2,
        POLICE_SCANNER_COLOUR_beige = 3,
        POLICE_SCANNER_COLOUR_graphite = 4,
        POLICE_SCANNER_COLOUR_green = 5,
        POLICE_SCANNER_COLOUR_grey = 6,
        POLICE_SCANNER_COLOUR_orange = 7,
        POLICE_SCANNER_COLOUR_pink = 8,
        POLICE_SCANNER_COLOUR_red = 9,
        POLICE_SCANNER_COLOUR_silver = 10,
        POLICE_SCANNER_COLOUR_white = 11,
        POLICE_SCANNER_COLOUR_yellow = 12
    }
    public enum EVehicleModelAudioPrefix : int
    {
        none = 0,
        POLICE_SCANNER_PREFIX_bright = 1,
        POLICE_SCANNER_PREFIX_light = 2,
        POLICE_SCANNER_PREFIX_dark = 3
    }
    public enum eModKitType : int
    {
        MKT_STANDARD = 0,
        MKT_SPORT = 1,
        MKT_SUV = 2,
        MKT_SPECIAL = 3
    }
    public enum CVehicleModVisible__eVehicleModBone : int
    {
        none = -1,
        chassis = 0,
        bodyshell = 48,
        bumper_f = 49,
        bumper_r = 50,
        wing_rf = 51,
        wing_lf = 52,
        bonnet = 53,
        boot = 54,
        exhaust = 56,
        exhaust_2 = 57,
        exhaust_3 = 58,
        exhaust_4 = 59,
        exhaust_5 = 60,
        exhaust_6 = 61,
        exhaust_7 = 62,
        exhaust_8 = 63,
        exhaust_9 = 64,
        exhaust_10 = 65,
        exhaust_11 = 66,
        exhaust_12 = 67,
        exhaust_13 = 68,
        exhaust_14 = 69,
        exhaust_15 = 70,
        exhaust_16 = 71,
        exhaust_17 = 72,
        exhaust_18 = 73,
        exhaust_19 = 74,
        exhaust_20 = 75,
        exhaust_21 = 76,
        exhaust_22 = 77,
        exhaust_23 = 78,
        exhaust_24 = 79,
        exhaust_25 = 80,
        exhaust_26 = 81,
        exhaust_27 = 82,
        exhaust_28 = 83,
        exhaust_29 = 84,
        exhaust_30 = 85,
        exhaust_31 = 86,
        exhaust_32 = 87,
        extra_1 = 420,
        extra_2 = 421,
        extra_3 = 422,
        extra_4 = 423,
        extra_5 = 424,
        extra_6 = 425,
        extra_7 = 426,
        extra_8 = 427,
        extra_9 = 428,
        extra_10 = 429,
        extra_11 = 430,
        extra_12 = 431,
        extra_13 = 432,
        extra_14 = 433,
        break_extra_1 = 436,
        break_extra_2 = 437,
        break_extra_3 = 438,
        break_extra_4 = 439,
        break_extra_5 = 440,
        break_extra_6 = 441,
        break_extra_7 = 442,
        break_extra_8 = 443,
        break_extra_9 = 444,
        break_extra_10 = 445,
        mod_col_1 = 446,
        mod_col_2 = 447,
        mod_col_3 = 448,
        mod_col_4 = 449,
        mod_col_5 = 450,
        mod_col_6 = 451,
        mod_col_7 = 452,
        mod_col_8 = 453,
        mod_col_9 = 454,
        mod_col_10 = 455,
        mod_col_11 = 456,
        mod_col_12 = 457,
        mod_col_13 = 458,
        mod_col_14 = 459,
        mod_col_15 = 460,
        mod_col_16 = 461,
        misc_a = 385,
        misc_b = 386,
        misc_c = 387,
        misc_d = 388,
        misc_e = 389,
        misc_f = 390,
        misc_g = 391,
        misc_h = 392,
        misc_i = 393,
        misc_j = 394,
        misc_k = 395,
        misc_l = 396,
        misc_m = 397,
        misc_n = 398,
        misc_o = 399,
        misc_p = 400,
        misc_q = 401,
        misc_r = 402,
        misc_s = 403,
        misc_t = 404,
        misc_u = 405,
        misc_v = 406,
        misc_w = 407,
        misc_x = 408,
        misc_y = 409,
        misc_z = 410,
        misc_1 = 411,
        misc_2 = 412,
        misc_10 = 641,
        misc_11 = 642,
        misc_12 = 643,
        handlebars = 95,
        steeringwheel = 96,
        swingarm = 29,
        forks_u = 21,
        forks_l = 22,
        headlight_l = 107,
        headlight_r = 108,
        indicator_lr = 113,
        indicator_lf = 111,
        indicator_rr = 114,
        indicator_rf = 112,
        taillight_l = 109,
        taillight_r = 110,
        window_lf = 42,
        window_rf = 43,
        window_rr = 45,
        window_lr = 44,
        window_lm = 46,
        window_rm = 47,
        hub_lf = 30,
        hub_rf = 31,
        windscreen_r = 41,
        neon_l = 120,
        neon_r = 121,
        neon_f = 122,
        neon_b = 123,
        door_dside_f = 3,
        door_dside_r = 4,
        door_pside_f = 5,
        door_pside_r = 6,
        bobble_head = 377,
        bobble_base = 378,
        bobble_hand = 379,
        engineblock = 380,
        spoiler = 381,
        mod_a = 493,
        mod_b = 494,
        mod_c = 495,
        mod_d = 496,
        mod_e = 497,
        mod_f = 498,
        mod_g = 499,
        mod_h = 500,
        mod_i = 501,
        mod_j = 502,
        mod_k = 503,
        mod_l = 504,
        mod_m = 505,
        mod_n = 506,
        mod_o = 507,
        mod_p = 508,
        mod_q = 509,
        mod_r = 510,
        mod_s = 511,
        mod_t = 512,
        mod_u = 513,
        mod_v = 514,
        mod_w = 515,
        mod_x = 516,
        mod_y = 517,
        mod_z = 518,
        mod_aa = 519,
        mod_ab = 520,
        mod_ac = 521,
        mod_ad = 522,
        mod_ae = 523,
        mod_af = 524,
        mod_ag = 525,
        mod_ah = 526,
        mod_ai = 527,
        mod_aj = 528,
        mod_ak = 529,
        turret_a1 = 530,
        turret_a2 = 531,
        turret_a3 = 532,
        turret_a4 = 533,
        turret_b1 = 543,
        turret_b2 = 544,
        turret_b3 = 545,
        turret_b4 = 546,
        rblade_1mod = 579,
        rblade_1fast = 580,
        rblade_2mod = 581,
        rblade_2fast = 582,
        rblade_3mod = 583,
        rblade_3fast = 584,
        fblade_1mod = 585,
        fblade_1fast = 586,
        fblade_2mod = 587,
        fblade_2fast = 588,
        fblade_3mod = 589,
        fblade_3fast = 590,
        sblade_1mod = 591,
        sblade_1_lfast = 592,
        sblade_1_rfast = 593,
        sblade_2mod = 594,
        sblade_2_1fast = 595,
        sblade_2_1fast___AGAIN = 596,//the hash is actually the same as sblade_2_1fast
        sblade_3mod = 597,
        sblade_3_lfast = 598,
        sblade_3_rfast = 599,
        spike_1mod = 600,
        spike_1ped_col = 601,
        spike1car_col = 602,
        spike_2mod = 603,
        spike_2ped_col = 604,
        spike_2car_col = 605,
        spike_3mod = 606,
        spike_3ped_col = 607,
        spike_3car_col = 608,
        scoop_1mod = 609,
        scoop_2mod = 610,
        scoop_3mod = 611,
        ramp_1mod = 612,
        ramp_2mod = 613,
        ramp_3mod = 614,
        spike_1modf = 615,
        spike_2modf = 616,
        spike_3modf = 617,
        ram_1modf = 618,
        ram_2modf = 619,
        ram_3modf = 620,
        ram_4modf = 621,
        miscwobble_1 = 622,
        miscwobble_2 = 623,
        miscwobble_3 = 624,
        miscwobble_4 = 625,
        miscwobble_5 = 626,
        miscwobble_6 = 627,
        miscwobble_7 = 628,
        miscwobble_8 = 629,
        supercharger_1 = 630,
        supercharger_2 = 631,
        supercharger_3 = 632,
        reversinglight_l = 118,
        reversinglight_r = 119,
    }
    public enum eVehicleModType : int
    {
        VMT_SPOILER = 0,
        VMT_BUMPER_F = 1,
        VMT_BUMPER_R = 2,
        VMT_SKIRT = 3,
        VMT_EXHAUST = 4,
        VMT_CHASSIS = 5,
        VMT_GRILL = 6,
        VMT_BONNET = 7,
        VMT_WING_L = 8,
        VMT_WING_R = 9,
        VMT_ROOF = 10,
        VMT_PLTHOLDER = 11,
        VMT_PLTVANITY = 12,
        VMT_INTERIOR1 = 13,
        VMT_INTERIOR2 = 14,
        VMT_INTERIOR3 = 15,
        VMT_INTERIOR4 = 16,
        VMT_INTERIOR5 = 17,
        VMT_SEATS = 18,
        VMT_STEERING = 19,
        VMT_KNOB = 20,
        VMT_PLAQUE = 21,
        VMT_ICE = 22,
        VMT_TRUNK = 23,
        VMT_HYDRO = 24,
        VMT_ENGINEBAY1 = 25,
        VMT_ENGINEBAY2 = 26,
        VMT_ENGINEBAY3 = 27,
        VMT_CHASSIS2 = 28,
        VMT_CHASSIS3 = 29,
        VMT_CHASSIS4 = 30,
        VMT_CHASSIS5 = 31,
        VMT_DOOR_L = 32,
        VMT_DOOR_R = 33,
        VMT_LIVERY_MOD = 34,
        VMT_LIGHTBAR = 35,
        VMT_ENGINE = 36,
        VMT_BRAKES = 37,
        VMT_GEARBOX = 38,
        VMT_HORN = 39,
        VMT_SUSPENSION = 40,
        VMT_ARMOUR = 41,
        VMT_NITROUS = 42,
        VMT_TURBO = 43,
        VMT_SUBWOOFER = 44,
        VMT_TYRE_SMOKE = 45,
        VMT_HYDRAULICS = 46,
        VMT_XENON_LIGHTS = 47,
        VMT_WHEELS = 48,
        VMT_WHEELS_REAR_OR_HYDRAULICS = 49
    }
    public enum eVehicleModCameraPos : int
    {
        VMCP_DEFAULT = 0,
        VMCP_FRONT = 1,
        VMCP_FRONT_LEFT = 2,
        VMCP_FRONT_RIGHT = 3,
        VMCP_REAR = 4,
        VMCP_REAR_LEFT = 5,
        VMCP_REAR_RIGHT = 6,
        VMCP_LEFT = 7,
        VMCP_RIGHT = 8,
        VMCP_TOP = 9,
        VMCP_BOTTOM = 10
    }





    public class CVehicleModelInfoVariation : MetaNodeAuto
    {
        public CVehicleVariationData[] variationData;
    }
    public class CVehicleVariationData : MetaNodeAuto
    {
        public string modelName;
        public CVehicleModelColorIndices[] colors;
        public JenkHash[] kits;
        public JenkHash[] windowsWithExposedEdges;
        public PlateProbabilities plateProbabilities;
        public byte lightSettings;
        public byte sirenSettings;

        public override string ToString()
        {
            return modelName;
        }
    }
    public class CVehicleModelColorIndices : MetaNodeAuto
    {
        public byte[] indices;
        public bool[] liveries;
    }
    public class PlateProbabilities : MetaNodeAuto
    {
        public LicensePlateProbabilityNamed[] Probabilities;
    }
    public class LicensePlateProbabilityNamed : MetaNodeAuto
    {
        public JenkHash Name;
        public uint Value;

        public override string ToString()
        {
            return Name.ToString() + ": " + Value.ToString();
        }
    }





    public class CVehicleModColors : MetaNodeAuto
    {
        public CVehicleModColor[] metallic;
        public CVehicleModColor[] classic;
        public CVehicleModColor[] matte;
        public CVehicleModColor[] metals;
        public CVehicleModColor[] chrome;
        public CVehicleModPearlescentColors pearlescent;
    }
    public class CVehicleModColor : MetaNodeAuto
    {
        public string name;
        public byte col;
        public byte spec;

        public override string ToString()
        {
            return name;
        }
    }
    public class CVehicleModPearlescentColors : MetaNodeAuto
    {
        public CVehicleModColor[] baseCols;
        public CVehicleModColor[] specCols;
    }





}
