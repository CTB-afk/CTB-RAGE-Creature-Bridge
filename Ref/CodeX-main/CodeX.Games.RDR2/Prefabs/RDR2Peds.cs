using CodeX.Core.Engine;
using CodeX.Core.Physics;
using CodeX.Core.Physics.Characters;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.RDR2.Prefabs
{
    public class RDR2Peds
    {
        public Rpf8FileManager FileManager;

        public Dictionary<string, CPedModelInfo__InitData> InitDatas = new();

        public string[] PedNames;
        public Dictionary<string, RDR2PedPrefab> Prefabs = new();
        public SimpleCache<JenkHash, YddFile> YddCache = new();
        public SimpleCache<JenkHash, YtdFile> YtdCache = new();
        public SimpleCache<JenkHash, YldFile> YldCache = new();
        public object CacheSyncRoot = new();
        public YtdFile GraphicsYtd;


        public void Init(Rpf8FileManager fman)
        {
            Core.Engine.Console.Write("RDR2Peds", "Initialising Peds...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            FileManager = fman;
            var dfm = fman?.DataFileMgr;
            var edf = dfm?.EnabledDataFiles;
            var erf = dfm?.EnabledRpfFiles;
            if (edf == null) return;
            if (erf == null) return;

            //load metapeds.ymt
            Core.Engine.Console.Write("RDR2Peds", "Loading Peds...");
            edf.TryGetValue("PED_METADATA_FILE", out var pedsfiles);
            var initlists = new CPedModelInfo__InitDataList[pedsfiles?.Count ?? 0];
            if (initlists != null)
            {
                Parallel.For(0, initlists.Length, i =>
                {
                    var entry = pedsfiles[i];
                    if (entry == null) return;
                    initlists[i] = FileManager.LoadMetaNode<CPedModelInfo__InitDataList>(entry);
                });
                foreach (var idl in initlists)
                {
                    if (idl == null) continue;
                    if (idl.InitDatas != null)
                    {
                        foreach (var initData in idl.InitDatas)
                        {
                            if (initData == null) continue;
                            if (string.IsNullOrEmpty(initData.Name)) continue;
                            InitDatas[initData.Name.ToLowerInvariant()] = initData;
                        }
                    }
                }
            }





            Core.Engine.Console.Write("RDR2Peds", "Building Prefabs...");
            PedNames = InitDatas.Keys.ToArray();
            foreach (var name in PedNames)
            {
                Prefabs[name] = new RDR2PedPrefab(this, name);
            }

            stopwatch.Stop();
            var totaltime = stopwatch.Elapsed.TotalMilliseconds;
            Core.Engine.Console.Write("RDR2Peds", $"Peds intialised. Total time: {totaltime} ms");
        }


        public RDR2PedPrefab GetPrefab(string name)
        {
            Prefabs.TryGetValue(name, out var prefab);
            return prefab;
        }


        public MetaPed LoadMetaPed(JenkHash hash)
        {
            var dfm = FileManager?.DataFileMgr;
            if (dfm?.StreamEntries == null) return null;

            var entry = dfm.TryGetStreamEntry(hash, Rpf8FileExt.ymt);
            if (entry == null) return null;

            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            var metaped = FileManager.LoadMetaNode<MetaPed>(entry);
            if (metaped == null) return null;

            return metaped;
        }
        public YftFile LoadYft(Rpf8FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            var yft = FileManager.LoadPiecePack(entry) as YftFile;
            if (yft == null) return null;
            return yft;
        }

        public YddFile LoadCachedYdd(JenkHash hash)
        {
            lock (CacheSyncRoot)
            {
                if (YddCache.TryGet(hash, out var exydd))
                {
                    return exydd;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf8FileExt.ydd);
            if (entry == null) return null;

            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            var ydd = FileManager.LoadPiecePack(entry) as YddFile;

            lock (CacheSyncRoot)
            {
                YddCache.Create(hash, ydd);
            }

            return ydd;
        }
        public YldFile LoadCachedYld(JenkHash hash)
        {
            lock (CacheSyncRoot)
            {
                if (YldCache.TryGet(hash, out var exyld))
                {
                    return exyld;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf8FileExt.yld);
            if (entry == null) return null;

            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            var yld = FileManager.LoadFilePack<YldFile>(entry);

            lock (CacheSyncRoot)
            {
                YldCache.Create(hash, yld);
            }

            return yld;
        }
        public YtdFile LoadCachedYtd(JenkHash hash)
        {
            lock (CacheSyncRoot)
            {
                if (YtdCache.TryGet(hash, out var exytd))
                {
                    return exytd;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf8FileExt.ytd);
            if (entry == null) return null;

            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            var ytd = FileManager.LoadTexturePack(entry) as YtdFile;

            lock (CacheSyncRoot)
            {
                YtdCache.Create(hash, ytd);
            }

            return ytd;
        }
        public YtdFile GetGraphicsYtd()
        {
            if (GraphicsYtd != null) return GraphicsYtd;

            var entry = FileManager.DataFileMgr.MapLookup("platform:/textures/graphics") as Rpf8FileEntry;
            if (entry == null) return null;

            Core.Engine.Console.Write("RDR2Peds", entry.Name);
            GraphicsYtd = FileManager.LoadTexturePack(entry) as YtdFile;

            return GraphicsYtd;
        }

        public void BeginCacheFrame()
        {
            lock (CacheSyncRoot)
            {
                YddCache.BeginFrame();
                YtdCache.BeginFrame();
                YldCache.BeginFrame();
            }
        }

        public void ApplyBaseTextures(Rsc8DrawableBase drawable, RDR2Ped forPed)
        {
            //TODO?
        }

    }

    public class RDR2PedPrefab : Prefab
    {
        public JenkHash NameHash;
        public RDR2Peds Peds;
        public CPedModelInfo__InitData InitData;
        public MetaPed MetaPed;
        public Rpf8FileEntry YftEntry;
        public Rpf8FileEntry YcdEntry;
        public Rpf8FileEntry YedEntry;

        public RDR2PedPrefab(RDR2Peds peds, string name)
        {
            Name = name;
            NameHash = new(name);
            Type = "Ped";
            Peds = peds;
            Peds.InitDatas?.TryGetValue(name, out InitData);
            var dfman = Peds?.FileManager?.DataFileMgr;
            if (dfman == null) return;
            if (InitData == null) return;

            YftEntry = dfman.TryGetStreamEntry(new(InitData.FragName?.ToLowerInvariant()), Rpf8FileExt.yft);
            YcdEntry = dfman.TryGetStreamEntry(new(InitData.ClipDictionaryName?.ToLowerInvariant()), Rpf8FileExt.ycd);//this has casing issues when names are unknown!!!
            YedEntry = dfman.TryGetStreamEntry(new(InitData.ExpressionSetName?.ToLowerInvariant()), Rpf8FileExt.yed);//this has casing issues when names are unknown!!!

            if (YftEntry == null)
            { }
            if (YcdEntry != null)
            { }
            if (YedEntry != null)
            { }


            var outfitSlot = new PrefabSlot("Outfit", PrefabSlotType.String);
            var subOutfitSlot = new PrefabSlot("SubOutfit", PrefabSlotType.String) { DependentOnSlot = outfitSlot };

            Slots = new PrefabSlot[]
            {
                outfitSlot,
                subOutfitSlot,
            };

        }

        private void LoadMetaPed()
        {
            MetaPed = Peds.LoadMetaPed(NameHash);
            if (MetaPed == null) return;
        }

        public override Entity CreateInstance(string preset = null)
        {
            if (MetaPed == null)
            {
                LoadMetaPed();
            }
            if (MetaPed == null) return null;

            return new RDR2Ped(this);
        }
    }

    public class RDR2Ped : Character, PrefabInstance
    {
        public RDR2PedPrefab Prefab;
        public YftFile Yft;
        public PieceLod[] Lods;
        public MetaPedOutfit Outfit;
        public MetaPedSubOutfit SubOutfit;
        public List<Rsc8SkeletonBone> BonesList = new();
        public List<Rsc8ClothInstance> ClothList = new();

        public RDR2Ped(RDR2PedPrefab prefab, bool buildPiece = true) : base(false)
        {
            PhysicsType = PhysicsObjectType.Static;
            DisableMouseSelect = false;

            Prefab = prefab;
            Name = prefab.Name;

            var mp = Prefab?.MetaPed;
            if ((mp.outfits != null) && (mp.outfits.Length > 0))
            {
                Outfit = mp.outfits[0];
            }
            else
            { }

            if (buildPiece)
            {
                BuildPiece();
            }
        }

        public void BuildPiece()
        {
            var peds = Prefab?.Peds;
            if (peds == null) return;

            peds.BeginCacheFrame();
            Yft = peds.LoadYft(Prefab.YftEntry);

            BuildOutfitPiece();
        }
        public void BuildOutfitPiece()
        {
            InitSkeleton();

            InitLods();
            LoadOutfit();

            FinalizeSkeleton();

            var piece = new Piece();
            piece.Name = Prefab.Name;
            piece.Lods = Lods;
            piece.Skeleton = Skeleton;
            piece.ImmediateLoad = true;
            piece.UpdateAllModels();
            piece.UpdateBounds();

            SetPiece(piece);
            UpdateBounds();

        }

        public void InitLods()
        {
            Lods = new PieceLod[4];
            var loddists = new[] { 10f, 25f, 50f, 500f };
            if (Prefab?.InitData != null)
            {
            }
            for (int i = 0; i < 4; i++)
            {
                var lod = new PieceLod();
                lod.LodDist = loddists[i];
                Lods[i] = lod;
            }
        }

        public void InitSkeleton()
        {
            BonesList.Clear();
            ClothList.Clear();
            var skel = new Rsc8Skeleton();
            skel.BonesMap = new Dictionary<ushort, Rsc8SkeletonBone>();
            
            SetSkeleton(skel);

            AttachSkeleton(Yft?.Fragment?.Drawable.Item?.SkeletonData.Item);

        }
        public void FinalizeSkeleton()
        {
            var skel = Skeleton as Rsc8Skeleton;
            if (skel == null) return;

            skel.Bones = BonesList.ToArray();

            skel.UpdateBoneTransforms();

        }
        public void AttachSkeleton(Rsc8Skeleton skel)
        {
            if (skel == null) return;
            var bones = skel.BoneData.Items;
            if (bones == null) return;
            var pskel = Skeleton as Rsc8Skeleton;
            if (pskel == null) return;
            if (pskel.BonesMap == null) return;

            if (skel.ParentBoneTag != 0)
            {
                if (pskel.BonesMap.TryGetValue(skel.ParentBoneTag, out var pbone))
                {
                    //when changing the parenting, bind poses also have to be transformed to the new bone
                    skel.ResetBoneBindPoses();//make sure they are reset to default before modifying
                    foreach (var bone in bones)
                    {
                        if (bone == null) continue;
                        if (bone.ParentIndex == -1)
                        {
                            bone.Parent = pbone;
                        }
                        bone.BindTransformInv = pbone.BindTransformInv * bone.BindTransformInv;
                    }
                }
            }

            foreach (var bone in bones)
            {
                if (pskel.BonesMap.TryGetValue(bone.Tag, out var exbone)) continue;
                bone.Index = BonesList.Count;
                BonesList.Add(bone);
                pskel.BonesMap.Add(bone.Tag, bone);
            }
        }
        public void AttachDrawable(Rsc8DrawableBase dwbl, Rsc8CharacterCloth cloth)
        {
            if (dwbl == null) return;
            if (dwbl.Lods == null) return;


            AttachSkeleton(dwbl.SkeletonData.Item);

            var extraskels = dwbl.ExtraSkeletonRefs.Items;
            if (extraskels != null)
            {
                foreach (var extra in extraskels)
                {
                    AttachSkeleton(extra);
                }
            }

            var skel = Skeleton as Rsc8Skeleton;
            
            dwbl.SetSkeleton(skel);

            if (cloth != null)
            {
                var clothinst = new Rsc8ClothInstance();
                clothinst.Init(cloth, skel);
                ClothList.Add(clothinst);
                if (dwbl.AllModels != null)
                {
                    foreach (var model in dwbl.AllModels)
                    {
                        if (model == null) continue;
                        if (model.Rig == null) continue;
                        model.Rig.ClothVertices = clothinst.Vertices;
                    }
                }
            }

            for (int i = 0; i < dwbl.Lods.Length; i++)
            {
                if (i >= Lods.Length) break;
                var vlod = Lods[i];
                var dlod = dwbl.Lods[i];
                if (dlod == null) break;
                var arr = vlod.Models;
                BufferUtil.ArrayAppend(ref arr, dlod.Models);
                vlod.Models = arr;
            }
        }
        public void ApplyTextures(Rsc8DrawableBase dwbl, Rsc8Texture texA, Rsc8Texture texN, Rsc8Texture texM, Rsc8Texture texP, Vector4 tint)
        {
            Prefab?.Peds?.ApplyBaseTextures(dwbl, this);

            if (dwbl.AllModels != null)
            {
                foreach (var model in dwbl.AllModels)
                {
                    if (model == null) continue;
                    if (model.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh == null) continue;
                        if (mesh.Textures != null)
                        {
                            //if (Ytd?.Textures != null)
                            //{
                            //    for (int i = 0; i < mesh.Textures.Length; i++)
                            //    {
                            //        var tex = mesh.Textures[i];
                            //        if (tex == null) continue;
                            //        if (tex.Name == null) continue;
                            //        var tn = tex.Name.ToLowerInvariant();
                            //        Ytd.Textures.TryGetValue(tn, out var ytdtex);
                            //        if (ytdtex != null)
                            //        {
                            //            mesh.Textures[i] = ytdtex;
                            //        }
                            //    }
                            //}
                            if ((texA != null) && (mesh.Textures.Length > 0))
                            {
                                mesh.Textures[0] = texA;
                            }
                            if ((texN != null) && (mesh.Textures.Length > 1))
                            {
                                mesh.Textures[1] = texN;
                            }
                            if ((texM != null) && (mesh.Textures.Length > 2))
                            {
                                mesh.Textures[2] = texM;
                            }
                            if ((texP != null) && (mesh.Textures.Length > 4))
                            {
                                mesh.Textures[4] = texP;

                                var shader = (mesh as Rsc8DrawableGeometry)?.ShaderRef;
                                if ((shader != null)&& (mesh.ShaderInputs != null))
                                {
                                    switch (shader.NameHash)
                                    {
                                        case 0x34d90761://"ped"
                                        case 0x7574b09b://"ped_standard"
                                        case 0x7dd2a845://"ped_standard_cloth"
                                        case 0xfe562866://"ped_standard_hair"
                                        case 0xcc5d1333://"ped_standard_hair_lod"
                                        case 0x92ca7852://"ped_standard_fur"
                                        case 0x1f747353://"ped_standard_alpha"
                                        case 0xa9dfb1e7://"ped_standard_cutout"
                                        case 0x89a1cf72://"ped_standard_eye"
                                        case 0x801d25b1://"ped_standard_eye_emissive"
                                        case 0x1280e07f://"ped_standard_eye_retroreflect"
                                        case 0x15c42150://"ped_standard_wrinkle"
                                        case 0xf74149b5://"ped_standard_eye_cap"
                                        case 0x0a156515://"ped_standard_hair_alpha"
                                        case 0x2a6e3cff://"ped_standard_hair_normal"
                                        case 0xc499b7a7://"ped_standard_hair_cloth"
                                        case 0x05e14454://"ped_standard_hat"
                                        case 0xe5acf189://"ped_standard_cloth_wrinkle"
                                        case 0x86acf99a://"ped_slod_tint"
                                        case 0x934fa33f://"ped_hair_cutout_alpha"
                                        case 0x7b10334d://"ped_standard_skin_tint"
                                        case 0x8b21e952://"ped_emissive_additive_alpha_flipbook"
                                        case 0xf1345b4c://"horse_standard"
                                            mesh.ShaderInputs.SetUInt32(0x2905BED7, 2); //"ColourTintMode"
                                            mesh.ShaderInputs.SetFloat4(0xC396EF65, tint);//"TintSettings"
                                            break;
                                        case 0x210fbc6a://"ped_standard_skin"
                                        case 0xb92431b7://"ped_skin"
                                        case 0x5ab0b830://"ped_standard_skin_tattoo_bake"
                                            break;
                                        default:
                                            break;
                                    }

                                }

                            }
                        }
                    }
                }
            }
        }

        public void LoadExplicitAsset(MetaPedDefExplicitAsset explicitAsset)
        {
            if (explicitAsset == null) return;

            var dwbl = GetDrawable(explicitAsset.drawable);
            if (dwbl == null) return;

            var cloth = GetCloth(explicitAsset.drawable);

            AttachDrawable(dwbl, cloth);

            var texa = GetTexture(explicitAsset.albedo);
            var texn = GetTexture(explicitAsset.normal);
            var texm = GetTexture(explicitAsset.material);
            var texp = GetTexture(explicitAsset.palette);
            var texpw = (texp != null) ? texp.Width : 1.0f;
            var tintval = 0.1f;//TODO: configure this
            var tint = new Vector4(explicitAsset.tint0, explicitAsset.tint1, explicitAsset.tint2, tintval * texpw) / texpw;
            if (texp != null)
            {
                texp.Sampler = TextureSampler.LinearWrap;
            }
            ApplyTextures(dwbl, texa, texn, texm, texp, tint);
        }
        public void LoadOutfit()
        {
            var outfit = Outfit;
            if (outfit == null) return;

            var usemain = (SubOutfit == null);
            if (usemain)
            {
                if (outfit.assets != null)
                {
                    foreach (var asset in outfit.assets)
                    {
                    }
                }
                if (outfit.explicitAssets != null)
                {
                    foreach (var explicitAsset in outfit.explicitAssets)
                    {
                        LoadExplicitAsset(explicitAsset);
                    }
                }
                else
                { }
            }
            if (SubOutfit != null)
            {
                if (SubOutfit.assets != null)
                {
                    foreach (var asset in SubOutfit.assets)
                    {
                    }
                }
                if (SubOutfit.explicitAssets != null)
                {
                    foreach (var explicitAsset in SubOutfit.explicitAssets)
                    {
                        LoadExplicitAsset(explicitAsset);
                    }
                }
            }
        }
        public MetaPedOutfit FindOutfit(string iname)
        {
            //input string could be just an index, or a name, or both in format "i: name"
            if (string.IsNullOrEmpty(iname)) return null;
            var mp = Prefab?.MetaPed;
            if (mp.outfits == null) return null;
            if (mp.outfits.Length == 0) return null;
            var strs = iname.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var istr = (strs.Length > 0) ? strs[0] : "0";
            if (int.TryParse(istr, out var i))
            {
                if ((i >= 0) && (i < mp.outfits.Length))
                {
                    return mp.outfits[i];
                }
            }
            var name = (strs.Length > 0) ? strs[strs.Length - 1] : "";
            for (int n = 0; n < mp.outfits.Length; n++)
            {
                var outfit = mp.outfits[n];
                if (outfit == null) continue;
                if (outfit.name == name)
                {
                    return outfit;
                }
            }
            return null;
        }
        public MetaPedSubOutfit FindSubOutfit(string iname)
        {
            //input string could be just an index, or a name, or both in format "i: name"
            if (string.IsNullOrEmpty(iname)) return null;
            if (Outfit == null) return null;
            if (Outfit.subOutfits == null) return null;
            if (Outfit.subOutfits.Length == 0) return null;
            var strs = iname.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var istr = (strs.Length > 0) ? strs[0] : "0";
            if (int.TryParse(istr, out var i))
            {
                if ((i >= 0) && (i < Outfit.subOutfits.Length))
                {
                    return Outfit.subOutfits[i];
                }
            }
            var name = (strs.Length > 0) ? strs[strs.Length - 1] : "";
            for (int n = 0; n < Outfit.subOutfits.Length; n++)
            {
                var subOutfit = Outfit.subOutfits[n];
                if (subOutfit == null) continue;
                if (subOutfit.name == name)
                {
                    return subOutfit;
                }
            }
            return null;
        }


        public CAssetOwnerEntry GetAssetOwner(JenkHash hash)
        {
            var dfm = Prefab?.Peds?.FileManager?.DataFileMgr;
            if (dfm == null)
            {
                return default;
            }
            dfm.AssetOwnerMap.TryGetValue(hash, out var entry);
            return entry;
        }
        public Rsc8DrawableBase GetDrawable(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var hash = new JenkHash(name);
            var dwbla = GetAssetOwner(hash);
            var dwblo = dwbla.owner;
            if (dwbla.ownerHd != 0)
            { }
            if (dwblo == 0) dwblo = hash;
            if (dwblo == 0) return null;
            var dwbld = Prefab?.Peds?.LoadCachedYdd(dwblo);
            if (dwbld == null) return null;
            if (dwbld.Pieces == null) return null;
            dwbld.Pieces.TryGetValue(hash, out var piece);
            return piece as Rsc8DrawableBase;
        }
        public Rsc8CharacterCloth GetCloth(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var hash = new JenkHash(name);
            var yld = Prefab?.Peds?.LoadCachedYld(hash);
            if (yld == null) return null;
            if (yld.Clothes == null) return null;
            yld.Clothes.TryGetValue(hash, out var cloth);
            return cloth;
        }
        public Rsc8Texture GetTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var hash = new JenkHash(name);
            var texa = GetAssetOwner(hash);
            var texo = texa.owner;
            if (texo == 0) texo = hash;
            if (texo == 0) texo = texa.ownerHd;
            if (texo == 0) return null;
            var texd = Prefab?.Peds?.LoadCachedYtd(texo);
            if (texd == null) texd = Prefab?.Peds?.GetGraphicsYtd();
            if (texd == null) return null;
            if (texd.TextureLookup == null) return null;
            texd.TextureLookup.TryGetValue(hash, out var tex);
            if (tex == null)
            {
                var texarr = texd?.TextureDictionary?.Textures.Items;
                if ((texarr != null) && (texa.index1 < texarr.Length))
                {
                    tex = texarr[texa.index1];
                }
            }

            if (texa.ownerHd != 0)
            {
                hash = (tex != null) ? new JenkHash(tex.Name) : hash;
                var texdhd = Prefab?.Peds?.LoadCachedYtd(texa.ownerHd);
                if (texdhd?.TextureLookup != null)
                {
                    texdhd.TextureLookup.TryGetValue(hash, out var texhd);
                    if (texhd != null) tex = texhd;
                }
            }

            if (tex == null)
            { }

            return tex;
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
            var mp = Prefab?.MetaPed;
            if (mp == null) return;
            switch (slot.Name)
            {
                case "Outfit":
                    if (mp.outfits == null) return;
                    if (mp.outfits.Length == 0) return;
                    options = new string[mp.outfits.Length];
                    for (int i = 0; i < mp.outfits.Length; i++)
                    {
                        var outfit = mp.outfits[i];
                        if (outfit == null) continue;
                        options[i] = string.IsNullOrEmpty(outfit.name) ? $"{i}" : $"{i}: {outfit.name}";
                    }
                    defaultOption = options[0];
                    break;
                case "SubOutfit":
                    if (Outfit == null) return;
                    if (Outfit.subOutfits == null) return;
                    if (Outfit.subOutfits.Length == 0) return;
                    options = new string[Outfit.subOutfits.Length + 1];
                    options[0] = "";
                    for (int i = 0; i < Outfit.subOutfits.Length; i++)
                    {
                        var subOutfit = Outfit.subOutfits[i];
                        if (subOutfit == null) continue;
                        options[i + 1] = string.IsNullOrEmpty(subOutfit.name) ? $"{i}" : $"{i}: {subOutfit.name}";
                    }
                    defaultOption = options[0];
                    break;
            }
        }
        public void SetSlotOption(PrefabSlot slot, object option)
        {
            if (slot == null) return;
            switch (slot.Name)
            {
                case "Outfit":
                    SetOutfit(option as string);
                    break;
                case "SubOutfit":
                    SetSubOutfit(option as string);
                    break;
            }
        }
        public void SetOutfit(string outfit)
        {
            Outfit = FindOutfit(outfit);
            SubOutfit = null;
            BuildOutfitPiece();
        }
        public void SetSubOutfit(string subOutfit)
        {
            SubOutfit = FindSubOutfit(subOutfit);
            BuildOutfitPiece();
        }

    }





    public class CPedModelInfo__InitDataList : MetaNodeAuto
    {
        public CPedModelInfo__InitData[] InitDatas;
    }
    public class CPedModelInfo__InitData : MetaNodeAuto
    {
        public string Name;
        public string[] LocoArchetypes;
        public string FragName;
        public string ClipDictionaryName;
        public string BlendShapeFileName;
        public string ExpressionSetName;
        public string Pedtype;
        public string MovementClipSet;
        public string zLldfKA_0xD282B498;
        public string FullBodyDamageClipSet;
        public string AdditiveDamageClipSet;
        public string CWnPRLA_0xF656E7CC;
        public string rmmwAAA_0x33EE71A3;
        public string HeDnkMA_0x7B02F627;
        public string GestureSettingsName;
        public string FacialClipsetGroupName;
        public string DefaultVisemeClipSet;
        public string SidestepClipSet;
        public string PoseMatcherName;
        public string GetupSetHash;
        public string ScenarioCapabilities;
        public string CreatureMetadataName;
        public string QqsBgDA_0x3207FDF6;
        public string DecisionMakerName;
        public string elSuUFA_0xC4E3A8E3;
        public string MotionTaskDataSetName;
        public string DefaultTaskDataSetName;
        public string PedCapsuleName;
        public string PedLayoutName;
        public string PedComponentSetName;
        public string PedIKSettingsName;
        public string TaskDataName;
        public string ClimbParamsName;
        public string SpOiUKA_0x0CE51A59;
        public bool AmbulanceShouldRespondTo;
        public bool CanRideBikeWithNoHelmet;
        public bool CanSpawnInCar;
        public bool bOnlyBulkyItemVariations;
        public string RelationshipGroup;
        public string NavCapabilitiesName;
        public string SpeedDataName;
        public string PerceptionInfo;
        public string DefaultBrawlingStyle;
        public string DefaultUnarmedWeapon;
        public string DefaultMeleeProgram;
        public string DefaultCombatDirector;
        public string StatName;
        public string SpeciesName;
        public string DiscoverableName;
        public string UndiscoveredName;
        public sAcsEOA_0xD2E63D65 HeqyrUA_0x9E63E6ED;
        public string ScavengerLayout;
        public string Personality;
        public string AmbientResponseProfile;
        public string DefaultWeaponLoadout;
        public string OkBwpeA_0x936A1503;
        public string WeaponAnimationsGroup;
        public string HealthConfigHash;
        public string pWuzKjA_0x895861DA;
        public string GCszWEA_0xB2FE2EDF;
        public string CombatInfo;
        public string vRBYINA_0x3CF2AF47;
        public string VfxInfoName;
        public string AmbientClipsForFlee;
        public KpmJJIA_0x4B992707 GenericSkinningSize;
        public bool xNUIIMA_0x43D57FD3;
        public string[] Drivers;
        //public object QualityProbability;//TODO: what is this?
        public ePedRadioGenre Radio1;
        public ePedRadioGenre Radio2;
        public float MinActivationImpulse;
        public float Stubble;
        public float AHOTUCA_0x0AB020BB;
        public float FurEffect;
        public float HDDist;
        public float LUeeQHA_0xC5691DF9;
        public float PWiLJQA_0xC6AF94A8;
        public bool pNxxeJA_0x5B0BE8DC;
        public ePedSize PedSize;
        public float Scale;
        public float CutsceneScale;
        public float ScaleRandomOffset;
        public float KilledPerceptionRangeModifer;
        public eSexinessFlags Sexiness;
        public eDamageDecalFlags HZaXwBA_0x7F0093DA;
        public eAgeGroup AgeGroup;
        public OFlzbDA_0xCCF05C2D XmDTPJA_0x6899D915;
        public byte MaxPassengersInCar;
        public eExternallyDrivenDOFs ExternallyDrivenDOFs;
        public string PedVoiceGroup;
        public string AnimalAudioObject;
        public string bHvrHOA_0x8C9CCCEB;
        public string EuOyoCA_0x7C337DA0;
        public string BreathingSettingsName;
        public SpecialAbilityType AbilityType;
        public string SuperlodType;
        public eScenarioPopStreamingSlot ScenarioPopStreamingSlot;
        public DefaultSpawnPreference DefaultSpawningPreference;
        public zAuyYiA_0x4FD6A0C0 SpawnRange;
        public bool TrackPed;
        public float TrackerPathWidth;
        public float[] lodDistances;
        public ushort TfOsRAA_0xF45D226F;
        public string AttributeSet;
        public string ZpYTvLA_0xC6D90BC4;
        public byte pnDfNFA_0x120C7AC8;
        public float aqAHgbA_0x187E18E5;
        public float fmfYWaA_0x15FD61AA;
        public float bCIVpUA_0x2FC486F7;
        public bool yMdDLFA_0xCFFE931E;
        public bool CwdmfbA_0xA5229965;

        public override string ToString()
        {
            return Name;
        }
    }

    public enum sAcsEOA_0xD2E63D65 : int
    {
        ADoZRQA_0xFCA68A52 = 0,
        jmonohA_0x4A59C18F = 1,
        gmNgolA_0x5995F032 = 2,
    }
    public enum KpmJJIA_0x4B992707 : int
    {
        XSmall = 0,
        Small = 1,
        Medium = 2,
        Large = 3,
        XLarge = 4,
    }
    public enum ePedRadioGenre : int
    {
        RADIO_GENRE_OFF = 0,
        RADIO_GENRE_MODERN_ROCK = 1,
        RADIO_GENRE_CLASSIC_ROCK = 2,
        RADIO_GENRE_POP = 3,
        RADIO_GENRE_MODERN_HIPHOP = 4,
        RADIO_GENRE_CLASSIC_HIPHOP = 5,
        RADIO_GENRE_PUNK = 6,
        RADIO_GENRE_LEFT_WING_TALK = 7,
        RADIO_GENRE_RIGHT_WING_TALK = 8,
        RADIO_GENRE_COUNTRY = 9,
        RADIO_GENRE_DANCE = 10,
        RADIO_GENRE_MEXICAN = 11,
        RADIO_GENRE_REGGAE = 12,
        RADIO_GENRE_JAZZ = 13,
        RADIO_GENRE_MOTOWN = 14,
        RADIO_GENRE_SURF = 15,
        RADIO_GENRE_UNSPECIFIED = 16,
    }
    public enum ePedSize : int
    {
        PS_SMALL = 0,
        PS_MEDIUM = 1,
        PS_MEDIUM_LARGE = 2,
        PS_LARGE = 3,
        PS_EXTRA_LARGE = 4,
    }
    [Flags] public enum eSexinessFlags : uint
    {
        SF_JEER_AT_HOT_PED = 1u << 0,
        SF_HURRIEDFEMALES_SEXY = 1u << 1, //really?
        SF_HOT_PERSON = 1u << 2,
    }
    [Flags] public enum eDamageDecalFlags : uint
    {
        DDF_PLAYER = 1u << 0,
        DDF_FRIENDLY = 1u << 1,
    }
    public enum eAgeGroup : int
    {
        AGE_INVALID = 0,
        AGE_CHILD = 1,
        AGE_YOUNG = 2,
        AGE_ADULT = 3,
        AGE_OLD = 4,
    }
    public enum OFlzbDA_0xCCF05C2D : int
    {
        unoSHVA_0x22D02028 = 0,
        qXLaCTB_0xCA9FC252 = 1,
        aTfMZDA_0x318E26FA = 2,
    }
    [Flags] public enum eExternallyDrivenDOFs : uint
    {
        EMPTY = 1u << 0,
        HIGH_HEELS = 1u << 1,
        COLLAR = 1u << 2,
        BREATHING = 1u << 3,
        ROOT_HEIGHT = 1u << 4,
        PISTOL_HOLSTER = 1u << 5,
        LONGARM = 1u << 6,
        SCALE = 1u << 7,
    }
    public enum SpecialAbilityType : int
    {
        SAT_NONE = -1,
        SAT_CAR_SLOWDOWN = 0,
        SAT_RAGE = 1,
        SAT_BULLET_TIME = 2,
        SAT_SNAPSHOT = 3,
        SAT_INSULT = 4,
        SAT_DEADEYE = 5,
        SAT_REVIVE = 6,
        SAT_EAGLE_EYE = 7,
    }
    public enum eScenarioPopStreamingSlot : int
    {
        SCENARIO_POP_STREAMING_NORMAL = 0,
        SCENARIO_POP_STREAMING_SMALL = 1,
    }
    public enum DefaultSpawnPreference : int
    {
        DSP_AERIAL = 0,
        DSP_AQUATIC = 1,
        DSP_GROUND_WILDLIFE = 2,
        DSP_NORMAL = 3,
    }
    public enum zAuyYiA_0x4FD6A0C0 : int
    {
        SR_Default = 0,
        SR_Short = 1,
        SR_Normal = 2,
        SR_Far = 3,
        SR_HumanAmbient = 4,
    }





    public class MetaPed : MetaNodeAuto
    {
        public MetaPedOutfit[] outfits;
        public string voiceGroup;
        public string pulverizeVfx;
        public string goreType;
        public eMetaPedType type;
        public ushort version;
        public bool allowRandomExpressions;

        public override string ToString()
        {
            return $"{type} {version}";
        }
    }
    public class MetaPedOutfit : MetaNodeAuto
    {
        public string name;
        public string ethnicity;
        public string slodDwd;
        public string voiceGroup;
        public string damagePack;
        public string goreType;
        public float scale;
        public float cutsceneScale;
        public float scaleRandomOffset;
        public float coatShine;
        public float coatShineBase;
        public float coatShineMin;
        public float coatShineMax;
        public float eyeRedness;
        public eAnimBoneTag removeLimbBone;
        public bool fullOutfit;
        public bool priorityLoad;
        public bool preStream;
        public MetaPedDefAsset[] assets;
        public MetaPedDefExplicitAsset[] explicitAssets;
        public MetaPedExpression[] expressions;
        public MetaPedSubOutfit[] subOutfits;
        public MetaPedOutfitVariation[] variations;
        public JenkHash[] tags;
        public MetaPedShopItemEntry[] shopItems;

        public override string ToString()
        {
            return name;
        }
    }
    public class MetaPedDefAsset : MetaNodeAuto
    {
        public JenkHash[] propertyTags;
        public JenkHash[] matchTags;
        public JenkHash[] filterTags;
        public JenkHash[] tintTags;
        public string palette;
        public byte tint0;
        public byte tint1;
        public byte tint2;
        public byte probability;
        public bool linkTextures;
    }
    public class MetaPedDefExplicitAsset : MetaNodeAuto
    {
        public string drawable;
        public string albedo;
        public string normal;
        public string material;
        public string palette;
        public byte tint0;
        public byte tint1;
        public byte tint2;
        public byte probability;
    }
    public class MetaPedExpression : MetaNodeAuto
    {
        public ushort id;
        public float value;
    }
    public class MetaPedSubOutfit : MetaNodeAuto
    {
        public string name;
        public bool fullOutfit;
        public MetaPedDefAsset[] assets;
        public MetaPedDefExplicitAsset[] explicitAssets;

        public override string ToString()
        {
            return name;
        }
    }
    public class MetaPedOutfitVariation : MetaNodeAuto
    {
        //TODO? what uses this?
    }
    public class MetaPedShopItemEntry : MetaNodeAuto
    {
        public string itemName;
        public string itemState;
    }

    public enum eMetaPedType : int
    {
        MPT_MALE = 0,
        MPT_FEMALE = 1,
        MPT_TEEN = 2,
        MPT_ANIMAL = 3,
    }
    public enum eAnimBoneTag : int
    {
        //TODO: 900 entries!
    }

}
