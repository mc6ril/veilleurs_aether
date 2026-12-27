using System;
using System.IO;

namespace Veilleurs.Adapters.Tests
{
    public static class ProjectFiles
    {
        public static string DataFolder => Path.Combine(Root(), "Assets", "StreamingAssets", "Veilleurs");

        private static string Root()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppDomain.CurrentDomain.BaseDirectory })
            {
                for (DirectoryInfo folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
                {
                    if (File.Exists(Path.Combine(folder.FullName, "ProjectSettings", "ProjectVersion.txt")))
                    {
                        return folder.FullName;
                    }
                }
            }

            throw new DirectoryNotFoundException("Racine du projet introuvable.");
        }
    }
}
