using CodeX.Core.Engine;
using CodeX.Core.Physics;
using CodeX.Core.Physics.Characters;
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
    public class GTA5Peds
    {
        public Rpf7FileManager FileManager;

        public HashSet<JenkHash> ResidentTxds = new();
        public Dictionary<JenkHash, JenkHash> TxdHierarchy = new();
        public Dictionary<string, CPedModelInfo__InitData> InitDatas = new();
        public Dictionary<string, fwExpressionSet> ExpressionSets = new();
        public Dictionary<JenkHash, Rpf7FileEntry> PedStreamYmts = new();
        public Dictionary<JenkHash, Rpf7FileEntry> PedStreamYfts = new();
        public Dictionary<JenkHash, Dictionary<string, Rpf7FileEntry>> PedStreamFiles = new();

        //CodeX stuff
        public string[] PedNames;
        public string[] YcdNames;
        public Dictionary<string, GTA5PedPrefab> Prefabs = new();
        public SimpleCache<JenkHash, YtdFile> YtdCache = new();
        public SimpleCache<JenkHash, YcdFile> YcdCache = new();
        public object CacheSyncRoot = new();

        public void Init(Rpf7FileManager fman)
        {

            Core.Engine.Console.Write("GTA5Peds", "Initialising Peds...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            FileManager = fman;
            var dfm = fman?.DataFileMgr;
            var edf = dfm?.EnabledDataFiles;
            var erf = dfm?.EnabledRpfFiles;
            if (edf == null) return;
            if (erf == null) return;

            //load peds.ymt and peds.meta
            Core.Engine.Console.Write("GTA5Peds", "Loading Peds...");
            edf.TryGetValue("PED_METADATA_FILE", out var pedsfiles);
            var initlists = new CPedModelInfo__InitDataList[(pedsfiles?.Count ?? 0) + 1];
            if (initlists != null)
            {
                Parallel.For(0, initlists.Length, i =>
                {
                    if (i == 0)
                    {
                        var bag = dfm.MetaLoad("platform:/data/peds.ymt");
                        initlists[i] = MetaNodeAuto.Create<CPedModelInfo__InitDataList>(bag);
                    }
                    else
                    {
                        var entry = pedsfiles[i - 1];
                        if (entry == null) return;
                        initlists[i] = FileManager.LoadMetaNode<CPedModelInfo__InitDataList>(entry);
                    }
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
                    if (idl.multiTxdRelationships != null)
                    {
                        foreach (var multiTxdRelationship in idl.multiTxdRelationships)
                        {
                            if (multiTxdRelationship == null) continue;
                            if (multiTxdRelationship.children == null) continue;
                            if (multiTxdRelationship.children.Length == 0) continue;
                            if (string.IsNullOrEmpty(multiTxdRelationship.parent)) continue;
                            var phash = new JenkHash(multiTxdRelationship.parent.ToLowerInvariant());
                            foreach (var child in multiTxdRelationship.children)
                            {
                                if (string.IsNullOrEmpty(child)) continue;
                                TxdHierarchy[new(child.ToLowerInvariant())] = phash;
                            }
                        }
                    }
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


            //load expression_sets
            Core.Engine.Console.Write("GTA5Peds", "Loading Expression Sets...");
            var expsetsentry = dfm.MapLookup("common:/data/anim/expression_sets/expression_sets.xml") as Rpf7FileEntry;
            if (expsetsentry != null)
            {
                var expsetmgr = fman.LoadMetaNode<fwExpressionSetManager>(expsetsentry);
                if (expsetmgr?.expressionSets != null)
                {
                    var yeds = new Dictionary<string, YedFile>();
                    foreach (var expset in expsetmgr.expressionSets)
                    {
                        if (expset?.key == null) continue;
                        var key = expset.key.ToLowerInvariant();
                        JenkIndex.Ensure(key, "GTA5");
                        ExpressionSets[expset.key.ToLowerInvariant()] = expset;
                        if (!string.IsNullOrEmpty(expset.dictionaryName))
                        {
                            var dn = expset.dictionaryName.ToLowerInvariant();
                            if (yeds.TryGetValue(dn, out var yed) == false)
                            {
                                var yedhash = new JenkHash(dn);
                                var yedentry = dfm.TryGetStreamEntry(yedhash, Rpf7FileExt.yed);
                                if (yedentry != null)
                                {
                                    yed = LoadYed(yedentry);
                                }
                                yeds[dn] = yed;
                            }
                            expset.Yed = yed;
                        }
                    }
                }
            }


            //TODO: load ped overlays (ped decorations)
            Core.Engine.Console.Write("GTA5Peds", "Loading Ped Overlays...");
            edf.TryGetValue("PED_OVERLAY_FILE", out var pedoverlayfiles);


            //TODO: load creaturemetadata
            Core.Engine.Console.Write("GTA5Peds", "Loading CreatureMetaData...");
            var creaturemetadatarpfs = new List<Rpf7File>();
            foreach (var rpf in erf)
            {
                if (rpf.Name != "creaturemetadata.rpf") continue;
                creaturemetadatarpfs.Add(rpf);
                //load all ymt's in this rpf..? this probably isn't the right approach, but how?
            }


            //gather PEDSTREAM_FILE rpf entries
            Core.Engine.Console.Write("GTA5Peds", "Loading Streamed Peds...");
            edf.TryGetValue("PEDSTREAM_FILE", out var pedstreamfiles);
            if (pedstreamfiles != null)
            {
                foreach (var pedstreamfile in pedstreamfiles)
                {
                    if (pedstreamfile == null) continue;
                    fman.ArchiveDict.TryGetValue(pedstreamfile.PathLower, out var archive);
                    var rpf = archive as Rpf7File;
                    if (rpf?.Root == null) continue;

                    var rootfiles = rpf.Root?.Files;
                    if (rootfiles != null)
                    {
                        foreach (var rootfile in rootfiles)
                        {
                            var entry = rootfile as Rpf7FileEntry;
                            if (entry == null) continue;
                            if (entry.NameLower == null) continue;
                            if (entry.NameLower.EndsWith(".ymt"))
                            {
                                PedStreamYmts[entry.ShortNameHash] = entry;
                            }
                            else if (entry.NameLower.EndsWith(".yft"))
                            {
                                PedStreamYfts[entry.ShortNameHash] = entry;
                            }
                        }
                    }
                    var rootdirs = rpf.Root?.Directories;
                    if (rootdirs != null)
                    {
                        foreach (var rootdir in rootdirs)
                        {
                            var entry = rootdir as Rpf7DirectoryEntry;
                            if (entry == null) continue;
                            if (PedStreamFiles.TryGetValue(entry.ShortNameHash, out var files) == false)
                            {
                                files = new();
                                PedStreamFiles[entry.ShortNameHash] = files;
                            }
                            foreach (var file in entry.Files)
                            {
                                var fentry = file as Rpf7FileEntry;
                                if (fentry != null)
                                {
                                    files[fentry.NameLower] = fentry;
                                }
                            }
                        }
                    }
                }
            }


            Core.Engine.Console.Write("GTA5Peds", "Building Prefabs...");
            PedNames = InitDatas.Keys.ToArray();
            foreach (var name in PedNames)
            {
                Prefabs[name] = new GTA5PedPrefab(this, name);
            }


            var ycdentries = FileManager.DataFileMgr.StreamEntries[(int)Rpf7FileExt.ycd];
            if (ycdentries != null)
            {
                var ycdlist = new List<string>() { "" };
                foreach (var ycde in ycdentries)
                {
                    if (ycde.Value == null) continue;
                    ycdlist.Add(ycde.Value.ShortName);
                }
                YcdNames = ycdlist.ToArray();
            }


            stopwatch.Stop();
            var totaltime = stopwatch.Elapsed.TotalMilliseconds;
            Core.Engine.Console.Write("GTA5Peds", $"Peds intialised. Total time: {totaltime} ms");
        }


        public GTA5PedPrefab GetPrefab(string name)
        {
            Prefabs.TryGetValue(name, out var prefab);
            return prefab;
        }


        public CPedVariationInfo LoadPedVariationInfo(JenkHash hash)
        {
            var dfm = FileManager?.DataFileMgr;
            if (dfm?.StreamEntries == null) return null;

            var entry = dfm.TryGetStreamEntry(hash, Rpf7FileExt.ymt);
            if (entry == null)
            {
                PedStreamYmts.TryGetValue(hash, out entry);
            }
            if (entry == null) return null;

            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var varinfo = FileManager.LoadMetaNode<CPedVariationInfo>(entry);
            if (varinfo == null) return null;

            return varinfo;
        }
        public YftFile LoadYft(Rpf7FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var yft = FileManager.LoadPiecePack(entry) as YftFile;
            if (yft == null) return null;
            return yft;
        }
        public YtdFile LoadYtd(Rpf7FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var ytd = FileManager.LoadTexturePack(entry) as YtdFile;
            if (ytd == null) return null;
            return ytd;
        }
        public YddFile LoadYdd(Rpf7FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var ydd = FileManager.LoadPiecePack(entry) as YddFile;
            if (ydd == null) return null;
            return ydd;
        }
        public YldFile LoadYld(Rpf7FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var yld = FileManager.LoadFilePack(entry, null, false) as YldFile;
            if (yld == null) return null;
            return yld;
        }
        public YedFile LoadYed(Rpf7FileEntry entry)
        {
            if (entry == null) return null;
            if (FileManager?.DataFileMgr == null) return null;
            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var yed = FileManager.LoadFilePack(entry, null, false) as YedFile;
            if (yed == null) return null;
            return yed;
        }

        public YtdFile LoadStreamYtd(JenkHash hash)
        {
            lock (CacheSyncRoot)
            {
                if (YtdCache.TryGet(hash, out var exytd))
                {
                    return exytd;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf7FileExt.ytd);
            if (entry == null) return null;

            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var ytd = FileManager.LoadTexturePack(entry) as YtdFile;

            lock (CacheSyncRoot)
            {
                YtdCache.Create(hash, ytd);
            }

            return ytd;
        }
        public YcdFile LoadStreamYcd(JenkHash hash)
        {
            lock (CacheSyncRoot)
            {
                if (YcdCache.TryGet(hash, out var exycd))
                {
                    return exycd;
                }
            }

            var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, Rpf7FileExt.ycd);
            if (entry == null) return null;

            Core.Engine.Console.Write("GTA5Peds", entry.Name);
            var ycd = FileManager.LoadFilePack(entry, null) as YcdFile;

            lock (CacheSyncRoot)
            {
                YcdCache.Create(hash, ycd);
            }

            return ycd;
        }
        public void BeginYtdCacheFrame()
        {
            lock (CacheSyncRoot)
            {
                YtdCache.BeginFrame();
            }
        }
        public void BeginYcdCacheFrame()
        {
            lock (CacheSyncRoot)
            {
                YcdCache.BeginFrame();
            }
        }

        public void ApplyBaseTextures(Rsc7DrawableBase drawable, GTA5Ped forPed)
        {
        }


    }


    public class GTA5PedPrefab : Prefab
    {
        public JenkHash NameHash;
        public GTA5Peds Peds;
        public CPedModelInfo__InitData InitData;
        public CPedVariationInfo VariationInfo;
        public Rpf7FileEntry YftEntry;
        public Rpf7FileEntry YtdEntry;
        public Rpf7FileEntry YddEntry;
        public Rpf7FileEntry YldEntry;
        public Rpf7FileEntry YedEntry;
        public fwExpressionSet ExpressionSet;

        public GTA5PedPrefab(GTA5Peds peds, string name)
        {
            Name = name;
            NameHash = new(name);
            Type = "Ped";
            Peds = peds;
            Peds.InitDatas?.TryGetValue(name, out InitData);
            var dfman = Peds?.FileManager?.DataFileMgr;
            if (dfman == null) return;
            if (InitData == null) return;

            YftEntry = dfman.TryGetStreamEntry(NameHash, Rpf7FileExt.yft);
            YtdEntry = dfman.TryGetStreamEntry(NameHash, Rpf7FileExt.ytd);
            YddEntry = dfman.TryGetStreamEntry(NameHash, Rpf7FileExt.ydd);
            YldEntry = dfman.TryGetStreamEntry(NameHash, Rpf7FileExt.yld);


            var yedname = InitData.ExpressionDictionaryName?.ToLowerInvariant();
            var yedhash = (string.IsNullOrEmpty(yedname) || (yedname == "null")) ? NameHash : new JenkHash(yedname);
            YedEntry = dfman.TryGetStreamEntry(yedhash, Rpf7FileExt.yed);
            if (string.IsNullOrEmpty(InitData.ExpressionSetName) == false)
            {
                if (Peds.ExpressionSets.TryGetValue(InitData.ExpressionSetName, out ExpressionSet) == false)
                { }//where are these expression sets?
            }


            if (InitData.IsStreamedGfx)
            {
                if (YftEntry == null) Peds.PedStreamYfts.TryGetValue(NameHash, out YftEntry);
                if (YftEntry == null)
                { }
            }

            var slots = new List<PrefabSlot>();
            for (int i = 0; i < 12; i++)
            {
                slots.Add(new PrefabSlot(((GTA5PedComponentSlot)i).ToString(), PrefabSlotType.String, "Components", false));
            }
            var ycdslot = new PrefabSlot("YCD", PrefabSlotType.String, "Animations");
            var clipslot = new PrefabSlot("Clip", PrefabSlotType.String, "Animations") { DependentOnSlot = ycdslot };
            var animslot = new PrefabSlot("Anim", PrefabSlotType.String, "Animations") { DependentOnSlot = clipslot };
            slots.Add(ycdslot);
            slots.Add(clipslot);
            slots.Add(animslot);
            Slots = slots.ToArray();

        }

        public override Entity CreateInstance(string preset = null)
        {
            if (VariationInfo == null)
            {
                VariationInfo = Peds.LoadPedVariationInfo(NameHash);
            }

            return new GTA5Ped(this);
        }


        public CPVComponentData GetComponentData(int slot)
        {
            if (VariationInfo == null) return null;
            if (VariationInfo.availComp == null) return null;
            if (VariationInfo.aComponentData3 == null) return null;
            if (slot >= VariationInfo.availComp.Length) return null;
            var compInd = VariationInfo.availComp[slot];
            if (compInd >= VariationInfo.aComponentData3.Length) return null;
            var compData = VariationInfo.aComponentData3[compInd];
            return compData;
        }
        public CPVDrawblData GetComponentDrawable(int slot, int drawbl)
        {
            var compData = GetComponentData(slot);
            if (compData == null) return null;
            if (compData.aDrawblData3 == null) return null;
            if (drawbl < 0) return null;
            if (drawbl >= compData.aDrawblData3.Length) return null;
            var item = compData.aDrawblData3[drawbl];
            return item;
        }
        public void GetComponentNames(int slot, int drawbl, int alt, int tex, out string name, out string texd, out string texn, out string texs)
        {
            name = null;
            texd = null;
            texn = null;
            texs = null;
            var dd = GetComponentDrawable(slot, drawbl);
            if (dd == null) return;
            name = GetDrawableName(dd, slot, drawbl, alt);
            texd = GetTextureName(dd, slot, drawbl, tex, "diff");
            texn = GetTextureName(dd, slot, drawbl, tex, "normal");
            texs = GetTextureName(dd, slot, drawbl, tex, "spec");
        }
        public string GetDrawableName(CPVDrawblData dd, int slot, int drawbl, int altnum)
        {
            var n = GetComponentSlotName(slot);
            var t = "u";
            var propType = (dd.propMask >> 4) & 3;
            switch (propType)
            {
                case 0: t = "u"; break;//TODO: what do these mean?
                case 1: t = "r"; break;
                case 2: t = "m"; break;
                case 3: t = "m"; break;
            }
            var a = (altnum > 0) ? $"_{altnum}" : "";
            return $"{n}_{drawbl.ToString("000")}_{t}{a}";
        }
        public string GetTextureName(CPVDrawblData dd, int slot, int drawbl, int texnum, string type)
        {
            return GetTexturePrefix(slot, drawbl, type) + GetTextureSuffix(dd, texnum);
        }
        public string GetTextureSuffix(CPVDrawblData dd, int texnum)
        {
            if (texnum < 0) texnum = 0;
            const string alphas = "abcdefghijklmnopqrstuvwxyz";
            var tex = ((dd.aTexData != null) && (texnum < dd.aTexData.Length)) ? dd.aTexData[texnum] : null;
            var texid = (tex != null) ? tex.texId : 1;
            var etexid = (GTA5PedTextureId)texid;
            return $"{alphas[texnum % 26]}_{(Enum.IsDefined(etexid) ? etexid.ToString() : "whi")}";
        }
        public string GetTexturePrefix(int slot, int drawbl, string type)
        {
            var n = GetComponentSlotName(slot);
            //var type = "diff";
            return $"{n}_{type}_{drawbl.ToString("000")}_";
        }
        public string GetComponentSlotName(int index)
        {
            var slot = (GTA5PedComponentSlot)index;
            return Enum.IsDefined(slot) ? slot.ToString() : "error";
        }

        public bool ParseDrawableName(string str, out int drawbl, out int altnum)
        {
            drawbl = 0;
            altnum = 0;
            if (string.IsNullOrEmpty(str)) return false;
            var parts = str.Split("_");
            if (parts.Length < 2) return false;
            var dstr = parts[1];
            var astr = (parts.Length >= 4) ? parts[3] : null;
            var dok = int.TryParse(dstr, out drawbl);
            var aok = int.TryParse(astr, out altnum);
            return dok && ((astr == null) || aok);
        }
        public bool ParseTextureSuffix(string str, out int texnum)
        {
            texnum = 0;
            if (string.IsNullOrEmpty(str)) return false;
            var c = str[0];
            const string alphas = "abcdefghijklmnopqrstuvwxyz";
            var n = alphas.IndexOf(c);
            if (n < 0) return false;
            texnum = n;
            return true;
        }

        public string[] GetComponentOptions(int slot)
        {
            var compData = GetComponentData(slot);
            if (compData?.aDrawblData3 == null) return null;// new[] { "" };
            var strs = new List<string>() { "" };
            for (int drawbl = 0; drawbl < compData.aDrawblData3.Length; drawbl++)
            {
                var drawblData = compData.aDrawblData3[drawbl];
                if (drawblData == null) continue;
                for (int alt = 0; alt <= drawblData.numAlternatives; alt++)
                {
                    var name = GetDrawableName(drawblData, slot, drawbl, alt);
                    if (drawblData.aTexData != null)
                    {
                        for (int tex = 0; tex < drawblData.aTexData.Length; tex++)
                        {
                            var texs = GetTextureSuffix(drawblData, tex);
                            strs.Add($"{name} + {texs}");
                        }
                    }
                    else
                    {
                        strs.Add(name);
                    }
                }
            }
            if (strs.Count == 0) return null;
            return strs.ToArray();
        }

    }

    public class GTA5Ped : Character, PrefabInstance
    {
        public GTA5PedPrefab Prefab;
        public YftFile Yft;
        public YtdFile Ytd;
        public YddFile Ydd;
        public YldFile Yld;
        public YedFile Yed;
        public YcdFile Ycd;
        public string[] DrawableNames { get; set; } = new string[12];
        public Rsc7Drawable[] Drawables { get; set; } = new Rsc7Drawable[12];
        public Rsc7Texture[] TexturesD { get; set; } = new Rsc7Texture[12];
        public Rsc7Texture[] TexturesN { get; set; } = new Rsc7Texture[12];
        public Rsc7Texture[] TexturesS { get; set; } = new Rsc7Texture[12];
        public Rsc7ClothInstance[] Clothes { get; set; } = new Rsc7ClothInstance[12];
        public Rsc7Expression[] Expressions { get; set; } = new Rsc7Expression[13];
        public PieceLod[] Lods;
        public int[] AlternativeIndexes = new int[12];
        public int[] DrawableIndexes = new int[12];
        public int[] TextureIndexes = new int[12];
        public YddFile[] StreamYdds;
        public YtdFile[] StreamYtdDs;
        public YtdFile[] StreamYtdNs;
        public YtdFile[] StreamYtdSs;
        public YldFile[] StreamYlds;
        public string ClipName;

        public GTA5Ped(GTA5PedPrefab prefab, bool buildPiece = true) : base(false)
        {
            PhysicsType = PhysicsObjectType.Static;
            DisableMouseSelect = false;

            Prefab = prefab;
            Name = prefab.Name;

            if (Prefab?.InitData?.IsStreamedGfx ?? false)
            {
                StreamYdds = new YddFile[12];
                StreamYtdDs = new YtdFile[12];
                StreamYtdNs = new YtdFile[12];
                StreamYtdSs = new YtdFile[12];
                StreamYlds = new YldFile[12];
            }

            Animator = new GTA5Animator();
            Animator.Target = this;

            //turn peds to the sun and the camera (TEMPORARY!)
            SetOrientation(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI), false);

            if (buildPiece)
            {
                BuildPiece();
            }
        }

        public void BuildPiece()
        {
            var peds = Prefab?.Peds;
            if (peds == null) return;

            peds.BeginYtdCacheFrame();
            peds.BeginYcdCacheFrame();
            Yft = peds.LoadYft(Prefab.YftEntry);
            Ytd = peds.LoadYtd(Prefab.YtdEntry);
            Ydd = peds.LoadYdd(Prefab.YddEntry);
            Yld = peds.LoadYld(Prefab.YldEntry);
            Yed = peds.LoadYed(Prefab.YedEntry);

            if (Expressions.Length != 13) Expressions = new Rsc7Expression[13];
            Rsc7Expression exp = null;
            Yed?.Expressions?.TryGetValue(new JenkHash(Prefab.InitData?.ExpressionName?.ToLowerInvariant()), out exp);
            if (exp == null) Yed?.Expressions?.TryGetValue(new JenkHash(Prefab.InitData?.ExpressionName), out exp);
            Expressions[12] = exp;
            if (Prefab.ExpressionSet != null)
            {
                var exprmap = Prefab.ExpressionSet.Yed?.Expressions;
                var exprs = Prefab.ExpressionSet.expressions;
                if ((exprs != null) && (exprmap != null))
                {
                    var expset = new Rsc7Expression[exprs.Length];
                    for (int i = 0; i < exprs.Length; i++)
                    {
                        exprmap.TryGetValue(new JenkHash(exprs[i]?.ToLowerInvariant()), out expset[i]);
                    }
                    var exparr = Expressions;
                    BufferUtil.ArrayAppend(ref exparr, expset);
                    Expressions = exparr;
                }
            }

            var skel = Yft?.Fragment?.Drawable.Item?.Skeleton;
            SetSkeleton(skel);

            BuildOutfitPiece();

            LoadYcd(Prefab.InitData?.ClipDictionaryName?.ToLowerInvariant());
        }
        public void BuildOutfitPiece()
        {
            InitLods();
            LoadComponents();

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
                //loddists[0] = Prefab.InitData.HDDist;//probably HD texture dist?
            }
            for (int i = 0; i < 4; i++)
            {
                var lod = new PieceLod();
                lod.LodDist = loddists[i];
                Lods[i] = lod;
            }
        }

        public void AttachDrawable(Rsc7DrawableBase dwbl)
        {
            if (dwbl == null) return;
            if (dwbl.Lods == null) return;

            dwbl.SetSkeleton(Skeleton as Rsc7Skeleton);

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
        public void ApplyTextures(Rsc7DrawableBase dwbl, Rsc7Texture texD, Rsc7Texture texN, Rsc7Texture texS)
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
                            if (Ytd?.Textures != null)
                            {
                                for (int i = 0; i < mesh.Textures.Length; i++)
                                {
                                    var tex = mesh.Textures[i];
                                    if (tex == null) continue;
                                    if (tex.Name == null) continue;
                                    var tn = tex.Name.ToLowerInvariant();
                                    Ytd.Textures.TryGetValue(tn, out var ytdtex);
                                    if (ytdtex != null)
                                    {
                                        mesh.Textures[i] = ytdtex;
                                    }
                                }
                            }
                            if ((texD != null) && (mesh.Textures.Length > 0))
                            {
                                mesh.Textures[0] = texD;
                            }
                            if ((texN != null) && (mesh.Textures.Length > 1))
                            {
                                mesh.Textures[1] = texN;
                            }
                            if ((texS != null) && (mesh.Textures.Length > 2))
                            {
                                mesh.Textures[2] = texS;
                            }
                        }
                    }
                }
            }
        }

        public void LoadComponentDrawable(int slot, string name, string texd, string texn, string texs)
        {
            if (string.IsNullOrEmpty(name))
            {
                DrawableNames[slot] = null;
                Drawables[slot] = null;
                TexturesD[slot] = null;
                TexturesN[slot] = null;
                TexturesS[slot] = null;
                Clothes[slot] = null;
                //Expressions[slot] = null;
                return;
            }

            DrawableNames[slot] = name;
            var namehash = new JenkHash(name?.ToLowerInvariant());
            var drawable = (Rsc7Drawable)null;
            var textureD = (Rsc7Texture)null;
            var textureN = (Rsc7Texture)null;
            var textureS = (Rsc7Texture)null;
            var clothing = (Rsc7CharacterCloth)null;
            var expression = (Rsc7Expression)null;
            if (Ydd?.Pieces != null)
            {
                Ydd.Pieces.TryGetValue(namehash, out var piece);
                drawable = piece as Rsc7Drawable;
            }
            if (Ytd?.Textures != null)
            {
                Ytd.Textures.TryGetValue(texd, out var ytdtexd);
                textureD = ytdtexd as Rsc7Texture;
                Ytd.Textures.TryGetValue(texn, out var ytdtexn);
                textureN = ytdtexn as Rsc7Texture;
                Ytd.Textures.TryGetValue(texs, out var ytdtexs);
                textureS = ytdtexs as Rsc7Texture;
            }
            Yld?.Clothes?.TryGetValue(namehash, out clothing);
            Yed?.Expressions?.TryGetValue(namehash, out expression);
            Expressions[slot] = expression;
            if (Prefab?.InitData?.IsStreamedGfx ?? false)
            {
                Prefab.Peds.PedStreamFiles.TryGetValue(Prefab.NameHash, out var streamfiles);
                if (streamfiles != null)
                {
                    streamfiles.TryGetValue(name + ".ydd", out var streamydd);
                    var ydd = StreamYdds[slot];
                    if ((ydd == null) || (ydd.FileInfo != streamydd))
                    {
                        ydd = Prefab.Peds.LoadYdd(streamydd);
                        StreamYdds[slot] = ydd;
                    }
                    if (ydd?.Pieces != null)
                    {
                        ydd.Pieces.TryGetValue(namehash, out var piece);
                        drawable = piece as Rsc7Drawable;
                    }

                    streamfiles.TryGetValue(texd + ".ytd", out var streamytdd);
                    var ytdd = StreamYtdDs[slot];
                    if ((ytdd == null) || (ytdd.FileInfo != streamytdd))
                    {
                        ytdd = Prefab.Peds.LoadYtd(streamytdd);
                        StreamYtdDs[slot] = ytdd;
                    }
                    if (ytdd?.Textures != null)
                    {
                        ytdd.Textures.TryGetValue(texd, out var texture);
                        textureD = texture as Rsc7Texture;
                    }

                    streamfiles.TryGetValue(texn + ".ytd", out var streamytdn);
                    var ytdn = StreamYtdNs[slot];
                    if ((ytdn == null) || (ytdn.FileInfo != streamytdn))
                    {
                        ytdn = Prefab.Peds.LoadYtd(streamytdn);
                        StreamYtdNs[slot] = ytdn;
                    }
                    if (ytdn?.Textures != null)
                    {
                        ytdn.Textures.TryGetValue(texn, out var texture);
                        textureN = texture as Rsc7Texture;
                    }

                    streamfiles.TryGetValue(texs + ".ytd", out var streamytds);
                    var ytds = StreamYtdSs[slot];
                    if ((ytds == null) || (ytds.FileInfo != streamytds))
                    {
                        ytds = Prefab.Peds.LoadYtd(streamytds);
                        StreamYtdSs[slot] = ytds;
                    }
                    if (ytds?.Textures != null)
                    {
                        ytds.Textures.TryGetValue(texs, out var texture);
                        textureS = texture as Rsc7Texture;
                    }

                    streamfiles.TryGetValue(name + ".yld", out var streamyld);
                    var yld = StreamYlds[slot];
                    if ((yld == null) || (yld.FileInfo != streamyld))
                    {
                        yld = Prefab.Peds.LoadYld(streamyld);
                        StreamYlds[slot] = yld;
                    }
                    if (yld?.Clothes != null)
                    {
                        yld.Clothes.TryGetValue(namehash, out clothing);
                    }
                }
            }
            Drawables[slot] = drawable;
            TexturesD[slot] = textureD;
            TexturesN[slot] = textureN;
            TexturesS[slot] = textureS;
            
            if (drawable != null)
            {
                ApplyTextures(drawable, textureD, textureN, textureS);
                AttachDrawable(drawable);
            }

            if (clothing != null)
            {
                var clothinst = new Rsc7ClothInstance();
                clothinst.Init(clothing, Skeleton as Rsc7Skeleton);
                Clothes[slot] = clothinst;
                if (drawable?.AllModels != null)
                {
                    foreach (var model in drawable.AllModels)
                    {
                        if (model == null) continue;
                        if (model.Meshes == null) continue;
                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh == null) continue;
                            if (mesh.Rig == null) continue;
                            mesh.Rig.ClothVertices = clothinst.Vertices;
                        }
                    }
                }
            }
            else
            {
                Clothes[slot] = null;
            }

        }
        public void LoadComponentDrawable(int slot, int drawbl, int alt, int tex)
        {
            if (Prefab == null) return;
            Prefab.GetComponentNames(slot, drawbl, alt, tex, out var name, out var texd, out var texn, out var texs);
            LoadComponentDrawable(slot, name, texd, texn, texs);
        }
        public void LoadComponents()
        {
            for (int i = 0; i < 12; i++)
            {
                var drawbl = DrawableIndexes[i];
                var alt = AlternativeIndexes[i];
                var tex = TextureIndexes[i];
                LoadComponentDrawable(i, drawbl, alt, tex);
            }
        }

        public string[] GetYcdClipNames(out string defaultval)
        {
            defaultval = null;
            var dict = Ycd?.Clips?.Dict;
            if (dict == null) return null;
            var list = new List<string>() { "" };
            foreach (var kvp in dict)
            {
                if (kvp.Value == null) continue;
                var name = kvp.Value.NameHash.ToString();
                list.Add(name);
                if (name == "idle") defaultval = "idle";//use idle as default value if it's present
            }
            ClipName = defaultval;
            list.Sort();
            return list.ToArray();
        }
        public string[] GetYcdAnimNames(out string defaultval)
        {
            defaultval = null;
            if (!string.IsNullOrEmpty(ClipName)) return null;
            var anims = Ycd?.Clips?.AnimDict.Item?.Animations;
            if (anims == null) return null;
            var list = new List<string>() { "" };
            foreach (var anim in anims)
            {
                if (anim == null) continue;
                var name = anim.Hash.ToString();
                list.Add(name);
            }
            list.Sort();
            return list.ToArray();
        }

        public void LoadYcd(string name)
        {
            var peds = Prefab.Peds;
            if (peds == null) return;
            peds.BeginYcdCacheFrame();
            Ycd = peds.LoadStreamYcd(new JenkHash(name));
            PlayClip("idle");
        }
        public void PlayClip(string name)
        {
            ClipName = name;
            var animator = Animator as GTA5Animator;
            if (animator == null) return;
            var clipdict = Ycd?.Clips?.Dict;
            var cliphash = new JenkHash(name?.ToLowerInvariant());
            var clip = (Rsc7Clip)null;
            clipdict?.TryGetValue(cliphash, out clip);
            animator.Clip = clip;
            animator.Anim = null;
        }
        public void PlayAnim(string name)
        {
            var animator = Animator as GTA5Animator;
            if (animator == null) return;
            var animdict = Ycd?.Clips?.AnimDict.Item?.Dict;
            var animhash = new JenkHash(name);
            var anim = (Rsc7Anim)null;
            animdict?.TryGetValue(animhash, out anim);
            animator.Anim = anim;
            animator.Clip = null;
        }



        public Prefab GetPrefab()
        {
            return Prefab;
        }
        public void GetSlotOptions(PrefabSlot slot, out object[] options, out object defaultOption)
        {
            options = null;
            defaultOption = null;
            if (Prefab == null) return;
            var peds = Prefab.Peds;
            if (peds == null) return;
            if (slot == null) return;
            if (slot.Group == "Components")
            {
                if (Enum.TryParse<GTA5PedComponentSlot>(slot.Name, out var slote) == false) return;
                options = Prefab.GetComponentOptions((int)slote);
                if (defaultOption == null)
                {
                    if ((options != null) && (options.Length > 1)) defaultOption = options[1];
                    else if ((options != null) && (options.Length > 0)) defaultOption = options[0];
                }
            }
            else if (slot.Group == "Animations")
            {
                if (slot.Name == "YCD")
                {
                    options = peds.YcdNames;
                    defaultOption = Prefab.InitData?.ClipDictionaryName?.ToLowerInvariant();
                }
                else if (slot.Name == "Clip")
                {
                    options = GetYcdClipNames(out var defaultstr);
                    defaultOption = defaultstr;
                }
                else if (slot.Name == "Anim")
                {
                    options = GetYcdAnimNames(out var defaultstr);
                    defaultOption = defaultstr;
                }
            }
        }
        public void SetSlotOption(PrefabSlot slot, object option)
        {
            if (Prefab == null) return;
            var peds = Prefab.Peds;
            if (peds == null) return;
            if (slot == null) return;
            if (slot.Group == "Components")
            {
                if (Enum.TryParse<GTA5PedComponentSlot>(slot.Name, out var slote) == false) return;
                var sloti = (int)slote;
                var options = (option as string)?.Split(" + ");
                var dstr = ((options != null) && (options.Length > 0)) ? options[0] : null;
                var tstr = ((options != null) && (options.Length > 1)) ? options[1] : null;
                var dok = Prefab.ParseDrawableName(dstr, out var drawbl, out var altnum);
                var tok = Prefab.ParseTextureSuffix(tstr, out var texnum);
                DrawableIndexes[sloti] = dok ? drawbl : -1;
                AlternativeIndexes[sloti] = dok ? altnum : -1;
                TextureIndexes[sloti] = tok ? texnum : -1;
                BuildOutfitPiece();
            }
            else if (slot.Group == "Animations")
            {
                if (slot.Name == "YCD")
                {
                    LoadYcd(option as string);
                }
                else if (slot.Name == "Clip")
                {
                    PlayClip(option as string);
                }
                else if (slot.Name == "Anim")
                {
                    PlayAnim(option as string);
                }
            }
        }

    }

    public enum GTA5PedComponentSlot : byte
    {
        head = 0,
        berd = 1,
        hair = 2,
        uppr = 3,
        lowr = 4,
        hand = 5,
        feet = 6,
        teef = 7,
        accs = 8,
        task = 9,
        decl = 10,
        jbib = 11,
    }
    public enum GTA5PedTextureId : byte
    {
        uni = 0,
        whi = 1,
        bla = 2,
        chi = 3,
        lat = 4,
        ara = 5,
        //? = 6,
        //? = 7,
        kor = 8,
        //? = 9,
        pak = 10,
    }


    public class CPedModelInfo__InitDataList : MetaNodeAuto
    {
        public string residentTxd;
        public string[] residentAnims;
        public CPedModelInfo__InitData[] InitDatas;
        public CTxdRelationship[] txdRelationships;
        public CMultiTxdRelationship[] multiTxdRelationships;
    }
    public class CPedModelInfo__InitData : MetaNodeAuto
    {
        public string Name;
        public string PropsName;
        public string ClipDictionaryName;
        public string BlendShapeFileName;
        public string ExpressionSetName;
        public string ExpressionDictionaryName;
        public string ExpressionName;
        public string Pedtype;
        public string MovementClipSet;
        public string[] MovementClipSets;
        public string StrafeClipSet;
        public string MovementToStrafeClipSet;
        public string InjuredStrafeClipSet;
        public string FullBodyDamageClipSet;
        public string AdditiveDamageClipSet;
        public string DefaultGestureClipSet;
        public string FacialClipsetGroupName;
        public string DefaultVisemeClipSet;
        public string SidestepClipSet;
        public string PoseMatcherName;
        public string PoseMatcherProneName;
        public string GetupSetHash;
        public string CreatureMetadataName;
        public string DecisionMakerName;
        public string MotionTaskDataSetName;
        public string DefaultTaskDataSetName;
        public string PedCapsuleName;
        public string PedLayoutName;
        public string PedComponentSetName;
        public string PedComponentClothName;
        public string PedIKSettingsName;
        public string TaskDataName;
        public bool IsStreamedGfx;
        public bool AmbulanceShouldRespondTo;
        public bool CanRideBikeWithNoHelmet;
        public bool CanSpawnInCar;
        public bool IsHeadBlendPed;
        public bool bOnlyBulkyItemVariations;
        public string RelationshipGroup;
        public string NavCapabilitiesName;
        public string PerceptionInfo;
        public string DefaultBrawlingStyle;
        public string DefaultUnarmedWeapon;
        public string Personality;
        public string CombatInfo;
        public string VfxInfoName;
        public string AmbientClipsForFlee;
        public ePedRadioGenre Radio1;
        public ePedRadioGenre Radio2;
        public float FUpOffset;
        public float RUpOffset;
        public float FFrontOffset;
        public float RFrontOffset;
        public float MinActivationImpulse;
        public float Stubble;
        public float HDDist;
        public float TargetingThreatModifier;
        public float KilledPerceptionRangeModifer;
        public eSexinessFlags Sexiness;
        public byte Age;
        public byte MaxPassengersInCar;
        public eExternallyDrivenDOFs ExternallyDrivenDOFs;
        public string PedVoiceGroup;
        public string AnimalAudioObject;
        public SpecialAbilityType AbilityType;
        public ThermalBehaviour ThermalBehaviour;
        public eSuperlodType SuperlodType;
        public eScenarioPopStreamingSlot ScenarioPopStreamingSlot;
        public DefaultSpawnPreference DefaultSpawningPreference;
        public float DefaultRemoveRangeMultiplier;
        public bool AllowCloseSpawning;

        public override string ToString()
        {
            return Name;
        }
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
    [Flags] public enum eSexinessFlags : uint
    {
        SF_JEER_AT_HOT_PED = 1u << 0,
        SF_HURRIEDFEMALES_SEXY = 1u << 1, //really?
        SF_HOT_PERSON = 1u << 2,
    }
    [Flags] public enum eExternallyDrivenDOFs : uint
    {
        EMPTY = 1u << 0,
        HIGH_HEELS = 1u << 1,
        COLLAR = 1u << 2,
    }
    public enum SpecialAbilityType : int
    {
        SAT_NONE = -1,
        SAT_CAR_SLOWDOWN = 0,
        SAT_RAGE = 1,
        SAT_BULLET_TIME = 2,
        SAT_SNAPSHOT = 3,
        SAT_INSULT = 4,
    }
    public enum ThermalBehaviour : int
    {
        TB_DEAD = 0,
        TB_COLD = 1,
        TB_WARM = 2,
        TB_HOT = 3,
    }
    public enum eSuperlodType : int
    {
        SLOD_HUMAN = 0,
        SLOD_SMALL_QUADPED = 1,
        SLOD_LARGE_QUADPED = 2,
        SLOD_NULL = 3,
        SLOD_KEEP_LOWEST = 4,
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

    public class CTxdRelationship : MetaNodeAuto
    {
        public string parent;
        public string child;

        public override string ToString()
        {
            return parent + ": " + child;
        }
    }
    public class CMultiTxdRelationship : MetaNodeAuto
    {
        public string parent;
        public string[] children;

        public override string ToString()
        {
            return parent + ": " + (children?.Length ?? 0).ToString() + " children";
        }
    }








    public class CPedVariationInfo : MetaNodeAuto
    {
        public bool bHasTexVariations;
        public bool bHasDrawblVariations;
        public bool bHasLowLODs;
        public bool bIsSuperLOD;
        public byte[] availComp; //ArrayOfBytes: 12
        public CPVComponentData[] aComponentData3;
        public CPedSelectionSet[] aSelectionSets;
        public CComponentInfo[] compInfos;
        public CPedPropInfo propInfo;
        public JenkHash dlcName;
    }
    public class CPVComponentData : MetaNodeAuto
    {
        public byte numAvailTex;
        public CPVDrawblData[] aDrawblData3;
    }
    public class CPVDrawblData : MetaNodeAuto
    {
        public byte propMask;
        public byte numAlternatives;
        public CPVTextureData[] aTexData;
        public CPVDrawblData__CPVClothComponentData clothData;
    }
    public class CPVTextureData : MetaNodeAuto
    {
        public byte texId;
        public byte distribution;
    }
    public class CPVDrawblData__CPVClothComponentData : MetaNodeAuto
    {
        public bool ownsCloth;
    }
    public class CPedSelectionSet : MetaNodeAuto
    {
        public JenkHash name;
        public byte[] compDrawableId; //ArrayOfBytes: 12
        public byte[] compTexId; //ArrayOfBytes: 12
        public byte[] propAnchorId; //ArrayOfBytes: 6
        public byte[] propDrawableId; //ArrayOfBytes: 6
        public byte[] propTexId; //ArrayOfBytes: 6
    }
    public class CComponentInfo : MetaNodeAuto
    {
        public JenkHash pedXml_audioID;
        public JenkHash pedXml_audioID2;
        public byte[] pedXml_expressionMods; //ArrayOfBytes: 5
        public uint flags;
        public int inclusions; //IntFlags2
        public int exclusions; //IntFlags2
        public ePedVarComp pedXml_vfxComps;
        public ushort pedXml_flags;
        public byte pedXml_compIdx;
        public byte pedXml_drawblIdx;
    }
    public class CPedPropInfo : MetaNodeAuto
    {
        public byte numAvailProps;
        public CPedPropMetaData[] aPropMetaData;
        public CAnchorProps[] aAnchors;
    }
    public class CPedPropMetaData : MetaNodeAuto
    {
        public JenkHash audioId;
        public byte[] expressionMods; //ArrayOfBytes: 5
        public CPedPropTexData[] texData;
        public ePropRenderFlags renderFlags;
        public uint propFlags;
        public ushort flags;
        public byte anchorId;
        public byte propId;
        public byte stickyness;
    }
    public class CPedPropTexData : MetaNodeAuto
    {
        public int inclusions; //IntFlags2
        public int exclusions; //IntFlags2
        public byte texId;
        public byte inclusionId;
        public byte exclusionId;
        public byte distribution;
    }
    public class CAnchorProps : MetaNodeAuto
    {
        public byte[] props;
        public eAnchorPoints anchor;
    }


    [Flags] public enum ePedVarComp : short
    {
        PV_COMP_INVALID = -1,
        PV_COMP_HEAD = 1 << 0,
        PV_COMP_BERD = 1 << 1,
        PV_COMP_HAIR = 1 << 2,
        PV_COMP_UPPR = 1 << 3,
        PV_COMP_LOWR = 1 << 4,
        PV_COMP_HAND = 1 << 5,
        PV_COMP_FEET = 1 << 6,
        PV_COMP_TEEF = 1 << 7,
        PV_COMP_ACCS = 1 << 8,
        PV_COMP_TASK = 1 << 9,
        PV_COMP_DECL = 1 << 10,
        PV_COMP_JBIB = 1 << 11,
        PV_COMP_MAX = 1 << 12,
    }
    [Flags] public enum ePropRenderFlags : int
    {
        PRF_ALPHA = 1 << 0,
        PRF_DECAL = 1 << 1,
        PRF_CUTOUT = 1 << 2,
    }
    public enum eAnchorPoints : int
    {
        ANCHOR_HEAD = 0,
        ANCHOR_EYES = 1,
        ANCHOR_EARS = 2,
        ANCHOR_MOUTH = 3,
        ANCHOR_LEFT_HAND = 4,
        ANCHOR_RIGHT_HAND = 5,
        ANCHOR_LEFT_WRIST = 6,
        ANCHOR_RIGHT_WRIST = 7,
        ANCHOR_HIP = 8,
        ANCHOR_LEFT_FOOT = 9,
        ANCHOR_RIGHT_FOOT = 10,
        ANCHOR_PH_L_HAND = 11,
        ANCHOR_PH_R_HAND = 12,
        NUM_ANCHORS = 13,
    }








    public class CCreatureMetaData : MetaNodeAuto
    {
        public CShaderVariableComponent[] shaderVariableComponents;
        public CPedPropExpressionData[] pedPropExpressions;
        public CPedCompExpressionData[] pedCompExpressions;
    }
    public class CShaderVariableComponent : MetaNodeAuto
    {
        public uint pedcompID;
        public uint maskID;
        public JenkHash shaderVariableHashString;
        public byte[] tracks;
        public ushort[] ids;
        public byte[] components;
    }
    public class CPedPropExpressionData : MetaNodeAuto
    {
        public uint pedPropID;
        public int pedPropVarIndex;
        public uint pedPropExpressionIndex;
        public byte[] tracks;
        public ushort[] ids;
        public byte[] types;
        public byte[] components;
    }
    public class CPedCompExpressionData : MetaNodeAuto
    {
        public uint pedCompID;
        public int pedCompVarIndex;
        public uint pedCompExpressionIndex;
        public byte[] tracks;
        public ushort[] ids;
        public byte[] types;
        public byte[] components;
    }





    public class fwExpressionSetManager : MetaNode
    {
        public fwExpressionSet[] expressionSets;

        public void Read(MetaNodeReader reader)
        {
            expressionSets = reader.ReadNodeArray<fwExpressionSet>("expressionSets");
        }
        public void Write(MetaNodeWriter writer)
        { }
    }
    public class fwExpressionSet : MetaNode
    {
        public string key;
        public string dictionaryName;
        public string[] expressions;

        public YedFile Yed;//for CodeX convenience

        public void Read(MetaNodeReader reader)
        {
            key = reader.ReadString("@key");
            dictionaryName = reader.ReadString("dictionaryName");
            expressions = reader.ReadStringArray("expressions");
        }
        public void Write(MetaNodeWriter writer)
        { }
    }

}
