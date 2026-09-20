using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Games.Galaxia.Core
{

    public class Cache<TKey, TVal>
    {
        //TODO..?
        //least-recently-used cache of fixed size
        
        public int Capacity;
        public int Multiplier;
        public int Count;
        //public List<TVal> Values;
        //public LinkedList<TKey> Keys;
        //public Dictionary<TKey, > Map;

    }

    public class IndexCache
    {
        //a pool of fixed size, providing a lookup from a Seed to a least-recently-used index

        public int Capacity;
        public int Count;
        public Dictionary<Seed, int> Dict;
        public Seed[] Keys;//reverse lookup to go from array index to seed
        public int[] FwdLinks;//each item is the index to the next
        public int[] BackLinks;//each item is the index to the previous
        public int First;//index of the first link (most recently used)
        public int Last;//index of the last link (least recently used)


        public IndexCache(int capacity)
        {
            Capacity = capacity;
            Count = 0;
            Dict = new Dictionary<Seed, int>(capacity);
            Keys = new Seed[capacity];
            FwdLinks = new int[capacity];
            BackLinks = new int[capacity];
            First = -1;
            Last = -1;
        }

        public int Allocate(in Seed seed, out bool wasCached)
        {

            //try find existing seed in the cache, return that index if found
            wasCached = Dict.TryGetValue(seed, out var i);
            if (wasCached)
            {
                BringToFront(i);
                return i;
            }

            //if the cache isn't full yet, use the current count
            if (Count < Capacity)
            {
                i = Count;//this part same as Add()
                AddFirst(i);
                Count++;
                Dict[seed] = i;
                Keys[i] = seed;
                return i;
            }

            //otherwise take the oldest index and remove the old seed
            i = Last;//this part same as TakeOldest()
            BringToFront(i);
            Dict.Remove(Keys[i]);
            Dict[seed] = i;
            Keys[i] = seed;
            return i;
        }

        public int Get(in Seed seed, out bool found)
        {
            found = Dict.TryGetValue(seed, out var i);
            if (found)
            {
                BringToFront(i);
                return i;
            }
            return -1;
        }

        public bool TryGet(in Seed seed, out int i)
        {
            if (Dict.TryGetValue(seed, out i))
            {
                BringToFront(i);
                return true;
            }
            return false;
        }

        public int TakeOldest(in Seed seed)
        {
            //only use this when full!
            var i = Last;
            BringToFront(i);
            Dict.Remove(Keys[i]);
            Dict[seed] = i;
            Keys[i] = seed;
            return i;
        }

        public int Add(in Seed seed)
        {
            //only use this when not full!
            var i = Count;
            AddFirst(i);
            Count++;
            Dict[seed] = i;
            Keys[i] = seed;
            return i;
        }

        [MI(MO.AggressiveInlining)] private void Remove(int i)
        {
            var next = FwdLinks[i];
            var prev = BackLinks[i];
            if (next >= 0) BackLinks[next] = prev;
            if (prev >= 0) FwdLinks[prev] = next;
            if (First == i) First = next;
            if (Last == i) Last = prev;
        }
        [MI(MO.AggressiveInlining)] private void AddFirst(int i)
        {
            if (First >= 0) BackLinks[First] = i;
            if (Last < 0) Last = i;
            BackLinks[i] = -1;
            FwdLinks[i] = First;
            First = i;
        }
        [MI(MO.AggressiveInlining)] private void BringToFront(int i)
        {
            Remove(i);
            AddFirst(i);
        }
    }
}
