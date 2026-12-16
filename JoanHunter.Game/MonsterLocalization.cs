
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace JoanHunter.Game
{
    public static class MonsterLocalization
    {
        private static readonly Lazy<Dictionary<int, string>> MonsterNames =
            new Lazy<Dictionary<int, string>>(LoadMonsterNames);

        public static string GetName(int monsterId, string fallback)
        {
            if (MonsterNames.Value.TryGetValue(
                monsterId,
                out string? name))
            {
                return name;
            }

            return fallback;
        }

        private static Dictionary<int, string> LoadMonsterNames()
        {
            var names = new Dictionary<int, string>();

            string filePath = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "en-us.xml"
            );

            if (!File.Exists(filePath))
                return names;

            try
            {
                var document = new XmlDocument
                {
                    XmlResolver = null
                };

                document.Load(filePath);

                XmlNodeList? monsters =
                    document.SelectNodes(
                        "//Strings/Monsters/World/Monster"
                    );

                if (monsters == null)
                    return names;

                foreach (XmlNode monster in monsters)
                {
                    string? idText =
                        monster.Attributes?["Id"]?.Value;

                    string? monsterName =
                        monster.Attributes?["String"]?.Value;

                    if (int.TryParse(idText, out int id) &&
                        !string.IsNullOrWhiteSpace(monsterName))
                    {
                        names[id] = monsterName;
                    }
                }
            }
            catch (Exception)
            {
                // Keep the fallback monster name if loading fails.
            }

            return names;
        }
    }
}
