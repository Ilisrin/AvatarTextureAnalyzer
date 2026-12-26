# Avatar Texture Analyzer for Unity

Inspect a selected avatar's texture references and estimate the impact of lowering resolution. No SDK, shader package or runtime component is required.

1. [Download the 0.1.0 preview](https://github.com/Ilisrin/AvatarTextureAnalyzer/raw/refs/heads/main/Downloads/RavenStudio_AvatarTextureAnalyzer_0.1.0.unitypackage) and import it into Unity, or copy the analyzer folder and matching metadata from `Assets/RavenStudio`.
2. Select the avatar root. Open **RavenStudio → Avatar Texture Analyzer**, check the target and click **Scan**. Drag a different root or prefab into the field to switch targets.
3. Sort by footprint, savings, reference count or name. Click a row to reveal renderer paths, material slots and shader properties. The search field also matches these details.
4. Change the preview cap to estimate savings. A shared texture counts once across the selection. The summary always covers all rows. **Copy CSV** copies only the visible selection of rows, including names and paths. Sanitize before sharing.

## Scope

The scanner inspects currently assigned shared materials. It counts unique Texture2D objects, not file names. It skips other texture types, animation swaps, property blocks and build-time changes. Shader assignments can include unused slots. Include inactive is on by default. Turning it off also skips disabled renderers.

The byte estimate sums the graphics format payload of each mip at the current Editor resolution, assuming full residency. No CPU copies, alignment, build compression or streaming adjustments are included. Unknown sizes are excluded. Caps halve both dimensions until the longest side fits. This is an estimate, particularly for non-power-of-two inputs.

Review flags mean Read/Write, dimensions over 2048 pixels, or at least 8 MiB. The tool never resizes, reimports, uploads or rewrites source assets. It stores a local language preference and copies CSV only on request.

On Windows with Unity 2022.3.22f1, the package imported into a clean test project. The scanner identified a shared texture and displayed both material references using the Standard shader. Testing with Unity 6000.5.10f1 was limited to compilation against its reference assemblies. Real avatars and Poiyomi remain untested. See [testing](Testing.md) and [license](../LICENSE).
