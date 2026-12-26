using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace RavenStudio.AvatarTextures
{
    internal static class TextureScan
    {
        private sealed class Binding
        {
            internal Texture2D Image;
            internal string Key;
        }

        // Per-scan keys avoid persisting session IDs and work across Unity's ID API change.
        private sealed class Keys
        {
            private readonly Dictionary<UnityEngine.Object, int> ids = new Dictionary<UnityEngine.Object, int>();
            internal int Of(UnityEngine.Object obj)
            {
                if (!ids.TryGetValue(obj, out int key)) ids.Add(obj, key = ids.Count + 1);
                return key;
            }
        }

        internal static TextureReport Run(GameObject root, bool includeInactive, out Dictionary<int, Texture2D> images)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            var keys = new Keys();
            images = new Dictionary<int, Texture2D>();
            var report = new TextureReport();
            var materials = new Dictionary<int, List<Binding>>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(includeInactive))
            {
                if (!renderer || (!includeInactive &&
                    (!renderer.gameObject.activeInHierarchy || !renderer.enabled))) continue;
                report.RendererCount++;
                string path = PathTo(renderer.transform, root.transform) + " / " + renderer.GetType().Name;
                var slots = renderer.sharedMaterials;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    Material mat = slots[slot];
                    if (!mat) { report.EmptySlots++; continue; }
                    int mid = keys.Of(mat);
                    report.Materials.Add(mid);
                    if (!materials.TryGetValue(mid, out var bindings))
                    {
                        bindings = ReadBindings(mat, report, keys);
                        materials.Add(mid, bindings);
                    }
                    foreach (var b in bindings)
                    {
                        Texture2D image = b.Image;
                        if (!image) continue;
                        int id = keys.Of(image);
                        images[id] = image;
                        report.Add(id, () => Measure(image, report),
                            keys.Of(renderer), mid, new Usage(path, slot, mat.name, b.Key));
                    }
                }
            }
            return report;
        }

        private static string PathTo(Transform node, Transform root)
        {
            string path = node.name;
            while (node != root && node.parent)
            {
                node = node.parent;
                path = node.name + "/" + path;
            }
            return path;
        }

        private static void Warn(TextureReport report, string reason)
        {
            report.Errors++;
            if (report.FirstWarning == null) report.FirstWarning = reason;
        }

        private static List<Binding> ReadBindings(Material mat, TextureReport report, Keys keys)
        {
            var results = new List<Binding>();
            if (!mat.shader || mat.shader.name == "Hidden/InternalErrorShader")
            {
                Warn(report, mat.name + " / missing shader");
                return results;
            }
            string[] properties;
            try { properties = mat.GetTexturePropertyNames(); }
            catch (Exception ex) { Warn(report, mat.name + " / " + ex.Message); return results; }
            foreach (var key in properties)
            {
                try
                {
                    var texture = mat.GetTexture(key);
                    if (!texture) continue;
                    if (texture is Texture2D image)
                        results.Add(new Binding { Image = image, Key = key });
                    else report.Skipped.Add(keys.Of(texture));
                }
                catch (Exception ex) { Warn(report, mat.name + " / " + key + " / " + ex.Message); }
            }
            return results;
        }

        private static TextureRecord Measure(Texture2D image, TextureReport report)
        {
            var row = new TextureRecord { Name = image.name, Path = AssetDatabase.GetAssetPath(image) };
            try
            {
                row.Width = image.width;
                row.Height = image.height;
                row.Levels = image.mipmapCount;
                row.Readable = image.isReadable;
                row.Streaming = image.streamingMipmaps;
                GraphicsFormat format = image.graphicsFormat;
                row.Format = format.ToString();
                if (format == GraphicsFormat.None) return row;
                long PerLevel(int w, int h) => GraphicsFormatUtility.ComputeMipmapSize(w, h, format);
                long Estimate(int cap) => TextureBudget.Estimate(row.Width, row.Height, row.Levels, cap, PerLevel);
                row.Bytes = Estimate(0);
                if (row.Bytes >= 0)
                {
                    foreach (int cap in TextureReport.Caps)
                    {
                        long after = Estimate(cap);
                        if (after >= 0) row.Savings[cap] = Math.Max(0, row.Bytes - after);
                    }
                }
            }
            catch (Exception ex) { Warn(report, image.name + " / " + ex.Message); }
            return row;
        }
    }
}
