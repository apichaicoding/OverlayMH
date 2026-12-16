
using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed record MhwGameSessionInfo(
        int ProcessId,
        string ProcessName,
        string ModuleName,
        ulong ModuleBaseAddress,
        int ModuleSize
    );

    public sealed class MhwGameSession
    {
        private readonly GameDetector _detector = new();

        public bool TryConnect(
            out MhwGameSessionInfo? session,
            out string error)
        {
            session = null;
            error = string.Empty;

            GameProcessInfo? game = _detector.FindGame();

            if (game == null)
            {
                error = "Monster Hunter: World is not running.";
                return false;
            }

            bool moduleSuccess =
                ProcessModuleReader.TryGetMainModule(
                    game.ProcessId,
                    out ProcessModuleInfo? module,
                    out error
                );

            if (!moduleSuccess || module == null)
            {
                return false;
            }

            if (!string.Equals(
                module.ModuleName,
                "MonsterHunterWorld.exe",
                System.StringComparison.OrdinalIgnoreCase))
            {
                error = "Unexpected game module.";
                return false;
            }

            session = new MhwGameSessionInfo(
                game.ProcessId,
                game.ProcessName,
                module.ModuleName,
                module.BaseAddress,
                module.ModuleSize
            );

            return true;
        }
    }
}