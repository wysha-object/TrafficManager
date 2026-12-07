using Unity.Entities;

namespace TrafficManager.Components
{
    public struct PathfindReprocessRequest : IComponentData
    {
        public uint m_Frame;
    }
}
