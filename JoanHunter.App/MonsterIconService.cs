
using System.IO;

namespace JoanHunter.App
{
    public static class MonsterIconService
    {
        private static readonly string IconDirectory =
            Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "Monsters",
                "Icons"
            );

        public static string? GetIconPath(int monsterId)
        {
            if (monsterId < 0)
                return null;

            string fileName = $"World_{monsterId:00}.png";

            string filePath = Path.Combine(
                IconDirectory,
                fileName
            );

            return File.Exists(filePath)
                ? filePath
                : null;
        }
    }
}
