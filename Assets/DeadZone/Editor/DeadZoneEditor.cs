using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadZone.EditorTools
{
    // Setup sekali (nama layer) + menu build. Gameplay sendiri tidak membutuhkan script ini.
    [InitializeOnLoad]
    static class DeadZoneEditor
    {
        static DeadZoneEditor()
        {
            EditorApplication.delayCall += NameLayers; EditorApplication.delayCall += EnsureLitMaterial;
            GuardPlayModeReload();
        }

        // Game ini membangun dirinya saat Play; kalau script di-reload di tengah Play semua referensi static
        // (Game.I, AudioManager.I, ...) hilang -> tombol menu error & tidak bisa main.
        // 1) Unity diminta menunda compile sampai Play selesai ("Recompile After Finished Playing").
        // 2) Kalau tetap terjadi reload saat Play, Play dihentikan otomatis (tinggal tekan Play lagi).
        static void GuardPlayModeReload()
        {
            const string key = "ScriptCompilationDuringPlay"; // 0 = recompile & lanjut main, 1 = setelah Play selesai
            if (EditorPrefs.GetInt(key, 0) == 0) EditorPrefs.SetInt(key, 1);

            bool noDomainReloadOnPlay = EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;
            if (noDomainReloadOnPlay && EditorApplication.isPlaying)
            {
                Debug.LogWarning("[DeadZone] Script di-reload saat Play - Play dihentikan agar game tidak rusak. Tekan Play lagi.");
                EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
            }
        }

        // Material sprite 2D berlampu di Resources, supaya shader URP ikut ter-build (Shader.Find gagal di build).
        static void EnsureLitMaterial()
        {
            const string dir = "Assets/DeadZone/Resources/Materials", path = dir + "/DZSpriteLit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (!sh) { Debug.LogError("[DeadZone] Shader Sprite-Lit-Default tidak ditemukan"); return; }
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/DeadZone/Resources", "Materials");
            AssetDatabase.CreateAsset(new Material(sh), path);
            AssetDatabase.SaveAssets();
        }

        static void NameLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            string[] names = { "Wall", "Player", "Enemy", "Prop", "Trigger" };
            bool changed = false;
            for (int i = 0; i < names.Length; i++)
            {
                var p = layers.GetArrayElementAtIndex(8 + i);
                if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = names[i]; changed = true; }
            }
            if (changed) tm.ApplyModifiedProperties();
        }

        [MenuItem("DEAD ZONE/Build Windows (x86_64)")]
        static void BuildWin() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/DeadZone.exe");

        [MenuItem("DEAD ZONE/Build macOS")]
        static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/DeadZone.app");

        static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EnsureLitMaterial();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[DeadZone] Build " + target + ": " + report.summary.result + " -> " + path);
        }
    }
}
