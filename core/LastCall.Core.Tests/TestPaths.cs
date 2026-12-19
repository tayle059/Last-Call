using System;
using System.IO;

namespace LastCall.Core.Tests
{
    /// <summary>Finds files in the repo from wherever the tests run.</summary>
    internal static class TestPaths
    {
        /// <summary>The full path of a file in game/Assets/LastCall/Content/Maps.</summary>
        public static string Map(string fileName)
        {
            return Path.Combine(RepoRoot(), "game", "Assets", "LastCall", "Content", "Maps", fileName);
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "game", "Assets")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("No game/Assets folder above " + AppContext.BaseDirectory);
        }
    }
}
