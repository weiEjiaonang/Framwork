using System.Collections.Generic;
using System.IO;
using HybridCLR;
using HybridCLR.Commands;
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

        [MenuItem("HybridCLR/项目/一键生成并同步DLL到资源目录", priority = 1)]
        public static void GenerateAndBakeAll()
        {
            PrebuildCommand.GenerateAll();
            BakeHotUpdateDlls();
            BakeAotDlls();
            AssetDatabase.Refresh();
            Debug.Log("HybridCLR 生成并同步 DLL 到资源目录完成");
        }

        [MenuItem("HybridCLR/项目/编译热更DLL并同步到资源目录", priority = 2)]
        public static void CompileAndBakeHotUpdateDlls()
        {
            CompileDllCommand.CompileDll(EditorUserBuildSettings.activeBuildTarget, EditorUserBuildSettings.development);
            BakeHotUpdateDlls();
            Debug.Log("热更 DLL 编译并同步到资源目录完成");
        }

        [MenuItem("HybridCLR/项目/拷贝热更DLL到资源目录", priority = 20)]
        public static void BakeHotUpdateDlls()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string srcDir = SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
            Directory.CreateDirectory(HotDllDir);

            var keepFiles = new HashSet<string>();
            foreach (string dllName in SettingsUtil.HotUpdateAssemblyFilesExcludePreserved)
            {
                keepFiles.Add($"{dllName}.bytes");
                CopyDll($"{srcDir}/{dllName}", $"{HotDllDir}/{dllName}.bytes");
            }
            RemoveStaleBytes(HotDllDir, keepFiles);
            AssetDatabase.Refresh();
        }

        [MenuItem("HybridCLR/项目/拷贝AOT元数据DLL到资源目录", priority = 21)]
        public static void BakeAotDlls()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string srcDir = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            Directory.CreateDirectory(AotDllDir);
            // AOT 元数据 bundle 的加载入口，保证目录内至少存在该寻址资源
            string entryPath = $"{AotDllDir}/{AotDllEntryFile}";
            if (!File.Exists(entryPath))
                File.WriteAllText(entryPath, "HybridCLR AOT metadata bundle entry");

            var keepFiles = new HashSet<string> { AotDllEntryFile };
            var patchedList = AOTGenericReferences.PatchedAOTAssemblyList;
            for (int i = 0; i < patchedList.Count; i++)
            {
                string dllName = patchedList[i];
                keepFiles.Add($"{dllName}.bytes");
                CopyDll($"{srcDir}/{dllName}", $"{AotDllDir}/{dllName}.bytes");
            }
            if (patchedList.Count == 0)
                Debug.Log("AOTGenericReferences.PatchedAOTAssemblyList 为空，未拷贝 AOT 元数据 DLL");
            RemoveStaleBytes(AotDllDir, keepFiles);
            AssetDatabase.Refresh();
        }

        private static void RemoveStaleBytes(string dir, HashSet<string> keepFiles)
        {
            foreach (string path in Directory.GetFiles(dir, "*.bytes"))
            {
                string fileName = Path.GetFileName(path);
                if (keepFiles.Contains(fileName)) continue;
                AssetDatabase.DeleteAsset(path.Replace('\\', '/'));
                Debug.Log($"删除过期 DLL 资源: {path}");
            }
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
