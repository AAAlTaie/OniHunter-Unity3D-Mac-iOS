using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BBWitch.EditorTools
{
    public class BBWitchImporter : AssetPostprocessor
    {
        const string Marker = "/BBWitch/";

        internal static string FindRoot()
        {
            foreach (var guid in AssetDatabase.FindAssets("BBWitchSetup t:MonoScript"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                const string tail = "Editor/BBWitchSetup.cs";
                if (path.EndsWith(tail)) return path.Substring(0, path.Length - tail.Length);
            }
            return null;
        }

        static bool InPackage(string path) => path.Contains(Marker);
        static bool IsModel(string path) => InPackage(path) && path.EndsWith("/Model/BB_Witch.fbx");
        static bool IsAnimation(string path) => InPackage(path) && path.Contains(Marker + "Animations/");

        internal static readonly (string file, bool normal, bool srgb)[] Textures =
        {
            ("BB_Witch_basecolor.jpg", false, true),
            ("BB_Witch_normal.jpg", true, false),
            ("BB_Witch_metallicSmoothness.png", false, false),
        };

        internal static void Apply2D(TextureImporter ti, bool normal, bool srgb)
        {
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = false;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.maxTextureSize = 4096;
        }

        public override uint GetVersion() => 5;

        void OnPreprocessTexture()
        {
            if (!InPackage(assetPath) || !assetPath.Contains(Marker + "Textures/")) return;
            var file = System.IO.Path.GetFileName(assetPath);
            var ti = (TextureImporter)assetImporter;
            foreach (var t in Textures)
                if (t.file == file) { Apply2D(ti, t.normal, t.srgb); return; }
            ti.textureShape = TextureImporterShape.Texture2D;
        }

        void OnPreprocessModel()
        {
            if (!IsModel(assetPath) && !IsAnimation(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            if (IsModel(assetPath))
            {
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.optimizeGameObjects = false;
            }
            else
            {
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsAnimation(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var source = mi.defaultClipAnimations;
            if (source == null || source.Length == 0) return;
            var fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var clips = new List<ModelImporterClipAnimation>();
            var full = source[0];
            Configure(full, fileName, IsLoop(fileName), !fileName.Contains("Turn"), false);
            clips.Add(full);
            foreach (var split in BBWitch.BBWitchAnim.Splits)
            {
                if (split.source != fileName) continue;
                var c = new ModelImporterClipAnimation
                {
                    takeName = full.takeName,
                    firstFrame = Mathf.Lerp(full.firstFrame, full.lastFrame, split.from),
                    lastFrame = Mathf.Lerp(full.firstFrame, full.lastFrame, split.to),
                };
                Configure(c, split.name, split.loop, true, false);
                clips.Add(c);
            }
            mi.clipAnimations = clips.ToArray();
        }

        static void Configure(ModelImporterClipAnimation c, string name, bool loop, bool lockRotation, bool feetHeight)
        {
            c.name = name;
            c.loopTime = loop;
            c.loopPose = loop && !IsLocomotion(name);
            c.lockRootRotation = lockRotation;
            c.keepOriginalOrientation = lockRotation;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = !feetHeight;
            c.heightFromFeet = feetHeight;
            c.lockRootPositionXZ = false;
            c.keepOriginalPositionXZ = false;
        }

        internal static bool IsLoop(string n)
        {
            var l = n.ToLowerInvariant();
            if (l.Contains(" to ")) return false;
            return l.Contains("idle") || l.Contains("walk") || l.Contains("run") && !l.Contains("jump") || l.Contains("sprint");
        }

        static bool IsLocomotion(string n)
        {
            var l = n.ToLowerInvariant();
            return l.Contains("walk") || l.Contains("run") || l.Contains("sprint");
        }
    }
}
