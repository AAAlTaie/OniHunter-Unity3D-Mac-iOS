using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BBWitch.EditorTools
{
    public static class BBWitchSetup
    {
        static string Root;
        const string P = "mixamorig:";

        static readonly Dictionary<string, float[]> ParticleRadius = new Dictionary<string, float[]>
        {
            {"Skirt00", new[]{-0.0252f, -0.0252f, 0.0557f, 0.0491f, 0.0681f, 0.0720f}},
            {"Skirt01", new[]{0.0153f, 0.0153f, 0.0720f, 0.0220f, 0.0220f, 0.0220f}},
            {"Skirt02", new[]{0.0318f, 0.0318f, 0.0361f, 0.0277f, 0.0377f, 0.0220f}},
            {"Skirt03", new[]{0.0308f, 0.0308f, 0.0236f, 0.0220f, 0.0220f, 0.0220f}},
            {"Skirt04", new[]{0.0153f, 0.0153f, 0.0220f, 0.0220f, 0.0220f, 0.0220f}},
            {"Skirt05", new[]{0.0160f, 0.0160f, 0.0220f, 0.0220f, 0.0220f, 0.0220f}},
            {"Skirt06", new[]{0.0387f, 0.0387f, 0.0720f, 0.0611f, 0.0452f, 0.0394f}},
            {"Skirt07", new[]{0.0532f, 0.0532f, 0.0720f, 0.0220f, 0.0230f, 0.0220f}},
            {"Skirt08", new[]{0.0507f, 0.0507f, 0.0629f, 0.0720f, 0.0651f, 0.0720f}},
            {"Skirt09", new[]{0.0146f, 0.0146f, 0.0332f, 0.0398f, 0.0553f, 0.0514f}},
            {"Skirt10", new[]{0.0249f, 0.0249f, 0.0343f, 0.0555f, 0.0614f, 0.0720f}},
            {"Skirt11", new[]{0.0370f, 0.0370f, 0.0366f, 0.0478f, 0.0650f, 0.0423f}},
            {"Skirt12", new[]{0.0308f, 0.0308f, 0.0220f, 0.0220f, 0.0220f, 0.0220f}},
            {"Skirt13", new[]{0.0425f, 0.0425f, 0.0395f, 0.0470f, 0.0633f, 0.0474f}},
            {"Skirt14", new[]{0.0220f, 0.0220f, 0.0517f, 0.0659f, 0.0596f, 0.0720f}},
            {"Skirt15", new[]{-0.0064f, -0.0064f, 0.0162f, 0.0494f, 0.0611f, 0.0520f}},
            {"Cape150", new[]{-0.0242f, -0.0242f, -0.0071f, -0.0061f}},
            {"Cape180", new[]{-0.0247f, -0.0247f, -0.0467f, -0.0307f}},
            {"Cape210", new[]{-0.0055f, -0.0055f, 0.0061f, 0.0100f}},
            {"Cape240", new[]{-0.0372f, -0.0372f, -0.0085f, 0.0100f}},
            {"Cape270", new[]{-0.0474f, -0.0474f, -0.0199f, 0.0079f}},
            {"Cape300", new[]{-0.0416f, -0.0416f, -0.0108f, 0.0100f}},
            {"Cape330", new[]{-0.0111f, -0.0111f, 0.0041f, 0.0100f}},
            {"Cape000", new[]{-0.0232f, -0.0232f, -0.0465f, -0.0331f}},
            {"Cape030", new[]{-0.0283f, -0.0283f, -0.0080f, -0.0097f}},
        };

        static readonly (string name, string start, string end, float radius, float endRadius)[] Colliders =
        {
            ("hips", "mixamorig:Hips", "mixamorig:Spine1", 0.1250f, 0.1250f),
            ("spine", "mixamorig:Spine1", "mixamorig:Neck", 0.1150f, 0.1150f),
            ("neck", "mixamorig:Neck", "mixamorig:Head", 0.0600f, 0.0600f),
            ("thighL", "mixamorig:LeftUpLeg", "mixamorig:LeftLeg", 0.0950f, 0.0750f),
            ("thighR", "mixamorig:RightUpLeg", "mixamorig:RightLeg", 0.0950f, 0.0750f),
            ("shinL", "mixamorig:LeftLeg", "mixamorig:LeftFoot", 0.0680f, 0.0480f),
            ("shinR", "mixamorig:RightLeg", "mixamorig:RightFoot", 0.0680f, 0.0480f),
            ("chestL", "Breast_L", "Breast_L_end", 0.1100f, 0.0550f),
            ("chestR", "Breast_R", "Breast_R_end", 0.1100f, 0.0550f),
            ("clavL", "mixamorig:LeftShoulder", "mixamorig:LeftArm", 0.0500f, 0.0500f),
            ("clavR", "mixamorig:RightShoulder", "mixamorig:RightArm", 0.0500f, 0.0500f),
            ("uarmL", "mixamorig:LeftArm", "mixamorig:LeftForeArm", 0.0750f, 0.0550f),
            ("uarmR", "mixamorig:RightArm", "mixamorig:RightForeArm", 0.0750f, 0.0550f),
        };

        [MenuItem("Tools/BB Witch/Build Character Prefab")]
        public static void Build()
        {
            if (!Prepare()) return;
            var mat = BuildMaterial();
            var controller = BuildController(out var clipNames);
            var go = Spawn("BB_Witch", mat, controller, true);
            var player = go.AddComponent<BBWitch.BBClipPlayer>();
            player.clips = clipNames.ToArray();
            player.index = Mathf.Max(0, clipNames.IndexOf("standing idle"));
            AddPhysics(go);
            var prefabPath = Root + "BB_Witch.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, prefabPath, InteractionMode.UserAction);
            Selection.activeGameObject = go;
            Debug.Log($"BB Witch built: {prefabPath} with {clipNames.Count} clips. Press Play, use ←/→ to switch clips.");
        }

        [MenuItem("Tools/BB Witch/Build Playable Character")]
        public static void BuildPlayable()
        {
            if (!Prepare()) return;
            var mat = BuildMaterial();
            var controller = BuildPlayerController();
            if (!controller) return;
            var model = Spawn("Model", mat, controller, false);
            var go = new GameObject("BB_Witch_Player");
            Undo.RegisterCreatedObjectUndo(go, "Build BB_Witch_Player");
            model.transform.SetParent(go.transform, false);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.28f;
            cc.skinWidth = 0.03f;
            cc.center = new Vector3(0f, cc.height * 0.5f + cc.skinWidth, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;

            go.AddComponent<BBWitch.BBPlayerController>();
            go.AddComponent<BBWitch.BBHealth>();
            AddPhysics(model);

            var prefabPath = Root + "BB_Witch_Player.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, prefabPath, InteractionMode.UserAction);
            SetupCamera(go.transform);
            EnsureGround(go.transform.position);
            Selection.activeGameObject = go;
            Debug.Log($"BB Witch playable character built: {prefabPath}. Press Play. WASD move, Shift run, C dash (+direction), LMB combo, tap RMB heavy / hold RMB charge, Q cast, E area, hold F block, mouse orbit, scroll zoom, Esc frees the cursor. Custom attack clips: BB Player Controller > Custom Animations.");
        }

        static bool Prepare()
        {
            Root = BBWitchImporter.FindRoot();
            if (Root == null)
            {
                Debug.LogError("BB Witch: could not find the BBWitch folder (looked for BBWitch/Editor/BBWitchSetup.cs).");
                return false;
            }
            if (AssetDatabase.FindAssets("BBWitchSetup t:MonoScript").Length > 1)
            {
                Debug.LogError("BB Witch: more than one copy of the BBWitch folder is in this project. Delete the extra copies and run Build again.");
                return false;
            }
            if (!System.IO.File.Exists(Root + "Model/BB_Witch.fbx"))
            {
                Debug.LogError($"BB Witch: {Root}Model/BB_Witch.fbx is missing. Re-import the package.");
                return false;
            }
            Debug.Log($"BB Witch: using folder {Root}");
            ReimportAll();
            return true;
        }

        static GameObject Spawn(string name, Material mat, RuntimeAnimatorController controller, bool rootMotion)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Model/BB_Witch.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = name;
            Undo.RegisterCreatedObjectUndo(go, "Build " + name);
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = mat;
                r.updateWhenOffscreen = true;
            }
            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = rootMotion;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return go;
        }

        static void SetupCamera(Transform player)
        {
            var cam = Camera.main;
            if (!cam)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                Undo.RegisterCreatedObjectUndo(camGo, "Create Camera");
            }
            var orbit = cam.GetComponent<BBWitch.BBThirdPersonCamera>();
            if (!orbit) orbit = cam.gameObject.AddComponent<BBWitch.BBThirdPersonCamera>();
            orbit.target = player;
            cam.transform.SetPositionAndRotation(player.position + player.rotation * new Vector3(0.3f, 2.2f, -3.6f), Quaternion.LookRotation(player.forward + Vector3.down * 0.2f));
            var controller = player.GetComponent<BBWitch.BBPlayerController>();
            if (controller) controller.cameraTransform = cam.transform;
        }

        static void EnsureGround(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, 10f)) return;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "BB Ground";
            ground.transform.position = new Vector3(at.x, 0f, at.z);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        }

        static Dictionary<string, AnimationClip> LoadClips()
        {
            var map = new Dictionary<string, AnimationClip>();
            foreach (var clip in AssetDatabase.FindAssets("t:Model", new[] { Root + "Animations" })
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .SelectMany(AssetDatabase.LoadAllAssetsAtPath)
                         .OfType<AnimationClip>()
                         .Where(c => !c.name.StartsWith("__preview__")))
                map[clip.name] = clip;
            return map;
        }

        static Dictionary<string, AnimationClip> clipMap;
        static List<string> missingClips;

        static AnimationClip Clip(string name)
        {
            if (clipMap.TryGetValue(name, out var clip)) return clip;
            missingClips.Add(name);
            return null;
        }

        static void AddTree(AnimatorController ctrl, string stateName, params (string clip, float threshold)[] children)
        {
            var state = ctrl.CreateBlendTreeInController(stateName, out var tree, 0);
            tree.blendParameter = BBWitch.BBWitchAnim.SpeedParam;
            tree.useAutomaticThresholds = false;
            foreach (var child in children) tree.AddChild(Clip(child.clip), child.threshold);
            if (stateName == BBWitch.BBWitchAnim.Locomotion) ctrl.layers[0].stateMachine.defaultState = state;
        }

        static void AddShot(AnimatorStateMachine sm, string name, float speed = 1f)
        {
            var state = sm.AddState(name);
            state.motion = Clip(name);
            state.speed = speed;
        }

        static void AddSlot(AnimatorController ctrl, AnimatorStateMachine sm, string state, string clip)
        {
            var motion = clipMap.TryGetValue(clip, out var found) ? found : null;
            if (!motion)
            {
                motion = new AnimationClip { name = clip };
                AssetDatabase.AddObjectToAsset(motion, ctrl);
            }
            var st = sm.AddState(state);
            st.motion = motion;
            st.speedParameterActive = true;
            st.speedParameter = BBWitch.BBWitchAnim.ActionSpeedParam;
        }

        static AnimatorController BuildPlayerController()
        {
            clipMap = LoadClips();
            missingClips = new List<string>();
            var path = Root + "BB_Witch_Player.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter(BBWitch.BBWitchAnim.SpeedParam, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(BBWitch.BBWitchAnim.ActionSpeedParam, AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;

            AddTree(ctrl, BBWitch.BBWitchAnim.Locomotion,
                (BBWitch.BBWitchAnim.Idle, 0f), (BBWitch.BBWitchAnim.Walk, BBWitch.BBWitchAnim.WalkSpeed), (BBWitch.BBWitchAnim.Run, BBWitch.BBWitchAnim.RunSpeed));
            foreach (var p in ctrl.parameters)
                if (p.name != BBWitch.BBWitchAnim.SpeedParam && p.name != BBWitch.BBWitchAnim.ActionSpeedParam) ctrl.RemoveParameter(p);

            foreach (var n in new[] { BBWitch.BBWitchAnim.BlockStart, BBWitch.BBWitchAnim.BlockIdle, BBWitch.BBWitchAnim.BlockEnd, BBWitch.BBWitchAnim.BlockHit })
                AddShot(sm, n);
            foreach (BBWitch.HitDirection d in System.Enum.GetValues(typeof(BBWitch.HitDirection)))
            {
                AddShot(sm, BBWitch.BBWitchAnim.Reaction(d, false));
                AddShot(sm, BBWitch.BBWitchAnim.Reaction(d, true));
                AddShot(sm, BBWitch.BBWitchAnim.Death(d));
            }

            foreach (var kind in BBWitch.BBWitchAnim.Kinds)
            {
                foreach (var builtIn in BBWitch.BBWitchAnim.BuiltIn(kind)) Clip(builtIn);
                for (var i = 0; i < BBWitch.BBWitchAnim.MaxSlots; i++)
                    AddSlot(ctrl, sm, BBWitch.BBWitchAnim.SlotState(kind, i), BBWitch.BBWitchAnim.SlotClip(kind, i));
            }
            foreach (var n in new[] { BBWitch.BBWitchAnim.ChargeStart, BBWitch.BBWitchAnim.ChargeLoop })
            {
                Clip(n);
                AddSlot(ctrl, sm, n, n);
            }
            foreach (var dir in BBWitch.BBWitchAnim.DashDirections)
            {
                Clip(BBWitch.BBWitchAnim.DashClip(dir));
                AddSlot(ctrl, sm, BBWitch.BBWitchAnim.DashState(dir), BBWitch.BBWitchAnim.DashClip(dir));
            }

            AssetDatabase.SaveAssets();
            if (missingClips.Count == 0) return ctrl;
            Debug.LogError("BB Witch: these animation clips were not found, re-import the Animations folder: " + string.Join(", ", missingClips.Distinct()));
            return null;
        }

        static void ReimportAll()
        {
            var fbm = Root + "Model/BB_Witch.fbm";
            if (AssetDatabase.IsValidFolder(fbm)) AssetDatabase.DeleteAsset(fbm);
            foreach (var t in BBWitchImporter.Textures) SetTexture(t.file, t.normal, t.srgb);
            AssetDatabase.ImportAsset(Root + "Model/BB_Witch.fbx", ImportAssetOptions.ForceUpdate);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Animations" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        static void SetTexture(string file, bool normal, bool srgb)
        {
            var path = Root + "Textures/" + file;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!ti) { Debug.LogError($"BB Witch: texture not found at {path}"); return; }
            BBWitchImporter.Apply2D(ti, normal, srgb);
            ti.SaveAndReimport();
        }

        static Texture2D Tex(string file)
        {
            var path = Root + "Textures/" + file;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tex) Debug.LogError($"BB Witch: {path} did not import as a 2D texture (imported as {AssetDatabase.GetMainAssetTypeAtPath(path)}). Select it and set Texture Shape to 2D.");
            return tex;
        }

        static Material BuildMaterial()
        {
            var path = Root + "BB_Witch.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("HDRP/Lit");
            if (!shader) shader = Shader.Find("Standard");
            AssetDatabase.DeleteAsset(path);
            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            var albedo = Tex("BB_Witch_basecolor.jpg");
            var normal = Tex("BB_Witch_normal.jpg");
            var ms = Tex("BB_Witch_metallicSmoothness.png");
            if (shader.name.StartsWith("Universal"))
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTexture("_MainTex", albedo);
                mat.SetTexture("_BumpMap", normal);
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else if (shader.name.StartsWith("HDRP"))
            {
                mat.SetTexture("_BaseColorMap", albedo);
                mat.SetTexture("_NormalMap", normal);
                mat.SetFloat("_Smoothness", 0.4f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_MainTex", albedo);
                mat.SetTexture("_BumpMap", normal);
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_GlossMapScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICGLOSSMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static AnimatorController BuildController(out List<string> names)
        {
            var path = Root + "BB_Witch.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            names = new List<string>();
            var clips = AssetDatabase.FindAssets("t:Model", new[] { Root + "Animations" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .OrderBy(c => c.name)
                .ToList();
            var i = 0;
            foreach (var clip in clips)
            {
                if (names.Contains(clip.name)) continue;
                var st = sm.AddState(clip.name, new Vector3(300 + (i % 4) * 260, (i / 4) * 60, 0));
                st.motion = clip;
                if (!BBWitchImporter.IsLoop(clip.name))
                {
                    var t = st.AddExitTransition();
                    t.hasExitTime = true;
                    t.exitTime = 0.95f;
                    t.duration = 0.2f;
                }
                if (clip.name == "standing idle") sm.defaultState = st;
                names.Add(clip.name);
                i++;
            }
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r) return r;
            }
            return null;
        }

        static void AddPhysics(GameObject go)
        {
            var root = go.transform;
            var cols = new Dictionary<string, BBWitch.BBSpringCollider>();
            foreach (var def in Colliders)
            {
                var s = Find(root, def.start);
                var c = s.gameObject.AddComponent<BBWitch.BBSpringCollider>();
                c.end = Find(root, def.end);
                c.radius = def.radius;
                c.endRadius = def.endRadius;
                cols[def.name] = c;
            }

            var sys = go.AddComponent<BBWitch.BBSpringBoneSystem>();
            sys.groups = new List<BBWitch.BBSpringGroup>
            {
                new BBWitch.BBSpringGroup { name = "Robe", stiffness = 95f, damping = 8.5f, airDrag = 0.6f, gravity = 2.5f, maxAngle = 55f, ringConstraint = true, ringClosed = true, ringMin = 0.65f, ringMax = 1.45f,
                    colliders = new List<BBWitch.BBSpringCollider> { cols["hips"], cols["thighL"], cols["thighR"], cols["shinL"], cols["shinR"] } },
                new BBWitch.BBSpringGroup { name = "Sleeves", stiffness = 18f, damping = 5f, airDrag = 0.8f, gravity = 9.81f, maxAngle = 140f,
                    colliders = new List<BBWitch.BBSpringCollider> { cols["hips"], cols["spine"], cols["thighL"], cols["thighR"] } },
                new BBWitch.BBSpringGroup { name = "Hair", stiffness = 70f, damping = 7f, airDrag = 0.6f, gravity = 4f, maxAngle = 40f,
                    colliders = new List<BBWitch.BBSpringCollider> { cols["spine"], cols["neck"] } },
                new BBWitch.BBSpringGroup { name = "Chest", stiffness = 128f, damping = 6.3f, airDrag = 0.2f, gravity = 0f, maxAngle = 11f },
                new BBWitch.BBSpringGroup { name = "Shoulder Cape", stiffness = 140f, damping = 18f, airDrag = 0.5f, gravity = 3f, maxAngle = 32f, ringConstraint = true, ringClosed = false, ringMin = 0.95f, ringMax = 1.06f,
                    colliders = new List<BBWitch.BBSpringCollider> { cols["neck"], cols["spine"], cols["chestL"], cols["chestR"], cols["clavL"], cols["clavR"], cols["uarmL"], cols["uarmR"] } },
            };

            sys.chains = new List<BBWitch.BBSpringChain>();
            for (var c = 0; c < 16; c++) AddChain(sys, root, $"Skirt{c:00}", 5, 0, 0.022f);
            foreach (var s in new[] { "L", "R" })
                for (var k = 0; k < 3; k++) AddChain(sys, root, $"Sleeve{s}{k}", 3, 1, 0.02f);
            for (var k = 0; k < 3; k++) AddChain(sys, root, $"Hair{k}", 3, 2, 0.015f);
            AddChain(sys, root, "Breast_L", 1, 3, 0f);
            AddChain(sys, root, "Breast_R", 1, 3, 0f);
            foreach (var cape in new[] { "Cape150", "Cape180", "Cape210", "Cape240", "Cape270", "Cape300", "Cape330", "Cape000", "Cape030" }) AddChain(sys, root, cape, 3, 4, 0.01f);
        }

        static void AddChain(BBWitch.BBSpringBoneSystem sys, Transform root, string name, int bones, int group, float radius)
        {
            var joints = new List<Transform>();
            if (bones == 1) joints.Add(Find(root, name));
            else for (var i = 0; i < bones; i++) joints.Add(Find(root, $"{name}_{i}"));
            joints.Add(Find(root, name + "_end"));
            if (joints.Any(j => !j)) { Debug.LogError($"BB Witch: missing bones for chain {name}"); return; }
            var pr = ParticleRadius.TryGetValue(name, out var arr) ? (float[])arr.Clone() : Enumerable.Repeat(radius, joints.Count).ToArray();
            sys.chains.Add(new BBWitch.BBSpringChain { group = group, joints = joints.ToArray(), particleRadius = pr });
        }
    }
}
