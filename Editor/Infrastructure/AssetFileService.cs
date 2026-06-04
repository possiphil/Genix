using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Infrastructure
{
    internal static class AssetFileService
    {
        public static string CleanName(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        public static string SanitizeName(string value, string fallback = "New Asset")
        {
            string result = CleanName(value, fallback);

            foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
                result = result.Replace(invalidCharacter.ToString(), string.Empty);

            return string.IsNullOrWhiteSpace(result) ? fallback : result;
        }

        public static string UniqueAssetPath(string folderPath, string assetName)
        {
            EnsureFolder(folderPath);
            string path = $"{folderPath}/{SanitizeName(assetName)}.asset";
            return AssetDatabase.GenerateUniqueAssetPath(path);
        }

        public static void EnsureFolders(params string[] folderPaths)
        {
            foreach (string folderPath in folderPaths)
                EnsureFolder(folderPath);
        }

        public static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string folderName = Path.GetFileName(folderPath);

            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(folderName))
                return;

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
