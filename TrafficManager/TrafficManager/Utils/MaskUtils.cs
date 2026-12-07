namespace TrafficManager.Utils
{
    public static class MaskUtils
    {
        public static ushort ToUshort(bool[] mask)
        {
            ushort rs = 0;
            for (int i = 0; i < 16; i++)
            {
                if (mask[i])
                {
                    rs |= (ushort)(1 << i);
                }
            }
            return rs;
        }

        public static bool[] ToArray(ushort mask)
        {
            var rs = new bool[16];
            for (int i = 0; i < 16; i++)
            {
                rs[i] = (mask & (1 << i)) != 0;
            }
            return rs;
        }

        public static ushort SetBit(ushort mask, int index, bool value)
        {
            return value ? (ushort)(mask | (1 << index)) : (ushort)(mask & (~(1 << index)));
        }

        public static ushort RemoveBit(ushort mask, int index)
        {
            return (ushort)(((ushort)(mask << (16 - index)) >> (16 - index)) | ((mask >> (index + 1)) << index));
        }

        public static ushort CopyBit(ushort mask1, ushort mask2, int sourceIndex, int targetIndex)
        {
            return (ushort)((mask1 & (~(1 << targetIndex))) | (((mask2 >> sourceIndex) & 1) << targetIndex));
        }

        public static ushort SwapBit(ushort mask, int index1, int index2)
        {
            return (ushort)((mask & (~(1 << index1)) & (~(1 << index2))) | (((mask >> index1) & 1) << index2) | (((mask >> index2) & 1) << index1));
        }
    }
}
