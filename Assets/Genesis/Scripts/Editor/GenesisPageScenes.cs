#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genesis.Editor
{
    [InitializeOnLoad]
    static class GenesisPageScenes
    {
        const string MainScenePath = "Assets/Genesis/Genesis.unity";
        const string PagesFolderPrefix = "Assets/Genesis/Pages/";
        const string GalleryScenePath = "Assets/Genesis/Gallery/GENESIS_VisualGallery.unity";

        static GenesisPageScenes()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneSaving += SavePageDesign;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        // Pages are authoring scenes. Only the linked Screens prefab ships with Genesis.
        static void SavePageDesign(Scene scene, string path)
        {
            if (EditorApplication.isPlaying || !path.StartsWith(PagesFolderPrefix, StringComparison.Ordinal)) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(root) || !root.GetComponentInChildren<GenesisScreen>(true)) continue;
                var asset = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
                if (!asset.StartsWith("Assets/Genesis/Screens/", StringComparison.Ordinal)) continue;
                foreach (var change in PrefabUtility.GetObjectOverrides(root, false))
                {
                    var component = change.instanceObject as Component;
                    if (!component || component.gameObject == root) continue;
                    if (component is RectTransform || component is UnityEngine.UI.Graphic ||
                        component is UnityEngine.UI.Button || component is GenesisPagePresentation)
                        PrefabUtility.ApplyObjectOverride(component, asset, InteractionMode.UserAction);
                }
            }
        }

        const string PreviousScene = "Genesis.Pages.PreviousStartScene";
        const string SavedPageScene = "Genesis.Pages.SavedPageScene";

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(PreviousScene + ".active", false))
            {
                var path = SessionState.GetString(PreviousScene, "");
                var savedPage = SessionState.GetString(SavedPageScene, "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.EraseBool(PreviousScene + ".active");
                SessionState.EraseString(SavedPageScene);
                if (!string.IsNullOrEmpty(savedPage))
                {
                    EditorApplication.delayCall += () =>
                    {
                        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(savedPage) == null) return;
                        var active = SceneManager.GetActiveScene();
                        if (active.path != savedPage && !active.isDirty)
                            EditorSceneManager.OpenScene(savedPage, OpenSceneMode.Single);
                        FrameScene(savedPage);
                    };
                }
                return;
            }
            if (state != PlayModeStateChange.ExitingEditMode) return;
            var page = SceneManager.GetActiveScene();
            if (!page.path.StartsWith(PagesFolderPrefix, StringComparison.Ordinal)) return;
            SessionState.SetString(PreviousScene, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetString(SavedPageScene, page.path);
            SessionState.SetBool(PreviousScene + ".active", true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (mode != OpenSceneMode.Single) return;
            string path = scene.path;
            EditorApplication.delayCall += () => FrameScene(path);
        }

        static void FrameScene(string path)
        {
            if (string.IsNullOrEmpty(path)) return;

            SceneView view = SceneView.lastActiveSceneView;
            if (view == null && SceneView.sceneViews.Count > 0)
                view = SceneView.sceneViews[0] as SceneView;
            if (view == null) return;

            if (path == MainScenePath)
            {
                view.in2DMode = true;
                view.LookAt(Vector3.zero, Quaternion.identity, 10f, true, true);
                view.Repaint();
            }
            else if (path == GalleryScenePath)
            {
                view.in2DMode = true;
                view.LookAt(new Vector3(0f, -2f, 0f), Quaternion.identity, 19f, true, true);
                view.Repaint();
            }
            else if (path.StartsWith(PagesFolderPrefix, StringComparison.Ordinal) &&
                     path.EndsWith(".unity", StringComparison.Ordinal))
            {
                view.in2DMode = true;
                view.LookAt(Vector3.zero, Quaternion.identity, 1120f, true, true);
                view.Repaint();
            }
        }
    }
}
#endif
