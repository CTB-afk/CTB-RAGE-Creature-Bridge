using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace CodeX.Core.Engine
{

    public class SimpleCache<TKey, TValue> //where TKey : struct
    {
        //simple dictionary based cache that will hold onto items for reuse in the next frame
        public Dictionary<TKey, TValue> Current = new Dictionary<TKey, TValue>();
        public Dictionary<TKey, TValue> Previous = new Dictionary<TKey, TValue>();

        public void BeginFrame()
        {
            var oltmp = Previous;
            Previous = Current;
            Current = oltmp;
            Current.Clear();
        }

        public bool TryGet(in TKey key, out TValue val)
        {
            if (Current.TryGetValue(key, out val))
            {
                return true;
            }
            if (Previous.TryGetValue(key, out val))
            {
                Current[key] = val;
                return true;
            }
            return false;
        }
        public void Create(in TKey key, in TValue val)
        {
            Current[key] = val;
        }

        public TValue GetOrCreate(in TKey key, Func<TValue> createFunc)
        {
            //Don't use this! use TryGet/Create instead!
            TValue o;
            if (Current.TryGetValue(key, out o))
            {
                return o;
            }
            if (Previous.TryGetValue(key, out o) == false)
            {
                o = createFunc();
            }
            Current[key] = o;
            return o;
        }

    }


}
