namespace ForgelightUnity.Editor.Helper
{
    using System.Collections.Generic;
    using Forgelight.Integration;
    using UnityEditor;
    using UnityEngine;

    public class EntityParenter
    {
        private EntityParenter() {}

        // 尝试从 GameObject 推断 .adr 文件名
        private static string InferActorDefinition(GameObject obj)
        {
            // 如果有 ZoneObject 组件，直接使用
            ZoneObject zoneObject = obj.GetComponent<ZoneObject>();
            if (zoneObject != null && !string.IsNullOrEmpty(zoneObject.actorDefinition))
            {
                return zoneObject.actorDefinition;
            }

            // 尝试从 Prefab 路径推断（Unity 2017 兼容）
            PrefabType prefabType = PrefabUtility.GetPrefabType(obj);
            if (prefabType == PrefabType.PrefabInstance || prefabType == PrefabType.ModelPrefabInstance)
            {
                UnityEngine.Object prefabParent = PrefabUtility.GetPrefabParent(obj);
                if (prefabParent != null)
                {
                    string prefabPath = AssetDatabase.GetAssetPath(prefabParent);
                    if (!string.IsNullOrEmpty(prefabPath))
                    {
                        // 尝试从路径中提取 .adr 文件名（路径可能包含 .adr 信息）
                        System.IO.FileInfo fileInfo = new System.IO.FileInfo(prefabPath);
                        string fileName = System.IO.Path.GetFileNameWithoutExtension(fileInfo.Name);
                        
                        // 如果文件名以常见后缀结尾，尝试提取 .adr 名称
                        // 或者直接使用文件名（可能需要去掉 LOD 后缀等）
                        return fileName;
                    }
                }
            }

            // 尝试从父对象名称推断（可能是 .adr 分组）
            if (obj.transform.parent != null)
            {
                string parentName = obj.transform.parent.name;
                // 如果父对象名称看起来像是 .adr 文件名（不包含空格或特殊字符，可能有扩展名）
                if (!string.IsNullOrEmpty(parentName) && !parentName.Contains(" "))
                {
                    // 可能是 .adr 文件名
                    if (parentName.EndsWith(".adr") || parentName.Contains("."))
                    {
                        return parentName;
                    }
                }
            }

            // 尝试从对象名称推断（去掉常见的 Unity 后缀）
            string objName = obj.name;
            // 去掉 "(Clone)" 后缀
            if (objName.EndsWith("(Clone)"))
            {
                objName = objName.Substring(0, objName.Length - 7).Trim();
            }
            // 去掉可能的 LOD 后缀（多种格式：_LOD0, _lod0, lod0, _LOD, lod）
            string[] lodPatterns = new string[] { "_LOD0", "_lod0", "_LOD1", "_lod1", "_LOD2", "_lod2", "_LOD3", "_lod3", "_LOD", "_lod", "lod0", "lod1", "lod2", "lod3" };
            foreach (string pattern in lodPatterns)
            {
                if (objName.ToLower().EndsWith(pattern.ToLower()))
                {
                    objName = objName.Substring(0, objName.Length - pattern.Length);
                    break;
                }
                else if (objName.ToLower().Contains(pattern.ToLower()))
                {
                    int lodIndex = objName.ToLower().IndexOf(pattern.ToLower());
                    objName = objName.Substring(0, lodIndex);
                    break;
                }
            }

            return objName;
        }

        // 标准化名称以便匹配（去掉扩展名、LOD 后缀等）
        private static string NormalizeNameForMatching(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            string normalized = name;
            
            // 去掉 .adr 扩展名
            if (normalized.EndsWith(".adr", System.StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - 4);
            }
            
            // 去掉 LOD 后缀
            string[] lodPatterns = new string[] { "_LOD0", "_lod0", "_LOD1", "_lod1", "_LOD2", "_lod2", "_LOD3", "_lod3", "_LOD", "_lod", "lod0", "lod1", "lod2", "lod3" };
            foreach (string pattern in lodPatterns)
            {
                if (normalized.ToLower().EndsWith(pattern.ToLower()))
                {
                    normalized = normalized.Substring(0, normalized.Length - pattern.Length);
                    break;
                }
                else if (normalized.ToLower().Contains(pattern.ToLower()))
                {
                    int lodIndex = normalized.ToLower().IndexOf(pattern.ToLower());
                    normalized = normalized.Substring(0, lodIndex);
                    break;
                }
            }
            
            return normalized.Trim();
        }

        // 从对象名称中提取 LOD 信息（返回 LOD 层级字符串，如 "_LOD0", "_LOD1" 等，如果没有则返回 null）
        private static string ExtractLODFromName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            string nameLower = name.ToLower();
            
            // 按优先级检查 LOD 模式
            string[] lodPatterns = new string[] { "_LOD0", "_lod0", "_LOD1", "_lod1", "_LOD2", "_lod2", "_LOD3", "_lod3", "lod0", "lod1", "lod2", "lod3", "_LOD", "_lod", "lod" };
            
            foreach (string pattern in lodPatterns)
            {
                int index = nameLower.IndexOf(pattern.ToLower());
                if (index >= 0)
                {
                    // 返回原始大小写的模式
                    return pattern;
                }
            }
            
            return null;
        }

        // 查找或创建 LOD 子分组
        private static GameObject FindOrCreateLODSubGroup(GameObject adrParent, string lodPattern)
        {
            if (adrParent == null || string.IsNullOrEmpty(lodPattern))
                return null;

            // 提取 LOD 层级数字（例如从 "_LOD0" 提取 "0"）
            int lodLevel = -1;
            string lodLevelStr = "";
            foreach (char c in lodPattern)
            {
                if (char.IsDigit(c))
                {
                    lodLevelStr += c;
                }
            }
            if (!string.IsNullOrEmpty(lodLevelStr))
            {
                int.TryParse(lodLevelStr, out lodLevel);
            }

            // 在 .adr 分组下查找现有的 LOD 子分组
            if (adrParent.transform != null)
            {
                foreach (Transform child in adrParent.transform)
                {
                    string childLOD = ExtractLODFromName(child.name);
                    if (!string.IsNullOrEmpty(childLOD))
                    {
                        // 提取子分组中的 LOD 层级
                        string childLODLevelStr = "";
                        foreach (char c in childLOD)
                        {
                            if (char.IsDigit(c))
                            {
                                childLODLevelStr += c;
                            }
                        }
                        
                        // 如果都有 LOD 层级数字，比较层级
                        if (!string.IsNullOrEmpty(childLODLevelStr) && !string.IsNullOrEmpty(lodLevelStr))
                        {
                            if (childLODLevelStr == lodLevelStr)
                            {
                                Debug.Log(string.Format("找到现有的 LOD 子分组（层级匹配）: {0}", child.name));
                                return child.gameObject;
                            }
                        }
                        // 如果层级不匹配，继续检查名称是否相似
                        else if (child.name.ToUpper().Contains(lodPattern.ToUpper()))
                        {
                            Debug.Log(string.Format("找到现有的 LOD 子分组（名称匹配）: {0}", child.name));
                            return child.gameObject;
                        }
                    }
                }

                // 如果没找到，尝试模糊匹配（检查是否包含相同的 LOD 模式）
                foreach (Transform child in adrParent.transform)
                {
                    if (child.name.ToUpper().Contains(lodPattern.ToUpper()) || 
                        lodPattern.ToUpper().Contains(child.name.ToUpper()))
                    {
                        // 进一步检查是否确实是 LOD 分组
                        string childLOD = ExtractLODFromName(child.name);
                        if (!string.IsNullOrEmpty(childLOD))
                        {
                            Debug.Log(string.Format("找到现有的 LOD 子分组（模糊匹配）: {0}", child.name));
                            return child.gameObject;
                        }
                    }
                }
            }

            // 如果没找到，创建新的 LOD 子分组
            // 构建 LOD 子分组名称：adr名称 + LOD后缀
            string adrBaseName = NormalizeNameForMatching(adrParent.name);
            // 确保 LOD 后缀格式正确
            string lodSuffix = lodPattern;
            if (!lodSuffix.ToUpper().Contains("LOD"))
            {
                if (lodLevel >= 0)
                {
                    lodSuffix = "_LOD" + lodLevel;
                }
                else
                {
                    lodSuffix = "_LOD";
                }
            }
            
            string lodGroupName = adrBaseName + lodSuffix;
            
            GameObject lodGroup = new GameObject(lodGroupName);
            lodGroup.transform.SetParent(adrParent.transform, false);
            lodGroup.transform.localPosition = Vector3.zero;
            
            Debug.Log(string.Format("创建新的 LOD 子分组: {0}", lodGroupName));
            return lodGroup;
        }

        // 递归设置对象及其子对象的 Layer
        private static void SetLayerRecursive(GameObject obj, int layer, HashSet<GameObject> visited)
        {
            if (obj == null || visited.Contains(obj))
            {
                return;
            }
            
            visited.Add(obj);
            obj.layer = layer;
            
            if (obj.transform != null)
            {
                foreach (Transform child in obj.transform)
                {
                    if (child != null && child.gameObject != null)
                    {
                        SetLayerRecursive(child.gameObject, layer, visited);
                    }
                }
            }
        }

        // 为对象添加 ZoneObject 组件（如果需要）
        private static void EnsureZoneObjectComponent(GameObject obj, string actorDefinition)
        {
            if (obj == null)
                return;
            
            ZoneObject zoneObject = obj.GetComponent<ZoneObject>();
            bool isNewComponent = false;
            
            if (zoneObject == null)
            {
                zoneObject = obj.AddComponent<ZoneObject>();
                isNewComponent = true;
                Debug.Log(string.Format("为对象 {0} 添加 ZoneObject 组件", obj.name));
            }
            
            // 保存对象当前的活动状态
            bool wasActive = obj.activeSelf;
            
            // 设置 actorDefinition（如果为空或不同）
            if (string.IsNullOrEmpty(zoneObject.actorDefinition) || zoneObject.actorDefinition != actorDefinition)
            {
                zoneObject.actorDefinition = actorDefinition;
            }
            
            // 如果是新组件或 renderDistance 为 0，设置默认值，避免对象被隐藏
            if (isNewComponent || zoneObject.renderDistance <= 0)
            {
                // 设置默认 renderDistance 为 150（与其他对象保持一致）
                zoneObject.renderDistance = 150f;
            }
            if (zoneObject.lodMultiplier <= 0)
            {
                zoneObject.lodMultiplier = 1.0f; // 默认 LOD 倍数
            }
            
            // 确保对象是激活的
            bool needsActivate = !obj.activeSelf;
            if (needsActivate)
            {
                obj.SetActive(true);
            }
            
            // 调用 OnValidate（这会触发 UpdateVisibility，可能会根据距离隐藏对象）
            zoneObject.OnValidate();
            
            // 如果对象被隐藏了，强制显示它（新添加的对象应该保持可见）
            if (!obj.activeSelf)
            {
                obj.SetActive(true);
                Debug.LogWarning(string.Format("对象 {0} 被隐藏了，已强制显示。renderDistance: {1}", obj.name, zoneObject.renderDistance));
            }
            
            Debug.Log(string.Format("设置对象 {0} 的 actorDefinition 为 {1}, renderDistance: {2}, active: {3}", 
                obj.name, actorDefinition, zoneObject.renderDistance, obj.activeSelf));
        }

        // 为 LOD 父对象（根对象）添加 ZoneObject 组件，但不为子对象添加
        // ZoneObject 组件应该只添加到代表整个 object 组的根对象上，而不是子 mesh 对象
        private static void EnsureZoneObjectComponentsRecursive(GameObject obj, string actorDefinition, HashSet<GameObject> visited)
        {
            if (obj == null || visited.Contains(obj))
            {
                return;
            }
            
            visited.Add(obj);
            
            // 只为根对象（LOD 父对象本身）添加 ZoneObject 组件
            // 不递归到子对象，因为子对象（如 mesh0, mesh1）不应该有 ZoneObject 组件
            EnsureZoneObjectComponent(obj, actorDefinition);
        }

        // 递归收集所有子对象中的 GameObject（包括有和没有 ZoneObject 的）
        private static void CollectZoneObjectsRecursive(GameObject obj, List<GameObject> zoneObjects, HashSet<GameObject> visited)
        {
            if (obj == null || visited.Contains(obj))
            {
                return;
            }

            visited.Add(obj);

            // 只过滤掉 HideAndDontSave 的对象，但仍然搜索其子对象
            bool skipThis = (obj.hideFlags == HideFlags.NotEditable || obj.hideFlags == HideFlags.HideAndDontSave);
            
            if (!skipThis)
            {
                // 收集所有对象，无论是否有 ZoneObject 组件
                // 对于直接拖入的对象，我们也会尝试处理
                zoneObjects.Add(obj);
            }

            // 无论当前对象是否被跳过，都继续递归搜索所有子对象
            if (obj.transform != null)
            {
                foreach (Transform child in obj.transform)
                {
                    if (child != null && child.gameObject != null)
                    {
                        CollectZoneObjectsRecursive(child.gameObject, zoneObjects, visited);
                    }
                }
            }
        }

        public static void ParentSelection()
        {
            // 收集所有 ZoneObject（包括选中对象及其所有子对象）
            List<GameObject> allZoneObjects = new List<GameObject>();
            HashSet<GameObject> visited = new HashSet<GameObject>();
            
            // 如果没有选中任何对象，尝试从场景中查找所有 ZoneObject
            if (Selection.gameObjects.Length == 0)
            {
                Debug.LogWarning("没有选中任何对象。请选中包含 ZoneObject 的对象或父对象。");
                return;
            }
            
            Debug.Log(string.Format("开始搜索，选中了 {0} 个对象", Selection.gameObjects.Length));
            
            // 递归搜索所有选中对象及其子对象
            foreach (GameObject selectedObj in Selection.gameObjects)
            {
                if (selectedObj != null)
                {
                    Debug.Log(string.Format("搜索对象: {0}", selectedObj.name));
                    CollectZoneObjectsRecursive(selectedObj, allZoneObjects, visited);
                }
            }

            Debug.Log(string.Format("找到 {0} 个对象（包括直接拖入的对象）", allZoneObjects.Count));

            if (allZoneObjects.Count == 0)
            {
                Debug.LogWarning("没有找到任何对象。");
                Debug.LogWarning("提示：您可以：");
                Debug.LogWarning("  1. 选中包含 ZoneObject 的对象");
                Debug.LogWarning("  2. 选中对象的父对象（会自动搜索所有子对象）");
                Debug.LogWarning("  3. 选中从 Project 直接拖入的 LOD 对象进行整理");
                
                return;
            }

            // 按 actorDefinition 分组收集对象
            Dictionary<string, List<GameObject>> actorGroups = new Dictionary<string, List<GameObject>>();
            Dictionary<string, Vector3> actorCentroids = new Dictionary<string, Vector3>();
            Dictionary<string, int> actorCounts = new Dictionary<string, int>();

            // 按 actorDefinition 分组（包括有和没有 ZoneObject 的对象）
            foreach (GameObject o in allZoneObjects)
            {
                // 尝试推断 .adr 文件名
                string actorDef = InferActorDefinition(o);
                
                if (string.IsNullOrEmpty(actorDef))
                {
                    actorDef = "Unknown";
                }

                if (!actorGroups.ContainsKey(actorDef))
                {
                    actorGroups[actorDef] = new List<GameObject>();
                    actorCentroids[actorDef] = Vector3.zero;
                    actorCounts[actorDef] = 0;
                }

                actorGroups[actorDef].Add(o);
                actorCentroids[actorDef] += o.transform.position;
                actorCounts[actorDef]++;
            }

            // 如果没有找到任何对象，取消操作
            if (actorGroups.Count == 0)
            {
                Debug.LogWarning("没有找到任何有效的 ZoneObject 进行分组。");
                return;
            }

            Debug.Log(string.Format("找到 {0} 个对象，分为 {1} 个 .adr 组：", allZoneObjects.Count, actorGroups.Count));
            foreach (var kvp in actorGroups)
            {
                Debug.Log(string.Format("  - {0}: {1} 个对象", kvp.Key, kvp.Value.Count));
            }

            // 查找现有的 Forgelight Zone Objects 父对象
            GameObject mainParent = GameObject.FindGameObjectWithTag("ForgelightZoneObjects");
            
            if (mainParent == null)
            {
                // 如果不存在，尝试通过名称查找（可能没有 tag）
                GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (GameObject obj in allObjects)
                {
                    if (obj.name.Contains("Forgelight Zone Objects"))
                    {
                        mainParent = obj;
                        break;
                    }
                }
            }

            // 如果还是找不到，创建新的
            if (mainParent == null)
            {
                mainParent = new GameObject("Forgelight Zone Objects");
                mainParent.tag = "ForgelightZoneObjects";
                mainParent.layer = LayerMask.NameToLayer("ForgelightZoneObject");
                Debug.Log("创建新的 Forgelight Zone Objects 父对象");
            }
            else
            {
                Debug.Log(string.Format("找到现有的 Forgelight Zone Objects 父对象: {0}", mainParent.name));
            }

            // 为每个 actorDefinition 查找或创建父对象
            Dictionary<string, GameObject> actorParents = new Dictionary<string, GameObject>();

            foreach (var kvp in actorGroups)
            {
                string actorDef = kvp.Key;
                
                // 在现有的主父对象下查找是否已有该 .adr 分组
                // 使用标准化名称进行匹配，以便匹配不同的命名格式
                GameObject actorParent = null;
                string normalizedActorDef = NormalizeNameForMatching(actorDef);
                
                if (mainParent.transform != null)
                {
                    // 先尝试精确匹配
                    foreach (Transform child in mainParent.transform)
                    {
                        if (child.name == actorDef)
                        {
                            actorParent = child.gameObject;
                            Debug.Log(string.Format("找到现有的 .adr 分组（精确匹配）: {0}", actorDef));
                            break;
                        }
                    }
                    
                    // 如果精确匹配失败，尝试标准化匹配
                    if (actorParent == null)
                    {
                        foreach (Transform child in mainParent.transform)
                        {
                            string normalizedChildName = NormalizeNameForMatching(child.name);
                            if (normalizedChildName == normalizedActorDef && !string.IsNullOrEmpty(normalizedActorDef))
                            {
                                actorParent = child.gameObject;
                                Debug.Log(string.Format("找到现有的 .adr 分组（标准化匹配）: {0} -> {1}", actorDef, child.name));
                                break;
                            }
                        }
                    }
                }
                
                // 如果不存在，创建新的分组
                if (actorParent == null)
                {
                    int count = actorCounts[actorDef];
                    Vector3 centroid = actorCentroids[actorDef] / count;
                    
                    // 使用标准化后的名称
                    string newGroupName = normalizedActorDef;
                    if (string.IsNullOrEmpty(newGroupName))
                    {
                        newGroupName = actorDef;
                    }
                    
                    // 检查现有分组是否有 .adr 扩展名，如果有则保持一致
                    bool hasAdrExtension = false;
                    if (mainParent.transform != null)
                    {
                        foreach (Transform child in mainParent.transform)
                        {
                            if (child.name.EndsWith(".adr", System.StringComparison.OrdinalIgnoreCase))
                            {
                                hasAdrExtension = true;
                                break;
                            }
                        }
                    }
                    if (hasAdrExtension && !newGroupName.EndsWith(".adr", System.StringComparison.OrdinalIgnoreCase))
                    {
                        newGroupName = newGroupName + ".adr";
                    }
                    
                    actorParent = new GameObject(newGroupName);
                    actorParent.transform.SetParent(mainParent.transform, false);
                    actorParent.transform.position = centroid;
                    
                    Debug.Log(string.Format("创建新的 .adr 分组: {0}", newGroupName));
                }
                
                actorParents[actorDef] = actorParent;
            }

            // 将对象设置到对应的父对象下
            // 注意：保持对象的原始层级结构，如果对象原本在某个 LOD 父对象下，应该移动整个 LOD 父对象
            foreach (var kvp in actorGroups)
            {
                string actorDef = kvp.Key;
                GameObject actorParent = actorParents[actorDef];

                // 按 LOD 父对象分组，这样可以一起移动整个 LOD 父对象
                Dictionary<GameObject, List<GameObject>> lodParentGroups = new Dictionary<GameObject, List<GameObject>>();
                List<GameObject> directObjects = new List<GameObject>(); // 没有 LOD 父对象的对象

                foreach (GameObject o in kvp.Value)
                {
                    // 检查对象是否原本就在某个 LOD 父对象下
                    if (o.transform.parent != null)
                    {
                        string parentName = o.transform.parent.name;
                        string lodPattern = ExtractLODFromName(parentName);
                        
                        if (!string.IsNullOrEmpty(lodPattern))
                        {
                            // 对象原本就在某个 LOD 父对象下
                            GameObject lodParent = o.transform.parent.gameObject;
                            
                            // 检查这个 LOD 父对象是否已经在目标 .adr 分组下
                            if (lodParent.transform.parent == actorParent.transform)
                            {
                                // 已经在正确的 .adr 分组下，不需要移动
                                Debug.Log(string.Format("对象 {0} 已在正确的 LOD 父对象 {1} 下，跳过", o.name, lodParent.name));
                                continue;
                            }
                            
                            // 按 LOD 父对象分组
                            if (!lodParentGroups.ContainsKey(lodParent))
                            {
                                lodParentGroups[lodParent] = new List<GameObject>();
                            }
                            lodParentGroups[lodParent].Add(o);
                        }
                        else
                        {
                            // 不在 LOD 父对象下，直接添加到 .adr 分组
                            directObjects.Add(o);
                        }
                    }
                    else
                    {
                        // 没有父对象，直接添加到 .adr 分组
                        directObjects.Add(o);
                    }
                }

                // 获取 ForgelightZoneObject Layer
                int forgelightLayer = LayerMask.NameToLayer("ForgelightZoneObject");
                if (forgelightLayer == -1)
                {
                    Debug.LogWarning("找不到 ForgelightZoneObject Layer，请确保该 Layer 已创建");
                }

                // 移动整个 LOD 父对象（如果它包含的所有子对象都在我们要移动的列表中）
                foreach (var lodKvp in lodParentGroups)
                {
                    GameObject lodParent = lodKvp.Key;
                    List<GameObject> objectsInLOD = lodKvp.Value;
                    
                    // 检查 LOD 父对象的所有子对象是否都在我们要移动的列表中
                    bool allChildrenSelected = true;
                    if (lodParent.transform.childCount > objectsInLOD.Count)
                    {
                        // LOD 父对象有更多子对象，只移动选中的对象
                        allChildrenSelected = false;
                    }
                    
                    if (allChildrenSelected)
                    {
                        // 移动整个 LOD 父对象到目标 .adr 分组
                        lodParent.transform.SetParent(actorParent.transform, true);
                        
                        // 设置 Layer
                        if (forgelightLayer != -1)
                        {
                            HashSet<GameObject> layerVisited = new HashSet<GameObject>();
                            SetLayerRecursive(lodParent, forgelightLayer, layerVisited);
                        }
                        
                        // 只为 LOD 父对象（根对象）添加 ZoneObject 组件
                        // 子对象（如 mesh0, mesh1）不应该有 ZoneObject 组件
                        // 使用 actorParent.name 作为 actorDefinition，确保与现有分组名称一致
                        EnsureZoneObjectComponent(lodParent, actorParent.name);
                        
                        Debug.Log(string.Format("将整个 LOD 父对象 {0} 移动到 .adr 分组 {1} 下，并设置 Layer 和组件", lodParent.name, actorParent.name));
                    }
                    else
                    {
                        // 只移动选中的对象到目标 .adr 分组
                        foreach (GameObject o in objectsInLOD)
                        {
                            o.transform.SetParent(actorParent.transform, true);
                            
                            // 设置 Layer
                            if (forgelightLayer != -1)
                            {
                                HashSet<GameObject> layerVisited = new HashSet<GameObject>();
                                SetLayerRecursive(o, forgelightLayer, layerVisited);
                            }
                            
                            // 确保有 ZoneObject 组件，使用 actorParent.name 作为 actorDefinition
                            EnsureZoneObjectComponent(o, actorParent.name);
                            
                            Debug.Log(string.Format("将对象 {0} 从 LOD 父对象移动到 .adr 分组 {1}，并设置 Layer 和组件", o.name, actorParent.name));
                        }
                    }
                }

                // 移动没有 LOD 父对象的对象
                foreach (GameObject o in directObjects)
                {
                    o.transform.SetParent(actorParent.transform, true);
                    
                    // 设置 Layer
                    if (forgelightLayer != -1)
                    {
                        HashSet<GameObject> layerVisited = new HashSet<GameObject>();
                        SetLayerRecursive(o, forgelightLayer, layerVisited);
                    }
                    
                    // 确保有 ZoneObject 组件，使用 actorParent.name 作为 actorDefinition
                    EnsureZoneObjectComponent(o, actorParent.name);
                    
                    Debug.Log(string.Format("将对象 {0} 添加到 .adr 分组 {1}，并设置 Layer 和组件", o.name, actorParent.name));
                }
            }
            
            Debug.Log("对象整理完成！");
        }
    }
}
