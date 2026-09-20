
namespace CodeX.Core.Utilities
{
    public static class BitUtil
    {
        public static bool IsBitSet(uint value, int bit)
        {
            return (((value >> bit) & 1) > 0);
        }
        public static bool IsBitSet(ulong value, int bit)
        {
            return (((value >> bit) & 1) > 0);
        }
        public static uint SetBit(uint value, int bit)
        {
            return (value | (1u << bit));
        }
        public static ulong SetBit(ulong value, int bit)
        {
            return (value | (1ul << bit));
        }
        public static uint ClearBit(uint value, int bit)
        {
            return (value & (~(1u << bit)));
        }
        public static ulong ClearBit(ulong value, int bit)
        {
            return (value & (~(1ul << bit)));
        }
        public static uint UpdateBit(uint value, int bit, bool flag)
        {
            if (flag) return SetBit(value, bit);
            else return ClearBit(value, bit);
        }
        public static ulong UpdateBit(ulong value, int bit, bool flag)
        {
            if (flag) return SetBit(value, bit);
            else return ClearBit(value, bit);
        }
        public static uint RotateLeft(uint value, int count)
        {
            return (value << count) | (value >> (32 - count));
        }
        public static uint RotateRight(uint value, int count)
        {
            return (value >> count) | (value << (32 - count));
        }
        public static int FindHighestBit(uint value)
        {
            var lz = System.Numerics.BitOperations.LeadingZeroCount(value);
            return 31 - lz;
            //for (int i = 31; i >= 0; i--)
            //{
            //    if (((value >> i) & 1) == 1) return i;
            //}
            //return 0;//value was 0?
        }
        public static int FindHighestBit(ulong value)
        {
            var lz = System.Numerics.BitOperations.LeadingZeroCount(value);
            return 63 - lz;
        }
    }
}
