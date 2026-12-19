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
