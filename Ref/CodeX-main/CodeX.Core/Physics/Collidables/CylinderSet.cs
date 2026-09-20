using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.CollisionDetection.CollisionTasks;
using BepuPhysics.CollisionDetection.SweepTasks;
using BepuPhysics.Trees;
using BepuUtilities;
using BepuUtilities.Memory;

namespace CodeX.Core.Physics.Collidables
{
    //based off the CustomVoxelCollidableDemo, as well as Mesh and BigCompound
    //this is just a set of oriented cylinders, essentially a compound but is self contained
    //and can be loaded on a background thread.

    public struct CylinderSet : IHomogeneousCompoundShape<Cylinder, CylinderWide>
    {
        public readonly int TypeId => 15;
        public Tree Tree;
        public Buffer<CylinderSetChild> Children;
        public readonly int ChildCount => Children.Length;

        public CylinderSet(Buffer<CylinderSetChild> children, BufferPool pool)
        {
            Children = children;
            Tree = new Tree(pool, children.Length);
            pool.Take(children.Length, out Buffer<BoundingBox> bounds);
            for (int i = 0; i < children.Length; ++i)
            {
                ref var child = ref children[i];
                ref var childBounds = ref bounds[i];
                child.Shape.ComputeBounds(in child.LocalPose.Orientation, out var childMin, out var childMax);
                childBounds.Min = childMin + child.LocalPose.Position;
                childBounds.Max = childMax + child.LocalPose.Position;
            }
            Tree.SweepBuild(pool, bounds);
            pool.Return(ref bounds);
        }

        public readonly ShapeBatch CreateShapeBatch(BufferPool pool, int initialCapacity, Shapes shapeBatches)
        {
            return new HomogeneousCompoundShapeBatch<CylinderSet, Cylinder, CylinderWide>(pool, initialCapacity);
        }
        public readonly void ComputeBounds(in Quaternion orientation, out Vector3 min, out Vector3 max)
        {
            Matrix3x3.CreateFromQuaternion(orientation, out var basis);
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            for (int i = 0; i < Children.Length; ++i)
            {
                ref var child = ref Children[i];
                Compound.GetRotatedChildPose(in child.LocalPose, in orientation, out var rotatedLocalPose);
                child.Shape.ComputeBounds(in rotatedLocalPose.Orientation, out var childMin, out var childMax);
                childMin += rotatedLocalPose.Position;
                childMax += rotatedLocalPose.Position;
                BoundingBox.CreateMerged(in min, in max, in childMin, in childMax, out min, out max);
            }
        }

        private struct LeafTester<TRayHitHandler> : IRayLeafTester where TRayHitHandler : struct, IShapeRayHitHandler
        {
            public unsafe CylinderSetChild* Children;
            public TRayHitHandler Handler;
            public Matrix3x3 Orientation;
            public RayData OriginalRay;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public unsafe LeafTester(in Buffer<CylinderSetChild> children, in TRayHitHandler handler, in Matrix3x3 orientation, in RayData originalRay)
            {
                Children = children.Memory;
                Handler = handler;
                Orientation = orientation;
                OriginalRay = originalRay;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public unsafe void TestLeaf(int leafIndex, RayData* ray, float* maximumT)
            {
                if (Handler.AllowTest(leafIndex))
                {
                    ref var child = ref Children[leafIndex];
                    if (child.Shape.RayTest(child.LocalPose, ray->Origin, ray->Direction, out var t, out var normal) && t <= *maximumT)
                    {
                        Matrix3x3.Transform(normal, Orientation, out normal);
                        Handler.OnRayHit(OriginalRay, ref *maximumT, t, normal, leafIndex);
                    }
                }
            }
        }

        public readonly unsafe void RayTest<TRayHitHandler>(in RigidPose pose, in RayData ray, ref float maximumT, ref TRayHitHandler hitHandler) where TRayHitHandler : struct, IShapeRayHitHandler
        {
            LeafTester<TRayHitHandler> leafTester;
            leafTester.Children = Children.Memory;
            leafTester.Handler = hitHandler;
            Matrix3x3.CreateFromQuaternion(pose.Orientation, out leafTester.Orientation);
            leafTester.OriginalRay = ray;
            Matrix3x3.TransformTranspose(ray.Origin - pose.Position, leafTester.Orientation, out var localOrigin);
            Matrix3x3.TransformTranspose(ray.Direction, leafTester.Orientation, out var localDirection);
            Tree.RayCast(localOrigin, localDirection, ref maximumT, ref leafTester);
            //The leaf tester could have mutated the hit handler; copy it back over.
            hitHandler = leafTester.Handler;
        }
        public readonly unsafe void RayTest<TRayHitHandler>(in RigidPose pose, ref RaySource rays, ref TRayHitHandler hitHandler) where TRayHitHandler : struct, IShapeRayHitHandler
        {
            LeafTester<TRayHitHandler> leafTester;
            leafTester.Children = Children.Memory;
            leafTester.Handler = hitHandler;
            Matrix3x3.CreateFromQuaternion(pose.Orientation, out leafTester.Orientation);
            Matrix3x3.Transpose(leafTester.Orientation, out var inverseOrientation);
            for (int i = 0; i < rays.RayCount; ++i)
            {
                rays.GetRay(i, out var ray, out var maximumT);
                leafTester.OriginalRay = *ray;
                Matrix3x3.Transform(ray->Origin - pose.Position, inverseOrientation, out var localOrigin);
                Matrix3x3.Transform(ray->Direction, inverseOrientation, out var localDirection);
                Tree.RayCast(localOrigin, localDirection, ref *maximumT, ref leafTester);
            }
            //The leaf tester could have mutated the hit handler; copy it back over.
            hitHandler = leafTester.Handler;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void GetLocalChild(int childIndex, out Cylinder childData)
        {
            ref var child = ref Children[childIndex];
            childData = child.Shape;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void GetPosedLocalChild(int childIndex, out Cylinder childData, out RigidPose childPose)
        {
            ref var child = ref Children[childIndex];
            childData = child.Shape;
            childPose = child.LocalPose;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly void GetLocalChild(int childIndex, ref CylinderWide childData)
        {
            //This function provides a reference to a lane in an AOSOA structure.
            //We are to fill in the first lane and ignore the others.
            ref var shape = ref Children[childIndex].Shape;
            GatherScatter.GetFirst(ref childData.Radius) = shape.Radius;
            GatherScatter.GetFirst(ref childData.HalfLength) = shape.HalfLength;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly unsafe void FindLocalOverlaps<TOverlaps, TSubpairOverlaps>(ref Buffer<OverlapQueryForPair> pairs, BufferPool pool, Shapes shapes, ref TOverlaps overlaps) where TOverlaps : struct, ICollisionTaskOverlaps<TSubpairOverlaps> where TSubpairOverlaps : struct, ICollisionTaskSubpairOverlaps
        {
            //All this enumerator does is take an overlap reported by the GetOverlaps function and add it to the overlaps list.
            ShapeTreeOverlapEnumerator<TSubpairOverlaps> enumerator;
            enumerator.Pool = pool;
            for (int i = 0; i < pairs.Length; ++i)
            {
                ref var pair = ref pairs[i];
                ref var set = ref Unsafe.AsRef<CylinderSet>(pair.Container);
                enumerator.Overlaps = Unsafe.AsPointer(ref overlaps.GetOverlapsForPair(i));
                set.Tree.GetOverlaps(pair.Min, pair.Max, ref enumerator);
            }
        }
        public readonly unsafe void FindLocalOverlaps<TOverlaps>(in Vector3 min, in Vector3 max, in Vector3 sweep, float maximumT, BufferPool pool, Shapes shapes, void* overlaps) where TOverlaps : ICollisionTaskSubpairOverlaps
        {
            //Similar to the non-swept FindLocalOverlaps function above, this just adds the overlaps to the provided collection.
            //Some unfortunate loss of type information due to some language limitations around generic pointers- pretend the overlaps pointer has type TOverlaps*.
            //It will when C# allows it.
            ShapeTreeSweepLeafTester<TOverlaps> enumerator;
            enumerator.Pool = pool;
            enumerator.Overlaps = overlaps;
            Tree.Sweep(min, max, sweep, maximumT, ref enumerator);
        }

        public void Dispose(BufferPool pool)
        {
            Tree.Dispose(pool);
            pool.Return(ref Children);
        }


        public static void RegisterTypes(Simulation s)
        {
            //The narrow phase must be notified about the existence of the new collidable type. For every pair type we want to support, a collision task must be registered.
            //All of the default engine types are registered upon simulation creation by a call to DefaultTypes.CreateDefaultCollisionTaskRegistry.
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<Sphere, CylinderSet, ConvexCompoundOverlapFinder<Sphere, SphereWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<Capsule, CylinderSet, ConvexCompoundOverlapFinder<Capsule, CapsuleWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<Box, CylinderSet, ConvexCompoundOverlapFinder<Box, BoxWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<Triangle, CylinderSet, ConvexCompoundOverlapFinder<Triangle, TriangleWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<Cylinder, CylinderSet, ConvexCompoundOverlapFinder<Cylinder, CylinderWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new ConvexCompoundCollisionTask<ConvexHull, CylinderSet, ConvexCompoundOverlapFinder<ConvexHull, ConvexHullWide, CylinderSet>, ConvexCylinderSetContinuations, NonconvexReduction>());

            s.NarrowPhase.CollisionTaskRegistry.Register(new CompoundPairCollisionTask<Compound, CylinderSet, CompoundPairOverlapFinder<Compound, CylinderSet>, CompoundCylinderSetContinuations<Compound>, NonconvexReduction>());
            s.NarrowPhase.CollisionTaskRegistry.Register(new CompoundPairCollisionTask<BigCompound, CylinderSet, CompoundPairOverlapFinder<BigCompound, CylinderSet>, CompoundCylinderSetContinuations<BigCompound>, NonconvexReduction>());

            //Note that this demo excludes mesh-Set and Set-Set pairs. Those get a little more complicated since there's some gaps in the pre-built helpers.
            //If you wanted to make your own, look into the various types related to meshes. They're a good starting point, although I'm not exactly happy with the complexity of the
            //current design. They might receive some significant changes- keep that in mind if you create anything which depends heavily on their current implementation.

            //To support sweep tests, we must also register sweep tasks. No extra work is required to support these; the interface implementation on the shape is good enough.
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<Sphere, SphereWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<Sphere, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<Capsule, CapsuleWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<Capsule, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<Box, BoxWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<Box, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<Triangle, TriangleWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<Triangle, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<Cylinder, CylinderWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<Cylinder, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new ConvexHomogeneousCompoundSweepTask<ConvexHull, ConvexHullWide, CylinderSet, Cylinder, CylinderWide, ConvexCompoundSweepOverlapFinder<ConvexHull, CylinderSet>>());

            s.NarrowPhase.SweepTaskRegistry.Register(new CompoundHomogeneousCompoundSweepTask<Compound, CylinderSet, Cylinder, CylinderWide, CompoundPairSweepOverlapFinder<Compound, CylinderSet>>());
            s.NarrowPhase.SweepTaskRegistry.Register(new CompoundHomogeneousCompoundSweepTask<BigCompound, CylinderSet, Cylinder, CylinderWide, CompoundPairSweepOverlapFinder<BigCompound, CylinderSet>>());
            //Supporting Set-mesh and Set-Set would again require a bit more effort, though a bit less than the collision task equivalents would.
        }

    }

    public struct CylinderSetChild
    {
        public Cylinder Shape;
        public RigidPose LocalPose;
    }



    public struct ConvexCylinderSetContinuations : IConvexCompoundContinuationHandler<NonconvexReduction>
    {
        public CollisionContinuationType CollisionContinuationType => CollisionContinuationType.NonconvexReduction;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref NonconvexReduction CreateContinuation<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, int childCount, in BoundsTestedPair pair, in OverlapQueryForPair pairQuery, out int index) where TCallbacks : struct, ICollisionCallbacks
        {
            ////can't use this handy function because it's making a compile error? so its contents are below...
            //return ref collisionBatcher.NonconvexReductions.CreateContinuation(childCount, collisionBatcher.Pool, out continuationIndex);
            ref var r = ref collisionBatcher.NonconvexReductions;
            var pool = collisionBatcher.Pool;
            if (!r.Continuations.Allocated)
            {
                pool.TakeAtLeast(64, out r.Continuations);
                r.IdPool = new IdPool(64, pool);
            }

            index = r.IdPool.Take();
            if (index >= r.Continuations.Length)
            {
                pool.ResizeToAtLeast(ref r.Continuations, index + 1, index);
            }

            r.Continuations[index].Create(childCount, pool);
            return ref r.Continuations[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void GetChildData<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, ref NonconvexReductionChild continuationChild, in BoundsTestedPair pair, int shapeTypeA, int childIndexB, out RigidPose childPoseB, out int childTypeB, out void* childShapeDataB) where TCallbacks : struct, ICollisionCallbacks
        {
            ref var set = ref Unsafe.AsRef<CylinderSet>(pair.B);
            ref var child = ref set.Children[childIndexB];
            Compound.GetRotatedChildPose(in child.LocalPose, in pair.OrientationB, out childPoseB);
            childTypeB = Cylinder.Id;
            //The collision batcher accumulates pairs to process by pointer, since in almost every other case the shape data is available by pointer already.
            //But in the box set case, we don't actually have an explicit shape (or a secondary storage location as we have in MeshReductions).
            //We can't just allocate a shape on the stack and return a pointer to it- the data needs to be valid until the collision batcher flushes that type batch.
            //Fortunately, the collision batcher exposes a handy per-pair-type heap allocated memory blob that we can use to store the shape data.
            //When the collision batcher flushes, it'll automatically get cleaned up.
            var shape = child.Shape;
            var shapeSize = 8;
            //This reinterprets the vector3 as a Box to copy into the cache, which is a bit gross.
            //The shape cache doesn't actually have any type information- it's just strategically placed memory.
            //In other words, we're just giving a place for these 4 bytes to live until the flush.
            collisionBatcher.CacheShapeB(shapeTypeA, childTypeB, Unsafe.AsPointer(ref shape), shapeSize, out childShapeDataB);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void ConfigureContinuationChild<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, ref NonconvexReduction continuation, int continuationChildIndex, in BoundsTestedPair pair, int shapeTypeA, int childIndexB, out RigidPose childPoseB, out int childTypeB, out void* childShapeDataB) where TCallbacks : struct, ICollisionCallbacks
        {
            ref var continuationChild = ref continuation.Children[continuationChildIndex];
            GetChildData(ref collisionBatcher, ref continuationChild, pair, shapeTypeA, childIndexB, out childPoseB, out childTypeB, out childShapeDataB);
            //Collision processors expect data to be provided in a specific order. The flip mask is used to make sure we're giving the data in the proper order.
            //The collision batcher also takes into account the flip mask when reporting collision data through callbacks to preserve original user order.
            if (pair.FlipMask < 0)
            {
                continuationChild.ChildIndexA = childIndexB;
                continuationChild.ChildIndexB = 0;
                continuationChild.OffsetA = childPoseB.Position;
                continuationChild.OffsetB = default;
            }
            else
            {
                continuationChild.ChildIndexA = 0;
                continuationChild.ChildIndexB = childIndexB;
                continuationChild.OffsetA = default;
                continuationChild.OffsetB = childPoseB.Position;
            }
        }
    }

    public unsafe struct CompoundCylinderSetContinuations<TCompoundA> : ICompoundPairContinuationHandler<NonconvexReduction> where TCompoundA : ICompoundShape
    {
        public CollisionContinuationType CollisionContinuationType => CollisionContinuationType.NonconvexReduction;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref NonconvexReduction CreateContinuation<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, int totalChildCount, ref Buffer<ChildOverlapsCollection> pairOverlaps, ref Buffer<OverlapQueryForPair> pairQueries, in BoundsTestedPair pair, out int index) where TCallbacks : struct, ICollisionCallbacks
        {
            ////can't use this handy function because it's making a compile error? so its contents are below...
            //return ref collisionBatcher.NonconvexReductions.CreateContinuation(totalChildCount, collisionBatcher.Pool, out continuationIndex);
            ref var r = ref collisionBatcher.NonconvexReductions;
            var pool = collisionBatcher.Pool;
            if (!r.Continuations.Allocated)
            {
                pool.TakeAtLeast(64, out r.Continuations);
                r.IdPool = new IdPool(64, pool);
            }

            index = r.IdPool.Take();
            if (index >= r.Continuations.Length)
            {
                pool.ResizeToAtLeast(ref r.Continuations, index + 1, index);
            }

            r.Continuations[index].Create(totalChildCount, pool);
            return ref r.Continuations[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void GetChildAData<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, ref NonconvexReduction continuation, in BoundsTestedPair pair, int childIndexA, out RigidPose childPoseA, out int childTypeA, out void* childShapeDataA) where TCallbacks : struct, ICollisionCallbacks
        {
            ref var compoundA = ref Unsafe.AsRef<TCompoundA>(pair.A);
            ref var compoundChildA = ref compoundA.GetChild(childIndexA);
            Compound.GetRotatedChildPose(compoundChildA.LocalPose, pair.OrientationA, out childPoseA);
            childTypeA = compoundChildA.ShapeIndex.Type;
            collisionBatcher.Shapes[childTypeA].GetShapeData(compoundChildA.ShapeIndex.Index, out childShapeDataA, out _);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void ConfigureContinuationChild<TCallbacks>(ref CollisionBatcher<TCallbacks> collisionBatcher, ref NonconvexReduction continuation, int continuationChildIndex, in BoundsTestedPair pair, int childIndexA, int childTypeA, int childIndexB, in RigidPose childPoseA, out RigidPose childPoseB, out int childTypeB, out void* childShapeDataB) where TCallbacks : struct, ICollisionCallbacks
        {
            ref var continuationChild = ref continuation.Children[continuationChildIndex];
            ConvexCylinderSetContinuations.GetChildData(ref collisionBatcher, ref continuationChild, pair, childTypeA, childIndexB, out childPoseB, out childTypeB, out childShapeDataB);
            if (pair.FlipMask < 0)
            {
                continuationChild.ChildIndexA = childIndexB;
                continuationChild.ChildIndexB = childIndexA;
                continuationChild.OffsetA = childPoseB.Position;
                continuationChild.OffsetB = childPoseA.Position;
            }
            else
            {
                continuationChild.ChildIndexA = childIndexA;
                continuationChild.ChildIndexB = childIndexB;
                continuationChild.OffsetA = childPoseA.Position;
                continuationChild.OffsetB = childPoseB.Position;
            }
        }

    }
}
