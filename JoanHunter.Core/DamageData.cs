
using System;

namespace JoanHunter.Core
{
    public sealed record DamageData(
        string PlayerName,
        float Damage,
        DateTime Timestamp
    );
}
