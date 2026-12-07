using Colossal.Serialization.Entities;
using Game.Pathfind;
using Game.Vehicles;
using TrafficManager.Models;
using Unity.Entities;

namespace TrafficManager.Utils
{
    public static class VehicleRulesUtils
    {
        public static T GetVehicleRule<T>(VehicleValues<T> vehicleRules, PathMethod pathMethod, CarTypes carTypes)
            where T : unmanaged, ISerializable
        {
            if ((pathMethod & PathMethod.Bicycle) != 0)
            {
                return vehicleRules.m_Bicycle;
            }
            else
            {
                if ((carTypes & CarTypes.PersonalCar) != 0)
                {
                    return vehicleRules.m_PersonalCar;
                }
                else if ((carTypes & CarTypes.Taxi) != 0)
                {
                    return vehicleRules.m_Taxi;
                }
                else if ((carTypes & CarTypes.PublicTransport) != 0)
                {
                    return vehicleRules.m_PublicTransport;
                }
                else if ((carTypes & CarTypes.DeliveryTruck) != 0)
                {
                    return vehicleRules.m_DeliveryTruck;
                }
                else if ((carTypes & CarTypes.Maintenance) != 0)
                {
                    return vehicleRules.m_Maintenance;
                }
                else if ((carTypes & CarTypes.Ambulance) != 0)
                {
                    return vehicleRules.m_Ambulance;
                }
                else if ((carTypes & CarTypes.Hearse) != 0)
                {
                    return vehicleRules.m_Hearse;
                }
                else if ((carTypes & CarTypes.GarbageTruck) != 0)
                {
                    return vehicleRules.m_GarbageTruck;
                }
                else if ((carTypes & CarTypes.FireTruck) != 0)
                {
                    return vehicleRules.m_FireTruck;
                }
                else if ((carTypes & CarTypes.Police) != 0)
                {
                    return vehicleRules.m_Police;
                }
                else if ((carTypes & CarTypes.PostVan) != 0)
                {
                    return vehicleRules.m_PostVan;
                }
            }
            return new T();
        }

        public static CarTypes GetCarTypes(
            Entity carEntity,
            ComponentLookup<PersonalCar> personalCarLookup,
            ComponentLookup<Taxi> taxiLookup,
            ComponentLookup<PublicTransport> publicTransportLookup,
            ComponentLookup<DeliveryTruck> deliveryTruckLookup,
            ComponentLookup<MaintenanceVehicle> maintenanceVehicleLookup,
            ComponentLookup<Ambulance> ambulanceLookup,
            ComponentLookup<Hearse> hearseLookup,
            ComponentLookup<GarbageTruck> garbageTruckLookup,
            ComponentLookup<FireEngine> fireEngineLookup,
            ComponentLookup<PoliceCar> policeCarLookup,
            ComponentLookup<PostVan> postVanLookup
        )
        {
            if (personalCarLookup.HasComponent(carEntity))
            {
                return CarTypes.PersonalCar;
            }
            else if (taxiLookup.HasComponent(carEntity))
            {
                return CarTypes.Taxi;
            }
            else if (publicTransportLookup.HasComponent(carEntity))
            {
                return CarTypes.PublicTransport;
            }
            else if (deliveryTruckLookup.HasComponent(carEntity))
            {
                return CarTypes.DeliveryTruck;
            }
            else if (maintenanceVehicleLookup.HasComponent(carEntity))
            {
                return CarTypes.Maintenance;
            }
            else if (ambulanceLookup.HasComponent(carEntity))
            {
                return CarTypes.Ambulance;
            }
            else if (hearseLookup.HasComponent(carEntity))
            {
                return CarTypes.Hearse;
            }
            else if (garbageTruckLookup.HasComponent(carEntity))
            {
                return CarTypes.GarbageTruck;
            }
            else if (fireEngineLookup.HasComponent(carEntity))
            {
                return CarTypes.FireTruck;
            }
            else if (policeCarLookup.HasComponent(carEntity))
            {
                return CarTypes.Police;
            }
            else if (postVanLookup.HasComponent(carEntity))
            {
                return CarTypes.PostVan;
            }
            return CarTypes.None;
        }
    }
}
