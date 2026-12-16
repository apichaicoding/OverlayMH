
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

using JoanHunter.Core;
using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed record MhwMonsterInfo(
        int MonsterId,
        string Em,
        ulong Address,
        MonsterData Data
    );

    public sealed class MhwMonsterReader
    {
        private const ulong MonsterListAddressRva = 0x0500CF40;
        private const int MonsterListOffset = 0x38;
        private const int ComponentCount = 128;

        private const int MonsterPointerOffset = 0x138;
        private const int MonsterEmOffset = 0x2A0;
        private const int MonsterIdOffset = 0x12280;

        private const int MonsterHealthOffset = 0x7670;
        private const int HealthValuesOffset = 0x60;

        private readonly ProcessMemoryReader _memory;
        private readonly MhwGameSessionInfo _session;

        public MhwMonsterReader(
            ProcessMemoryReader memory,
            MhwGameSessionInfo session)
        {
            _memory = memory;
            _session = session;
        }


        public bool TryReadMonsters(
            out IReadOnlyList<MhwMonsterInfo> monsters,
            out string error)
        {
            var results = new List<MhwMonsterInfo>();
            var foundAddresses = new HashSet<ulong>();
            var emSamples = new List<string>();
            var idSamples = new List<string>();

            monsters = results;
            error = string.Empty;

            int componentPointers = 0;
            int monsterPointers = 0;
            int uniqueMonsters = 0;
            int emReadCount = 0;
            int emMatchedCount = 0;
            int idReadCount = 0;
            int healthPointers = 0;
            int validHpCount = 0;

            // 1. Read Monster List Root
            ulong rootAddress =
                _session.ModuleBaseAddress +
                MonsterListAddressRva;

            if (!TryReadPointer(rootAddress, out ulong root))
            {
                error = $"ROOT READ FAILED | Address=0x{rootAddress:X}";
                return false;
            }

            if (!IsPlausiblePointer(root))
            {
                error =
                    $"ROOT INVALID | Address=0x{rootAddress:X} | " +
                    $"Value=0x{root:X}";
                return false;
            }

            // 2. Get Component List Address
            // Match HunterPie's ReadAsync(address, offsets) behavior.
            // Dereference root once, then add 0x38 without reading again.
            ulong components = root + (ulong)MonsterListOffset;

            // 3. Scan Component List
            for (int i = 0; i < ComponentCount; i++)
            {
                ulong entryAddress =
                    components + ((ulong)i * 8);

                if (!TryReadPointer(entryAddress, out ulong component))
                    continue;

                if (!IsPlausiblePointer(component))
                    continue;

                componentPointers++;

                // 4. Read Monster Pointer
                if (!TryReadPointer(
                    component + MonsterPointerOffset,
                    out ulong monsterAddress))
                    continue;

                if (!IsPlausiblePointer(monsterAddress))
                    continue;

                monsterPointers++;

                if (!foundAddresses.Add(monsterAddress))
                    continue;

                uniqueMonsters++;


                // 5. Read EM Code (diagnostic)
                bool emSuccess = TryReadEm(
                    monsterAddress,
                    out string em);

                if (emSuccess)
                {
                    emReadCount++;

                    emSamples.Add(
                        $"[{i}] 0x{monsterAddress:X} {em}");
                }
                else
                {
                    emSamples.Add(
                        $"[{i}] 0x{monsterAddress:X} EM_READ_FAILED");
                }

                // 6. Read Monster ID independently
                bool idSuccess = TryReadInt32(
                    monsterAddress + MonsterIdOffset,
                    out int id);

                if (idSuccess)
                {
                    idReadCount++;

                    idSamples.Add(
                        $"[{i}] 0x{monsterAddress:X} ID={id}");
                }
                else
                {
                    idSamples.Add(
                        $"[{i}] 0x{monsterAddress:X} ID_READ_FAILED");
                }

                // 7. Read Health Pointer
                if (!TryReadPointer(
                    monsterAddress + MonsterHealthOffset,
                    out ulong healthPointer))
                    continue;

                if (!IsPlausiblePointer(healthPointer))
                    continue;

                healthPointers++;

                // 8. Read HP Values
                ulong healthAddress =
                    healthPointer + HealthValuesOffset;

                if (!_memory.TryReadBytes(
                    healthAddress,
                    8,
                    out byte[] healthBytes,
                    out _))
                    continue;

                float maxHp =
                    BitConverter.ToSingle(healthBytes, 0);

                float currentHp =
                    BitConverter.ToSingle(healthBytes, 4);

                if (!float.IsFinite(maxHp) ||
                    !float.IsFinite(currentHp) ||
                    maxHp <= 0 ||
                    currentHp < 0 ||
                    currentHp > maxHp * 1.5f)
                    continue;

                validHpCount++;

                emSamples.Add(
                    $"[HP_VALID] Index={i}, " +
                    $"Address=0x{monsterAddress:X}, " +
                    $"EM={(emSuccess ? em : "READ_FAILED")}, " +
                    $"ID={(idSuccess ? id.ToString() : "READ_FAILED")}, " +
                    $"HP={currentHp:F0}/{maxHp:F0}"
                );

                // Only accept confirmed large-monster EM entries
                if (!emSuccess || !idSuccess)
                    continue;

                if (!em.StartsWith(
                    @"em\em",
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                if (em.StartsWith(
                    @"em\ems",
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                emMatchedCount++;

                string monsterName = GetMonsterName(em);

                var data = new MonsterData(
                    monsterName,
                    currentHp,
                    maxHp
                );

                results.Add(
                    new MhwMonsterInfo(
                        id,
                        GetMonsterName(em),
                        monsterAddress,
                        data
                    )
                );
            }

            monsters = results;

            if (results.Count == 0)
            {
                error =
                    $"No valid monsters. " +
                    $"Components={componentPointers}, " +
                    $"MonsterPointers={monsterPointers}, " +
                    $"Unique={uniqueMonsters}, " +
                    $"EMRead={emReadCount}, " +
                    $"EMMatched={emMatchedCount}, " +
                    $"IDRead={idReadCount}, " +
                    $"HealthPointers={healthPointers}, " +
                    $"ValidHP={validHpCount}, " +
                    $"EMSamples={string.Join(" || ", emSamples)}, " +
                    $"IDSamples={string.Join(" || ", idSamples)}";

                return false;
            }

            return true;
        }

        // Compatibility method สำหรับโค้ดเดิม
        public bool TryReadMonster(
            out MonsterData? monsterData,
            out int monsterId,
            out string error)
        {
            monsterData = null;
            monsterId = 0;

            if (!TryReadMonsters(
                out IReadOnlyList<MhwMonsterInfo> monsters,
                out error))
            {
                return false;
            }

            MhwMonsterInfo first = monsters[0];

            monsterData = first.Data;
            monsterId = first.MonsterId;

            return true;
        }

        private bool TryReadEm(
            ulong monsterAddress,
            out string em)
        {
            em = string.Empty;

            // Read string object pointer
            ulong stringObjectAddress =
                monsterAddress + (ulong)MonsterEmOffset;

            if (!TryReadPointer(
                stringObjectAddress,
                out ulong stringPointer))
                return false;

            if (!IsPlausiblePointer(stringPointer))
                return false;

            // HunterPie reads string at stringPointer + 0x0C
            ulong stringAddress = stringPointer + 0x0C;

            if (!_memory.TryReadBytes(
                stringAddress,
                64,
                out byte[] bytes,
                out _))
                return false;

            int length = Array.IndexOf(bytes, (byte)0);

            if (length < 0)
                length = bytes.Length;

            em = Encoding.ASCII.GetString(
                bytes,
                0,
                length
            ).Trim();

            return em.StartsWith(
                @"em\em",
                StringComparison.OrdinalIgnoreCase);
        }

        private bool TryReadPointer(
            ulong address,
            out ulong value)
        {
            value = 0;

            if (!_memory.TryReadBytes(
                address,
                8,
                out byte[] bytes,
                out _))
                return false;

            value =
                BinaryPrimitives.ReadUInt64LittleEndian(bytes);

            return true;
        }

        private bool TryReadInt32(
            ulong address,
            out int value)
        {
            value = 0;

            if (!_memory.TryReadBytes(
                address,
                4,
                out byte[] bytes,
                out _))
                return false;

            value =
                BinaryPrimitives.ReadInt32LittleEndian(bytes);

            return true;
        }

        private static bool IsPlausiblePointer(ulong value)
        {
            return value >= 0x10000 &&
                   value <= 0x00007FFFFFFFFFFF;
        }

        private static string GetMonsterName(string em)
        {
            string[] parts = em.Split(
                new[] { '\\', '/' },
                StringSplitOptions.RemoveEmptyEntries);

            return parts.Length >= 2
                ? parts[1]
                : em;
        }
    }
}
