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
        // Mod.log が定義されていない場合、こちらでロガーを取得してください
        private static readonly ILog log = LogManager.GetLogger("ZeroCapacitySystem");

        protected override void OnUpdate()
        {
            if (m_Initialized) return;

            var prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();

            // 公園データを持つPrefabをクエリ
            EntityQuery query = GetEntityQuery(ComponentType.ReadOnly<ParkData>());

            if (query.IsEmptyIgnoreFilter)
            {
                log.Info("No ParkData prefabs found yet. Waiting...");
                return;
            }

            int updatedCount = 0;
            int addedCount = 0;

            using (var prefabEntities = query.ToEntityArray(Allocator.Temp))
            {
                log.Info($"Starting capacity override for {prefabEntities.Length} prefabs...");

                foreach (var prefabEntity in prefabEntities)
                {
                    // Prefabの名前を取得（解析に不可欠）
                    string prefabName = "Unknown";
                    if (EntityManager.TryGetComponent<PrefabData>(prefabEntity, out var pData))
                    {
                        var prefabInfo = prefabSystem.GetPrefab<PrefabBase>(pData);
                        prefabName = prefabInfo.name;
                    }

                    if (EntityManager.HasComponent<BuildingPropertyData>(prefabEntity))
                    {
                        var property = EntityManager.GetComponentData<BuildingPropertyData>(prefabEntity);

                        log.Debug($"[Update] Prefab: {prefabName} | Old Res: {property.m_ResidentialProperties}, Multi: {property.m_SpaceMultiplier}");

                        property.m_ResidentialProperties = 0;
                        property.m_SpaceMultiplier = 0;
                        property.m_AllowedSold = Game.Economy.Resource.NoResource;

                        EntityManager.SetComponentData(prefabEntity, property);
                        updatedCount++;
                    }
                    else
                    {
                        // PropertyDataがないもの（LotSize/4が適用される対象）
                        log.Debug($"[Add] Prefab: {prefabName} | No BuildingPropertyData found. Adding new to force zero.");

                        EntityManager.AddComponentData(prefabEntity, new BuildingPropertyData
                        {
                            m_ResidentialProperties = 0,
                            m_SpaceMultiplier = 0
                        });
                        addedCount++;
                    }
                }
            }

            log.Info($"--- Capacity Override Complete ---");
            log.Info($"Total Prefabs Processed: {updatedCount + addedCount}");
            log.Info($"Existing Properties Updated: {updatedCount}");
            log.Info($"New Properties Added: {addedCount}");
            log.Info($"----------------------------------");

            m_Initialized = true;
            this.Enabled = false;
        }
    }
}