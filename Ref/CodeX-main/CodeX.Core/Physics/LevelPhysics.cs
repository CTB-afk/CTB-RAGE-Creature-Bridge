using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuPhysics.Trees;
using BepuUtilities;
using BepuUtilities.Memory;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics.Characters;
using CodeX.Core.Physics.Collidables;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;
using BMesh = BepuPhysics.Collidables.Mesh;

namespace CodeX.Core.Physics
{

    public class LevelPhysics
    {
        public Level Level;
        public Vector3 GravityVec = new Vector3(0, 0, -9.8f);
        public Simulation Simulation;
        private BufferPool BufferPool;
        private ThreadDispatcher ThreadDispatcher;
        private float TimeAccumulator;
        private SimpleInterpolator Interpolator = new SimpleInterpolator();
        private object CommandsSyncRoot = new object();
        private List<PhysicsCommand> Commands = new List<PhysicsCommand>();
        private List<PhysicsCommand> CommandsProc = new List<PhysicsCommand>();
        private Dictionary<Entity, PhysicsObjectConfig> Entities = new Dictionary<Entity, PhysicsObjectConfig>();
        private Dictionary<int, PhysicsObjectRef> DynamicObjects = new Dictionary<int, PhysicsObjectRef>();
        private Dictionary<int, PhysicsObjectRef> KinematicObjects = new Dictionary<int, PhysicsObjectRef>();
        private Dictionary<int, PhysicsObjectRef> StaticKinematics = new Dictionary<int, PhysicsObjectRef>();
        private Dictionary<int, Constraint> DynamicConstraints = new Dictionary<int, Constraint>();
        private HashSet<Entity> SkeletonEntities = new HashSet<Entity>();
        private Dictionary<Collider, PhysicsCacheItem> ColliderCache = new Dictionary<Collider, PhysicsCacheItem>();
        private Dictionary<Collider, PhysicsCacheItem[]> CompoundCache = new Dictionary<Collider, PhysicsCacheItem[]>();
        private int ActiveCountValue;
        private CollidableProperty<PhysicsBodyProperties> Properties;
        public CharacterControllers Characters;

        private BufferPool DelayLoadBufferPool;
        private object DelayLoadBufferPoolSyncRoot = new object();
        private long DelayLoadTaskCount = 0;
        private Dictionary<Entity, Collider> DelayLoadEntities = new Dictionary<Entity, Collider>();
        private HashSet<Collider> DelayLoadColliders = new HashSet<Collider>();
        private DelayLoadSet<BMesh> DelayLoadMeshes;
        private DelayLoadSet<BoxSet> DelayLoadBoxSets;
        private DelayLoadSet<SphereSet> DelayLoadSphereSets;
        private DelayLoadSet<CapsuleSet> DelayLoadCapsuleSets;
        private DelayLoadSet<CylinderSet> DelayLoadCylinderSets;
        private Dictionary<Entity, Collider> DelayLoadCancelEntities = new Dictionary<Entity, Collider>();
        private List<Entity> DelayLoadTemp = new List<Entity>();

        public static Setting NumThreads = Settings.Register("Physics.NumThreads", SettingType.Int, 4);
        public static Setting StepRate = Settings.Register("Physics.StepRate", SettingType.Float, 60.0f);
        public static Setting TimeWarp = Settings.Register("Physics.TimeWarp", SettingType.Float, 1.0f);
        public static Setting MaxSteps = Settings.Register("Physics.MaxSteps", SettingType.Float, 5.0f);
        public static Setting Running = Settings.Register("Physics.Running", SettingType.Bool, true);
        public static Setting Gravity = Settings.Register("Physics.Gravity", SettingType.Bool, true);

        public Statistic UpdateTimeStat = Statistics.Register("Physics.UpdateTime", StatisticType.Timer);
        public Statistic EntityCountStat = Statistics.Register("Physics.EntityCount", StatisticType.Counter);
        public Statistic ActiveCountStat = Statistics.Register("Physics.ActiveCount", StatisticType.Counter);
        public Statistic ColliderCountStat = Statistics.Register("Physics.ColliderCount", StatisticType.Counter);
        public Statistic DelayLoadCountStat = Statistics.Register("Physics.DelayLoadCount", StatisticType.Counter);

        public LevelPhysics(Level level)
        {
            Level = level;

            BufferPool = new BufferPool();
            DelayLoadBufferPool = new BufferPool();
            ThreadDispatcher = new ThreadDispatcher(NumThreads.GetInt());

            Characters = new CharacterControllers(BufferPool);
            Properties = new CollidableProperty<PhysicsBodyProperties>();

            //The following sets up a simulation with the callbacks defined above, and tells it to use 8 velocity iterations per substep and only one substep per solve.
            //It uses the default SubsteppingTimestepper. You could use a custom ITimestepper implementation to customize when stages run relative to each other, or to insert more callbacks.         
            var solveDesc = new SolveDescription(8, 4);
            Simulation = Simulation.Create(BufferPool, new NarrowPhaseCallbacks(this), new PoseIntegratorCallbacks(this), solveDesc);

            Characters.Initialize(Simulation);
            Properties.Initialize(Simulation);

            DelayLoadMeshes = new DelayLoadSet<BMesh>(this);
            DelayLoadBoxSets = new DelayLoadSet<BoxSet>(this);
            DelayLoadSphereSets = new DelayLoadSet<SphereSet>(this);
            DelayLoadCapsuleSets = new DelayLoadSet<CapsuleSet>(this);
            DelayLoadCylinderSets = new DelayLoadSet<CylinderSet>(this);

            BoxSet.RegisterTypes(Simulation);
            SphereSet.RegisterTypes(Simulation);
            CapsuleSet.RegisterTypes(Simulation);
            CylinderSet.RegisterTypes(Simulation);
        }

        public void Add(Entity e)
        {
            if (e == null) return;
            if (e.Piece == null) return;
            if (e.Piece.Collider == null) return;
            if (e.DisablePhysics) return;

            SendCommand(PhysicsCommandType.AddEntity, e);
        }
        public void Remove(Entity e)
        {
            if (e == null) return;
            if (e.Piece == null) return;
            if (e.Piece.Collider == null) return;

            SendCommand(PhysicsCommandType.RemoveEntity, e);
        }

        public void SendCommand(PhysicsCommandType type, object target = null, params object[] args)
        {
            lock (CommandsSyncRoot)
            {
                Commands.Add(new PhysicsCommand(type, target, args));
            }
        }

        public RaycastResult RayCast(in Ray ray, float maxDist = 20.0f, Entity ignoreEntity = null)
        {
            var result = new RaycastResult();
            var hitHandler = new SimpleRayHitHandler();
            if (ignoreEntity != null)
            {
                if (Entities.TryGetValue(ignoreEntity, out var ignoreConfig))
                {
                    hitHandler.SetIgnoreConfig(ref ignoreConfig);
                }
            }
            Simulation.RayCast(ray.Position, ray.Direction, maxDist, ref hitHandler);
            if (hitHandler.Hit)
            {
                result.Hit = true;
                result.HitT = hitHandler.HitT;
                result.HitNormal = hitHandler.HitNormal;
                result.HitPosition = ray.Position + (ray.Direction * hitHandler.HitT);
                if (hitHandler.HitCollidable.Mobility != CollidableMobility.Static)
                {
                    if (DynamicObjects.TryGetValue(hitHandler.HitCollidable.RawHandleValue, out var objref))
                    {
                        result.HitEntity = objref.Entity;
                    }
                }
            }
            return result;
        }


        public void Dispose()
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                var waitcount = 0;
                while ((Interlocked.Read(ref DelayLoadTaskCount) != 0) && (waitcount < 100))
                {
                    Thread.Sleep(100);
                    waitcount++;
                }

                Simulation.Dispose();
                Characters.Dispose();
                Properties.Dispose();
                ThreadDispatcher.Dispose();
                BufferPool.Clear();
                DelayLoadBufferPool.Clear();

                Simulation = null;
                BufferPool = null;
                DelayLoadBufferPool = null;
                ThreadDispatcher = null;

                //Engine.Console.Write("LevelPhysics", "LevelPhysics Disposed");
            });
        }

        public void Update(float elapsed)
        {
            if (Simulation == null) return;

            UpdateTimeStat.StartTimer();

            ProcessCommands();

            RunTasks();

            EntityCountStat.SetCounter(Entities.Count);
            ActiveCountStat.SetCounter(ActiveCountValue);
            ColliderCountStat.SetCounter(ColliderCache.Count);
            DelayLoadCountStat.SetCounter(DelayLoadEntities.Count);

            SyncKinematicObjects();

            if (Running.GetBool())
            {
                var timeStepDuration = 1.0f / StepRate.GetFloat();
                var timeWarpFactor = TimeWarp.GetFloat();
                var maxSteps = MaxSteps.GetFloat();
                TimeAccumulator += (elapsed * timeWarpFactor);
                if (TimeAccumulator > (timeStepDuration * maxSteps))
                {
                    ////if more than maxSteps are needed, currently just step once to reduce system load.
                    ////if maxSteps needs to be a hard cap instead, divide by maxSteps below.
                    ////either way, some fidelity is lost in this case.
                    //timeStepDuration = TimeAccumulator;// / maxSteps;

                    //if more than maxSteps are needed, just limit to max steps.
                    //physics will lag behind real time in this case.
                    TimeAccumulator = (timeStepDuration * maxSteps);
                }
                while (TimeAccumulator >= timeStepDuration)
                {
                    var tanext = TimeAccumulator - timeStepDuration;
                    if (tanext < timeStepDuration)
                    {
                        Interpolator.CapturePoses(Simulation);
                    }

                    Simulation.Timestep(timeStepDuration, ThreadDispatcher);
                    TimeAccumulator = tanext;
                }

                var weight = TimeAccumulator / timeStepDuration;
                //if (weight == 0.0f) weight = 1.0f;

                Interpolator.Interpolate(Simulation, weight);

                SyncDynamicObjects();
            }

            UpdateTimeStat.StopTimer();
        }


        private void ProcessCommands()
        {

            lock (CommandsSyncRoot)
            {
                CommandsProc.Clear();
                CommandsProc.AddRange(Commands);
                Commands.Clear();
            }

            for (int i = 0; i < CommandsProc.Count; i++)
            {
                var c = CommandsProc[i];
                switch (c.Type)
                {
                    case PhysicsCommandType.AddEntity: AddToSimulation(c.Target as Entity); break;
                    case PhysicsCommandType.RemoveEntity: RemoveFromSimulation(c.Target as Entity); break;
                    case PhysicsCommandType.PauseEntity: PauseEntitySimulation(c.Target as Entity); break;
                    case PhysicsCommandType.ResumeEntity: ResumeEntitySimulation(c.Target as Entity); break;
                    case PhysicsCommandType.UpdateEntity: UpdateEntitySimulation(c.Target as Entity); break;
                    case PhysicsCommandType.ResetEntity: ResetEntitySimulation(c.Target as Entity); break;
                    case PhysicsCommandType.ResetAll: ResetSimulation(); break;
                }
            }
        }

        private void AddToSimulation(Entity e)
        {
            //ensure collider shapes in simulation
            //add statics/bodies to simulation
            //create constraints from collider(s)

            //could be:
            //single rigid body
            //collection of rigid bodies and constraints eg character, vehicle (using bones, cloth)
            //collection of static level geometry (also interactive eg water)
            //combination of above?

            if (Entities.ContainsKey(e)) return;
            var c = e.Piece?.Collider;
            if (c == null) return;
            if (NeedsDelayLoad(c))
            {
                DelayLoadEntities[e] = c;
                DelayLoadColliders.Add(c);
                return;
            }
            var config = Add(new PhysicsObjectRef(e, c), e.PhysicsType);
            Entities[e] = config;
            e.PhysicsHandle = config.Handle;

            if (e is Character character)
            {
                AllocateCharacter(character, config.Handle);
            }

            if ((e.PhysicsType == PhysicsObjectType.Dynamic) && (config.Children != null))
            {
                var skel = e.Skeleton;// ?? e.Piece?.Skeleton;
                if (skel != null)
                {
                    SkeletonEntities.Add(e);
                }
            }

        }
        private void RemoveFromSimulation(Entity e)
        {
            //remove statics/bodies from simulation
            //remove collider shapes from simulation if no longer used

            if (DelayLoadEntities.Remove(e, out var dc))
            {
                //entity never actually got loaded... but still need to remove the collider if necessary!
                DelayLoadCancelEntities[e] = dc;
                return;
            }
            if (Entities.TryGetValue(e, out var config) == false) return;
            Remove(config);
            Entities.Remove(e);
            e.PhysicsHandle = -1;

            if (e is Character character)
            {
                RemoveCharacter(character, config.Handle);
            }

            SkeletonEntities.Remove(e);
        }
        private void PauseEntitySimulation(Entity e)
        {
            //if entity is static, add to list of statics to update pose for. (fake kinematic)
            //if entity is dynamic, convert it to kinematic in the sim, remove from DynamicObjects and add to KinematicObjects
            //if entity is kinematic, no action necessary
            if (Entities.TryGetValue(e, out var config) == false) return;
            var h = config.Handle;
            if (h < 0) return;
            switch (config.Type)
            {
                case PhysicsObjectType.Static:
                    StaticKinematics[h] = config.Object;
                    break;
                case PhysicsObjectType.Dynamic:
                    var br = new BodyReference(new BodyHandle(h), Simulation.Bodies);
                    br.BecomeKinematic();
                    DynamicObjects.Remove(h);
                    KinematicObjects[h] = config.Object;
                    break;
            }
        }
        private void ResumeEntitySimulation(Entity e)
        {
            //if entity is static, remove from list of statics to update pose for.
            //if entity is dynamic, convert it back to dynamic in the sim, remove from KinematicObjects and add to DynamicObjects
            //if entity is kinematic, no action necessary
            if (Entities.TryGetValue(e, out var config) == false) return;
            var h = config.Handle;
            if (h < 0) return;
            switch (config.Type)
            {
                case PhysicsObjectType.Static:
                    StaticKinematics.Remove(h);
                    break;
                case PhysicsObjectType.Dynamic:
                    var c = config.Object.Collider;
                    if (c == null) return;
                    var br = new BodyReference(new BodyHandle(h), Simulation.Bodies);
                    br.SetLocalInertia(c.BodyInertia);
                    KinematicObjects.Remove(h);
                    DynamicObjects[h] = config.Object;
                    break;
            }
        }
        private void UpdateEntitySimulation(Entity e)
        {
            //force update the simulation pose(s) for this entity

            if (Entities.TryGetValue(e, out var config) == false) return;

            UpdateObject(ref config);

            Entities[e] = config;
        }
        private void ResetEntitySimulation(Entity e)
        {
            //reset the given entity to its initial state

            if (Entities.TryGetValue(e, out var config) == false) return;

            ResetObject(ref config);
        }
        private void ResetSimulation()
        {
            //reset all entities to their initial state

            foreach (var kvp in Entities)
            {
                var e = kvp.Key;
                var config = kvp.Value;
                ResetObject(ref config);
            }
        }
        private void ResetObject(ref PhysicsObjectConfig config)
        {
            //reset a physics object and all its children to their initial state

            config.Object.SyncFromPhysics(config.InitialState);
            UpdateSimulationObjectState(config, config.InitialState);

            if ((config.Children != null) && (config.Type == PhysicsObjectType.Dynamic))
            {
                for (int i = 0; i < config.Children.Length; i++)
                {
                    ResetObject(ref config.Children[i]);
                }
            }
        }
        private void UpdateObject(ref PhysicsObjectConfig config)
        {
            config.Object.SyncToPhysics(out var state);
            UpdateSimulationObjectState(config, state);
            config.InitialState = state;

            if (config.Children != null)
            {
                for (int i = 0; i < config.Children.Length; i++)
                {
                    UpdateObject(ref config.Children[i]);
                }
            }
        }

        [MI(MO.AggressiveInlining)]
        private void UpdateSimulationObjectState(in PhysicsObjectConfig config, in PhysicsObjectState state)
        {
            if (config.Handle < 0) return;
            switch (config.Type)
            {
                case PhysicsObjectType.Static:
                    var sr = new StaticReference(new StaticHandle(config.Handle), Simulation.Statics);
                    sr.Pose = state.GetRigidPose();
                    sr.UpdateBounds();
                    ////TODO: this isn't adequate! sleeping objects in contact still need to be awoken!
                    break;
                case PhysicsObjectType.Kinematic:
                case PhysicsObjectType.Dynamic:
                    var br = new BodyReference(new BodyHandle(config.Handle), Simulation.Bodies);
                    br.Pose = state.GetRigidPose();
                    br.Velocity.Linear = state.Velocity;
                    br.Velocity.Angular = state.AngularVelocity;
                    br.UpdateBounds();
                    br.Awake = true;
                    break;
            }
        }


        private PhysicsObjectConfig Add(in PhysicsObjectRef o, PhysicsObjectType type, int parentHandle = -1)
        {
            var c = o.Collider;
            if (c == null) return new PhysicsObjectConfig(o, type) { Handle = -1 };
            if (c.DisablePhysics) return new PhysicsObjectConfig(o, type) { Handle = -1 };

            if (ColliderCache.TryGetValue(c, out var cacheItem) == false)
            {
                cacheItem = CreateSimulationShape(c);
            }
            cacheItem.RefCount++;
            ColliderCache[c] = cacheItem;
            var shape = cacheItem.Shape;

            o.SyncToPhysics(out var state);
            var h = -1;
            var bv = new BodyVelocity(state.Velocity, state.AngularVelocity);
            var r = new PhysicsObjectConfig(o, type);
            r.InitialState = state;

            int addBody(BodyDescription bd)
            {
                var bh = Simulation.Bodies.Add(bd);
                var groupid = (parentHandle >= 0) ? parentHandle : bh.Value;
                ref var bp = ref Properties.Allocate(bh);
                bp.Filter = new PhysicsCollisionFilter(groupid, c.FilterGroups, c.FilterTargets);
                bp.Friction = c.BodyFriction;
                return bh.Value;
            }

            if (shape.Exists)
            {
                var pose = state.GetRigidPose();
                var cdesc = new CollidableDescription(shape, c.SpeculativeMargin, c.Continuity);
                var badesc = new BodyActivityDescription(c.SleepThreshold);
                switch (type)
                {
                    case PhysicsObjectType.Static:
                        h = Simulation.Statics.Add(new StaticDescription(pose, shape)).Value;
                        break;
                    case PhysicsObjectType.Kinematic:
                        h = addBody(BodyDescription.CreateKinematic(pose, bv, cdesc, badesc));
                        KinematicObjects[h] = o;
                        break;
                    case PhysicsObjectType.Dynamic:
                        if (c.BodyInertia.InverseMass == 0) c.ComputeBodyInertia();//this really should be done already
                        h = addBody(BodyDescription.CreateDynamic(pose, bv, c.BodyInertia, cdesc, badesc));
                        DynamicObjects[h] = o;
                        r.Constraints = AddConstraints(h, parentHandle, c);
                        break;
                }
            }

            r.Handle = h;

            if ((c.ColliderType != ColliderType.Compound) && (c.PartChildren != null))
            {
                var clen = c.PartChildren.Length;
                var children = new PhysicsObjectConfig[clen];
                for (int i = 0; i < clen; i++)
                {
                    children[i] = Add(o.GetChild(i), type, h);
                }
                r.Children = children;
            }

            return r;
        }
        private void Remove(in PhysicsObjectConfig config)
        {
            if (config.Collider == null) return;
            if (config.Children != null)
            {
                for (int i = 0; i < config.Children.Length; i++)
                {
                    Remove(config.Children[i]);
                }
            }
            if (config.Handle >= 0)
            {
                switch (config.Type)
                {
                    case PhysicsObjectType.Static:
                        Simulation.Statics.Remove(new StaticHandle(config.Handle));
                        break;
                    case PhysicsObjectType.Kinematic:
                        Simulation.Bodies.Remove(new BodyHandle(config.Handle));
                        KinematicObjects.Remove(config.Handle);
                        break;
                    case PhysicsObjectType.Dynamic:
                        Simulation.Bodies.Remove(new BodyHandle(config.Handle));
                        DynamicObjects.Remove(config.Handle);
                        RemoveConstraints(config);
                        break;
                }
            }
            if (ColliderCache.TryGetValue(config.Collider, out var cacheItem))
            {
                cacheItem.RefCount--;
                if (cacheItem.RefCount <= 0)
                {
                    ColliderCache.Remove(config.Collider);
                    RemoveSimulationShape(config.Collider, cacheItem);
                }
                else
                {
                    ColliderCache[config.Collider] = cacheItem;
                }
            }
        }


        private int[] AddConstraints(int handle, int parentHandle, Collider c)
        {
            if (c.Constraints == null) return null;
            if (c.Constraints.Length == 0) return null;
            var r = new int[c.Constraints.Length];
            for (int i = 0; i < c.Constraints.Length; i++)
            {
                var constraint = c.Constraints[i];
                r[i] = constraint.AddToSimulation(Simulation, handle, parentHandle);
                if (constraint.IsDynamic)
                {
                    DynamicConstraints.Add(r[i], constraint);
                }
            }
            return r;
        }
        private void RemoveConstraints(in PhysicsObjectConfig config)
        {
            if (config.Constraints == null) return;
            for (int i = 0; i < config.Constraints.Length; i++)
            {
                var c = config.Constraints[i];
                DynamicConstraints.Remove(c);
            }
        }


        private PhysicsCacheItem CreateSimulationCompound(Collider c)
        {
            var item = new PhysicsCacheItem();
            var cc = c.PartChildren?.Length ?? 0;
            if (cc == 0) return item;

            var cb = new CompoundBuilder(BufferPool, Simulation.Shapes, cc);
            var cachearr = new PhysicsCacheItem[cc];
            var actualcount = 0;
            for (int i = 0; i < cc; i++)
            {
                var child = c.PartChildren[i] as Collider;
                if (child == null) continue;
                if (child.PartInstances != null) continue;
                if (child.ColliderType == ColliderType.Compound) continue;

                var citem = CreateSimulationShape(child);
                cachearr[i] = citem;

                var xform = child.PartTransform;
                var pose = new RigidPose(xform.Translation, xform.Orientation);

                cb.Add(citem.Shape, pose, child.BodyInertia.InverseInertiaTensor, child.Mass);
                actualcount++;
            }
            if (actualcount == 0)
            {
                cb.Dispose();
                return item;
            }

            CompoundCache[c] = cachearr;

            cb.BuildDynamicCompound(out var children, out var inertia, out var center);
            cb.Dispose();
            c.CenterOfMassOffset = center;
            c.BodyInertia = inertia;

            var shape = new Compound(children);
            item.Shape = Simulation.Shapes.Add(shape);

            return item;
        }
        private PhysicsCacheItem CreateSimulationShape<TShape>(in TShape shape) where TShape : unmanaged, IShape
        {
            var item = new PhysicsCacheItem();
            item.Shape = Simulation.Shapes.Add(shape);
            return item;
        }
        private PhysicsCacheItem CreateSimulationShape(Collider c)
        {
            if (c.PartInstances != null)
            {
                return new PhysicsCacheItem();//shouldn't get here, as instanced shapes should always be delay loaded
            }
            var ps = c.PartSize;
            switch (c.ColliderType)
            {
                case ColliderType.Box: return CreateSimulationShape(new Box(ps.X, ps.Y, ps.Z));
                case ColliderType.Sphere: return CreateSimulationShape(new Sphere(ps.X));
                case ColliderType.Capsule: return CreateSimulationShape(new Capsule(ps.X, ps.Y));
                case ColliderType.Cylinder: return CreateSimulationShape(new Cylinder(ps.X, ps.Y));
                case ColliderType.ConvexHull: return new PhysicsCacheItem();//ConvexHullHelper.ComputeHull(); //TODO: create convex hull shape
                case ColliderType.Compound: return CreateSimulationCompound(c);
                case ColliderType.Skeleton: return new PhysicsCacheItem();//TODO: create skeleton shapes
                case ColliderType.Cloth: return new PhysicsCacheItem();//TODO: create cloth shapes
                case ColliderType.Mesh: return new PhysicsCacheItem();//shouldn't get here! as meshes should always be delay loaded
                default: return new PhysicsCacheItem();
            }
        }
        private void RemoveSimulationShape(Collider c, in PhysicsCacheItem cacheItem)
        {
            var shape = cacheItem.Shape;
            var disposeshape = false;

            if (shape.Exists)
            {
                if (c.PartInstances != null)
                {
                    switch (c.ColliderType)
                    {
                        case ColliderType.Box:
                            DelayLoadBoxSets.Unload(c, shape);
                            break;
                        case ColliderType.Sphere:
                            DelayLoadSphereSets.Unload(c, shape);
                            break;
                        case ColliderType.Capsule:
                            DelayLoadCapsuleSets.Unload(c, shape);
                            break;
                        case ColliderType.Cylinder:
                            DelayLoadCylinderSets.Unload(c, shape);
                            break;
                        default:
                            break;
                    }
                }
                else
                {
                    switch (c.ColliderType)
                    {
                        case ColliderType.Mesh:
                            DelayLoadMeshes.Unload(c, shape);//let a task unload this as need to sync the pool usage
                            break;
                        case ColliderType.Compound:
                            RemoveSimulationCompound(c, cacheItem);
                            disposeshape = true;
                            break;
                    }
                }

                if (disposeshape)
                {
                    Simulation.Shapes.RemoveAndDispose(shape, BufferPool);
                }
                else
                {
                    Simulation.Shapes.Remove(shape);
                }
            }

        }
        private void RemoveSimulationCompound(Collider c, in PhysicsCacheItem cacheItem)
        {
            //only need to remove the compund children, the compound itself will be removed above
            if (CompoundCache.TryGetValue(c, out var arr) == false) return;
            CompoundCache.Remove(c);
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                ref var item = ref arr[i];
                if (item.Shape.Exists)
                {
                    Simulation.Shapes.Remove(item.Shape);
                }
            }
        }



        private void AllocateCharacter(Character c, int handle)
        {
            if (handle < 0) return;
            var bodyHandle = new BodyHandle(handle);
            ref var character = ref Characters.AllocateCharacter(bodyHandle);
            character.LocalUp = c.LocalUp;
            character.CosMaximumSlope = MathF.Cos(c.MaximumSlope);
            character.JumpVelocity = c.JumpVelocity;
            character.MaximumVerticalForce = c.MaximumVerticalForce;
            character.MaximumHorizontalForce = c.MaximumHorizontalForce;
            character.MinimumSupportDepth = c.MinimumSupportDepth;
            character.MinimumSupportContinuationDepth = c.MinimumSupportContinuationDepth;
            c.Characters = Characters;
        }
        private void RemoveCharacter(Character c, int handle)
        {
            if (handle < 0) return;
            var bodyHandle = new BodyHandle(handle);
            Characters.RemoveCharacterByBodyHandle(bodyHandle);
            if (c.Characters == Characters)//the character could have changed level. don't nuke its new reference!
            {
                c.Characters = null;
            }
        }



        private void SyncKinematicObjects()
        {
            //update simulation poses for kinematic objects
            //also update dynamic constraints

            foreach (var kvp in KinematicObjects)
            {
                var br = new BodyReference(new BodyHandle(kvp.Key), Simulation.Bodies);
                var obj = kvp.Value;
                obj.SyncToPhysics(out var state);
                br.Pose = state.GetRigidPose();
                br.Velocity.Linear = state.Velocity;
                br.Velocity.Angular = state.AngularVelocity;
                br.Awake = true;
                br.UpdateBounds();
            }

            foreach (var kvp in StaticKinematics)
            {
                var sr = new StaticReference(new StaticHandle(kvp.Key), Simulation.Statics);
                var obj = kvp.Value;
                obj.SyncToPhysics(out var state);
                sr.Pose = state.GetRigidPose();
                sr.UpdateBounds();
                ////TODO: this isn't adequate! sleeping objects in contact still need to be awoken!
            }

            foreach (var kvp in DynamicConstraints)
            {
                var c = kvp.Value;
                if (c.NeedsUpdate)
                {
                    c.UpdateSimulation(Simulation, kvp.Key);
                    c.NeedsUpdate = false;
                }
            }

        }

        private void SyncDynamicObjects()
        {
            //update dynamic object poses from simulation

            var ab = Simulation.Bodies.ActiveSet;
            for (int i = 0; i < ab.Count; i++)
            {
                var bh = ab.IndexToHandle[i];
                if (DynamicObjects.TryGetValue(bh.Value, out var obj))
                {
                    var pose = Interpolator.CurPoses[i];
                    var br = new BodyReference(bh, Simulation.Bodies);
                    var state = new PhysicsObjectState();
                    state.Position = pose.Position;
                    state.Orientation = pose.Orientation;
                    state.Velocity = br.Velocity.Linear;
                    state.AngularVelocity = br.Velocity.Angular;
                    obj.SyncFromPhysics(state);
                }
            }

            foreach (var ent in SkeletonEntities)
            {
                var skel = ent.Skeleton;// ?? ent.Piece?.Skeleton;
                if (skel == null) continue;
                if (skel.Bones == null) continue;
                var eo = ent.OrientationInv;
                var ep = ent.Position;
                for (int i = 1; i < skel.Bones.Length; i++)//don't update root bone here, the entity was updated instead
                {
                    var b = skel.Bones[i];
                    var p = eo.Multiply(b.PhysicsTranslation - ep);
                    var o = eo * b.PhysicsRotation;
                    b.AnimTransform = Matrix4x4Ext.Transformation(b.Scale, o, p);
                    Matrix4x4.Invert(b.AnimTransform, out b.AnimTransformInv);
                }
                skel.UpdateBoneTransforms(false);
                ent.Piece?.UpdateBounds();
                ent.UpdateBounds();
            }

            ActiveCountValue = ab.Count;
        }




        private void RunTasks()
        {

            foreach (var c in DelayLoadColliders)
            {
                Interlocked.Increment(ref DelayLoadTaskCount);
                System.Threading.Tasks.Task.Run(() =>
                {
                    DoDelayLoad(c);
                    Interlocked.Decrement(ref DelayLoadTaskCount);
                });
            }
            DelayLoadColliders.Clear();

            DelayLoadMeshes.AddLoadedToSimulation();
            DelayLoadBoxSets.AddLoadedToSimulation();
            DelayLoadSphereSets.AddLoadedToSimulation();
            DelayLoadCapsuleSets.AddLoadedToSimulation();
            DelayLoadCylinderSets.AddLoadedToSimulation();

            if (DelayLoadEntities.Count > 0)
            {
                foreach (var kvp in DelayLoadEntities)
                {
                    if (NeedsDelayLoad(kvp.Value) == false)
                    {
                        AddToSimulation(kvp.Key);//it's all loaded now, so can add
                        DelayLoadTemp.Add(kvp.Key);
                    }
                }
                foreach (var e in DelayLoadTemp)
                {
                    DelayLoadEntities.Remove(e);
                }
                DelayLoadTemp.Clear();
            }

            if (DelayLoadCancelEntities.Count > 0)
            {
                foreach (var kvp in DelayLoadCancelEntities)
                {
                    if (NeedsDelayLoad(kvp.Value) == false)
                    {
                        TryCleanupCollider(kvp.Value);//this collider got loaded now, but the entity wasn't added, so remove the collider if it's no longer used
                        DelayLoadTemp.Add(kvp.Key);
                    }
                }
                foreach (var e in DelayLoadTemp)
                {
                    DelayLoadCancelEntities.Remove(e);
                }
                DelayLoadTemp.Clear();
            }

            DelayLoadMeshes.DisposeUnloaded(mesh => mesh.Dispose(DelayLoadBufferPool));
            DelayLoadBoxSets.DisposeUnloaded(set => set.Dispose(DelayLoadBufferPool));
            DelayLoadSphereSets.DisposeUnloaded(set => set.Dispose(DelayLoadBufferPool));
            DelayLoadCapsuleSets.DisposeUnloaded(set => set.Dispose(DelayLoadBufferPool));
            DelayLoadCylinderSets.DisposeUnloaded(set => set.Dispose(DelayLoadBufferPool));

        }



        private bool NeedsDelayLoad(Collider c)
        {
            if (ColliderCache.ContainsKey(c)) return false;//don't need to load it again
            if (c.DisablePhysics) return false;
            if (c.PartChildren != null)
            {
                for (int i = 0; i < c.PartChildren.Length; i++)
                {
                    var cc = c.PartChildren[i] as Collider;
                    if (cc != null)
                    {
                        if (NeedsDelayLoad(cc)) return true;
                    }
                }
            }
            if (c.PartInstances != null)
            {
                switch (c.ColliderType)
                {
                    case ColliderType.Box: return true;
                    case ColliderType.Sphere: return true;
                    case ColliderType.Capsule: return true;
                    case ColliderType.Cylinder: return true;
                }
            }
            else
            {
                switch (c.ColliderType)
                {
                    case ColliderType.Mesh: return true;
                }
            }
            return false;
        }
        private void DoDelayLoad(Collider c)
        {
            if (c.DisablePhysics) return;
            if (c.PartChildren != null)
            {
                for (int i = 0; i < c.PartChildren.Length; i++)
                {
                    var cc = c.PartChildren[i] as Collider;
                    if (cc != null)
                    {
                        DoDelayLoad(cc);
                    }
                }
            }
            if (c.PartInstances != null)
            {
                switch (c.ColliderType)
                {
                    case ColliderType.Box:
                        var boxset = CreateBoxSet(c);
                        DelayLoadBoxSets.SetLoaded(c, boxset);
                        break;
                    case ColliderType.Sphere:
                        var sphset = CreateSphereSet(c);
                        DelayLoadSphereSets.SetLoaded(c, sphset);
                        break;
                    case ColliderType.Capsule:
                        var capset = CreateCapsuleSet(c);
                        DelayLoadCapsuleSets.SetLoaded(c, capset);
                        break;
                    case ColliderType.Cylinder:
                        var cylset = CreateCylinderSet(c);
                        DelayLoadCylinderSets.SetLoaded(c, cylset);
                        break;
                }
            }
            else
            {
                switch (c.ColliderType)
                {
                    case ColliderType.Mesh:
                        var mesh = CreateBepuMesh(c);
                        DelayLoadMeshes.SetLoaded(c, mesh);
                        break;
                }
            }
        }
        private void TryCleanupCollider(Collider c)
        {
            if (c == null) return;
            if (c.PartChildren != null)
            {
                for (int i = 0; i < c.PartChildren.Length; i++)
                {
                    TryCleanupCollider(c.PartChildren[i] as Collider);
                }
            }
            if (ColliderCache.TryGetValue(c, out var cacheItem))
            {
                if (cacheItem.RefCount <= 0)
                {
                    ColliderCache.Remove(c);
                    RemoveSimulationShape(c, cacheItem);
                }
            }
        }


        private BMesh CreateBepuMesh(Collider c)
        {
            var m = c.PartMesh;
            var inds = m.Indices;
            var scale = c.Scale;// Vector3.One;
            var tricount = inds.Length / 3;
            if (tricount < 1)
            { return default(BMesh); }
            Buffer<Triangle> triangles;
            lock (DelayLoadBufferPoolSyncRoot)
            {
                DelayLoadBufferPool.Take<Triangle>(tricount, out triangles);
            }
            for (int i = 0; i < tricount; i++)
            {
                ref var t = ref triangles[i];
                var ii = i * 3;
                t.A = m.GetVertexPosition(inds[ii + 0]);
                t.B = m.GetVertexPosition(inds[ii + 2]);
                t.C = m.GetVertexPosition(inds[ii + 1]);
            }
            BMesh mesh;
            lock (DelayLoadBufferPoolSyncRoot)//this really sucks because Mesh ctor might take a while
            {
                mesh = new BMesh(triangles, scale, DelayLoadBufferPool);
            }
            return mesh;
        }
        private BoxSet CreateBoxSet(Collider c)
        {
            var insts = c.PartInstances;
            var instcount = insts.Length;
            if (instcount < 1)
            { return default(BoxSet); }
            Buffer<BoxSetChild> children;
            lock (DelayLoadBufferPoolSyncRoot)
            {
                DelayLoadBufferPool.Take(instcount, out children);
            }
            for (int i = 0; i < instcount; i++)
            {
                ref var inst = ref insts[i];
                ref var child = ref children[i];
                var imat = inst.GetTransform();
                child.Shape = new Box(inst.ParamX, inst.ParamY, inst.ParamZ);
                child.LocalPose = new RigidPose(imat.Translation, imat.ToQuaternion());
            }
            BoxSet boxset;
            lock (DelayLoadBufferPoolSyncRoot)//this really sucks because BoxSet ctor might take a while
            {
                boxset = new BoxSet(children, DelayLoadBufferPool);
            }
            return boxset;
        }
        private SphereSet CreateSphereSet(Collider c)
        {
            var insts = c.PartInstances;
            var instcount = insts.Length;
            if (instcount < 1)
            { return default(SphereSet); }
            Buffer<SphereSetChild> children;
            lock (DelayLoadBufferPoolSyncRoot)
            {
                DelayLoadBufferPool.Take(instcount, out children);
            }
            for (int i = 0; i < instcount; i++)
            {
                ref var inst = ref insts[i];
                ref var child = ref children[i];
                var imat = inst.GetTransform();
                child.Shape = new Sphere(inst.ParamX);
                child.LocalPose = new RigidPose(imat.Translation, imat.ToQuaternion());
            }
            SphereSet sphset;
            lock (DelayLoadBufferPoolSyncRoot)//this really sucks because SphereSet ctor might take a while
            {
                sphset = new SphereSet(children, DelayLoadBufferPool);
            }
            return sphset;
        }
        private CapsuleSet CreateCapsuleSet(Collider c)
        {
            var insts = c.PartInstances;
            var instcount = insts.Length;
            if (instcount < 1)
            { return default(CapsuleSet); }
            Buffer<CapsuleSetChild> children;
            lock (DelayLoadBufferPoolSyncRoot)
            {
                DelayLoadBufferPool.Take(instcount, out children);
            }
            for (int i = 0; i < instcount; i++)
            {
                ref var inst = ref insts[i];
                ref var child = ref children[i];
                var imat = inst.GetTransform();
                var ipos = imat.Translation + (imat.Row2().XYZ() * (inst.ParamY * 0.5f));
                child.Shape = new Capsule(inst.ParamX, inst.ParamY);
                child.LocalPose = new RigidPose(ipos, imat.ToQuaternion());
            }
            CapsuleSet capset;
            lock (DelayLoadBufferPoolSyncRoot)//this really sucks because CapsuleSet ctor might take a while
            {
                capset = new CapsuleSet(children, DelayLoadBufferPool);
            }
            return capset;
        }
        private CylinderSet CreateCylinderSet(Collider c)
        {
            var insts = c.PartInstances;
            var instcount = insts.Length;
            if (instcount < 1)
            { return default(CylinderSet); }
            Buffer<CylinderSetChild> children;
            lock (DelayLoadBufferPoolSyncRoot)
            {
                DelayLoadBufferPool.Take(instcount, out children);
            }
            for (int i = 0; i < instcount; i++)
            {
                ref var inst = ref insts[i];
                ref var child = ref children[i];
                var imat = inst.GetTransform();
                var ipos = imat.Translation + (imat.Row2().XYZ() * (inst.ParamY * 0.5f));
                child.Shape = new Cylinder(inst.ParamX, inst.ParamY);
                child.LocalPose = new RigidPose(ipos, imat.ToQuaternion());
            }
            CylinderSet cylset;
            lock (DelayLoadBufferPoolSyncRoot)//this really sucks because CylinderSet ctor might take a while
            {
                cylset = new CylinderSet(children, DelayLoadBufferPool);
            }
            return cylset;
        }


        private unsafe struct NarrowPhaseCallbacks : INarrowPhaseCallbacks
        {
            public LevelPhysics Physics;
            public CharacterControllers Characters;
            public CollidableProperty<PhysicsBodyProperties> Properties;


            public NarrowPhaseCallbacks(LevelPhysics physics)
            {
                Physics = physics;
                Characters = physics.Characters;
                Properties = physics.Properties;
            }

            public void Initialize(Simulation simulation)
            {
                /// <summary>
                /// Performs any required initialization logic after the Simulation instance has been constructed.
                /// </summary>
                /// <param name="simulation">Simulation that owns these callbacks.</param>
                //Often, the callbacks type is created before the simulation instance is fully constructed, so the simulation will call this function when it's ready.
                //Any logic which depends on the simulation existing can be put here.

            }

            [MI(MO.AggressiveInlining)]
            public bool AllowContactGeneration(int workerIndex, CollidableReference a, CollidableReference b, ref float speculativeMargin)
            {
                /// <summary>
                /// Chooses whether to allow contact generation to proceed for two overlapping collidables.
                /// </summary>
                /// <param name="workerIndex">Index of the worker that identified the overlap.</param>
                /// <param name="a">Reference to the first collidable in the pair.</param>
                /// <param name="b">Reference to the second collidable in the pair.</param>
                /// <returns>True if collision detection should proceed, false otherwise.</returns>
                //Before creating a narrow phase pair, the broad phase asks this callback whether to bother with a given pair of objects.
                //This can be used to implement arbitrary forms of collision filtering. See the RagdollDemo or NewtDemo for examples.
                //Here, we'll make sure at least one of the two bodies is dynamic.
                //The engine won't generate static-static pairs, but it will generate kinematic-kinematic pairs.
                //That's useful if you're trying to make some sort of sensor/trigger object, but since kinematic-kinematic pairs
                //can't generate constraints (both bodies have infinite inertia), simple simulations can just ignore such pairs.

                //It's impossible for two statics to collide, and pairs are sorted such that bodies always come before statics.
                if (b.Mobility != CollidableMobility.Static)
                {
                    return PhysicsCollisionFilter.AllowCollision(Properties[a.BodyHandle].Filter, Properties[b.BodyHandle].Filter);
                }

                return a.Mobility == CollidableMobility.Dynamic || b.Mobility == CollidableMobility.Dynamic;
            }

            [MI(MO.AggressiveInlining)]
            public bool AllowContactGeneration(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB)
            {
                /// <summary>
                /// Chooses whether to allow contact generation to proceed for the children of two overlapping collidables in a compound-including pair.
                /// </summary>
                /// <param name="pair">Parent pair of the two child collidables.</param>
                /// <param name="childIndexA">Index of the child of collidable A in the pair. If collidable A is not compound, then this is always 0.</param>
                /// <param name="childIndexB">Index of the child of collidable B in the pair. If collidable B is not compound, then this is always 0.</param>
                /// <returns>True if collision detection should proceed, false otherwise.</returns>
                /// <remarks>This is called for each sub-overlap in a collidable pair involving compound collidables. If neither collidable in a pair is compound, this will not be called.
                /// For compound-including pairs, if the earlier call to AllowContactGeneration returns false for owning pair, this will not be called. Note that it is possible
                /// for this function to be called twice for the same subpair if the pair has continuous collision detection enabled; 
                /// the CCD sweep test that runs before the contact generation test also asks before performing child pair tests.</remarks>
                //This is similar to the top level broad phase callback above. It's called by the narrow phase before generating
                //subpairs between children in parent shapes. 
                //This only gets called in pairs that involve at least one shape type that can contain multiple children, like a Compound.
                return true;
            }

            [MI(MO.AggressiveInlining)]
            public unsafe bool ConfigureContactManifold<TManifold>(int workerIndex, CollidablePair pair, ref TManifold manifold, out PairMaterialProperties pairMaterial) where TManifold : unmanaged, IContactManifold<TManifold>
            {
                /// <summary>
                /// Provides a notification that a manifold has been created for a pair. Offers an opportunity to change the manifold's details. 
                /// </summary>
                /// <param name="workerIndex">Index of the worker thread that created this manifold.</param>
                /// <param name="pair">Pair of collidables that the manifold was detected between.</param>
                /// <param name="manifold">Set of contacts detected between the collidables.</param>
                /// <param name="pairMaterial">Material properties of the manifold.</param>
                /// <returns>True if a constraint should be created for the manifold, false otherwise.</returns>
                //The IContactManifold parameter includes functions for accessing contact data regardless of what the underlying type of the manifold is.
                //If you want to have direct access to the underlying type, you can use the manifold.Convex property and a cast like Unsafe.As<TManifold, ConvexContactManifold or NonconvexContactManifold>(ref manifold).

                //The engine does not define any per-body material properties. Instead, all material lookup and blending operations are handled by the callbacks.
                //For the purposes of this demo, we'll use the same settings for all pairs.
                //(Note that there's no 'bounciness' or 'coefficient of restitution' property!
                //Bounciness is handled through the contact spring settings instead. Setting See here for more details: https://github.com/bepu/bepuphysics2/issues/3 and check out the BouncinessDemo for some options.)


                pairMaterial.FrictionCoefficient = Properties[pair.A.BodyHandle].Friction;
                if (pair.B.Mobility != CollidableMobility.Static)
                {
                    //If two bodies collide, just average the friction.
                    pairMaterial.FrictionCoefficient = (pairMaterial.FrictionCoefficient + Properties[pair.B.BodyHandle].Friction) * 0.5f;
                }
                else
                { }//TODO: handle static surface friction values!

                //pairMaterial.FrictionCoefficient = 1.0f;
                pairMaterial.MaximumRecoveryVelocity = 2f;
                pairMaterial.SpringSettings = new SpringSettings(30, 1);
                //For the purposes of the demo, contact constraints are always generated.

                Characters.TryReportContacts(pair, ref manifold, workerIndex, ref pairMaterial);

                return true;
            }

            [MI(MO.AggressiveInlining)]
            public bool ConfigureContactManifold(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB, ref ConvexContactManifold manifold)
            {
                /// <summary>
                /// Provides a notification that a manifold has been created between the children of two collidables in a compound-including pair.
                /// Offers an opportunity to change the manifold's details. 
                /// </summary>
                /// <param name="workerIndex">Index of the worker thread that created this manifold.</param>
                /// <param name="pair">Pair of collidables that the manifold was detected between.</param>
                /// <param name="childIndexA">Index of the child of collidable A in the pair. If collidable A is not compound, then this is always 0.</param>
                /// <param name="childIndexB">Index of the child of collidable B in the pair. If collidable B is not compound, then this is always 0.</param>
                /// <param name="manifold">Set of contacts detected between the collidables.</param>
                /// <returns>True if this manifold should be considered for constraint generation, false otherwise.</returns>
                return true;
            }

            public void Dispose()
            {
                /// <summary>
                /// Releases any resources held by the callbacks. Called by the owning narrow phase when it is being disposed.
                /// </summary>

            }

        }

        private struct PoseIntegratorCallbacks : IPoseIntegratorCallbacks
        {
            //Note that the engine does not require any particular form of gravity- it, like all the contact callbacks, is managed by a callback.
            public LevelPhysics Physics;
            public CollidableProperty<PhysicsBodyProperties> Properties;
            private Vector3Wide gravityDt;

            public AngularIntegrationMode AngularIntegrationMode => AngularIntegrationMode.ConserveMomentum;
            public bool AllowSubstepsForUnconstrainedBodies => false;
            public bool IntegrateVelocityForKinematics => false;

            public PoseIntegratorCallbacks(LevelPhysics physics) : this()
            {
                Physics = physics;
                Properties = physics.Properties;
            }

            public void Initialize(Simulation simulation)
            {
                /// <summary>
                /// Performs any required initialization logic after the Simulation instance has been constructed.
                /// </summary>
                /// <param name="simulation">Simulation that owns these callbacks.</param>

                //In this demo, we don't need to initialize anything.
                //If you had a simulation with per body gravity stored in a CollidableProperty<T> or something similar, having the simulation provided in a callback can be helpful.
            }

            public void PrepareForIntegration(float dt)
            {
                /// <summary>
                /// Callback invoked ahead of dispatches that may call into <see cref="IntegrateVelocity"/>.
                /// It may be called more than once with different values over a frame. For example, when performing bounding box prediction, velocity is integrated with a full frame time step duration.
                /// During substepped solves, integration is split into substepCount steps, each with fullFrameDuration / substepCount duration.
                /// The final integration pass for unconstrained bodies may be either fullFrameDuration or fullFrameDuration / substepCount, depending on the value of AllowSubstepsForUnconstrainedBodies. 
                /// </summary>
                /// <param name="dt">Current integration time step duration.</param>
                /// <remarks>This is typically used for precomputing anything expensive that will be used across velocity integration.</remarks>

                //No reason to recalculate gravity * dt for every body; just cache it ahead of time.
                if (Gravity.GetBool() == false)
                {
                    gravityDt = Vector3Wide.Broadcast(Vector3.Zero);
                }
                else
                {
                    gravityDt = Vector3Wide.Broadcast(Physics.GravityVec * dt);
                }
            }

            public void IntegrateVelocity(Vector<int> bodyIndices, Vector3Wide position, QuaternionWide orientation, BodyInertiaWide localInertia, Vector<int> integrationMask, int workerIndex, Vector<float> dt, ref BodyVelocityWide velocity)
            {
                /// <summary>
                /// Callback for a bundle of bodies being integrated.
                /// </summary>
                /// <param name="bodyIndices">Indices of the bodies being integrated in this bundle.</param>
                /// <param name="position">Current body positions.</param>
                /// <param name="orientation">Current body orientations.</param>
                /// <param name="localInertia">Body's current local inertia.</param>
                /// <param name="integrationMask">Mask indicating which lanes are active in the bundle. Active lanes will contain 0xFFFFFFFF, inactive lanes will contain 0.</param>
                /// <param name="workerIndex">Index of the worker thread processing this bundle.</param>
                /// <param name="dt">Durations to integrate the velocity over. Can vary over lanes.</param>
                /// <param name="velocity">Velocity of bodies in the bundle. Any changes to lanes which are not active by the integrationMask will be discarded.</param>

                //This also is a handy spot to implement things like position dependent gravity or per-body damping.
                //We don't have to check for kinematics; IntegrateVelocityForKinematics returns false in this type, so we'll never see them in this callback.
                //Note that these are SIMD operations and "Wide" types. There are Vector<float>.Count lanes of execution being evaluated simultaneously.
                //The types are laid out in array-of-structures-of-arrays (AOSOA) format. That's because this function is frequently called from vectorized contexts within the solver.
                //Transforming to "array of structures" (AOS) format for the callback and then back to AOSOA would involve a lot of overhead, so instead the callback works on the AOSOA representation directly.

                velocity.Linear += gravityDt;
            }
        }

        public class SimpleInterpolator
        {
            public Dictionary<int, RigidPose> PrevPoses = new Dictionary<int, RigidPose>();
            public List<RigidPose> CurPoses = new List<RigidPose>();
            public float Weight;

            public void CapturePoses(Simulation s)
            {
                var ab = s.Bodies.ActiveSet;
                PrevPoses.Clear();
                for (int i = 0; i < ab.Count; i++)
                {
                    PrevPoses[ab.IndexToHandle[i].Value] = ab.SolverStates[i].Motion.Pose;
                }
                if (PrevPoses.Count != ab.Count)
                { }
            }

            public void Interpolate(Simulation s, float weight)
            {
                Weight = Math.Max(Math.Min(weight, 1), 0);
                var ab = s.Bodies.ActiveSet;
                CurPoses.Clear();
                if (PrevPoses.Count != ab.Count)
                { }
                for (int i = 0; i < ab.Count; i++)
                {
                    var cur = ab.SolverStates[i].Motion.Pose;
                    var bh = ab.IndexToHandle[i].Value;
                    if (PrevPoses.TryGetValue(bh, out var prev) == false)
                    {
                        //body is newly activated... need to interpolate from its last known position!
                        //TODO: where to get that position value from? it might be newly added...
                        //TODO: for now, just use the current value, will look wonky though.
                        prev = cur;
                    }

                    //interpolate..
                    var p = Vector3.Lerp(prev.Position, cur.Position, weight);
                    var o = Quaternion.Normalize(Quaternion.Slerp(prev.Orientation, cur.Orientation, weight));
                    CurPoses.Add(new RigidPose(p, o));
                }
            }

        }


        public class DelayLoadSet<T> where T : unmanaged, IShape
        {
            public LevelPhysics Physics;
            public Dictionary<Collider, T> Loaded = new Dictionary<Collider, T>();
            public List<T> Unloaded = new List<T>();
            public object LoadedSyncRoot = new object();

            public DelayLoadSet(LevelPhysics p)
            {
                Physics = p;
            }

            public void SetLoaded(Collider c, T shape)
            {
                lock (LoadedSyncRoot)
                {
                    Loaded[c] = shape;
                }
            }

            public void AddLoadedToSimulation()
            {
                lock (LoadedSyncRoot)
                {
                    if (Loaded.Count > 0)
                    {
                        foreach (var kvp in Loaded)
                        {
                            var shape = kvp.Value;
                            var item = new PhysicsCacheItem();
                            item.Shape = Physics.Simulation.Shapes.Add(shape);
                            Physics.ColliderCache[kvp.Key] = item;
                        }
                        Loaded.Clear();
                    }
                }
            }


            public void Unload(Collider c, TypedIndex shapeid)
            {
                var shape = Physics.Simulation.Shapes.GetShape<T>(shapeid.Index);
                Unloaded.Add(shape);
            }

            public void DisposeUnloaded(Action<T> action)
            {
                if (Unloaded.Count > 0)
                {
                    var arr = Unloaded.ToArray();
                    Unloaded.Clear();

                    System.Threading.Tasks.Task.Run(() =>
                    {
                        lock (Physics.DelayLoadBufferPoolSyncRoot)//maybe change this
                        {
                            for (int i = 0; i < arr.Length; i++)
                            {
                                action(arr[i]);
                            }
                        }
                    });
                }
            }
        }


        public struct SimpleRayHitHandler : IRayHitHandler
        {
            public int IgnoreStaticHandle = -1;
            public int IgnoreDynamicHandle = -1;
            public int IgnoreKinematicHandle = -1;
            public PhysicsObjectConfig[] IgnoreObjects;
            public bool Hit;
            public float HitT = float.MaxValue;
            public Vector3 HitNormal;
            public CollidableReference HitCollidable;
            public int HitChildIndex = -1;

            public SimpleRayHitHandler()
            { }

            public void SetIgnoreConfig(ref PhysicsObjectConfig ignoreConfig)
            {
                if (ignoreConfig.Type == PhysicsObjectType.Static)
                {
                    IgnoreStaticHandle = ignoreConfig.Handle;
                }
                else if (ignoreConfig.Type == PhysicsObjectType.Dynamic)
                {
                    IgnoreDynamicHandle = ignoreConfig.Handle;
                }
                else
                {
                    IgnoreKinematicHandle = ignoreConfig.Handle;
                }
                IgnoreObjects = ignoreConfig.Children;
            }

            public bool AllowTest(CollidableReference collidable)
            {
                if (collidable.Mobility == CollidableMobility.Static)
                {
                    if (collidable.RawHandleValue == IgnoreStaticHandle) return false;
                }
                else if (collidable.Mobility == CollidableMobility.Dynamic)
                {
                    if (collidable.RawHandleValue == IgnoreDynamicHandle) return false;
                }
                else
                {
                    if (collidable.RawHandleValue == IgnoreKinematicHandle) return false;
                }
                if (IgnoreObjects != null)
                {
                    var cet = (collidable.Mobility == CollidableMobility.Static) ? PhysicsObjectType.Static :
                        (collidable.Mobility == CollidableMobility.Dynamic) ? PhysicsObjectType.Dynamic :
                        PhysicsObjectType.Kinematic;

                    for (int i = 0; i < IgnoreObjects.Length; i++)
                    {
                        ref var obj = ref IgnoreObjects[i];
                        if (obj.Type != cet) continue;
                        if (obj.Handle == collidable.RawHandleValue) return false;
                    }
                }
                return true;
            }
            public bool AllowTest(CollidableReference collidable, int childIndex)
            {
                return true;
            }
            public void OnRayHit(in RayData ray, ref float maximumT, float t, in Vector3 normal, CollidableReference collidable, int childIndex)
            {
                if (t > HitT) return;
                maximumT = (t < maximumT) ? t : maximumT;
                Hit = true;
                HitT = t;
                HitNormal = normal;
                HitCollidable = collidable;
                HitChildIndex = childIndex;
            }
        }
        public struct RaycastResult
        {
            public bool Hit;
            public float HitT;
            public Vector3 HitNormal;
            public Vector3 HitPosition;
            public Entity HitEntity;
        }
    }


    public enum PhysicsCommandType
    {
        AddEntity,
        RemoveEntity,
        PauseEntity,
        ResumeEntity,
        UpdateEntity,
        ResetEntity,
        ResetAll,
    }
    public struct PhysicsCommand
    {
        public PhysicsCommandType Type;
        public object Target;
        public object[] Args;

        public PhysicsCommand(PhysicsCommandType type, object target, params object[] args)
        {
            Type = type;
            Target = target;
            Args = args;
        }
    }

    public enum PhysicsObjectType
    {
        Static, //doesn't move
        Dynamic, //rigid body updated by simulation
        Kinematic, //movable object controlled by game engine, eg animated bones, characters etc
    }
    public struct PhysicsObjectState
    {
        public Vector3 Position;
        public Quaternion Orientation;
        public Vector3 Velocity;
        public Vector3 AngularVelocity;

        public PhysicsObjectState()
        {
            Position = Vector3.Zero;
            Orientation = Quaternion.Identity;
            Velocity = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
        }

        public RigidPose GetRigidPose()
        {
            return new RigidPose(Position, Orientation);
        }
    }
    public struct PhysicsObjectConfig
    {
        public PhysicsObjectRef Object;
        public PhysicsObjectType Type;
        public PhysicsObjectState InitialState;
        public PhysicsObjectConfig[] Children;
        public Collider Collider;
        public int Handle;
        public int[] Constraints;

        public PhysicsObjectConfig(in PhysicsObjectRef o, PhysicsObjectType type)
        {
            Object = o;
            Type = type;
            Collider = o.Collider;
        }
    }
    public struct PhysicsObjectRef
    {
        public Collider Collider;
        public Entity Entity;
        public Bone Bone;

        public PhysicsObjectRef(Entity e, Collider c, Bone b = null)
        {
            Collider = c;
            Entity = e;
            Bone = b;
        }

        public void SyncToPhysics(out PhysicsObjectState state)
        {
            if (Entity != null)
            {
                var ep = Entity.Position;
                var eo = Entity.Orientation;
                if (Collider.CenterOfMassOffset != Vector3.Zero)
                {
                    ep = ep + eo.Multiply(Collider.CenterOfMassOffset);
                }
                state.Position = ep;
                state.Orientation = eo;
                state.Velocity = Entity.Velocity;
                state.AngularVelocity = Entity.AngularVelocity;
            }
            else
            {
                state = new PhysicsObjectState();
            }
            if (Bone != null)
            {
                if (Bone.AnimTransform.Decompose(out var s, out var o, out var p))
                {
                    var eo = Entity.Orientation;
                    var ep = Entity.Position;
                    state.Orientation = o * eo;
                    state.Position = eo.Multiply(p) + ep;
                    //state.Velocity = eo.Multiply(state.Velocity);//is this right?
                    //state.AngularVelocity = eo.Multiply(state.AngularVelocity);//is this right?
                }
            }
            if (Collider.PartTransform.IsIdentity() == false)
            {
                var eo = Entity.Orientation;
                var ep = Entity.Position;
                var cp = Collider.PartTransform.Translation;
                var co = Collider.PartTransform.Orientation;
                state.Orientation = co * eo;
                state.Position = eo.Multiply(cp) + ep;
                //TODO: velocities!
            }
        }
        public void SyncFromPhysics(in PhysicsObjectState state)
        {
            var p = state.Position;
            var o = state.Orientation;
            var v = state.Velocity;
            var a = state.AngularVelocity;

            if (Bone != null)
            {
                Bone.PhysicsTranslation = p;
                Bone.PhysicsRotation = o;
                //perhaps bones need to have velocity too?
            }
            else if (Entity != null)
            {
                if (Collider.CenterOfMassOffset != Vector3.Zero)
                {
                    p = p - o.Multiply(Collider.CenterOfMassOffset);
                }
                Entity.SetTransform(p, o);
                Entity.Velocity = v;
                Entity.AngularVelocity = a;
            }
        }


        public PhysicsObjectRef GetChild(int i)
        {
            var cc = Collider.PartChildren[i] as Collider;
            var bo = (Bone)null;
            if ((cc != null) && (cc.BoneIndex >= 0) && (Entity != null))
            {
                var sk = Entity.Skeleton;// ?? Entity.Piece?.Skeleton;
                bo = sk?.GetBone(cc.BoneIndex);
            }
            var o = new PhysicsObjectRef(Entity, cc, bo);
            return o;
        }

    }

    public struct PhysicsCacheItem
    {
        public TypedIndex Shape;
        public int RefCount;
    }


    public struct PhysicsBodyProperties
    {
        public PhysicsCollisionFilter Filter;
        public float Friction;
    }

    public struct PhysicsCollisionFilter
    {
        public ulong SubgroupMembership;
        public ulong CollidableSubgroups;
        public int GroupId;
        public PhysicsCollisionFilter(int groupId)
        {
            GroupId = groupId;
            SubgroupMembership = ulong.MaxValue;
            CollidableSubgroups = ulong.MaxValue;
        }
        public PhysicsCollisionFilter(int groupId, int subgroupId)
        {
            GroupId = groupId;
            System.Diagnostics.Debug.Assert(subgroupId >= 0 && subgroupId < 64, "The subgroup field is a ulong; it can only hold 64 distinct subgroups.");
            SubgroupMembership = (1ul << subgroupId);
            CollidableSubgroups = ulong.MaxValue;
        }
        public PhysicsCollisionFilter(int groupId, ulong subgroupMembership, ulong collidableSubgroups)
        {
            GroupId = groupId;
            SubgroupMembership = subgroupMembership;
            CollidableSubgroups = collidableSubgroups;
        }
        public void DisableCollision(int subgroupId)
        {
            System.Diagnostics.Debug.Assert(subgroupId >= 0 && subgroupId < 64, "The subgroup field is a ulong; it can only hold 64 distinct subgroups.");
            CollidableSubgroups ^= (1ul << subgroupId);
        }
        public static void DisableCollision(ref PhysicsCollisionFilter filterA, ref PhysicsCollisionFilter filterB)
        {
            filterA.CollidableSubgroups &= ~filterB.SubgroupMembership;
            filterB.CollidableSubgroups &= ~filterA.SubgroupMembership;
        }
        [MI(MO.AggressiveInlining)]
        public static bool AllowCollision(in PhysicsCollisionFilter a, in PhysicsCollisionFilter b)
        {
            return a.GroupId != b.GroupId || (a.CollidableSubgroups & b.SubgroupMembership) > 0;
        }

    }
}
