using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.Galaxia.Core
{
    public class Zone : StreamingLevel<GalaxiaGame, ZoneStreamingCache, GalaxiaFileManager>
    {
        public Space ParentSpace;
        public float Size = 10000.0f;//allow 10km from 0,0,0 in each direction by default
        public bool HasPlayer = true;//this will get updated later
        private List<Ship> ShipsList = new();
        private List<Entity> EntitiesRemList = new();
        private bool StreamUpdated = false;
        private bool EntitiesAdded = false;


        public Zone(Space parent, in Vector3L pos, string name = null) : base(parent?.Game, null)
        {
            Name = name ?? (SpaceTypes.GetZoneName(parent.Type) + ": " + pos.ToString());
            Level = parent;
            ParentSpace = parent;
            Position64 = pos;

            InitPhysicsSim();
            PhysicsSim.GravityVec = Vector3.Zero;
        }

        protected override bool StreamingInit()
        {
            Cache = new ZoneStreamingCache(this);
            StreamUpdateRequest = true;
            return true;
        }

        protected override bool StreamingUpdate()
        {
            StreamUpdated = true;
            return true;
        }

        protected virtual void AddZoneEntities()
        {

            ////###DEBUG  test cube grid
            //var box = new Piece(Shape.CreateBox(new Vector3(10), 0xFFFFFFFF, 1));
            //box.Collider.SpeculativeMargin = 0.2f;
            //for (var x = -10; x <= 10; x++)
            //{
            //    for (var y = -10; y <= 10; y++)
            //    {
            //        if ((x == 0) && (y == 0)) continue;
            //        var ent = new Entity(box, new Vector3(x, y, 0) * 100);
            //        ent.PhysicsType = PhysicsObjectType.Dynamic;
            //        Add(ent);
            //    }
            //}

        }

        public override void Update(float elapsed)
        {
            if ((EntitiesAdded == false) && (StreamUpdated == true))
            {
                AddZoneEntities();
                EntitiesAdded = true;
            }

            EntitiesRemList.Clear();

            base.Update(elapsed);

            
            ShipsList.Clear();
            var playerfound = false;
            var temps = TempEntities;//ships will be in here
            if (temps != null)
            {
                foreach (var e in temps)
                {
                    if (e is Ship ship)
                    {
                        if (TryLeaveZone(ship)) //try to make ships leave the current zone
                        {
                            EntitiesRemList.Add(ship);
                        }
                        else
                        {
                            ShipsList.Add(ship);
                        }
                        playerfound = true;
                    }
                    else if (e is CodeX.Core.Physics.Characters.Character)
                    {
                        playerfound = true;
                    }
                }
                foreach (var e in temps)
                {
                    if (TryEnterShip(e)) //try to make any non-ship temp entities enter ships 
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

            HasPlayer = playerfound;
        }

        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var minsize = 0.001f;// EntityMinRenderSize.GetFloat();
            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);
            foreach (var ent in Entities)
            {
                CullOrAddEntity(proj, ent, minsize, isshadow, isscreen);
            }
        }

        public bool TryLeaveZoneImmediate(Entity e)
        {
            //WARNING: ONLY use this in Player.Update, not safe for Level.Update!!
            //for use when teleporting. ignores zone bounds etc and immediately moves the entity to the parent.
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
        private bool TryLeaveZone(Ship ship)
        {

            var shipThrust = ship.ThrustControl.Length();
            var shipSpeed = ship.Velocity.Length();
            var shipBoost = ship.Boost;
            var forceLeave = (ship.Position.Length() > Size) || (shipSpeed > 500.0f);
            var tryingToLeave = (shipThrust > 0) && (shipSpeed > 500.0f) && shipBoost;
            if ((forceLeave == false) && (tryingToLeave == false)) return false;

            TransformToParent(ship);

            //ParentSpace.Add(e, true);
            ParentSpace.EntitiesAddList.Add(ship);

            return true;
        }
        private bool TryEnterShip(Entity e)
        {
            if (e is Ship) return false;//ships can't enter other ships

            for (int i = 0; i < ShipsList.Count; i++)
            {
                var ship = ShipsList[i];
                var relp = e.Position - ship.Position;
                if (relp.Length() > ship.EnterExitRadius) continue;
                var locp = ship.OrientationInv.Multiply(relp);
                if (ship.EnterExitBox.Contains(locp) != ContainmentType.Contains) continue;
                var loco = Quaternion.Normalize(ship.OrientationInv * e.Orientation);
                var newvel = ship.OrientationInv.Multiply(e.Velocity - ship.Velocity);
                var newang = ship.OrientationInv.Multiply(e.AngularVelocity);
                e.SetTransform(locp, loco);
                e.Velocity = newvel;
                e.AngularVelocity = newang;
                ship.Add(e, true);
                return true;
            }

            return false;
        }

        private void TransformToParent(Entity e)
        {
            //transform position, orientation and velocity into parent space
            var convscale = (double)(MetersPerUnit * ParentSpace.UnitsPerMeter);
            var rel = new Vector3D(e.Position) * convscale;
            var newvel = (Orientation.Multiply(new Vector3D(e.Velocity)) * convscale) + new Vector3D(Velocity);
            e.Position64 = Position64 + new Vector3L(Orientation.Multiply(rel));
            e.Orientation = Quaternion.Normalize(Orientation * e.Orientation);
            e.OrientationInv = Quaternion.Inverse(e.Orientation);
            e.Velocity = newvel.ToVector3();
            e.SetPosition(Vector3.Zero);
        }
        public Vector3L TransformToParent(in Vector3 p)
        {
            //transform a point into parent space
            if (ParentSpace == null) return Vector3L.Zero;
            var convscale = (double)(MetersPerUnit * ParentSpace.UnitsPerMeter);
            var rel = new Vector3D(p) * convscale;
            return Position64 + new Vector3L(Orientation.Multiply(rel));
        }
        public Vector3 TransformFromParent(in Vector3L p)
        {
            if (ParentSpace == null) return Vector3.Zero;
            var convscale = (double)(ParentSpace.MetersPerUnit * UnitsPerMeter);
            return OrientationInv.Multiply(p.RelativeTo(Position64, convscale)).ToVector3();
        }


        public void Relocate(in Vector3L newpos)
        {
            //newpos is in parent space
            //offset positions of all entities by the difference
            var offset = newpos.RelativeTo(Position64, (double)ParentSpace.MetersPerUnit);
            Position64 = newpos;
            //TODO!
        }



        public void GetPrimaryLightSources(in Vector3 pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            //for the local scene's lighting
            if (ParentSpace != null)
            {
                var ppos = TransformToParent(pos);
                ParentSpace.GetPrimaryLightSources(ppos, out l1, out l2);
                l1.Direction = OrientationInv.Multiply(l1.Direction);
                l2.Direction = OrientationInv.Multiply(l2.Direction);
            }
            else
            {
                l1.Direction = Vector3.Normalize(pos);
                l1.Colour = new ColourF(1, 1, 1, 1);
                l1.ColourFiltered = l1.Colour;
                l1.ApparentSize = 0;
                l2.Direction = Vector3.Zero;
                l2.Colour = new ColourF(0, 0, 0, 0);
                l2.ColourFiltered = l2.Colour;
                l2.ApparentSize = 0;
            }
        }



        public virtual void ResolveCollisions(Ship ship, in Vector3 disp, float elapsed)
        {
            //find ship collisions in this zone (terrain etc), and adjust ship position/velocity as a result.
        }


    }

    public class ZoneStreamingCache : StreamingCache
    {
        public Zone Owner;

        public ZoneStreamingCache(Zone owner)
        {
            Owner = owner;
        }

        public override void BeginFrame()
        {
            base.BeginFrame();
            //RemoveOldItems(Nodes, RemoveNodes);
        }

    }

}
