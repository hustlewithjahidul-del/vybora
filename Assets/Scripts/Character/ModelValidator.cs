using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Vybora.Character
{
    public class ModelValidationReport
    {
        public bool IsValid;
        public string Message = "";
        public uint Version;
        public int ByteLength;
        public int MeshCount;
        public int MaterialCount;
        public int TextureCount;
        public int AnimationCount;
        public bool HasSkinOrRig;
    }

    /// <summary>
    /// Validates GLB (glTF 2.0 binary) headers, chunk bounds, size limits,
    /// meshes, materials, textures, skinning/rig presence, and animation clips
    /// before runtime import into Unity.
    /// </summary>
    public static class ModelValidator
    {
        public const int MaxGlbBytes = 80 * 1024 * 1024; // 80 MB Android safety ceiling
        private const uint GlbMagic = 0x46546C67; // "glTF" little-endian
        private const uint JsonChunkType = 0x4E4F534A; // "JSON" little-endian

        public static ModelValidationReport ValidateGlbFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return new ModelValidationReport { IsValid = false, Message = "GLB file not found." };
            }
            return ValidateGlbBytes(File.ReadAllBytes(path));
        }

        public static ModelValidationReport ValidateGlbBytes(byte[] data)
        {
            var report = new ModelValidationReport();
            if (data == null || data.Length < 20)
            {
                report.Message = "File too small to be a valid GLB.";
                return report;
            }

            if (data.Length > MaxGlbBytes)
            {
                report.Message = $"GLB exceeds Android safety limit ({data.Length / (1024 * 1024)} MB > 80 MB).";
                return report;
            }

            uint magic = BitConverter.ToUInt32(data, 0);
            uint version = BitConverter.ToUInt32(data, 4);
            uint declaredLength = BitConverter.ToUInt32(data, 8);

            report.Version = version;
            report.ByteLength = data.Length;

            if (magic != GlbMagic)
            {
                report.Message = "Invalid GLB magic bytes (expected 'glTF').";
                return report;
            }

            if (version != 2)
            {
                report.Message = $"Unsupported glTF version {version} (expected version 2).";
                return report;
            }

            if (declaredLength != (uint)data.Length)
            {
                report.Message = $"Truncated GLB (header says {declaredLength} bytes, file has {data.Length}).";
                return report;
            }

            uint chunkLength = BitConverter.ToUInt32(data, 12);
            uint chunkType = BitConverter.ToUInt32(data, 16);
            if (chunkType != JsonChunkType || 20 + chunkLength > data.Length)
            {
                report.Message = "GLB missing valid JSON metadata chunk.";
                return report;
            }

            string json = Encoding.UTF8.GetString(data, 20, (int)chunkLength);
            report.MeshCount = CountOccurrences(json, "\"primitives\"");
            report.MaterialCount = json.Contains("\"materials\"") ? Math.Max(1, CountOccurrences(json, "\"pbrMetallicRoughness\"")) : 0;
            report.TextureCount = json.Contains("\"images\"") ? CountOccurrences(json, "\"mimeType\"") : 0;
            report.HasSkinOrRig = json.Contains("\"skins\"") && json.Contains("\"joints\"");
            report.AnimationCount = json.Contains("\"animations\"") ? CountOccurrences(json, "\"samplers\"") : 0;

            if (report.MeshCount == 0)
            {
                report.Message = "GLB contains no renderable mesh primitives.";
                return report;
            }

            report.IsValid = true;
            report.Message = report.HasSkinOrRig
                ? "Valid GLB v2 with skeleton rig."
                : "Valid GLB v2 (static mesh; no skeleton rig detected).";
            return report;
        }

        private static int CountOccurrences(string source, string token)
        {
            int count = 0;
            int idx = 0;
            while ((idx = source.IndexOf(token, idx, StringComparison.Ordinal)) >= 0)
            {
                count++;
                idx += token.Length;
            }
            return count;
        }
    }
}
