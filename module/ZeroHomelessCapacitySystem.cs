using Colossal.Entities;
using Colossal.Logging;
using Game.Buildings;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace NoHomelessSpaces
{
    [UpdateAfter(typeof(PrefabSystem))]
    public partial class ZeroHomelessCapacitySystem : SystemBase
    {
        private bool m_Initialized = false;

        protected override void OnUpdate()
        {
            if (m_Initialized) return;

            var prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();

            EntityQuery query = GetEntityQuery(ComponentType.ReadOnly<ParkData>());

            if (query.IsEmptyIgnoreFilter)
            {
                Mod.log.Info("No ParkData prefabs found yet. Waiting...");
                return;
            }

            int updatedCount = 0;
            int addedCount = 0;

            using (var prefabEntities = query.ToEntityArray(Allocator.Temp))
            {
                Mod.log.Info($"Starting capacity override for {prefabEntities.Length} prefabs...");

                foreach (var prefabEntity in prefabEntities)
                {
                    string prefabName = "Unknown";
                    if (EntityManager.TryGetComponent<PrefabData>(prefabEntity, out var pData))
                    {
                        var prefabInfo = prefabSystem.GetPrefab<PrefabBase>(pData);
                        prefabName = prefabInfo.name;
                    }

                    if (EntityManager.HasComponent<BuildingPropertyData>(prefabEntity))
                    {
                        var property = EntityManager.GetComponentData<BuildingPropertyData>(prefabEntity);

                        Mod.log.Debug($"[Update] Prefab: {prefabName} | Old Res: {property.m_ResidentialProperties}, Multi: {property.m_SpaceMultiplier}");

                        property.m_ResidentialProperties = 0;
                        property.m_SpaceMultiplier = 0;
                        property.m_AllowedSold = Game.Economy.Resource.NoResource;

                        EntityManager.SetComponentData(prefabEntity, property);
                        updatedCount++;
                    }
                    else
                    {
                        Mod.log.Debug($"[Add] Prefab: {prefabName} | No BuildingPropertyData found. Adding new to force zero.");

                        EntityManager.AddComponentData(prefabEntity, new BuildingPropertyData
                        {
                            m_ResidentialProperties = 0,
                            m_SpaceMultiplier = 0
                        });
                        addedCount++;
                    }
                }
            }

            Mod.log.Info($"--- Capacity Override Complete ---");
            Mod.log.Info($"Total Prefabs Processed: {updatedCount + addedCount}");
            Mod.log.Info($"Existing Properties Updated: {updatedCount}");
            Mod.log.Info($"New Properties Added: {addedCount}");
            Mod.log.Info($"----------------------------------");

            m_Initialized = true;
            this.Enabled = false;
        }
    }
}