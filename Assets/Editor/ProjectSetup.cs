using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TextureImportRules : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Textures/")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 1024;
        ti.mipmapEnabled = true;
        ti.anisoLevel = 4;
        ti.wrapMode = TextureWrapMode.Repeat;

        if (assetPath.Contains("_Normal"))
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.sRGBTexture = false;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else if (assetPath.Contains("_Roughness") || assetPath.Contains("_Metalness") || assetPath.Contains("_MetallicGloss"))
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = false;
            ti.textureCompression = assetPath.Contains("_MetallicGloss")
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
        }
        else
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}

public static class ProjectSetup
{
    [MenuItem("Horror/Configure Project")]
    public static void Configure()
    {
        Directory.CreateDirectory("Assets/Resources/Materials");
        Directory.CreateDirectory("Assets/Scenes");

        CreateBaseMaterial("BaseLit", "Universal Render Pipeline/Lit");
        CreateBaseMaterial("BaseUnlit", "Universal Render Pipeline/Unlit");

        PackMetallicGloss();
        AssetDatabase.Refresh();

        ConfigurePlayerSettings();
        CreateScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PROJECT SETUP DONE");
    }

    static void CreateBaseMaterial(string name, string shaderName)
    {
        string path = "Assets/Resources/Materials/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError("SHADER NOT FOUND: " + shaderName);
            return;
        }
        Material mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
    }

    static Texture2D LoadRaw(string path)
    {
        if (!File.Exists(path)) return null;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(path));
        return tex;
    }

    static void PackMetallicGloss()
    {
        string[] names = { "Concrete046", "Tiles141", "Metal064", "Planks037A" };
        for (int n = 0; n < names.Length; n++)
        {
            string name = names[n];
            string basePath = "Assets/Resources/Textures/";
            Texture2D rough = LoadRaw(basePath + name + "_Roughness.jpg");
            if (rough == null) continue;
            Texture2D metal = LoadRaw(basePath + name + "_Metalness.jpg");

            int w = rough.width;
            int h = rough.height;
            Color[] rp = rough.GetPixels();
            Color[] mp = metal != null ? metal.GetPixels() : null;

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] op = new Color[rp.Length];
            for (int i = 0; i < rp.Length; i++)
            {
                float metallic = mp != null ? mp[i].grayscale : 0f;
                float smooth = 1f - rp[i].grayscale;
                op[i] = new Color(metallic, metallic, metallic, smooth);
            }
            outTex.SetPixels(op);
            outTex.Apply();

            string outPath = basePath + name + "_MetallicGloss.png";
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            Object.DestroyImmediate(rough);
            if (metal != null) Object.DestroyImmediate(metal);
            Debug.Log("PACKED " + outPath);
        }
    }

    static void ConfigurePlayerSettings()
    {
        PlayerSettings.companyName = "OxygenForge";
        PlayerSettings.productName = "KARANTINA";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;
        PlayerSettings.visibleInBackground = true;

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.oxygenforge.karantina");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.oxygenforge.karantina");

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.blitType = AndroidBlitType.Always;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.forceInternetPermission = false;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
    }

    static void CreateScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject go = new GameObject("Game");
        go.AddComponent<GameManager>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Asylum.unity");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Asylum.unity", true)
        };
        Debug.Log("SCENE CREATED");
    }
}

public static class BuildTools
{
    static string[] Scenes()
    {
        return new[] { "Assets/Scenes/Asylum.unity" };
    }

    public static void BuildWin()
    {
        Build(BuildTarget.StandaloneWindows64, "Build/Windows/KARANTINA.exe");
    }

    public static void BuildLinux()
    {
        Build(BuildTarget.StandaloneLinux64, "Build/Linux/KARANTINA.x86_64");
    }

    public static void BuildAndroid()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Build/Android/KARANTINA.apk");
    }

    static void Build(BuildTarget target, string path)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = Scenes(),
            locationPathName = path,
            target = target,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("BUILD " + target + " => " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
