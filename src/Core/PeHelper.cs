using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace PhotoshopPatch.Core;

/// <summary>
/// Minimal PE reader. Enough to walk sections, map RVA to file offset and find a
/// signature. No disassembler, no relocation maths — the targets here are fixed
/// release binaries with known anchors.
/// </summary>
public static class PeHelper
{
    private const ushort DosMagic = 0x5A4D;
    private const uint PeMagic = 0x00004550;

    public static IReadOnlyList<Section> Sections(byte[] image)
    {
        if (image.Length < 0x40) throw new BadImageFormatException("truncated DOS header");
        if (BinaryPrimitives.ReadUInt16LittleEndian(image) != DosMagic)
            throw new BadImageFormatException("no MZ header");

        var peOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(0x3C));
        if (peOffset + 0x18 > image.Length) throw new BadImageFormatException("PE header out of range");
        if (BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(peOffset)) != PeMagic)
            throw new BadImageFormatException("no PE signature");

        var count = BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(peOffset + 6));
        var optSize = BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(peOffset + 20));
        var table = peOffset + 24 + optSize;
        if (count > 96) throw new BadImageFormatException("implausible section count");

        var list = new List<Section>(count);
        for (var i = 0; i < count; i++)
        {
            var at = table + i * 40;
            if (at + 40 > image.Length) throw new BadImageFormatException("section table truncated");

            var name = System.Text.Encoding.ASCII.GetString(image, at, 8).TrimEnd('\0');
            list.Add(new Section(
                name,
                VirtualSize: BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(at + 8)),
                VirtualAddress: BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(at + 12)),
                RawSize: BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(at + 16)),
                RawPointer: BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(at + 20))));
        }

        return list;
    }

    public static int RvaToOffset(IReadOnlyList<Section> sections, uint rva)
    {
        foreach (var s in sections)
        {
            if (rva < s.VirtualAddress) continue;
            var delta = rva - s.VirtualAddress;
            if (delta >= s.VirtualSize || delta >= s.RawSize) continue;
            return (int)(s.RawPointer + delta);
        }

        throw new BadImageFormatException($"rva 0x{rva:X} not inside any section");
    }

    /// <summary>First offset whose bytes match <paramref name="pattern"/>, or -1.</summary>
    public static int Find(ReadOnlySpan<byte> image, ReadOnlySpan<byte> pattern)
    {
        if (pattern.Length == 0 || pattern.Length > image.Length) return -1;

        var first = pattern[0];
        for (var i = 0; i <= image.Length - pattern.Length; i++)
        {
            if (image[i] != first) continue;
            if (image.Slice(i, pattern.Length).SequenceEqual(pattern)) return i;
        }

        return -1;
    }

    public static byte[] Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length == 0) throw new BadImageFormatException($"{path} is empty");
        return bytes;
    }

    public readonly record struct Section(string Name, uint VirtualSize, uint VirtualAddress, uint RawSize, uint RawPointer);
}
