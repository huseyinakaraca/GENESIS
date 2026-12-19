#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genesis.Editor
{
    public static class GenesisProgressionAssetSetup
    {
        const string DataDir = "Assets/Genesis/Data";
        const string ConfigPath = DataDir + "/GenesisProgressionConfig.asset";
        const string MainScenePath = "Assets/Genesis/Genesis.unity";

        static void EnsureFolder(string fullPath)
        {
            if (AssetDatabase.IsValidFolder(fullPath)) return;
            string parent = Path.GetDirectoryName(fullPath).Replace('\\', '/');
            string leaf = Path.GetFileName(fullPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        [MenuItem("Genesis/Upgrade2/1. Create Progression Config")]
        public static void CreateProgressionConfig()
        {
            EnsureFolder(DataDir);

            var config = AssetDatabase.LoadAssetAtPath<GenesisProgressionConfig>(ConfigPath);
            bool created = false;
            if (!config)
            {
                config = ScriptableObject.CreateInstance<GenesisProgressionConfig>();
                config.ApplyDefaults();
                AssetDatabase.CreateAsset(config, ConfigPath);
                created = true;
            }
            else if (config.upgrades == null || config.upgrades.Length != GenesisProgressionConfig.BranchCount ||
                     config.difficulties == null || config.difficulties.Length != GenesisProgressionConfig.DifficultyCount)
            {
                config.ApplyDefaults();
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            GenesisBattle battle = null;
            var colonyGo = GameObject.Find("Genesis Colony");
            if (colonyGo) battle = colonyGo.GetComponent<GenesisBattle>();
            if (!battle) battle = UnityEngine.Object.FindAnyObjectByType<GenesisBattle>();
            if (!battle)
                throw new InvalidOperationException("GenesisBattle not found in " + MainScenePath);

            var battleSo = new SerializedObject(battle);
            var prop = battleSo.FindProperty("progressionConfig");
            if (prop == null)
                throw new InvalidOperationException("progressionConfig field not found on GenesisBattle. Ensure GenesisBattle.Progression.cs compiled cleanly.");

            prop.objectReferenceValue = config;
            battleSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(battle);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            Debug.Log("[GenesisProgressionAssetSetup] " + (created ? "Created" : "Verified") +
                      " " + ConfigPath + " and wired to " + battle.gameObject.name + " in " + MainScenePath + ".");
        }
    }
}
#endif
