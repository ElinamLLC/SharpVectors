using System.IO;

using NUnit.Framework;

namespace SharpVectors.Rendering.Wpf.Tests
{
    internal static class TestFileLocator
    {
        private static string _repoRoot;

        public static string ResolveFromRepo(params string[] segments)
        {
            string repoRoot = FindRepoRoot();
            if (string.IsNullOrWhiteSpace(repoRoot) || segments == null || segments.Length == 0)
            {
                return null;
            }

            string path = repoRoot;
            for (int i = 0; i < segments.Length; i++)
            {
                path = Path.Combine(path, segments[i]);
            }

            return path;
        }

        private static string FindRepoRoot()
        {
            if (!string.IsNullOrWhiteSpace(_repoRoot))
            {
                return _repoRoot;
            }

            string testDirectory = TestContext.CurrentContext.TestDirectory;
            if (string.IsNullOrWhiteSpace(testDirectory))
            {
                return null;
            }

            var current = new DirectoryInfo(testDirectory);
            while (current != null)
            {
                bool hasMarkers = Directory.Exists(Path.Combine(current.FullName, "Samples"))
                    && Directory.Exists(Path.Combine(current.FullName, "Source"))
                    && Directory.Exists(Path.Combine(current.FullName, "Tests"));

                if (hasMarkers)
                {
                    _repoRoot = current.FullName;
                    return _repoRoot;
                }

                current = current.Parent;
            }

            return null;
        }
    }
}