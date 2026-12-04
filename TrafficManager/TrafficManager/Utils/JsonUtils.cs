using System.Collections.Generic;
using Colossal.Annotations;
using Colossal.UI.Binding;

namespace TrafficManager.Utils
{
    public static class JsonUtils
    {
        public static void Read<T>(this IJsonReader reader, out T value)
            where T : struct, IJsonReadable
        {
            value = default;
            value.Read(reader);
        }

        public static void Read(this IJsonReader reader, out bool[] value)
        {
            int length = (int)reader.ReadArrayBegin();
            value = new bool[length];
            for (int i = 0; i < length; i++)
            {
                reader.ReadArrayElement((ulong)i);
                reader.Read(out value[i]);
            }
            reader.ReadArrayEnd();
        }

        public static void Write(this IJsonWriter writer, [CanBeNull] float[] value)
        {
            if (value != null)
            {
                int num = value.Length;
                writer.ArrayBegin(num);
                for (int i = 0; i < num; i++)
                {
                    writer.Write(value[i]);
                }
                writer.ArrayEnd();
            }
            else
            {
                writer.WriteNull();
            }
        }

        public static void Write(this IJsonWriter writer, [CanBeNull] bool[] value)
        {
            if (value != null)
            {
                int num = value.Length;
                writer.ArrayBegin(num);
                for (int i = 0; i < num; i++)
                {
                    writer.Write(value[i]);
                }
                writer.ArrayEnd();
            }
            else
            {
                writer.WriteNull();
            }
        }
    }
}
