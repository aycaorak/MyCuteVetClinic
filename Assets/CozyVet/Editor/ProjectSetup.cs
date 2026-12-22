using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyVet.EditorTools
{
    /// <summary>
    /// Oyun bir projeye ilk eklendiğinde gereken proje ayarlarını bir kez uygular:
    /// 2D NavMesh ajan ölçüleri, yatay ekran ve Build listesi. Ardından Clinic sahnesini açar.
    /// Clinic sahnesi Build listesindeyse kurulum yapılmış sayılır ve hiçbir şeye dokunulmaz.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        static ProjectSetup() => EditorApplication.delayCall += RunOnce;

        static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorBuildSettings.scenes.Any(s => s.path == ProjectBuilder.ScenePath)) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectBuilder.ScenePath) == null) return;

            Apply();

            // Açık sahnede kaydedilmemiş değişiklik varsa ona dokunma.
            if (!Application.isBatchMode && !SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.OpenScene(ProjectBuilder.ScenePath);
        }

        [MenuItem("Cozy Vet/Proje Ayarlarını Uygula")]
        public static void Apply()
        {
            ApplyNavMeshAgent();
            ProjectBuilder.ConfigurePlayer();
            AddSceneToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("COZYVET: proje ayarları uygulandı");
        }

        /// <summary>Clinic ilk sıraya gelir, listedeki diğer sahneler korunur.</summary>
        public static void AddSceneToBuild()
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != ProjectBuilder.ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectBuilder.ScenePath, true) }
                .Concat(others).ToArray();
        }

        static void ApplyNavMeshAgent()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
            SerializedProperty agent = settings.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            agent.FindPropertyRelative("agentRadius").floatValue = 0.12f;
            agent.FindPropertyRelative("agentHeight").floatValue = 0.5f;
            agent.FindPropertyRelative("agentClimb").floatValue = 0.05f;
            agent.FindPropertyRelative("minRegionArea").floatValue = 0.1f;
            settings.FindProperty("m_SettingNames").GetArrayElementAtIndex(0).stringValue = "Clinic Agent 2D";
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
