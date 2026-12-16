
using System;
using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed record MhwMonsterSizeData(
        float SizeMultiplier,
        float SizeModifier,
        float NormalizedSize
    );

    public sealed class MhwMonsterSizeReader
    {
        private const int SizeMultiplierOffset = 0x184;
        private const int SizeModifierOffset = 0x7730;

        private readonly ProcessMemoryReader _memory;

        public MhwMonsterSizeReader(ProcessMemoryReader memory)
        {
            _memory = memory;
        }

        public bool TryRead(
            ulong monsterAddress,
            out MhwMonsterSizeData? sizeData)
        {
            sizeData = null;

            if (!TryReadFloat(
                monsterAddress + SizeMultiplierOffset,
                out float sizeMultiplier))
                return false;

            if (!TryReadFloat(
                monsterAddress + SizeModifierOffset,
                out float sizeModifier))
                return false;

            if (!float.IsFinite(sizeMultiplier) ||
                !float.IsFinite(sizeModifier) ||
                sizeMultiplier <= 0)
                return false;

            // Match HunterPie's modifier validation.
            if (sizeModifier <= 0 || sizeModifier >= 2)
                sizeModifier = 1f;

            float normalizedSize =
                (float)Math.Round(
                    sizeMultiplier / sizeModifier * 100f
                ) / 100f;

            if (!float.IsFinite(normalizedSize) ||
                normalizedSize <= 0)
                return false;

            sizeData = new MhwMonsterSizeData(
                sizeMultiplier,
                sizeModifier,
                normalizedSize
            );

            return true;
        }

        private bool TryReadFloat(
            ulong address,
            out float value)
        {
            value = 0;

            if (!_memory.TryReadBytes(
                address,
                4,
                out byte[] bytes,
                out _))
                return false;

            value = BitConverter.ToSingle(bytes, 0);

            return float.IsFinite(value);
        }
    }
}
