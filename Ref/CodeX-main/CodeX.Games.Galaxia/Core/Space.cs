using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Shaders;
using CodeX.Games.Galaxia.Spaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace CodeX.Games.Galaxia.Core
{
    public class Space : StreamingLevel<GalaxiaGame, SpaceStreamingCache, GalaxiaFileManager>
    {
		public Seed Seed;
		public SpaceType Type;
		public SpaceShape Shape;
		public Space ParentSpace;
		public List<Space> ParentSpaces;//hierarchy of parents
		public Seed ParentSeed;
		public Vector3L ShapeVar;
		public Vector3L ExitShapeVar;
		public long Size;//in this space units, should be power of 2
        public long MaxNodeSize; //should be <= (containing space sizeradius / 2)
        public long MinNodeSize;
        public bool AllLeafNodes; //are all nodes leaves? (i.e. populated with items)
        public bool ContiguousNodes; //only one level covered at a time - for eg voxel spaces / LOD hierarchies
		public bool LodNodes; //whether to use the lod nodes sytem to render nodes from outside
		public float LodNodesDistMin; //min distance to render lod nodes at (in parent space units)
		public float LodNodesDistMax; //max distance to render lod nodes at (in parent space units)
		public int LodNodesDepthMin;//min node depth for lod nodes
		public float MaxAcceleration;
        public float MaxVelocity;
        public float MinVelocity;
        public float Radius; // = sqrtf(2*SizeF*SizeF)
        public float MaxAccDistScale; //<1
        public float EntryDistScale; //=0.99
        public float ExitDistScale; //=1.01
        public float MaxAccRadius; //=Radius*MaxAccDistScale
        public float EntryRadius; //=Radius*EntryDistScale
        public float ExitRadius; //=Radius*ExitDistScale
		public float NodeDetail;//max (dist/rad) for streamed nodes
		public long SeedHash;
		public Vector3L StreamPosition64Prev;
		private float StreamUpdateTimer;
		private float StreamUpdateTimeout = 10.0f;//will auto-request a stream update every so often
        public List<Entity> Objects = new();//objects for this space that aren't in nodes, eg planets
		public bool Movable;//set to true if this space can move in its parent, needed for lod nodes


        public StreamingList<SpaceNode> StreamNodes = new StreamingList<SpaceNode>();
		public StreamingList<SpaceItemRef> StreamImpostors = new StreamingList<SpaceItemRef>();
		public SimpleCache<SceneViewProjection, ImpostorEntity> ImpostorEntities = new SimpleCache<SceneViewProjection, ImpostorEntity>();

        public List<Entity> EntitiesAddList = new List<Entity>();
        public List<Entity> EntitiesRemList = new List<Entity>();
		private ConcurrentDictionary<Seed, Space> PinnedChildSpaces = new();//currently active child spaces (containing ships etc)
		private List<Zone> AllZones;

		public Space(SpaceType type, Space parent, bool allleaves, bool contiguous) : base(parent?.Game, type.ToString())
		{
			MetersPerUnit = SpaceTypes.GetMetersPerUnit(type);
			UnitsPerMeter = 1.0f / MetersPerUnit;
			Name = type.ToString();
			Use64bitCoords = true;
			RenderFurthestFirst = true;
			StreamingUpdateDistance = SpaceTypes.GetStreamUpdateDistance(type);
			StreamSleepTime = 10;
			StreamTimeOfDayUpdate = false;

            Type = type;
			Shape = SpaceShape.Sphere;
			Level = parent;
			ParentSpace = parent;
			AllLeafNodes = allleaves;
			ContiguousNodes = contiguous;
			MaxAcceleration = SpaceTypes.GetMaxAcceleration(type);
			MaxVelocity = SpaceTypes.GetMaxVelocity(type);
			MinVelocity = SpaceTypes.GetMinVelocity(type);
			MaxAccDistScale = 0.4f;
			EntryDistScale = 0.999f;
			ExitDistScale = 1.001f;
			NodeDetail = SpaceTypes.GetNodeDetail(type);

			if (parent != null)
			{
				ParentSeed = parent.Seed;
				Seed.Parent = ParentSeed.Hash64();
				ParentSpaces = new List<Space>();
				var p = parent;
				while (p != null)
				{
					ParentSpaces.Add(p);
					p = p.ParentSpace;
				}
			}
			else
			{
				ParentSeed.Type = (long)SpaceType.Universe;
			}

			SeedHash = (type == SpaceType.Universe) ? 0 : Seed.Hash64();
        }

		public void SetSize(long size)
		{
            Size = size;
            MaxNodeSize = SpaceTypes.GetMaxNodeSize(Type, size);
            MinNodeSize = SpaceTypes.GetMinNodeSize(Type);
			Radius = size;
            MaxAccRadius = Radius * MaxAccDistScale;
            EntryRadius = Radius * EntryDistScale;
            ExitRadius = Radius * ExitDistScale;
        }


        protected override bool StreamingInit()
		{
			Cache = new SpaceStreamingCache(this);
            StreamUpdateRequest = true;
            return true;
		}

        protected override void StreamingPreUpdate()
        {
            //base.StreamingPreUpdate();
            //foreach (var ent in StreamEntities.PreviousSet) //unload entities that aren't in range any more
            //{
            //    //if (!StreamEntities.RenderSet.Contains(ent))
            //    //{
            //    //    ent.Piece = null;
            //    //}
            //}
        }
        
		protected override bool StreamingUpdate()
		{
			StreamNodes.BeginIteration();
			StreamImpostors.BeginIteration();

            //load all nodes and entities in range - TODO: also take into account player nodes so they don't leave cache when zoomed far out
            var spos = StreamPosition64;
            var ents = StreamEntities.CurrentSet;
			var nodes = StreamNodes.CurrentList;
			var impostors = StreamImpostors.CurrentList;
            var needsAnotherUpdate = false;

            //get nodes
			//TODO: get nodes for all current players' positions to make sure the areas remain loaded when zooming
            var pos = (AllLeafNodes || ContiguousNodes) ? Vector3L.Zero : GetNodePos(ref spos, MinNodeSize* 2L);
			GetNodes(ref pos, ref spos, MaxNodeSize, 0, null, nodes);


			//get entities from nodes
			foreach (var node in nodes)
			{
				GetNodeItems(node, ref spos, ents, impostors);
			}

			GetObjects(ref spos, ents);

            //get lod nodes from space entities
            foreach (var ent in ents)
			{
				GetLodNodes(ref spos, nodes, ent as Space);
			}

			if (impostors.Count > 0)
			{
                impostors.Sort((a, b) => b.Distance.CompareTo(a.Distance));//distance sort back to front for render
            }

			foreach (var node in nodes)
			{
				if (node.StreamRequestRenderSync == false) continue;
                node.UpdateRequestRenderSync = true;
                node.StreamRequestRenderSync = false;
            }

            StreamNodes.EndIteration();//probably really should synchronize this
			StreamImpostors.EndIteration();
            if (needsAnotherUpdate) StreamUpdateRequest = true;

			StreamPosition64Prev = spos;
			BackgroundLevel = null;//triggers a rebuild of BackgroundLocals

            return true;
		}


		public override void Update(float elapsed)
		{
			EntitiesAddList.Clear();
			EntitiesRemList.Clear();
			ImpostorEntities.BeginFrame();

            base.Update(elapsed);

            //try to make ships leave the current space, or enter a subspace
			var temps = TempEntities;//ships will be in here
			if (temps != null)
			{
				foreach (var e in temps)
				{
					if (TryLeaveSpace(e) || TryEnterSubSpace(e) || TryEnterZone(e))
					{
                        EntitiesRemList.Add(e);
					}
				}
			}

			if (EntitiesRemList.Count > 0)
			{
				foreach (var e in EntitiesRemList)
				{
                    if (e is Level l) l.Pinned = true;
                    Remove(e);
				}
				EntitiesRemList.Clear();
			}
			if (EntitiesAddList.Count > 0)
			{
				foreach (var e in EntitiesAddList)
				{
					Add(e, true);
                    if (e is Level l) l.Pinned = false;
                }
                EntitiesAddList.Clear();
			}

			//remove child levels which are no longer needed
			Levels.ForEach(l => 
			{
				if ((l.Levels.Count == 0) && 
					(l.Pinned == false) && 
					(l is not Ship) && 
					((l.TempEntities == null) || (l.TempEntities.Count == 0)))
				{
					EntitiesRemList.Add(l);
				}
			});
			if (AllZones != null)
			{
				foreach (var z in AllZones)
				{
					if ((z.Levels.Count == 0) &&
						(z.Pinned == false) &&
						(z.HasPlayer == false))
					{
						EntitiesRemList.Add(z);
					}
				}
			}
			if (EntitiesRemList.Count > 0)
			{
				foreach (var e in EntitiesRemList)
				{
					if (e is Level l)
					{
						Levels.Remove_Direct(l);
					}
					if (e is Space s)
					{
						UnpinChildSpace(s);
					}
					if (e is Zone z)
					{
						AllZones.Remove(z);
						//CodeX.Core.Engine.Console.Write(this, (z.Name ?? "Zone") + " deleted!");
					}
				}
				EntitiesRemList.Clear();
			}

            //final node update tasks
            var nodes = StreamNodes.ActiveList;
			foreach (var node in nodes)
			{
				if (node.UpdateRequestRenderSync)
				{
					node.RequireRenderThreadSync = true;
					node.UpdateRequestRenderSync = false;
				}
				if (node.IsLodMovable)//update movable lod nodes' positions and orientations depending on the parent
				{
					var space = node.Space;
					node.Position64 = space.TransformToParent(node.Seed.Position);
					node.Orientation = space.Orientation;
					node.OrientationInv = space.OrientationInv;
					node.UpdateWorldTransform();
				}
			}

			StreamUpdateTimer += elapsed;
			if (StreamUpdateTimer > StreamUpdateTimeout)
			{
				StreamUpdateRequest = true;
				StreamUpdateTimer = 0;
			}
		}


		public override void GetEntities(SceneViewProjection proj)
		{
            base.GetEntities(proj);

			var isbackgr = (proj.View.Type == SceneViewType.CubeMap);
            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);
			if (isshadow) return;

			var bgcheck = (isbackgr == false) || (Background == null);//don't render this level's entities into this level's background
			var bglocal = (isbackgr == true) && (BackgroundLocals != null);//whether or not to exclude entities if they are in background locals

			var hdspace = (Space)null;//find view's child space of this one, used to filter out lod nodes
			foreach (var lproj in proj.View.Projections)
			{
				if ((lproj.Level is Space space) && (space.ParentSpace == this))
				{
					if (space.StreamNodes.ActiveList.Count == 0) break;
					hdspace = space;
					break;
				}
			}

			//fade between node batch (LOD), impostor, and HD entities...
			var ppos = proj.Params.Position64;

			if ((proj.View.ViewEntities == null) && bgcheck)
			{
				var nodes = StreamNodes.ActiveList;
				if (nodes.Count > 0)
				{
					foreach (var node in nodes)
					{
						if (node.Piece == null) continue;
						if (node.Level == hdspace) continue;//filter out lod nodes for current child space
                        if (bglocal && BackgroundLocals.Contains(node)) continue;//filter out current bglocals
                        var c = node.Position64.RelativeTo(ppos, 1.0f);
						if (proj.Frustum.ContainsCube(ref c, node.Size))
						{
                            node.CurrentDistance = c.Length();
                            proj.Entities.Add(node);
						}
					}
				}

				var imps = StreamImpostors.ActiveList;
				if (imps.Count > 0)
				{
					if (ImpostorEntities.TryGet(proj, out var impent) == false)
					{
						impent = new ImpostorEntity(SpacePieces.GetImpostorPiece(Type));
						ImpostorEntities.Create(proj, impent);
                    }
					impent.Impostors.Clear();
					var projup = proj.Params.ViewInvMatrix.Row2().XYZ();
					foreach (var imp in imps)
					{
						ref var seed = ref imp.Node.ItemSeeds[imp.Index];
						var c = seed.Position.RelativeTo(ppos, 1.0f);
						var item = BufferUtil.ReadStruct<SpaceItemBase>(imp.Node.ItemsData, imp.Offset);
						if (proj.Frustum.ContainsSphereNoOpt(ref c, item.Radius))
						{
							var dist = c.Length();
							var diam = item.Radius * 2.0f;
							var adst = dist / diam;
							var adstmax = SpaceTypes.GetImpostorDetail(seed.SpaceType);
							var adstmin = adstmax * 0.9f;
							if (adst > adstmax) continue;//avoid overloading GPU rendering impostors that are now too small

							var iref = new ImpostorItemRef();
							iref.ItemRef = imp;
							iref.Orientation = item.Orientation;
							iref.Position = c;
							iref.Direction = Vector3.Normalize(c);
							iref.UpDirection = projup;
							iref.Size = item.Radius;// * 2.0f;
							iref.Distance = dist;
							iref.ApparentSize = 2.0f * iref.Size / iref.Distance;
							iref.PixelSize = iref.ApparentSize * proj.View.Params.Height;
							iref.Fade = FloatUtil.Saturate((adstmax - adst) / (adstmax - adstmin));
							impent.Impostors.Add(iref);
						}
					}
					if (impent.Impostors.Count > 0)
					{
                        impent.RequireRenderThreadSync = true;
						impent.Position64 = ppos;
						proj.Entities.Add(impent);
					}
				}
            }

			var ents = proj.View.ViewEntities ?? StreamEntities.ActiveSet;
			if ((ents != null) && bgcheck)
            {
				foreach (var ent in ents)
				{
					if (ent == null) continue;
					if (ent.Piece == null) continue;
					if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
					if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;
					if (bglocal && BackgroundLocals.Contains(ent)) continue;

                    var c = ent.Position64.RelativeTo(ppos, 1.0f);
					var r = ent.BoundingSphere.Radius;
					if (proj.Frustum.ContainsSphereNoOpt(ref c, r))
					{
						var cl = c.Length();
						if ((ent is Space space) && (space.Shape == SpaceShape.Belt))
						{
							//attempt to order belts/rings to render furthest first, it's not perfect
							var sv = space.ShapeVar.ToVector3() * (space.MetersPerUnit * UnitsPerMeter);
							ent.CurrentDistance = Math.Max(0, Math.Max(cl - sv.X, sv.Y - cl));
						}
						else
						{
							ent.CurrentDistance = Math.Max(cl - r, 0);
						}
						proj.Entities.Add(ent);
					}
                }
            }

			proj.SortEntities(true);


			if (isscreen)
			{
				var pos = proj.Params.Position64;
                if ((pos - StreamPosition64).ToVector3().Length() > StreamingUpdateDistance)
				{
					StreamPosition64 = pos;
                    StreamUpdateRequest = true;
				}
			}
        }



		public void SetSeed(in Seed seed)
		{
			Seed = seed;
			SeedHash = seed.Hash64();
			Position64 = seed.Position;
		}


        public virtual void InitNode(SpaceNode node)
        {
            //create node.ItemSeeds array in subclasses and call CreateItemsData()
        }

		public static Vector3L GetNodePos(ref Vector3L pos, long ns)
		{
			var posBase = ns * 2;
			var offset = new Vector3L(pos.X >= 0 ? ns : -ns, pos.Y >= 0 ? ns : -ns, pos.Z >= 0 ? ns : -ns);
			return pos - (pos % posBase) + offset;
		}

		public void GetNodes(ref Vector3L pos, ref Vector3L spos, long size, int depth, SpaceNode parentNode, List<SpaceNode> output)
		{
            //get nodes for a viewpoint inside this space.
            var c = pos.RelativeTo(spos, 1.0f);
			var rad = size * 1.732050808f;// * 3.464101615f; //
			var cl = c.Length();
			var ad = (rad <= 0) ? NodeDetail : cl / rad;
			var halfsize = size / 2;
			var nhalfsize = -halfsize;
			var leaf = halfsize < MinNodeSize;
			var cp = new Vector3L();
			var cdepth = depth + 1;
			var inrange = (ad <= NodeDetail);//bigger than the given detail level?
            var getchildren = false;
			var outputnode = false;
			var seed = new Seed();
			seed.Position = pos;
			seed.Scale = size;
			seed.Parent = SeedHash;
			seed.Type = (long)Type;

			if (ContiguousNodes)
			{
				getchildren = inrange && (leaf == false); //split this node
				outputnode = (getchildren == false); //otherwise add this node to the result
			}
			else if (inrange)
			{
				outputnode = (AllLeafNodes || leaf);
				getchildren = (leaf == false);
			}
            if (outputnode || getchildren)
			{
                var node = Cache.GetSpaceNode(seed, parentNode, this);
                node.StreamingDistance = cl;
                node.ApparentDist = ad;
                node.IsLeaf = leaf;
				if (outputnode && ((node.Piece != null) || (node.ItemSeeds != null)))
				{
                    if (ContiguousNodes) node.CalcEdgeFactors(ref spos);
                    output.Add(node);
                }
				if (getchildren)
				{
                    for (int i = 0; i < 8; i++)
                    {
                        cp.X = pos.X + (((i & 1) == 0) ? nhalfsize : halfsize);
                        cp.Y = pos.Y + (((i & 2) == 0) ? nhalfsize : halfsize);
                        cp.Z = pos.Z + (((i & 4) == 0) ? nhalfsize : halfsize);
                        GetNodes(ref cp, ref spos, halfsize, cdepth, node, output);
                    }
                }
            }
        }

		public void GetLodNodes(ref Vector3L pos, ref Vector3D spos, long size, int depth, SpaceNode parentNode, List<SpaceNode> output, SpaceStreamingCache cache)
		{
            //get nodes for a viewpoint outside this space (using the outside space's cache)
            var c = (pos.ToVector3D() - spos).ToVector3();
            var rad = size * 1.732050808f;// * 3.464101615f; //
            var cl = c.Length();
            var ad = (rad <= 0) ? NodeDetail : cl / rad;
            var halfsize = size / 2;
            var nhalfsize = -halfsize;
            var leaf = halfsize < MinNodeSize;
            var cp = new Vector3L();
            var cdepth = depth + 1;
            var inrange = (ad <= NodeDetail) || (depth < LodNodesDepthMin);
            var getchildren = false;
            var outputnode = false;
            var seed = new Seed();
            seed.Position = pos;
            seed.Scale = size;
            seed.Parent = SeedHash;
            seed.Type = (long)Type;

			if (ContiguousNodes)
			{
				getchildren = inrange && (leaf == false); //split this node
				outputnode = (getchildren == false); //otherwise add this node to the result
			}
			else if (inrange)
			{
				outputnode = (AllLeafNodes || leaf);
				getchildren = (leaf == false);
			}
            if (outputnode || getchildren)
            {
                var node = cache.GetSpaceNode(seed, parentNode, this);
                node.StreamingDistance = cl;
                node.ApparentDist = ad;
                node.IsLeaf = leaf;
                if (outputnode && ((node.Piece != null) || (node.ItemSeeds != null)))
                {
					if (ContiguousNodes) node.CalcEdgeFactors(ref spos);
                    output.Add(node);
                }
                if (getchildren)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        cp.X = pos.X + (((i & 1) == 0) ? nhalfsize : halfsize);
                        cp.Y = pos.Y + (((i & 2) == 0) ? nhalfsize : halfsize);
                        cp.Z = pos.Z + (((i & 4) == 0) ? nhalfsize : halfsize);
                        GetLodNodes(ref cp, ref spos, halfsize, cdepth, node, output, cache);
                    }
                }
            }
        }
        public void GetLodNodes(ref Vector3L spos, List<SpaceNode> output, SpaceStreamingCache cache)
		{
			//helper function for above, assuming spos is in the parent space
			if ((AllLeafNodes || ContiguousNodes) == false) return;//grid-type spaces can't do this
			if (ParentSpace == null) return;

            var convscale = (double)(ParentSpace.MetersPerUnit * UnitsPerMeter);
			var sposo = spos.RelativeTo(Position64, convscale);
			var sposd = OrientationInv.Multiply(sposo);
			var pos = Vector3L.Zero;

            GetLodNodes(ref pos, ref sposd, MaxNodeSize, 0, null, output, cache);

        }
		public void GetLodNodes(ref Vector3L spos, List<SpaceNode> output, Space space)
		{
			//another helper version, designed to be called from the parent space's StreamingUpdate
            if (space == null) return;
            if (space.LodNodes == false) return;
            var dist = space.Position64.RelativeTo(spos, 1.0).Length();
            if (dist < space.LodNodesDistMin) return;//ideally need to check if player is in this space
            if (dist > space.LodNodesDistMax) return;
            space.GetLodNodes(ref spos, output, Cache);
        }

		public void GetHDNodes(in Vector3L min, in Vector3L max, in Vector3L pos, long size, int depth, SpaceNode parentNode, List<SpaceNode> output, SpaceStreamingCache cache)
		{
            var halfsize = size / 2;
            var nhalfsize = -halfsize;
            var leaf = halfsize < MinNodeSize;
            var cdepth = depth + 1;
            var getchildren = !leaf;
            var outputnode = leaf;
            var seed = new Seed();
            seed.Position = pos;
            seed.Scale = size;
            seed.Parent = SeedHash;
            seed.Type = (long)Type;

            var node = cache.GetSpaceNode(seed, parentNode, this);
            //node.StreamingDistance = cl;
            //node.ApparentDist = ad;
            node.IsLeaf = leaf;

            if (outputnode && ((node.Piece != null) || (node.ItemSeeds != null)))
            {
                output.Add(node);
            }
            if (getchildren)
            {
                var cp = new Vector3L();
                for (int i = 0; i < 8; i++)
                {
                    cp.X = pos.X + (((i & 1) == 0) ? nhalfsize : halfsize);
                    cp.Y = pos.Y + (((i & 2) == 0) ? nhalfsize : halfsize);
                    cp.Z = pos.Z + (((i & 4) == 0) ? nhalfsize : halfsize);

					var cmin = cp - halfsize;
					var cmax = cp + halfsize;
					if ((cmin.X > max.X) || (cmax.X < min.X)) continue;
					if ((cmin.Y > max.Y) || (cmax.Y < min.Y)) continue;
					if ((cmin.Z > max.Z) || (cmax.Z < min.Z)) continue;

                    GetHDNodes(min, max, cp, halfsize, cdepth, node, output, cache);
                }
            }

        }
        public void GetHDNodes(in Vector3L min, in Vector3L max, List<SpaceNode> output, SpaceStreamingCache cache)
		{
            //get all HD nodes that are wholly or partially within the box
            //need to recurse from root node(s) since cache needs parent node

            if ((AllLeafNodes || ContiguousNodes) == false) return;//grid-type spaces can't (currently) do this

            GetHDNodes(min, max, Vector3L.Zero, MaxNodeSize, 0, null, output, cache);


			////TODO: handle like this for grid-type spaces (but use MaxNodeSize)
            //var mns2 = MinNodeSize * 2;
            //var smin = new Vector3L(min.X < 0 ? 1 : 0, min.Y < 0 ? 1 : 0, min.Z < 0 ? 1 : 0);
            //var smax = new Vector3L(max.X < 0 ? 1 : 0, max.Y < 0 ? 1 : 0, max.Z < 0 ? 1 : 0);
            //var nmin = (((min / mns2) - smin) * mns2) + MinNodeSize;
            //var nmax = (((max / mns2) - smax) * mns2) + MinNodeSize;
            //for (var x = nmin.X; x <= nmax.X; x += mns2)
            //{
            //	for (var y = nmin.Y; y <= nmax.Y; y += mns2)
            //	{
            //		for (var z = nmin.Z; z <= nmax.Z; z += mns2)
            //		{
            //			var seed = new Seed();
            //			seed.Position = new Vector3L(x, y, z);
            //			seed.Scale = MinNodeSize;
            //			seed.Parent = SeedHash;
            //			seed.Type = (long)Type;
            //		}
            //	}
            //}

        }

        public void GetNodeItems(SpaceNode node, ref Vector3L spos, HashSet<Entity> entities, List<SpaceItemRef> impostors)
		{
			if (node.ItemSeeds == null) return;
			if (node.ItemsData == null) return;

			//ensure node LOD piece and mesh

			//ensure any node items in range, and their pieces etc
			var n = node.ItemSeeds.Length;
			if ((node.Items == null) || (node.Items.Length != n))
			{
				node.Items = new Entity[n];
			}
            var offset = 0;
			for (int i = 0; i < n; i++)
			{
				var seed = node.ItemSeeds[i];
				var type = seed.SpaceType;
				var dist = seed.Position.RelativeTo(spos, 1.0f).Length();
				var item = BufferUtil.ReadStruct<SpaceItemBase>(node.ItemsData, offset);
				var diam = item.Radius * 2.0f;
				var adst = dist / diam;
				if (adst < SpaceTypes.GetEntityDetail(type))
				{
					var ent = node.Items[i];
					if (ent == null)
					{
						if ((int)type < 100) //SpaceType <100 is a subspace
						{
							ent = TryGetPinnedChildSpace(seed);
							if (ent == null)
							{
								ent = SpaceTypes.GetItemSpace(seed, this);
							}
						}
						else //TODO: create entities for non-spaces
						{ }
						node.Items[i] = ent;
					}
                    if (ent != null)
					{
                        entities.Add(ent);
					}
				}
				else if (adst < SpaceTypes.GetImpostorDetail(type))
				{
					node.ItemRefs[i].Distance = dist;
					impostors.Add(node.ItemRefs[i]);
				}
				offset += SpaceTypes.GetItemDataSize(type);
			}

        }

		public void GetObjects(ref Vector3L spos, HashSet<Entity> entities)
		{
            var maxApparentDist = 1000.0f;//TODO: make this a setting
            foreach (var obj in Objects)
            {
                var rad = obj.BoundingSphere.Radius;
                var dist = obj.Position64.RelativeTo(spos, 1.0f).Length();
                var adst = dist / Math.Max(1, rad);
                if (adst < maxApparentDist)
                {
                    if (obj is Space s)
                    {
                        s.EnsurePiece();
                    }
                    entities.Add(obj);
                }
            }
        }

        public bool CanEnterSubSpace(in Vector3L pos, Space space)
		{
			var uconv = MetersPerUnit * space.UnitsPerMeter;
            var relpos = pos.RelativeTo(space.Position64, uconv);
			var dist = relpos.Length();
            if (dist < space.EntryRadius)
            {
                var shape = space.Shape;
                switch (shape)
                {
                    case SpaceShape.Sphere: return true;
                    case SpaceShape.Belt:
                        if ((dist > (space.ShapeVar.Y * ExitDistScale)) && (dist < (space.ShapeVar.X * EntryDistScale)))
                        {
                            relpos = space.OrientationInv.Multiply(relpos);
                            return (Math.Abs(relpos.Y) < space.ShapeVar.Z);
                        }
                        break;
                }
            }
            return false;
        }
		public bool CanExitSpace(in Vector3L pos)
		{
            var dist = pos.DistanceTo(Vector3L.Zero, 1.0f);
            var disth = (long)dist;
            switch (Shape)
            {
                case SpaceShape.Sphere:
					return (dist > ExitRadius);
                case SpaceShape.Belt:
					return (disth > ExitShapeVar.X) || (disth < ExitShapeVar.Y) || (Math.Abs(pos.Y) > ExitShapeVar.Z);
            }
			return true;
        }

        public Space TryGetSubSpace(in Vector3L pos)
		{
			//### use this from main thread
			Space s = null;
			var ents = StreamEntities.ActiveSet;
			foreach (var e in ents)
			{
				var space = e as Space;
				if (space == null) continue;
				if (CanEnterSubSpace(pos, space))
				{
					s = space;
					break;
				}
			}
			if (s != null) return s;

			//var useroot = (AllLeafNodes || ContiguousNodes);
			//var curSize = useroot ? MaxNodeSize : MinNodeSize * 2;
			//var nodePos = useroot ? Vector3L.Zero : GetNodePos(ref pos, curSize);
			//return TryGetSubSpaceInNode(ref pos, ref nodePos, curSize, null);
			return null;
		}
		public Space TryGetSubSpace(in Seed seed)
		{
            //### use this from main thread
            var ents = StreamEntities.ActiveSet;
            foreach (var e in ents)
			{
                var space = e as Space;
                if (space == null) continue;
                if (space.Seed != seed) continue;
                return space;
            }
			var s = FindSubSpaceObject(seed);
			if (s != null) return s;
			s = TryGetPinnedChildSpace(seed);
			if (s != null) return s;
			return null;
        }
		public Zone TryGetZone(in Vector3L pos)
		{
			var zone = (Zone)null;
			if (AllZones != null)
			{
				foreach (var z in AllZones)
				{
					var d = z.Position64.RelativeTo(pos, MetersPerUnit);
					if (d.Length() < z.Size)
					{
						zone = z;
						break;
					}
				}
			}
			else
			{
				AllZones = new();
			}
			if (zone == null)
			{
				zone = CreateZone(pos);
				AllZones.Add(zone);
			}
			return zone;
		}



		public bool TryLeaveSpaceImmediate(Entity e)
		{
			//WARNING: ONLY use this in Player.Update, not safe for Level.Update!!
			//for use when teleporting. ignores space bounds etc and immediately moves the entity to the parent.
			if (e == null) return false;
            if (e is Space) return false;
            if (ParentSpace == null) return false;

			TransformToParent(e);
			var l = e as Level;
			if (l != null) l.Pinned = true;
            Remove(e);
			ParentSpace.Add(e, true);
            if (l != null) l.Pinned = false;

            return true;
        }
		public bool TryEnterSubSpaceImmediate(Entity e, in Seed seed)
		{
            //WARNING: ONLY use this in Player.Update, not safe for Level.Update!!
            //for use when teleporting. creates sub space if necessary
            if (e == null) return false;
            if (e is Space) return false;

			var childSpace = TryGetSubSpace(seed);
			if (childSpace == null)
			{
                childSpace = SpaceTypes.GetItemSpace(seed, this);				
            }
			if (childSpace == null) return false;

            PinChildSpace(childSpace);
            AddLevel(childSpace);

            TransformToChild(e, childSpace);
            var l = e as Level;
            if (l != null) l.Pinned = true;
            Remove(e);
            childSpace.Add(e, true);
            if (l != null) l.Pinned = false;

			return true;
		}

        private bool TryLeaveSpace(Entity e)
		{
			if (e is Space) return false;
			if (ParentSpace == null) return false;

			if (CanExitSpace(e.Position64) == false) return false;

            TransformToParent(e);

			//ParentSpace.Add(e, true);
			ParentSpace.EntitiesAddList.Add(e);

            return true;
        }
        private bool TryEnterSubSpace(Entity e)
		{
			if (e is Space) return false;

            //check if the entity is now in the bounds of a child space, push to child if inside
            var childSpace = TryGetSubSpace(e.Position64);
            if (childSpace == null) return false;

			PinChildSpace(childSpace);
			AddLevel(childSpace);

            TransformToChild(e, childSpace);

            childSpace.Add(e, true);

            return true;
        }
		private bool TryEnterZone(Entity e)
		{
            if (e is Space) return false;

			if (e is Ship ship)
			{
				if (ship.ThrustControl.LengthSquared() != 0) return false;
			}

			//check if the entity is moving slow enough and creating a zone at this location is possible,
			//or an existing zone already exists here
			var espdms = e.Velocity.Length() * MetersPerUnit;
			if (espdms > 100.0f) return false;//TODO: make this better - have space-specific threshold? or zone-specific

			var zone = TryGetZone(e.Position64);
			if (zone == null) return false;

			AddLevel(zone);

			TransformToChild(e, zone);

			zone.Add(e, true);

            return true;
		}

        private void TransformToParent(Entity e)
		{
            //transform position, orientation and velocity into parent space
            var convscale = (double)(MetersPerUnit * ParentSpace.UnitsPerMeter);
            var rel = e.Position64.RelativeTo(Vector3L.Zero, convscale);
            var newvel = (Orientation.Multiply(new Vector3D(e.Velocity)) * convscale) + new Vector3D(Velocity);
            e.Position64 = Position64 + new Vector3L(Orientation.Multiply(rel));
            e.Orientation = Quaternion.Normalize(Orientation * e.Orientation);
			e.OrientationInv = Quaternion.Inverse(e.Orientation);
            e.Velocity = newvel.ToVector3();
        }
        private void TransformToChild(Entity e, Level c)
		{
            //transform position, orientation and velocity into child space
			var cspace = c as Space;
            var convscale = (double)(MetersPerUnit * c.UnitsPerMeter);
            var rel = e.Position64.RelativeTo(c.Position64, convscale);
            var newvel = c.OrientationInv.Multiply(new Vector3D(e.Velocity - c.Velocity)) * convscale;
            var newvell = Vector3D.Length(newvel);
			if (double.IsNaN(newvell))
			{
				newvel = Vector3D.Zero;
			}
			else if ((cspace != null) && (newvell > (cspace.MaxVelocity * 20.0)))
			{
				//newvel = V3D(0.0); //too fast!!! stop!
				newvel = newvel * 0.001; //too fast!!! slow down?
			}
			e.Orientation = Quaternion.Normalize(c.OrientationInv * e.Orientation);
			e.OrientationInv = Quaternion.Inverse(e.Orientation);
			e.Velocity = newvel.ToVector3();
			if (c.Use64bitCoords)
			{
				e.Position64 = new Vector3L(c.OrientationInv.Multiply(rel));
				e.SetPosition(Vector3.Zero);
			}
			else
			{
				e.Position64 = Vector3L.Zero;
				e.SetPosition(c.OrientationInv.Multiply(rel).ToVector3());
			}
		}

		public Vector3L TransformToParent(in Vector3L p)
		{
			//transform a point into parent space
			if (ParentSpace == null) return p;
            var convscale = (double)(MetersPerUnit * ParentSpace.UnitsPerMeter);
            var rel = p.RelativeTo(Vector3L.Zero, convscale);
            return Position64 + new Vector3L(Orientation.Multiply(rel));
        }
		public Vector3L TransformToChild(in Vector3L p, Level c)
		{
            //transform a point into a child space
            if (c == null) return p;
            var convscale = (double)(MetersPerUnit * c.UnitsPerMeter);
            var rel = p.RelativeTo(c.Position64, convscale);
            return new Vector3L(c.OrientationInv.Multiply(rel));
        }


        public virtual void EnsurePiece() { }//for spaces that need their own streamed piece

		public virtual void UpdateLightSources() { }//for space entities that need lights updated

		public virtual void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
		{
			l1.Direction = Vector3.Normalize(pos.ToVector3());
			l1.Colour = new ColourF(1, 1, 1, 1);
			l1.ColourFiltered = l1.Colour;
			l1.ApparentSize = 0;
			l2.Direction = Vector3.Zero;
			l2.Colour = new ColourF(0, 0, 0, 0);
			l2.ColourFiltered = l2.Colour;
			l2.ApparentSize = 0;
		}


        public virtual Space FindSubSpaceObject(in Seed seed)//for spaces that have their own subspace lists
        {
            foreach (var obj in Objects)
            {
                if (obj is Space space)
                {
                    if (space.Seed == seed) return space;
                }
            }
            return null;
        }


		public virtual void ResolveCollisions(Ship ship, in Vector3 disp, float elapsed)
		{
			//find ship collisions in this space (terrain etc), and adjust ship position/velocity as a result.
			//to be handled by subclass as necessary.
		}

		public virtual Zone CreateZone(in Vector3L pos) //for spaces that need their own Zone subclass
		{
			return new Zone(this, pos);
		}


        private void PinChildSpace(Space s)
		{
			//call from main thread (could be already pinned)
			if (s == null) return;
			PinnedChildSpaces[s.Seed] = s;
		}
        private void UnpinChildSpace(Space s)
		{
			//call from main thread
			if (s == null) return;
			PinnedChildSpaces.TryRemove(s.Seed, out var es);
		}
        private Space TryGetPinnedChildSpace(in Seed seed)
		{
			//call from streaming thread (or main thread)
			PinnedChildSpaces.TryGetValue(seed, out var es);
			return es;
		}



    }

    public enum SpaceShape
	{
		Sphere = 0,
		Belt = 1,
	}
    public enum SpaceType : int
    {
		Player = -1,
		None = 0,
		Universe = 1,
		Galaxy = 10,
		Cluster = 100,
		Nebula = 200,
		Star = 30,
		AsteroidBelt = 40,
		Asteroid = 41,
		Planet = 50,
		PlanetRing = 51,
		Rock = 500,
		Orbit = 1000,
	}
	public static class SpaceTypes
	{
		public static float GetMetersPerUnit(SpaceType type)
		{
			switch (type)
			{
				case SpaceType.Universe: return 10000000000000000.0f;
				case SpaceType.Galaxy: return 10000.0f;
				case SpaceType.Cluster: return 10000.0f;
				case SpaceType.Nebula: return 10000.0f;
				case SpaceType.Star: return 1.0f;
				case SpaceType.AsteroidBelt: return 1.0f;
				case SpaceType.Asteroid: return 0.0001f;
				case SpaceType.Planet: return 0.0001f;
				case SpaceType.PlanetRing: return 0.0001f;
				default: return 0.0001f;
			}
		}
		public static long GetMinNodeSize(SpaceType type)
		{
			switch (type)
			{
				case SpaceType.Universe: return 10000000L;
				case SpaceType.Galaxy: return 100000000000000L;
				case SpaceType.Cluster: return 4000000000000L;
				case SpaceType.Nebula: return 10000000000L;
				case SpaceType.Star: return 10000000000L;
				case SpaceType.AsteroidBelt: return 4000000L;//4Mm
				case SpaceType.Asteroid: return 320000L;//32m
				case SpaceType.Planet: return 320000L;//32m
				case SpaceType.PlanetRing: return 320000L;//32m
				default: return 5120000L;
			}
		}
		public static long GetMaxNodeSize(SpaceType type, long spaceSize)
		{
			switch (type)
			{
				case SpaceType.Universe: return 320000000L;
				case SpaceType.Star: return 1280000000000L;
				case SpaceType.PlanetRing: return 40960000L;//4km
				case SpaceType.AsteroidBelt: return 512000000L;//512Mm
            }

            var minNodeSize = GetMinNodeSize(type);
			var minNodeCount = (ulong)(spaceSize / minNodeSize);
			var maxNodeBits = BitUtil.FindHighestBit(minNodeCount) + 1;
			var maxNodeSize = (1L << maxNodeBits) * minNodeSize;
            //long maxNodeSize = GetMinNodeSize(type);
            //while (maxNodeSize < spaceSize) maxNodeSize *= 2L;

			return maxNodeSize;
        }
        public static float GetMaxAcceleration(SpaceType type)
        {
            switch (type)
            {
                case SpaceType.Universe: return 10000000.0f;
                case SpaceType.Galaxy: return 1000000000000000.0f;
                case SpaceType.Cluster: return 1000000000000.0f;
                case SpaceType.Nebula: return 1000000000000.0f;
                case SpaceType.Star: return 1000000000000.0f;
                case SpaceType.AsteroidBelt: return 100000000000.0f;
                case SpaceType.Asteroid: return 1000000000.0f;
                case SpaceType.Planet: return 1000000000.0f;
                case SpaceType.PlanetRing: return 10000000000.0f;
                default: return 1000000000.0f;
            }
        }
        public static float GetMaxVelocity(SpaceType type)
        {
            switch (type)
            {
                case SpaceType.Universe: return 50000000.0f;
                case SpaceType.Galaxy: return 20000000000000000.0f;
                case SpaceType.Cluster: return 10000000000000000.0f;
                case SpaceType.Nebula: return 10000000000000000.0f;
                case SpaceType.Star: return 5000000000000000.0f;
                case SpaceType.AsteroidBelt: return 100000000000000.0f;
                case SpaceType.Asteroid: return 100000000000.0f;
                case SpaceType.Planet: return 500000000000.0f;
                case SpaceType.PlanetRing: return 100000000000000.0f;
                default: return 10000000.0f;
            }
        }
        public static float GetMinVelocity(SpaceType type)
        {
            switch (type)
            {
                case SpaceType.Universe: return 2000.0f;
                case SpaceType.Galaxy: return 200000000000.0f;
                case SpaceType.Cluster: return 10000.0f;
                case SpaceType.Nebula: return 10000.0f;
                case SpaceType.Star: return 10000.0f;
                case SpaceType.AsteroidBelt: return 10000.0f;
                case SpaceType.Asteroid: return 1000.0f;
                case SpaceType.Planet: return 1000.0f;
                case SpaceType.PlanetRing: return 10000.0f;
                default: return 10000.0f;
            }
        }
        public static float GetNodeDetail(SpaceType type)
        {
            //auto gs = SettingsManager::Graphics(); //TODO: use settings...
            switch (type)
            {
                case SpaceType.Universe: return 5.0f;
                case SpaceType.Galaxy: return 2.85f;
                case SpaceType.Cluster: return 4.0f;
                case SpaceType.Nebula: return 2.0f;
                case SpaceType.Star: return 2.0f;
                case SpaceType.AsteroidBelt: return 3.0f;
                case SpaceType.Asteroid: return 2.0f;
                case SpaceType.Planet: return 2.0f;
                case SpaceType.PlanetRing: return 2.0f;
                default: return 2.0f;
            }
        }
        public static float GetEntityDetail(SpaceType type)//max (dist/size) for streamed HD entities
        {
			switch (type)
			{
				case SpaceType.Galaxy: return 7.0f;
				case SpaceType.Nebula: return 3.0f;
				case SpaceType.Star: return 30.0f;
				default: return 3.0f;
			}
        }
        public static float GetImpostorDetail(SpaceType type)//max (dist/size) for impostors
        {
            switch (type)
            {
				case SpaceType.Galaxy: return 100.0f;
				case SpaceType.Nebula: return 100.0f;
                default: return 0.0f;
            }
        }
        public static float GetStreamUpdateDistance(SpaceType type) //this is in the space's units
		{
            switch (type)
            {
                case SpaceType.Universe: return 10000.0f;
                case SpaceType.Galaxy: return 10000000000000.0f;
                default: return 10000.0f;//TODO: improve this
            }
        }
		public static Vector4 GetPointFades(SpaceType type) //(dist/size) near fade begin/end, far fade begin/end
		{
			switch (type)
			{
				case SpaceType.Galaxy: return new Vector4(180, 200, 2000, 2500);
				case SpaceType.Star: return new Vector4(5, 30, 2000, 2500);
                default: return new Vector4(10, 20, 2000, 2500);
            }
		}
		public static int GetItemDataSize(SpaceType type)
		{
			switch (type)
			{
				case SpaceType.Galaxy: return BufferUtil.GetStructSize<GalaxyData>();
				case SpaceType.Cluster: return BufferUtil.GetStructSize<ClusterData>();
				case SpaceType.Nebula: return BufferUtil.GetStructSize<NebulaData>();
				case SpaceType.Star: return BufferUtil.GetStructSize<StarData>();
                case SpaceType.Planet: return BufferUtil.GetStructSize<PlanetData>();
                case SpaceType.PlanetRing: return BufferUtil.GetStructSize<PlanetRingData>();
                case SpaceType.Asteroid: return BufferUtil.GetStructSize<AsteroidData>();
                case SpaceType.AsteroidBelt: return BufferUtil.GetStructSize<AsteroidBeltData>();
                default: return 0;//BufferUtil.GetStructSize<SpaceItemBase>();
            }
		}
		public static void GetItemData(in Seed seed, byte[] data, int offset)
		{
			var type = seed.SpaceType;
			switch (type)
			{
				case SpaceType.Galaxy: Galaxy.Generate(seed, data, offset); break;
				case SpaceType.Cluster: Cluster.Generate(seed, data, offset); break;
				case SpaceType.Nebula: Nebula.Generate(seed, data, offset); break;
                case SpaceType.Star: StarSystem.Generate(seed, data, offset); break;
                case SpaceType.Planet: Planet.Generate(seed, data, offset); break;
                case SpaceType.PlanetRing: PlanetRing.Generate(seed, data, offset); break;
                case SpaceType.Asteroid: Asteroid.Generate(seed, data, offset); break;
                case SpaceType.AsteroidBelt: AsteroidBelt.Generate(seed, data, offset); break;
                default:
					break;
			}
		}
		public static Space GetItemSpace(in Seed seed, Space parent)
		{
			var type = seed.SpaceType;
            switch (type)
            {
                case SpaceType.Galaxy: return new Galaxy(parent, seed);
				case SpaceType.Star: return new StarSystem(parent, seed);
				case SpaceType.Planet: return new Planet(parent, seed);
				case SpaceType.PlanetRing: return new PlanetRing(parent, seed);
				case SpaceType.Asteroid: return new Asteroid(parent, seed);
				case SpaceType.AsteroidBelt: return new AsteroidBelt(parent, seed);
            }
			return null;
        }
        public static string GetItemDescription(in Seed seed)
		{
			var spaceType = seed.SpaceType;
            switch (spaceType)
            {
                case SpaceType.None: return "No information available.";
                case SpaceType.Player: return "A dangerous and unpredictable entity.";
                case SpaceType.Universe: return "Galaxia Procedural Universe";
            }

			var res = string.Empty;

            if (spaceType == SpaceType.Galaxy)
            {
				var galaxy = new GalaxyData();
                Galaxy.Generate(seed, ref galaxy);
                var diastr = SpaceUtils.FormatDistance(galaxy.Size.X * 2.0f * GetMetersPerUnit(SpaceType.Universe));
                res = GalaxyTypes.Format(galaxy.Type) + " Galaxy\nDiameter: " + diastr;
            }
            else if (spaceType == SpaceType.Star)
            {
                var starData = new StarData();
                StarSystem.Generate(seed, ref starData);
                var starInfo = new StarSeedInfo(seed.Scale);
                res = StarTypes.Format(starInfo.StarType, seed);
                if ((StarType)starData.SubType != StarType.None)
                {
                    res += " Binary\n(" + StarTypes.Format((StarType)starData.SubType, seed) + " companion)";
                }
                var diastr = SpaceUtils.FormatDistance(starData.StellarRadii.X * 2.0f);
                var msstr = SpaceUtils.FormatHugeMass(starData.Mass);//FormatMass(starData.Mass);//starData.Mass is in units 1e20kg!
                res += " System\nDiameter: " + diastr + "\nMass: " + msstr;
            }
            else if (spaceType == SpaceType.Cluster)
            {
                var cluster = new ClusterData();
                Cluster.Generate(seed, ref cluster);
                var cltype = (cluster.ClusterType < 0.5f) ? ClusterType.Open : ClusterType.Globular;
                var diastr = SpaceUtils.FormatDistance(cluster.Size.X * 2.0f * GetMetersPerUnit(SpaceType.Galaxy));
                res = ClusterTypes.Format(cltype, seed) + " Cluster\nDiameter: " + diastr;
            }
            else if (spaceType == SpaceType.Nebula)
            {
                var nebula = new NebulaData();
                Nebula.Generate(seed, ref nebula);
                var diastr = SpaceUtils.FormatDistance(nebula.Size.X * 2.0f * GetMetersPerUnit(SpaceType.Galaxy));
                res = "Nebula\nDiameter: " + diastr;
            }
            else if (spaceType == SpaceType.Planet)
            {
                var planet = new PlanetData();
                Planet.Generate(seed, ref planet);
                var planetSeed = new PlanetSeed(seed);
                var tstr = planetSeed.GetPlanetTypeName();
                var diastr = SpaceUtils.FormatDistance(planet.TerrainOuterRad * 2.0f);
                var smstr = SpaceUtils.FormatDistance(planetSeed.SemiMajor);
                var msstr = SpaceUtils.FormatMass(planetSeed.Mass);
                var dystr = SpaceUtils.FormatTime(planet.RotationPeriod);
                //var yrstr = SpaceUtils.FormatTime(pthing->Orbit.Period);
                res = tstr + "\nDiameter: " + diastr + "\nMass: " + msstr + "\nSemiMajor: " + smstr + "\nDay: " + dystr /*+ "\nYear: " + yrstr*/;
            }
            else if (spaceType == SpaceType.PlanetRing)
            {
                var planetRingSeed = new PlanetRingSeed(seed);
                var sminstr = SpaceUtils.FormatDistance(planetRingSeed.SemiMajorMin);
                var smaxstr = SpaceUtils.FormatDistance(planetRingSeed.SemiMajorMax);
                res = "Planet Ring\nSemiMajor Min: " + sminstr + "\nSemiMajor Max: " + smaxstr;
            }
            else if (spaceType == SpaceType.AsteroidBelt)
            {
                var asteroidBeltSeed = new AsteroidBeltSeed(seed);
                var sminstr = SpaceUtils.FormatDistance(asteroidBeltSeed.SemiMajorMin);
                var smaxstr = SpaceUtils.FormatDistance(asteroidBeltSeed.SemiMajorMax);
                res = "Asteroid Belt\nSemiMajor Min: " + sminstr + "\nSemiMajor Max: " + smaxstr;
            }
            else if (spaceType == SpaceType.Asteroid)
            {
                var asteroid = new AsteroidData();
                Asteroid.Generate(seed, ref asteroid);
                var diastr = SpaceUtils.FormatDistance(asteroid.Size.X * 2.0f * GetMetersPerUnit(SpaceType.AsteroidBelt));
                var msstr = SpaceUtils.FormatMass(asteroid.Mass);
                res = "Asteroid\nDiameter: " + diastr + "\nMass: " + msstr;
            }
            else
            {
                res = "No information available.";
            }
            return res;
        }
		public static string GetItemName(in Seed seed)
		{
			switch (seed.SpaceType)
			{
				case SpaceType.None: return "Unknown";
				case SpaceType.Player: return "Player";
				case SpaceType.Universe: return "Galaxia Procedural Universe";
				case SpaceType.Galaxy:
					if (seed == Galaxy.MilkyWaySeed) return "Malkyywi Galaxy";
					break;
			}
			const string symbols = "- '";
			const string numbers = "0123456789";
			const string alphaUpper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
			const string alphaLower = "abcdefghijklmnopqrstuvwxyz";
			const string vowels = "aeiou";
			const string consonants = "bcdfghjklnmpqrstvwxyz";
			var res = new StringBuilder();
			var rnd = new Rand(seed);
			var regNoChance = 0.1f;
			var isring = false;
			var isbelt = false;
			switch (seed.SpaceType)
			{
				case SpaceType.Galaxy:
				case SpaceType.Cluster:
				case SpaceType.Nebula:
				case SpaceType.Star:
					regNoChance = 0.5f;
					break;
				case SpaceType.PlanetRing: isring = true; break;
				case SpaceType.AsteroidBelt: isbelt = true; break;
			}
			var r0 = rnd.NextFloat();
			if (r0 < regNoChance)
			{
                var appendType = (rnd.NextFloat() < ((isring || isbelt) ? 0.9f : 0.3f));
				if (appendType)
				{
					if (isring) res.Append("Ring ");
					if (isbelt) res.Append("Belt ");
				}
				//generate a "registration number" eg. ABC-1234 or DE-12J-37 
				var n0 = (int)rnd.NextFloat(1.5f, 4.1f);
				var n1 = (int)rnd.NextFloat(1.1f, 4.1f);
				var b0 = (rnd.NextFloat() < 0.2f);
				for (int i = 0; i < n0; i++)
				{
					var c0 = ((int)rnd.NextFloat(0.0f, 27000.0f)) % 26;
					res.Append(alphaUpper[c0]);
				}
				res.Append(symbols[0]);
				for (int i = 0; i < n1; i++)
				{
					var alpha = (rnd.NextFloat() < 0.05f);
					if (alpha)
					{
						var upper = (rnd.NextFloat() < 0.5f);
						var c0 = ((int)rnd.NextFloat(0.0f, 27000.0f)) % 26;
						res.Append(upper ? alphaUpper[c0] : alphaLower[c0]);
					}
					else
					{
						var c0 = ((int)rnd.NextFloat(0.0f, 10000.0f)) % 10;
						res.Append(numbers[c0]);
					}
				}
				if (b0)
				{
					res.Append(symbols[0]);
					var n2 = (int)rnd.NextFloat(1.1f, 3.1f);
					for (int i = 0; i < n2; i++)
					{
						var alpha = (rnd.NextFloat() < 0.05f);
						if (alpha)
						{
							var upper = (rnd.NextFloat() < 0.5f);
							var c0 = ((int)rnd.NextFloat(0.0f, 27000.0f)) % 26;
							res.Append(upper ? alphaUpper[c0] : alphaLower[c0]);
						}
						else
						{
							int c0 = ((int)rnd.NextFloat(0.0f, 10000.0f)) % 10;
							res.Append(numbers[c0]);
						}
					}

				}
			}
			else
			{
				//generate an english-like name
				var length = (int)rnd.NextFloat(2.95f, 11.1f);
				var appendType = (rnd.NextFloat() < ((isring || isbelt) ? 0.9f : 0.3f));
				var hyphen = (rnd.NextFloat() < 0.015f);
				var apostr = (rnd.NextFloat() < 0.015f);
				var space = (rnd.NextFloat() < 0.015f);
				var wasVowel = false;
				var lastc = 0;
				for (int i = 0; i < length; i++)
				{
					if (i == 0)
					{
						var c0 = ((int)rnd.NextFloat(0.0f, 27000.0f)) % 26;
						res.Append(alphaUpper[c0]);
						wasVowel = isVowel(c0);
						lastc = c0;
					}
					else
					{
						if (lastc == 16)//Q
						{
							res.Append(alphaLower[20]);//u
							lastc = 20;
							wasVowel = true;
						}

						bool useVowel = (rnd.NextFloat() < (wasVowel ? 0.1f : 0.7f));
						if (useVowel)
						{
							var c0 = ((int)rnd.NextFloat(0.0f, 5000.0f)) % 5;
							res.Append(vowels[c0]);
							wasVowel = true;
							lastc = vowelinds[c0];
						}
						else
						{
							var c0 = ((int)rnd.NextFloat(0.0f, 21000.0f)) % 21;
							res.Append(consonants[c0]);
							wasVowel = false;
							lastc = consoinds[c0];
						}

						if (hyphen && (rnd.NextFloat() < 0.2f))
						{
							res.Append(symbols[0]);

							if (rnd.NextFloat() < 0.98f) 
							{
								hyphen = false;
							}
							if (i > (length - 2))
							{
								i -= (int)rnd.NextFloat(1.95f, 7.1f);
								hyphen = false;//just to stop this going out of control
							}
						}
						if (space && (rnd.NextFloat() < 0.2f))
						{
							res.Append(symbols[1]);

							var c0 = ((int)rnd.NextFloat(0.0f, 27000.0f)) % 26;
							res.Append(alphaUpper[c0]);
							wasVowel = isVowel(c0);
							lastc = c0;

							if (rnd.NextFloat() < 0.98f)
							{
								space = false;
							}
							if (i > (length - 3))
							{
								i -= (int)rnd.NextFloat(2.95f, 7.1f);
								if (i <= 0) i = 1;//makes sure not to put a random capital in...
								space = false;//just to stop this going out of control
							}
						}
						if (apostr && (rnd.NextFloat() < 0.2f))
						{
							res.Append(symbols[2]);

							if (rnd.NextFloat() < 0.98f)
							{
								apostr = false;
							}
							if (i > (length - 2))
							{
								i -= (int)rnd.NextFloat(1.95f, 4.1f);
								apostr = false;//just to stop this going out of control
							}
						}
					}
				}
				if (appendType)
				{
					switch (seed.SpaceType)
					{
						case SpaceType.Galaxy: res.Append(" Galaxy"); break;
						case SpaceType.Cluster: res.Append(" Cluster"); break;
						case SpaceType.Nebula: res.Append(" Nebula"); break;
						case SpaceType.AsteroidBelt: res.Append(" Belt"); break;
						case SpaceType.PlanetRing: res.Append(" Ring"); break;
						case SpaceType.Rock: res.Append(" Rock"); break;
					}
				}
			}

			return res.ToString();
		}
		public static string GetZoneName(SpaceType type)
		{
            switch (type)
            {
                case SpaceType.Universe: return "Intergalactic Void";
                case SpaceType.Galaxy: return "Interstellar Void";
                case SpaceType.Star: return "Interplanetary Void";
				default: return "Unknown Location";
            }
        }


        //required for GetItemName
        private static readonly int[] vowelinds = { 0, 4, 8, 14, 20 };
        private static readonly int[] consoinds = { 1, 2, 3, 5, 6, 7, 9, 10, 11, 12, 13, 15, 16, 17, 18, 19, 21, 22, 23, 24, 25 };
        private static bool isVowel(int c)
        {
            switch (c)
            {
                case 0: //A
                case 4: //E
                case 8: //I
                case 14://O
                case 20://U
                    return true;
            }
            return false;
        }
    }
	public static class SpacePieces
	{

        public static Piece _PointsPiece1;
        public static Piece _PointsPiece2;
        public static Piece _PointsPiece3;
        public static Piece GetPointsPiece(SpaceType type)
        {
            if (_PointsPiece1 == null)
            {
                Piece makePiece(ShaderBucket b)
                {
                    var q = Shape.CreateQuad();
                    var p = new Piece(q, 1e30f);
                    q.Shader = GalaxiaShaders.Get<PointsShader>();
                    q.SetShaderBucket(b);
                    return p;
                }
                _PointsPiece1 = makePiece(ShaderBucket.Galactic1);
                _PointsPiece2 = makePiece(ShaderBucket.Galactic2);
                _PointsPiece3 = makePiece(ShaderBucket.Galactic3);
            }
            switch (type)
            {
                case SpaceType.Universe: return _PointsPiece1;
                case SpaceType.Galaxy: return _PointsPiece2;
                default: return _PointsPiece3;
            }
        }


        public static Piece _ImpostorPiece1;
        public static Piece _ImpostorPiece2;
        public static Piece _ImpostorPiece3;
        public static Piece GetImpostorPiece(SpaceType type)
        {
            if (_ImpostorPiece1 == null)
            {
                _ImpostorPiece1 = new ImpostorPiece(ShaderBucket.Galactic1);
                _ImpostorPiece2 = new ImpostorPiece(ShaderBucket.Galactic2);
                _ImpostorPiece3 = new ImpostorPiece(ShaderBucket.Galactic3);
            }
            switch (type)
            {
                case SpaceType.Universe: return _ImpostorPiece1;
                case SpaceType.Galaxy: return _ImpostorPiece2;
                default: return _ImpostorPiece3;
            }
        }


    }


    public class SpaceStreamingCache : StreamingCache
	{
		public Space Owner;
		private Dictionary<Seed, SpaceNode> Nodes = new Dictionary<Seed, SpaceNode>();
		private List<Seed> RemoveNodes = new List<Seed>();

		public SpaceStreamingCache(Space owner)
		{
			Owner = owner;
		}

		public override void BeginFrame()
		{
			base.BeginFrame();
			//RemoveOldItems(Nodes, RemoveNodes);
            RemoveNodes.Clear();
            var dict = Nodes;
            foreach (var kvp in dict)
            {
                var item = kvp.Value;
                if ((CurrentFrame - item.LastUseFrame) > CacheFrameCount)
                {
                    RemoveNodes.Add(kvp.Key);
                }
            }
            foreach (var remitem in RemoveNodes)
            {
                var dr = dict[remitem];
				if (dr != null)
				{
					dr.ItemSeeds = null;
					dr.ItemsData = null;
					dr.Items = null;//does this help?
					//dr.Object = null;
				}
                dict.Remove(remitem);
            }
        }

        public SpaceNode GetSpaceNode(in Seed seed, SpaceNode parentNode, Space space)
        {
            if (!Nodes.TryGetValue(seed, out var node))
            {
                node = new SpaceNode(seed, space, parentNode);
				space.InitNode(node);
				if (space.ParentSpace == Owner)
				{
					node.ConvertToLodNode(space);
				}
                Nodes[seed] = node;
            }
            node.LastUseFrame = CurrentFrame;
            return node;
        }
	}



    public class SpaceNode : Entity
    {
        public Seed Seed;
		public Space Space;
		public SpaceNode ParentNode;
		public long Size;//in owner units
        public long LastUseFrame;//for caching purposes
        public Seed[] ItemSeeds;
		public byte[] ItemsData;
        public Entity[] Items;
		public SpaceItemRef[] ItemRefs;
		public float ApparentDist;//for StreamingPosition  (dist / size)
		public bool IsLeaf;
		public bool IsLod;
		public bool IsLodMovable;
		public Vector3 EdgeFactorsP;//positive direction for each axis
		public Vector3 EdgeFactorsN;//negative direction
        public Vector3 EdgeFactorsPRender;//render synced versions of above
        public Vector3 EdgeFactorsNRender;
		public bool StreamRequestRenderSync;//signal to the main thread to request a render thread sync
		public bool UpdateRequestRenderSync;//signal to the render thread to request a render thread sync

        public SpaceNode(in Seed seed, Space space, SpaceNode parent)
		{
			Seed = seed;
			Space = space;
			ParentNode = parent;
			Size = seed.Scale;
			Position64 = seed.Position;
			Level = space;
		}

		public void CreateItemsData()
		{
			if (ItemSeeds == null) return;
			var count = ItemSeeds.Length;
			var datasize = 0;
			for (int i = 0; i < count; i++)
			{
				datasize += SpaceTypes.GetItemDataSize(ItemSeeds[i].SpaceType);
			}

			var batch = new EntityBatch(this);
			batch.InstanceLayout = 3;
			batch.InstanceCount = count;
			var pointstructsize = batch.StructureSize;
			var pointdatasize = count * pointstructsize;
            var pointdata = new byte[pointdatasize];
			var data = new byte[datasize];
			var refs = new SpaceItemRef[count];
            var offset = 0;
            for (int i = 0; i < count; i++)
            {
				var spacetype = ItemSeeds[i].SpaceType;
				SpaceTypes.GetItemData(ItemSeeds[i], data, offset);//procedurally generates the required data for this item
				var itemBase = BufferUtil.ReadStruct<SpaceItemBase>(data, offset);
				var itemPoint = new PointsShaderInstance();
				itemPoint.Position = new Vector4(itemBase.Seed.Position.RelativeTo(Seed.Position, 1.0f), 0.0f);
				itemPoint.Extents = new Vector4(new Vector2(itemBase.PointSize), 0.0f, 0.0f);
				itemPoint.Colour = itemBase.PointColour;
				itemPoint.Colour.W = itemBase.PointShine;
				itemPoint.Fades = SpaceTypes.GetPointFades(spacetype);
                BufferUtil.WriteStruct(pointdata, i * pointstructsize, ref itemPoint);
				refs[i] = new SpaceItemRef() { Node = this, Index = i, Offset = offset };
                offset += SpaceTypes.GetItemDataSize(spacetype);
            }
			ItemsData = data;
			ItemRefs = refs;
			batch.Data = pointdata;
			SetBatch(batch);

            Piece = SpacePieces.GetPointsPiece(Seed.SpaceType);//quad mesh with points shader

        }

		public void ConvertToLodNode(Space fromSpace)
		{
			var pspace = fromSpace.ParentSpace;
			if (pspace == null) return;
			if (IsLod) return;
			IsLod = true;
			IsLodMovable = fromSpace.Movable;
			Position64 = fromSpace.TransformToParent(Position64);
			Orientation = fromSpace.Orientation;
			OrientationInv = fromSpace.OrientationInv;
            var sconv = fromSpace.MetersPerUnit * pspace.UnitsPerMeter;
			Size = (long)(Size * (double)sconv);
			var pointdata = Batch?.Data;
			if (pointdata != null)
			{
				var pointstructsize = Batch.StructureSize;
				var count = ItemSeeds.Length;
				for (int i = 0; i < count; i++)
				{
					var offset = i * pointstructsize;
					var itemPoint = BufferUtil.ReadStruct<PointsShaderInstance>(pointdata, offset);
					itemPoint.Position *= sconv;
					itemPoint.Extents *= sconv;
					BufferUtil.WriteStruct(pointdata, offset, ref itemPoint);
				}
			}
			else
			{
				Scale = new Vector3(sconv);
			}
			UpdateWorldTransform();
        }

		public void CalcEdgeFactors(ref Vector3D spos)
		{
			//for voxel/contiguous hierarchies, used to fix gaps in the mesh where different lod levels meet
			//for each direction +/- x/y/z indicates whether the adjacent cell is a parent lod of the current level
			//(ie is the depth of each adjacent cell less than this node's depth?)

			EdgeFactorsP.X = CalcEdgeFactor(ref spos, new Vector3L(1, 0, 0));
			EdgeFactorsP.Y = CalcEdgeFactor(ref spos, new Vector3L(0, 1, 0));
			EdgeFactorsP.Z = CalcEdgeFactor(ref spos, new Vector3L(0, 0, 1));
			EdgeFactorsN.X = CalcEdgeFactor(ref spos, new Vector3L(-1, 0, 0));
			EdgeFactorsN.Y = CalcEdgeFactor(ref spos, new Vector3L(0, -1, 0));
			EdgeFactorsN.Z = CalcEdgeFactor(ref spos, new Vector3L(0, 0, -1));

			StreamRequestRenderSync = true;
		}
		public void CalcEdgeFactors(ref Vector3L spos)
		{
			var sposd = spos.ToVector3D();
			CalcEdgeFactors(ref sposd);
		}
		private float CalcEdgeFactor(ref Vector3D spos, in Vector3L dir)
		{
			//(return 1 if neighbour is parent level, or 0 if neighbour is same level or higher detail level)
			//if the adjacent node has the same parent, return 0 (node will be at same lod level as this one)
			//otherwise, get the parent node in that direction and if that is split, return 0, else return 1

			if (ParentNode == null) return 0;
			var nd = Space.NodeDetail;
			var siz = Seed.Scale;
			var apos = Seed.Position + (dir * (siz * 2));//adjacent pos for this dir
			var ppos = ParentNode.Seed.Position;
			var psiz = ParentNode.Seed.Scale;
			var pmin = ppos - psiz;
			var pmax = ppos + psiz;
			if ((dir.X != 0) && (apos.X > pmin.X) && (apos.X < pmax.X)) return 0;//is apos within the same parent?
			if ((dir.Y != 0) && (apos.Y > pmin.Y) && (apos.Y < pmax.Y)) return 0;
			if ((dir.Z != 0) && (apos.Z > pmin.Z) && (apos.Z < pmax.Z)) return 0;
			var bpos = ppos + (dir * (siz * 4));//adjacent parent pos for this dir
            var c = (bpos.ToVector3D() - spos).ToVector3();
            var rad = siz * 2 * 1.732050808f;//parent radius
            var cl = c.Length();
            var ad = (rad <= 0) ? nd : cl / rad;
			var inrange = (ad <= nd);// || (depth < LodNodesDepthMin);//TODO: how to handle the min depth here?
            return inrange ? 0 : 1;
		}

        public override void RenderThreadSync()
        {
			EdgeFactorsPRender = EdgeFactorsP;
			EdgeFactorsNRender = EdgeFactorsN;
        }

        public override string ToString()
		{
			var ec = (ItemSeeds != null) ? ItemSeeds.Length : 0;
			return $"{Seed} ({ec} items)";
		}


	}

	public struct SpaceItemBase
	{
		public Seed Seed;
		public Quaternion Orientation;
		public ColourF PointColour;
		public float PointShine;
		public float PointSize;
		public float Radius;
		public float SpaceSize;
	}
	public struct SpaceItemRef
	{
		public SpaceNode Node;
		public int Index;
		public int Offset;
		public float Distance;
	}

	public struct SpaceLightSource
	{
		public Vector3 Direction;
		public ColourF Colour;
		public ColourF ColourFiltered;//includes adjustments from eclipses, planet atmospheres etc
		public float ApparentSize;//apparent radius of the light source
	}



	public class SpacePointer
	{
		public List<Seed> SpaceSeeds; //space seeds from inner to outer
		public Seed ItemSeed; //target item's seed
		public Vector3L Position; //for entities when position differs from seed pos
		public Quaternion Orientation; //also for entities
        public float Radius; //entities can have radius different to seed scale
        public bool IsEntity; //whether or not this is a pointer to an entity
        public bool HasValue; //whether or not this pointer currently has a value


		public SpacePointer() { }
        public SpacePointer(Space space, in Seed seed)
		{
            SetSpace(space);
			ItemSeed = seed;
			Position = default;
            Orientation = default;
            Radius = 0;
            IsEntity = false;
            HasValue = true;
        }
		public SpacePointer(Level level, Entity e)
		{
			if (level is Zone zone)
			{
				//for this version, ignore the zone and just project the entity's transform into the parent space
				SetSpace(zone.ParentSpace);
                Position = zone.TransformToParent(e?.Position ?? default);
                Orientation = zone.Orientation * (e?.Orientation ?? Quaternion.Identity);
            }
            else
			{
                SetSpace(level as Space);
                Position = e?.Position64 ?? default;
				Orientation = e?.Orientation ?? Quaternion.Identity;
            }
            ItemSeed = default;
            Radius = e?.BoundingSphere.Radius ?? 0;
            IsEntity = true;
            HasValue = true;
        }

        public void Clear()
		{
			SpaceSeeds = null;
			ItemSeed = default;
			Position = default;
			Orientation = default;
			Radius = 0;
			IsEntity = false;
			HasValue = false;
		}
		public void SetSpace(Space space)
		{
			if (SpaceSeeds == null)
			{
				var sc = 0;
				var sp = space;
				while (sp?.ParentSpace != null)//don't include the universe seed
				{
					sc++;
					sp = sp.ParentSpace;
				}
				SpaceSeeds = new(sc);
			}
			else
			{
				SpaceSeeds.Clear();
			}
			var s = space;
			while (s?.ParentSpace != null)
			{
				SpaceSeeds.Add(s.Seed);
				s = s.ParentSpace;
            }
		}
		public void Update(Entity e)
		{
			if (e != null)
			{
                Position = e.Position64;
				Orientation = e.Orientation;
                Radius = e.BoundingSphere.Radius;
            }
        }

		public static SpacePointer Parse(string str)
		{
			if (string.IsNullOrEmpty(str)) return null;
			var sso = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
            var parts = str.Split(';', sso);
			if (parts.Length < 5) return null;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            var p = new SpacePointer();
			var posparts = parts[0].Split(',', sso);
			if (posparts.Length == 3)
			{
				long.TryParse(posparts[0], c, out p.Position.X);
				long.TryParse(posparts[1], c, out p.Position.Y);
				long.TryParse(posparts[2], c, out p.Position.Z);
			}
            var oriparts = parts[1].Split(',', sso);
			if (oriparts.Length == 4)
			{
				p.Orientation.X = FloatUtil.Parse(oriparts[0]);
				p.Orientation.Y = FloatUtil.Parse(oriparts[1]);
				p.Orientation.Z = FloatUtil.Parse(oriparts[2]);
				p.Orientation.W = FloatUtil.Parse(oriparts[3]);
			}
            p.Radius = FloatUtil.Parse(parts[2]);
			p.IsEntity = parts[3] == "1";
			p.ItemSeed = Seed.Parse(parts[4]);
			var sc = parts.Length - 5;
			if (sc > 0)
			{
				p.SpaceSeeds = new(sc);
				for (int i = 5; i < parts.Length; i++)
				{
					p.SpaceSeeds.Add(Seed.Parse(parts[i]));
				}
			}
			p.HasValue = true;
            return p;
		}
		public string SerialString()
		{
            var c = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
			sb.AppendFormat(c, "{0},{1},{2};{3},{4},{5},{6};{7};", 
				Position.X, 
				Position.Y, 
				Position.Z, 
				Orientation.X,
				Orientation.Y,
				Orientation.Z,
				Orientation.W,
				FloatUtil.ToString(Radius));
			sb.Append(IsEntity ? "1;" : "0;");
			sb.Append(ItemSeed.SerialString());
			sb.Append(";");
			if (SpaceSeeds != null)
			{
				foreach (var seed in SpaceSeeds)
				{
					sb.Append(seed.SerialString());
					sb.Append(";");
				}
			}
			var str = sb.ToString();
			return str;
		}

    }




    public static class SpaceUtils
	{

        public static ColourF TemperatureColour(float temp, float cmult)
        {
            //black body colour temperature curve...
            var colour = new ColourF();
            var tp = temp * 0.01f;
            if (temp <= 6600.0f)
            {
                colour.Red = 1.0f;
                colour.Green = Math.Min(Math.Max(0.390081f * MathF.Log(Math.Max(tp, 1.0f)) - 0.631841f, /*0.001f*/0.0f), 1.0f);
                colour.Blue = Math.Min(Math.Max(0.543206f * MathF.Log(Math.Max(tp - 10.0f, 1.0f)) - 1.196254f, /*0.001f*/0.0f), 1.0f);
            }
            else
            {
                colour.Red = Math.Min(Math.Max(MathF.Pow(tp - 60.0f, -0.133204f) * 1.292936f, 0.0f), 1.0f);
                colour.Green = Math.Min(Math.Max(MathF.Pow(tp - 60.0f, -0.075514f) * 1.129890f, 0.0f), 1.0f);
                colour.Blue = 1.0f;
            }
            colour.Red *= cmult;
            colour.Green *= cmult;
            colour.Blue *= cmult;
            colour.Alpha = 1.0f;
            return colour;
        }



        public static string FormatDistance(float d)
        {
            const float au = 149600000000.0f;
            const float c = 299792458.0f;
            const float cd = c * 3600.0f * 24.0f;
            const float cy = cd * 365.0f;
            const float cmy = cy * 1000000.0f;
            var ad = Math.Abs(d);
            if (ad == 0.0f) return string.Format("{0:F1} m", d);
            if (ad < 0.000000001f) return string.Format("{0:F1} pm", d * 1000000000000.0f);
            if (ad < 0.000001f) return string.Format("{0:F1} nm", d * 1000000000.0f);
            if (ad < 0.001f) return string.Format("{0:F1} µm", d * 1000000.0f);
            if (ad < 0.1f) return string.Format("{0:F1} mm", d * 1000.0f);
            if (ad < 1000.0f) return string.Format("{0:F1} m", d);
            if (ad < 1000000.0f) return string.Format("{0:F1} km", d * 0.001f);
            if (ad < 1000000000.0f) return string.Format("{0:F1} Mm", d * 0.000001f);
            if (ad < (au * 0.1f)) return string.Format("{0:F1} ls", d / c);
            if (ad < au) return string.Format("{0:F2} au", d / au);
            if (ad < cd) return string.Format("{0:F1} au", d / au);
            if (ad < cy) return string.Format("{0:F1} ld", d / cd);
            if (ad < cmy) return string.Format("{0:F1} ly", d / cy);
            return string.Format("{0:F1} Mly", d / cmy);
        }
        public static string FormatVelocity(float v)
        {
            const float c = 299792458.0f;
            const float cd = c * 3600.0f * 24.0f;
            const float cy = cd * 365.0f;
            const float cmy = cy * 1000000.0f;
            var av = Math.Abs(v);
            if (av == 0.0f) return string.Format("{0:F1} m/s", v);
            if (av < 0.000000001f) return string.Format("{0:F1} pm/s", v * 1000000000000.0f);
            if (av < 0.000001f) return string.Format("{0:F1} nm/s", v * 1000000000.0f);
            if (av < 0.001f) return string.Format("{0:F1} µm/s", v * 1000000.0f);
            if (av < 0.1f) return string.Format("{0:F1} mm/s", v * 1000.0f);
            if (av < 1000.0f) return string.Format("{0:F1} m/s", v);
            if (av < 1000000.0f) return string.Format("{0:F1} km/s", v * 0.001f);
            if (av < 1000000000.0f) return string.Format("{0:F1} Mm/s", v * 0.000001f);
            if (av < cd) return string.Format("{0:F1} c", v / c);
            if (av < cy) return string.Format("{0:F1} ld/s", v / cd);
            if (av < cmy) return string.Format("{0:F1} ly/s", v / cy);
            return string.Format("{0:F1} Mly/s", v / cmy);
        }
        public static string FormatAcceleration(float a)
        {
            const float c = 299792458.0f;
            const float cd = c * 3600.0f * 24.0f;
            const float cy = cd * 365.0f;
            const float cmy = cy * 1000000.0f;
            var av = Math.Abs(a);
            if (av == 0.0f) return string.Format("{0:F1} m/s²", a);
            if (av < 0.000000001f) return string.Format("{0:F1} pm/s²", a * 1000000000000.0f);
            if (av < 0.000001f) return string.Format("{0:F1} nm/s²", a * 1000000000.0f);
            if (av < 0.001f) return string.Format("{0:F1} µm/s²", a * 1000000.0f);
            if (av < 0.1f) return string.Format("{0:F1} mm/s²", a * 1000.0f);
            if (av < 1000.0f) return string.Format("{0:F1} m/s²", a);
            if (av < 1000000.0f) return string.Format("{0:F1} km/s²", a * 0.001f);
            if (av < 1000000000.0f) return string.Format("{0:F1} Mm/s²", a * 0.000001f);
            if (av < cd) return string.Format("{0:F1} c/s", a / c);
            if (av < cy) return string.Format("{0:F1} ld/s²", a / cd);
            if (av < cmy) return string.Format("{0:F1} ly/s²", a / cy);
            return string.Format("{0:F1} Mly/s²", a / cmy);
        }
        public static string FormatTime(float t)
        {
            const float minute = 60.0f;
            const float hour = minute * 60.0f;
            const float eday = hour * 24.0f;
            const float eyear = eday * 365.0f;
            var at = Math.Abs(t);
            if (at == 0.0f) return string.Format("{0:F1} s", t);
            if (at < 0.000000001f) return string.Format("{0:F1} ps", t * 1000000000000.0f);
            if (at < 0.000001f) return string.Format("{0:F1} ns", t * 1000000000.0f);
            if (at < 0.001f) return string.Format("{0:F1} µs", t * 1000000.0f);
            if (at < 0.1f) return string.Format("{0:F1} ms", t * 1000.0f);
            if (at < minute) return string.Format("{0:F1} sec", t);
            if (at < hour) return string.Format("{0:F0} min {1:F0} sec", MathF.Floor(t / minute), t - MathF.Floor(t / minute));
            if (at < (eday * 10.0f)) return string.Format("{0:F1} hours", t / hour);
            if (at < eyear) return string.Format("{0:F1} Earth days", t / eday);
            return string.Format("{0:F1} Earth years", t / eyear);
        }
        public static string FormatMass(float m)
        {
            const float tonne = 1000.0f;
            const float ktonne = 1000000.0f;
            const float mtonne = 1000000000.0f;
            const float gtonne = 1000000000000.0f;
            const float pmass = 1.303e22f;    //Pluto mass
            const float emass = 5.97219e24f; //Earth mass
            const float jmass = 1.8986e27f;  //Jupiter mass
            const float smass = 1.98855e30f; //Solar mass
            var am = Math.Abs(m);
            if (am == 0.0f) return string.Format("{0:F1} kg", m);
            if (am < 0.000000001f) return string.Format("{0:F1} ng", m * 1000000000000.0f);
            if (am < 0.000001f) return string.Format("{0:F1} µg", m * 1000000000.0f);
            if (am < 0.001f) return string.Format("{0:F1} mg", m * 1000000.0f);
            if (am < 0.1f) return string.Format("{0:F1} g", m * 1000.0f);
            if (am < tonne) return string.Format("{0:F1} kg", m);
            if (am < ktonne) return string.Format("{0:F1} t", m / tonne);
            if (am < mtonne) return string.Format("{0:F1} kt", m / ktonne);
            if (am < gtonne) return string.Format("{0:F1} Mt", m / mtonne);
            if (am < pmass * 0.01f) return string.Format("{0:F1} Gt", m / gtonne);
            if (am < emass * 0.01f) return string.Format("{0:F3}x Pluto", m / pmass);
            if (am < jmass * 0.1f) return string.Format("{0:F3}x Earth", m / emass);
            if (am < smass * 0.1f) return string.Format("{0:F3}x Jupiter", m / jmass);
            return string.Format("{0:F2}x Sol", m / smass);
        }
        public static string FormatHugeMass(float m)
        {
            //for things like supermassive black holes.
            //m should be in units of 1e20 kg
            const float smass = 1.98855e10f; //Solar mass
            var s = m / smass;
            if (s >= 100.0f) return string.Format("{0:F0}x Sol", s);
            if (s >= 10.0f) return string.Format("{0:F1}x Sol", s);
            if (s >= 1.0f) return string.Format("{0:F2}x Sol", s);
            return string.Format("{0:F3}x Sol", s);
        }
        public static string FormatMass(float m, bool hugemass)
        {
            if (hugemass) return FormatHugeMass(m);
            else return FormatMass(m);
        }



    }



}
