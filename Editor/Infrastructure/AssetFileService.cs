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
    }
}
