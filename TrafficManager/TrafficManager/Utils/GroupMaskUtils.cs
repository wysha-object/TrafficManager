using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static TrafficManager.Models.UI.UITypes;

namespace TrafficManager.Utils
{
    public static class GroupMaskUtils
    {
        public static ushort ToUshort(bool[] groupMask)
        {
            ushort rs = 0;
            for (int i = 0; i < 16; i++)
            {
                if (groupMask[i])
                {
                    rs |= (ushort)(1 << i);
                }
            }
            return rs;
        }

        public static bool[] ToArray(ushort groupMask)
        {
            var rs = new bool[16];
            for (int i = 0; i < 16; i++)
            {
                rs[i] = (groupMask & (1 << i)) != 0;
            }
            return rs;
        }
    }
}
