using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebGLItchBuilder
{
    [MenuItem("Tools/Configure itch.io WebGL Settings")]
    public static void ConfigureSettings()
    {
        NamedBuildTarget webTarget = NamedBuildTarget.WebGL;

        PlayerSettings.defaultWebScreenWidth = 720;
        PlayerSettings.defaultWebScreenHeight = 1280;
        PlayerSettings.runInBackground = false;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.stripUnusedMeshComponents = true;

        PlayerSettings.SetManagedStrippingLevel(webTarget, ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(webTarget, Il2CppCodeGeneration.OptimizeSize);

        PlayerSettings.WebGL.template = "PROJECT:ItchResponsive";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.initialMemorySize = 64;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;

        string codeOptValue = SetAndReadWebCodeOptimization("DiskSize");

        // Set WebGL default quality to Low (index 1: full texture resolution, vsync off, no shadows)
        string[] qualityNames = QualitySettings.names;
        if (qualityNames != null && qualityNames.Length > 1)
        {
            QualitySettings.SetQualityLevel(1, true);
        }

        AssetDatabase.SaveAssets();

        Debug.Log(
            "itch.io WebGL settings configured and saved:\n" +
            $"  template = {PlayerSettings.WebGL.template}\n" +
            $"  compressionFormat = {PlayerSettings.WebGL.compressionFormat}\n" +
            $"  decompressionFallback = {PlayerSettings.WebGL.decompressionFallback}\n" +
            $"  dataCaching = {PlayerSettings.WebGL.dataCaching}\n" +
            $"  exceptionSupport = {PlayerSettings.WebGL.exceptionSupport}\n" +
            $"  debugSymbolMode = {PlayerSettings.WebGL.debugSymbolMode}\n" +
            $"  initialMemorySize = {PlayerSettings.WebGL.initialMemorySize}\n" +
            $"  memoryGrowthMode = {PlayerSettings.WebGL.memoryGrowthMode}\n" +
            $"  stripEngineCode = {PlayerSettings.stripEngineCode}\n" +
            $"  managedStrippingLevel = {PlayerSettings.GetManagedStrippingLevel(webTarget)}\n" +
            $"  il2cppCodeGeneration = {PlayerSettings.GetIl2CppCodeGeneration(webTarget)}\n" +
            $"  codeOptimization = {codeOptValue}");
    }

    private static string SetAndReadWebCodeOptimization(string enumName)
    {
        Type userBuildSettingsType = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
        if (userBuildSettingsType == null) return "WebGL module not loaded";

        PropertyInfo prop = userBuildSettingsType.GetProperty("codeOptimization", BindingFlags.Public | BindingFlags.Static);
        if (prop == null) return "Property unavailable";

        object targetValue = Enum.Parse(prop.PropertyType, enumName);
        prop.SetValue(null, targetValue);
        object actualValue = prop.GetValue(null);
        return actualValue != null ? actualValue.ToString() : "Unknown";
    }

    [MenuItem("Tools/Build WebGL for itch.io")]
    public static void PerformBuild()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        ConfigureSettings();

        string outputPath = GetBuildOutputArg() ?? "Build/WebGL";
        if (Directory.Exists(outputPath))
        {
            Directory.Delete(outputPath, recursive: true);
        }
        Directory.CreateDirectory(outputPath);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            return;
        }

        Debug.Log($"WebGL build succeeded! Output: {Path.GetFullPath(outputPath)}, TotalSize: {report.summary.totalSize / (1024f * 1024f):F2} MB");
    }

    private static string GetBuildOutputArg()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "-buildOutput", StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }
}
