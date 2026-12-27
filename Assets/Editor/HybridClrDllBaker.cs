using System.IO;
using HybridCLR;
using UnityEditor;
using UnityEngine;

namespace Base.Editor
{
    /// <summary>
    /// 把 HybridCLR 产出的热更 DLL 与裁剪后的 AOT 元数据 DLL 拷贝为 .bytes 到 YooAsset 资源目录。
    /// </summary>
    public static class HybridClrDllBaker
    {
        private const string HotDllDir = "Assets/RawResources/HydClr/Hot";
        private const string AotDllDir = "Assets/RawResources/HydClr/Aot";
        private const string AotDllEntryFile = "AOT.dll.bytes";

        [MenuItem("HybridCLR/项目/拷贝热更DLL到资源目录")]
        public static void BakeHotUpdateDlls()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string srcDir = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
            Directory.CreateDirectory(HotDllDir);
            foreach (string dllName in SettingsUtil.HotUpdateAssemblyFilesExcludePreserved)
            {
                CopyDll($"{srcDir}/{dllName}", $"{HotDllDir}/{dllName}.bytes");
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("HybridCLR/项目/拷贝AOT元数据DLL到资源目录")]
        public static void BakeAotDlls()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string srcDir = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            Directory.CreateDirectory(AotDllDir);
            // AOT 元数据 bundle 的加载入口，保证目录内至少存在该寻址资源
            string entryPath = $"{AotDllDir}/{AotDllEntryFile}";
            if (!File.Exists(entryPath))
                File.WriteAllText(entryPath, "HybridCLR AOT metadata bundle entry");
            foreach (string dllName in AOTGenericReferences.PatchedAOTAssemblyList)
            {
                CopyDll($"{srcDir}/{dllName}", $"{AotDllDir}/{dllName}.bytes");
            }
            AssetDatabase.Refresh();
        }

        private static void CopyDll(string srcPath, string dstPath)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"源文件不存在: {srcPath}");
                return;
            }
            File.Copy(srcPath, dstPath, true);
            Debug.Log($"拷贝完成: {srcPath} -> {dstPath}");
        }
    }
}
