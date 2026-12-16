
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

using JoanHunter.Memory;

namespace JoanHunter.Game
{
    public sealed record MhwPartyMemberDamage(
        int Slot,
        ulong Address,
        string Name,
        string Weapon,
        short HunterRank,
        short MasterRank,
        int TotalDamage
    );

    public sealed class MhwPartyDamageReader
    {
        // MHW Build 421810
        private const ulong PartyAddressRva = 0x05013530;
        private const ulong DamageAddressRva = 0x051C46B8;

        private static readonly int[] PartyOffsets =
        {
            0x1AB0
        };

        private static readonly int[] DamageOffsets =
        {
            0x258,
            0x38,
            0x450,
            0x8,
            0x48
        };

        private const int PartyMemberStructureSize = 0x58;

        private const int PartyMemberNameOffset = 0x49;
        private const int PartyMemberNameLength = 32;

        private const int WeaponOffset = 0x7C;
        private const int LevelOffset = 0x70;

        private const int DamageMemberStride = 0x2A0;
        private const int MaxPartyMembers = 4;

        private static readonly string[] WeaponNames =
        {
            "Great Sword",
            "Sword & Shield",
            "Dual Blades",
            "Long Sword",
            "Hammer",
            "Hunting Horn",
            "Lance",
            "Gunlance",
            "Switch Axe",
            "Charge Blade",
            "Insect Glaive",
            "Bow",
            "Heavy Bowgun",
            "Light Bowgun"
        };

        private readonly ProcessMemoryReader _memory;
        private readonly ulong _moduleBaseAddress;

        public MhwPartyDamageReader(
            ProcessMemoryReader memory,
            MhwGameSessionInfo session)
        {
            _memory = memory;
            _moduleBaseAddress = session.ModuleBaseAddress;
        }

        public bool TryReadPartyMembers(
            out IReadOnlyList<MhwPartyMemberDamage> members,
            out string error)
        {
            var results = new List<MhwPartyMemberDamage>();

            members = results;
            error = string.Empty;

            ulong partyRootAddress =
                _moduleBaseAddress + PartyAddressRva;

            if (!TryResolveReadAddress(
                partyRootAddress,
                PartyOffsets,
                out ulong partyInformationAddress,
                out error))
            {
                error = $"PARTY ADDRESS FAILED: {error}";
                return false;
            }

            ulong damageRootAddress =
                _moduleBaseAddress + DamageAddressRva;

            if (!TryResolveReadAddress(
                damageRootAddress,
                DamageOffsets,
                out ulong damageInformationAddress,
                out error))
            {
                error = $"DAMAGE ADDRESS FAILED: {error}";
                return false;
            }

            for (int i = 0; i < MaxPartyMembers; i++)
            {
                ulong entryAddress =
                    partyInformationAddress +
                    ((ulong)i * PartyMemberStructureSize);

                if (!TryReadPointer(
                    entryAddress,
                    out ulong memberAddress,
                    out _))
                {
                    continue;
                }

                if (!IsPlausiblePointer(memberAddress))
                    continue;

                // Hunter name
                ulong nameAddress =
                    memberAddress + PartyMemberNameOffset;

                if (!TryReadBytes(
                    nameAddress,
                    PartyMemberNameLength,
                    out byte[] nameBytes,
                    out _))
                {
                    continue;
                }

                string name = DecodeName(nameBytes);

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                // Weapon ID
                if (!TryReadByte(
                    memberAddress + WeaponOffset,
                    out byte weaponId,
                    out string weaponError))
                {
                    error =
                        $"WEAPON READ FAILED | Slot={i} | {weaponError}";
                    return false;
                }

                string weaponName = GetWeaponName(weaponId);

                // High Rank and Master Rank
                if (!TryReadBytes(
                    memberAddress + LevelOffset,
                    4,
                    out byte[] levelBytes,
                    out string levelError))
                {
                    error =
                        $"LEVEL READ FAILED | Slot={i} | {levelError}";
                    return false;
                }

                short hunterRank =
                    BinaryPrimitives.ReadInt16LittleEndian(
                        levelBytes.AsSpan(0, 2));

                short masterRank =
                    BinaryPrimitives.ReadInt16LittleEndian(
                        levelBytes.AsSpan(2, 2));

                // Cumulative damage
                ulong memberDamageAddress =
                    damageInformationAddress +
                    ((ulong)i * DamageMemberStride);

                if (!TryReadInt32(
                    memberDamageAddress,
                    out int damage,
                    out string damageError))
                {
                    error =
                        $"DAMAGE READ FAILED | Slot={i} | {damageError}";
                    return false;
                }

                if (damage < 0)
                {
                    error =
                        $"INVALID DAMAGE | Slot={i} | Value={damage}";
                    return false;
                }

                results.Add(
                    new MhwPartyMemberDamage(
                        i,
                        memberAddress,
                        name,
                        weaponName,
                        hunterRank,
                        masterRank,
                        damage
                    )
                );
            }

            members = results;
            return true;
        }

        private static string GetWeaponName(byte weaponId)
        {
            if (weaponId == 255)
                return "None";

            if (weaponId < WeaponNames.Length)
                return WeaponNames[weaponId];

            return $"Unknown ({weaponId})";
        }

        private bool TryResolveReadAddress(
            ulong address,
            int[] offsets,
            out ulong result,
            out string error)
        {
            result = 0;
            error = string.Empty;

            for (int i = 0; i < offsets.Length; i++)
            {
                ulong currentAddress = address;

                if (!TryReadPointer(
                    currentAddress,
                    out ulong nextAddress,
                    out error))
                {
                    error =
                        $"STEP {i + 1}/{offsets.Length} | " +
                        $"READ FAILED AT 0x{currentAddress:X} | {error}";
                    return false;
                }

                if (!IsPlausiblePointer(nextAddress))
                {
                    error =
                        $"STEP {i + 1}/{offsets.Length} | " +
                        $"READ AT 0x{currentAddress:X} | " +
                        $"POINTER = 0x{nextAddress:X} | " +
                        $"OFFSET = 0x{offsets[i]:X}";
                    return false;
                }

                address = nextAddress + (ulong)offsets[i];
            }

            result = address;
            return true;
        }

        private bool TryReadPointer(
            ulong address,
            out ulong pointer,
            out string error)
        {
            pointer = 0;

            if (!TryReadBytes(address, 8, out byte[] bytes, out error))
                return false;

            pointer =
                BinaryPrimitives.ReadUInt64LittleEndian(bytes);

            return true;
        }

        private bool TryReadInt32(
            ulong address,
            out int value,
            out string error)
        {
            value = 0;

            if (!TryReadBytes(address, 4, out byte[] bytes, out error))
                return false;

            value =
                BinaryPrimitives.ReadInt32LittleEndian(bytes);

            return true;
        }

        private bool TryReadByte(
            ulong address,
            out byte value,
            out string error)
        {
            value = 0;

            if (!TryReadBytes(address, 1, out byte[] bytes, out error))
                return false;

            value = bytes[0];
            return true;
        }

        private bool TryReadBytes(
            ulong address,
            int length,
            out byte[] bytes,
            out string error)
        {
            return _memory.TryReadBytes(
                address,
                length,
                out bytes,
                out error);
        }

        private static bool IsPlausiblePointer(ulong value)
        {
            return value >= 0x10000 &&
                   value <= 0x00007FFFFFFFFFFF;
        }

        private static string DecodeName(byte[] bytes)
        {
            int length = Array.IndexOf(bytes, (byte)0);

            if (length < 0)
                length = bytes.Length;

            return Encoding.UTF8
                .GetString(bytes, 0, length)
                .Trim();
        }
    }
}
