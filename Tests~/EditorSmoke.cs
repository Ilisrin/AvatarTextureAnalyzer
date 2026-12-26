// Copy next to TextureScan.cs ONLY in a disposable Unity project.
// Run with -batchmode -nographics -quit -executeMethod RavenStudio.AvatarTextures.EditorSmoke.Run
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RavenStudio.AvatarTextures
{
    public static class EditorSmoke
    {
        private static void Verify(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException(message);
        }

        [MenuItem("RavenStudio/Tests/Texture Analyzer Smoke Test")]
        public static void Run()
        {
            var shader = Shader.Find("Standard");
            Verify(shader && shader.isSupported || (shader && Application.isBatchMode), "Use a Built-in RP test project.");
            var root = new GameObject("Root") { hideFlags=HideFlags.HideAndDontSave };
            var image = new Texture2D(32,16,TextureFormat.RGBA32,false) {name="A"};
            var other = new Texture2D(32,16,TextureFormat.RGBA32,false) {name="A"};
            var first = new Material(shader) {name="First", mainTexture=image};
            var second = new Material(shader) {name="Second", mainTexture=image};
            var third = new Material(shader) {name="Third", mainTexture=other};
            try
            {
                var a = root.AddComponent<MeshRenderer>();
                a.sharedMaterials = new[] {first, second};
                var child = new GameObject("Coat");
                child.transform.SetParent(root.transform);
                child.SetActive(false);
                var b = child.AddComponent<SkinnedMeshRenderer>();
                b.sharedMaterials = new[] {first, third};
                var active = TextureScan.Run(root, false, out var live);
                Verify(active.RendererCount==1 && active.Materials.Count==2, "Inactive exclusion");
                Verify(live.ContainsValue(image) && !live.ContainsValue(other), "Inactive texture");
                var all = TextureScan.Run(root, true, out var textures);
                Verify(all.RendererCount==2 && all.Materials.Count==3, "Renderer/material count");
                int id = textures.Single(p=>p.Value==image).Key;
                Verify(textures.ContainsValue(other) && all.Rows[id].Bytes==2048, "Identity and size");
                Verify(all.Rows[id].Materials.Count==2 && all.Rows[id].Renderers.Count==2, "Shared image");
                Verify(all.Rows[id].Uses.Count(u=>u.Property=="_MainTex")==3, "Slot references");
                Verify(!child.activeSelf && first.mainTexture==image && third.mainTexture==other &&
                    a.sharedMaterials[1]==second && b.sharedMaterials[0]==first, "Unmodified inputs");
                Debug.Log("Avatar Texture Analyzer smoke test passed.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(third);
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(other);
            }
        }
    }
}
