using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Infrastructure
{
    internal static class StarterContentInstaller
    {
        private const string MenuPath = "Tools/Genix/Import Starter Content";
        private const string PackageName = "com.possiphil.genix";
        private const string StarterContentPath = "Samples~/Starter Content/Genix";

        private static string CreateResultMessage(CopyStats stats)
        {
            if (stats.Failed > 0)
            {
                return $"Starter Content import finished with {stats.Failed} failed file(s).\n\n" +
                       $"Copied: {stats.Copied}\nSkipped existing: {stats.Skipped}";
            }

            if (stats.Copied == 0)
                return "Starter Content is already imported. No files were changed.";

            return $"Starter Content imported into {ProjectContentPaths.Root}.\n\n" +
                   $"Copied: {stats.Copied}\nSkipped existing: {stats.Skipped}";
        }

        private sealed class CopyStats
        {
            public int Copied;
            public int Skipped;
            public int Failed;
        }
    }
}
