using System;
using System.Collections.Generic;

namespace TrafficManager.Utils
{
    public static class EqualityComparerUtils
    {
        public sealed class ListEqualityComparer<T> : EqualityComparer<List<T>>
        {
            public static ListEqualityComparer<T> Instance { get; } = new ListEqualityComparer<T>();

            private ListEqualityComparer() { }

            public override bool Equals(List<T> x, List<T> y)
            {
                if (ReferenceEquals(x, y))
                    return true;
                if (x == null || y == null || x.Count != y.Count)
                    return false;

                var comparer = EqualityComparer<T>.Default;
                for (int i = 0; i < x.Count; i++)
                {
                    if (!comparer.Equals(x[i], y[i]))
                        return false;
                }
                return true;
            }

            public override int GetHashCode(List<T> obj)
            {
                if (obj == null)
                    return 0;

                var hash = new HashCode();
                for (int i = 0; i < obj.Count; i++)
                    hash.Add(obj[i]);
                return hash.ToHashCode();
            }
        }
    }
}
