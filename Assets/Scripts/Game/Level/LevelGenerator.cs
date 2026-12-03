using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;

namespace Level
{
    public class LevelGenerator : NetworkBehaviour
    {
        [Header("Level Params")]
        [SerializeField] private GameObject _startModule;
        [SerializeField] private GameObject _endModule;
        [SerializeField] private List<GameObject> _middleModules;
        [SerializeField] private List<GameObject> _bossModules;
        [SerializeField] private List<GameObject> _lootModules;
        [SerializeField] private NavMeshSurface navMeshSurface;
        public int maxDepth = 5;
        private int requiredBossCount = 1;
        private int maxBossModules = 1;

        [SerializeField]
        [Range(0f, 1f)]
        private float lootModuleChance = 0.1f;
        
        [SerializeField] private int maxLootModules = 3;
        
        private bool bossModuleSpawnedOnSide = false;
        
        private bool hugeModuleSpawned = false;
        
        [Header("Instanciated Modules")]
        [SerializeField] private List<GameObject> instansiatedModules = new List<GameObject>();
        [SerializeField] private List<ModuleData> instansiatedBossModules = new List<ModuleData>();
        [SerializeField] private List<ModuleData> instansiatedlootModules = new List<ModuleData>();
        
        public NetworkVariable<bool> GenerationComplete =
            new NetworkVariable<bool>(
                false,
                NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server
            );
        
        
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Debug.Log($"OnNetworkSpawn [Level Generator]");
                Debug.Log($"[Level Generator] Params" +
                          $" currentModulesCount: {GameModeManager.Instance.currentModulesCount};" +
                          $" currentBossesCount: {GameModeManager.Instance.currentBossesCount};" +
                          $" currentMaxBossModulesCount: {GameModeManager.Instance.currentMaxBossModulesCount}");
                GenerateLevelWithParams(
                    GameModeManager.Instance.currentModulesCount,
                    GameModeManager.Instance.currentBossesCount.Value,
                    GameModeManager.Instance.currentMaxBossModulesCount
                    );
                GameModeManager.Instance.SetLevelGenerator(this);
            }
        }

        public override void OnDestroy()
        {
            if (navMeshSurface != null)
                navMeshSurface.RemoveData();
            base.OnDestroy();
        }

        public void GenerateLevelWithParams(int modulesCount, int bossesCount, int bossModulesCount)
        {
            modulesCount = Mathf.Min(modulesCount, 6);
            maxDepth = modulesCount;
            requiredBossCount = bossesCount;
            maxBossModules = bossModulesCount;
            
            maxLootModules = Mathf.Min(bossesCount, 3);
            
            Debug.Log("Generating level with " + modulesCount + " modules. " + bossesCount + " bosses. " + bossModulesCount + " boss modules.");
            while (instansiatedBossModules.Count <= 0)
            {
                DeleteAllRooms();
                GenerateLevel();
            }
            
            StartCoroutine(OnGenerationComplete());
        }
        
        public void GenerateLevel()
        {
            GameObject start = Instantiate(_startModule);
            start.GetComponent<NetworkObject>().Spawn();
            ModuleData startData = start.GetComponent<ModuleData>();

            instansiatedModules.Add(start);
            
            List<Transform> startExits = new List<Transform>(startData.exitPoints);
            startExits.Shuffle();
            foreach (Transform exit in startExits)
            {
                bossModuleSpawnedOnSide = false;
                GenerateBranch(exit, 1, start);
            }
            
        }

        private void GenerateBranch(Transform attachPoint, int depth, GameObject previousModule)
        {
            if (depth > maxDepth)
            {
                
                InstantiateAndAlignBossModule(attachPoint, previousModule);
                return;
            }

            GameObject selectedModule = null;
            ModuleData selectedData = null;
            _middleModules.Shuffle();
            // Перебираем все middleModules
            foreach (GameObject prefab in _middleModules)
            {
                GameObject tempModule = Instantiate(prefab);
                ModuleData tempData = tempModule.GetComponent<ModuleData>();
                
                if (tempData.isHugeRoom)
                {
                    if (hugeModuleSpawned)
                    {
                        tempModule.SetActive(false);
                        Destroy(tempModule);
                        continue;
                    }
                }
                
                AlignAndRotateModule(tempModule, tempData, attachPoint);
                
                // Если НЕ пересекается — можно использовать
                if (!IsIntersecting(tempModule, previousModule) && tempModule.name != previousModule.name)
                {
                    selectedModule = tempModule;
                    selectedData = tempData;
                    if (selectedData.isHugeRoom) hugeModuleSpawned = true;
                    break;
                }

                // Иначе удаляем и пробуем следующий
                tempModule.SetActive(false);
                Destroy(tempModule);
            }

            // НИ ОДИН middle не подошёл — ставим EndModule
            if (selectedModule == null)
            {
                InstantiateAndAlignEndModule(attachPoint);
                return;
            }
            
            selectedModule.GetComponent<NetworkObject>().Spawn();
            
            instansiatedModules.Add(selectedModule);
            // ===== Успешно выбран middle модуль =====
            List<Transform> moduleExits = new List<Transform>(selectedData.exitPoints);
            if (moduleExits.Count == 0) return;
            moduleExits.Shuffle();
            foreach (Transform exit in moduleExits)
                GenerateBranch(exit, depth + 1, selectedModule);
        }


        // ===== НОВОЕ: поворот + позиция =====
        private void AlignAndRotateModule(GameObject module, ModuleData data, Transform attachPoint)
        {
            // 1. Поворачиваем so entry.forward = exit.forward
            Quaternion exitRot = Quaternion.LookRotation(attachPoint.forward, Vector3.up);
            Quaternion entryRot = Quaternion.LookRotation(data.entryPoint.forward, Vector3.up);
            Quaternion alignment = exitRot * Quaternion.Inverse(entryRot);

            module.transform.rotation = alignment;

            // 2. Выравниваем позицию entryPoint → attachPoint
            Vector3 offset = data.entryPoint.position - module.transform.position;
            module.transform.position = attachPoint.position - offset;
        }

        private void InstantiateAndAlignEndModule(Transform attachPoint)
        {
            GameObject end = Instantiate(_endModule);
            
            ModuleData data = end.GetComponent<ModuleData>();
            
            AlignAndRotateModule(end, data, attachPoint);
            end.GetComponent<NetworkObject>().Spawn();
            instansiatedModules.Add(end);
        }

        private bool IsIntersecting(GameObject testModule, GameObject previous)
        {
            BoxCollider box = testModule.GetComponent<BoxCollider>();
            if (box == null)
                return false;

            Vector3 worldCenter = box.transform.TransformPoint(box.center);
            Quaternion worldRot = box.transform.rotation;

            foreach (GameObject other in instansiatedModules)
            {
                if (other == null) 
                {
                    Debug.Log("other not found");
                    continue;
                }
                if (other.GetComponent<ModuleData>().id == previous.GetComponent<ModuleData>().id) continue;

                BoxCollider otherBox = other.GetComponent<BoxCollider>();
                if (otherBox == null)
                {
                    Debug.Log("Collider not found");
                    continue;
                }

                // Получаем параметры другого модуля
                Vector3 otherCenter = otherBox.transform.TransformPoint(otherBox.center);
                Quaternion otherRot = otherBox.transform.rotation;
                
                if (Physics.ComputePenetration(
                        box,
                        box.transform.position,
                        box.transform.rotation,

                        otherBox,
                        otherBox.transform.position,
                        otherBox.transform.rotation,

                        out Vector3 direction,
                        out float distance))
                {
                    return true;
                }
            }

            return false;
        }


        private void InstantiateAndAlignBossModule(Transform attachPoint, GameObject previousModule)
        {
            if (instansiatedBossModules.Count >= maxBossModules || bossModuleSpawnedOnSide)
            {
                if (TryInstantiateLootModule(attachPoint, previousModule))
                {
                    return;
                }
                
                InstantiateAndAlignEndModule(attachPoint);
                return;
            }
            _bossModules.Shuffle();
            GameObject selectedModule = null;
            ModuleData selectedData = null;
            
            // Перебираем все middleModules
            foreach (GameObject prefab in _bossModules)
            {
                GameObject tempModule = Instantiate(prefab);
                ModuleData tempData = tempModule.GetComponent<ModuleData>();

                AlignAndRotateModule(tempModule, tempData, attachPoint);

                // Если НЕ пересекается — можно использовать
                if (!IsIntersecting(tempModule, previousModule))
                {
                    selectedModule = tempModule;
                    selectedData = tempData;
                    break;
                }

                // Иначе удаляем и пробуем следующий
                tempModule.SetActive(false);
                Destroy(tempModule);
            }

            // НИ ОДИН bossModule не подошёл — ставим EndModule
            if (selectedModule == null || instansiatedBossModules.Count == requiredBossCount)
            {
                if (instansiatedBossModules.Count == requiredBossCount && selectedModule != null)
                    Destroy(selectedModule);
                Debug.Log("No Space For Boss Module");
                
                if (TryInstantiateLootModule(attachPoint, previousModule))
                {
                    return;
                }

                InstantiateAndAlignEndModule(attachPoint);
                return;
            }
            
            selectedModule.GetComponent<NetworkObject>().Spawn();
            instansiatedModules.Add(selectedModule);
            instansiatedBossModules.Add(selectedModule.GetComponent<ModuleData>());
            bossModuleSpawnedOnSide = true;
        }

        private void CalculateBossesForAllRooms()
        {

            int bossesLeft = requiredBossCount;
            int roomCount = instansiatedBossModules.Count;
            if (roomCount == 0) return; // regenerate
            
            int middle = requiredBossCount / roomCount;
            int i = 0;
            
            foreach (ModuleData module in instansiatedBossModules)
            {
                i++;
                
                
                if (i == instansiatedBossModules.Count)
                {
                    module.bossRoomController.bossesToSpawn = bossesLeft;
                    bossesLeft = 0;
                }
                else
                {
                    module.bossRoomController.bossesToSpawn = middle;
                    bossesLeft -= middle;
                }
            }
        }
        
        private bool TryInstantiateLootModule(Transform attachPoint, GameObject previousModule)
        {
            if (instansiatedlootModules.Count >= maxLootModules)
                return false;
            
            float roll =
                Random.Range(0f, 1f);

            if (roll > lootModuleChance)
                return false;

            if (_lootModules == null ||
                _lootModules.Count == 0)
                return false;

            _lootModules.Shuffle();

            foreach (GameObject prefab in _lootModules)
            {
                if (prefab == null)
                    continue;

                GameObject tempModule = Instantiate(prefab);

                ModuleData tempData = tempModule.GetComponent<ModuleData>();

                if (tempData == null)
                {
                    Debug.LogError(
                        $"[LevelGenerator] Loot prefab " +
                        $"{prefab.name} doesn't have ModuleData."
                    );

                    Destroy(tempModule);
                    continue;
                }

                AlignAndRotateModule(tempModule, tempData, attachPoint
                );

                if (!IsIntersecting(tempModule, previousModule))
                {
                    tempModule.GetComponent<NetworkObject>().Spawn();

                    instansiatedModules.Add(tempModule);
                    instansiatedlootModules.Add(tempModule.GetComponent<ModuleData>());

                    return true;
                }

                tempModule.SetActive(false);
                Destroy(tempModule);
            }
            
            return false;
        }

        private void DisableAllModulesColliders()
        {
            foreach (var moduleObj in instansiatedModules)
            {
                moduleObj.GetComponent<ModuleData>().DisableCollidersRpc();
            }
        }
        
        public void DeleteAllRooms()
        {
            if (!IsServer) return;
            foreach (var module in instansiatedModules)
            {
                if (module != null)
                    module.GetComponent<NetworkObject>().Despawn(true);
            }

            ClearNavMesh();
            instansiatedModules.Clear();
            instansiatedBossModules.Clear();
            instansiatedlootModules.Clear();
            hugeModuleSpawned = false;
        }
        
        public IReadOnlyList<GameObject> InstantiatedModules
        {
            get { return instansiatedModules; }
        }


        private IEnumerator OnGenerationComplete()
        {
            DisableAllModulesColliders();

            yield return null;

            navMeshSurface.RemoveData();
            navMeshSurface.BuildNavMesh();

            CalculateBossesForAllRooms();

            GenerationComplete.Value = true;
        }
        
        // ====================================== NavMesh Baking =====================================
        private void ClearNavMesh()
        {
            if (navMeshSurface != null)
            {
                navMeshSurface.RemoveData();
                Debug.Log("[NavMesh] Cleared");
            }
        }
        
        private IEnumerator BakeNavMeshCoroutine()
        {
            if (!IsServer) yield break;

            if (navMeshSurface == null)
            {
                Debug.LogError("[NavMesh] Surface not assigned");
                yield break;
            }

            yield return null;

            navMeshSurface.RemoveData();
            navMeshSurface.BuildNavMesh();

            Debug.Log("[NavMesh] Baked");
        }
        

    }
}
