using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ValheimArmoryEvolution.Common {

    // Unpacks the asset bundle inside the mod's file to one beside it, which the game reads as it needs it. Loaded from inside,
    // all of it would be copied into memory first.
    internal static class EmbeddedBundle {
        // Null if the mod was built without it.
        internal static AssetBundle Load(Assembly assembly, string resource) {
            using Stream packed = assembly.GetManifestResourceStream(resource);
            if (packed == null) { return null; }
            try {
                string path = Path.ChangeExtension(assembly.Location, ".bundle");
                if (IsSame(path, packed) == false) { Unpack(packed, path); }
                AssetBundle bundle = AssetBundle.LoadFromFile(path);
                if (bundle != null) { return bundle; }
                Logger.LogWarning($"The mod's assets could not be read from {path}, so they are loaded into memory.");
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) {
                Logger.LogWarning($"The mod's assets could not be unpacked beside it, so they are loaded into memory: {e.Message}");
            }
            using MemoryStream all = new MemoryStream((int)packed.Length);
            packed.Position = 0;
            packed.CopyTo(all);
            return AssetBundle.LoadFromMemory(all.GetBuffer());
        }

        private static bool IsSame(string path, Stream packed) {
            if (File.Exists(path) == false) { return false; }
            using FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1);
            return file.Length == packed.Length && Checksum(file) == Checksum(packed);
        }

        private static Hash128 Checksum(Stream stream) {
            Hash128 sum = new Hash128();
            byte[] block = new byte[1 << 20];
            stream.Position = 0;
            for (int count = 1; count > 0;) {
                count = 0;
                // Where one block ends and the next begins is part of the sum, so each is filled.
                for (int got = 1; got > 0 && count < block.Length; count += got) { got = stream.Read(block, count, block.Length - count); }
                sum.Append(block, 0, count);
            }
            return sum;
        }

        // Under another name until it is whole, as the game may be closed or the disk run full.
        private static void Unpack(Stream packed, string path) {
            // First, as it fails while another running game reads the old one.
            File.Delete(path);
            string part = path + ".part";
            packed.Position = 0;
            using (FileStream file = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None)) { packed.CopyTo(file, 1 << 20); }
            File.Move(part, path);
            Logger.LogInfo($"Unpacked the mod's assets to {path}.");
        }
    }
}
