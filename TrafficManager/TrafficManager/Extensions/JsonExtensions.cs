using System;
using Colossal.Annotations;
using Colossal.UI.Binding;

namespace TrafficManager.Extensions
{
    public static class IJsonReaderExtensions
    {
        public static void Read<T>(this IJsonReader reader, out T value)
            where T : struct, IJsonReadable
        {
            value = default;
            value.Read(reader);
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

        public static void TryRead<T>(this IJsonReader reader, out T value)
        {
            value = default;
            if (value is IJsonReadable readableValue)
            {
                readableValue.Read(reader);
                value = (T)readableValue;
            }
            else if (value is float)
            {
                reader.Read(out float floatValue);
                value = (T)(object)floatValue;
            }
            else if (value is bool)
            {
                reader.Read(out bool boolValue);
                value = (T)(object)boolValue;
            }
            else
            {
                throw new InvalidOperationException($"Unsupported UI field value type: {typeof(T).FullName}");
            }
        }

        public static void TryWrite<T>(this IJsonWriter writer, T value)
        {
            if (value is IJsonWritable writableValue)
            {
                writer.Write(writableValue);
            }
            else if (value is float floatValue)
            {
                writer.Write(floatValue);
            }
            else if (value is bool boolValue)
            {
                writer.Write(boolValue);
            }
            else
            {
                throw new InvalidOperationException($"Unsupported UI field value type: {typeof(T).FullName}");
            }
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
