using System;
using System.IO;

namespace JoanHunter.App
{
    public partial class MainWindow
    {
        private string _lastDebugLine = string.Empty;

        // Writes one line each time something changes.
        private void LogQuestState()
        {
            string state = "?";
            string party = "?";

            if (_questTimerReader != null &&
                _questTimerReader.TryReadQuestData(out int s, out _, out _))
                state = s.ToString();

            if (_partyDamageReader != null &&
                _partyDamageReader.TryReadPartyMembers(out var members, out _))
                party = members.Count.ToString();

            string line =
                $"state={state} party={party} " +
                $"cards={HunterDisplays.Count} monsters={MonsterDisplays.Count}";

            if (line == _lastDebugLine)
                return;

            _lastDebugLine = line;

            string folder = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "JoanHunter");

            Directory.CreateDirectory(folder);

            File.AppendAllText(
                System.IO.Path.Combine(folder, "quest-log.txt"),
                $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
        }
    }
}