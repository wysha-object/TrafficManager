using Colossal.Serialization.Entities;

namespace TrafficManager.Models
{
    public struct VehicleValues<T>
    {
        public T m_PersonalCar;
        public T m_Taxi;
        public T m_PublicTransport;
        public T m_DeliveryTruck;
        public T m_Maintenance;
        public T m_Ambulance;
        public T m_Hearse;
        public T m_GarbageTruck;
        public T m_FireTruck;
        public T m_Police;
        public T m_PostVan;
        public T m_Bicycle;
    }
}
