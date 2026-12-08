using System;
using BBWitch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MagicPrototype.EditorTools
{
    public static class MagicPrototypeSetup
    {
        const string Root = "Assets/MagicPrototype";
        const string Placeholders = Root + "/Placeholders";
        const string MaterialFolder = Placeholders + "/Materials";
        const string PrefabFolder = Placeholders + "/Prefabs";
        const string UnlitShader = "Universal Render Pipeline/Unlit";
        const string LitShader = "Universal Render Pipeline/Lit";

        [MenuItem("Tools/Magic Prototype/Build Spells And Enemies")]
        static void Build()
        {
            EnsureFolder(Root, "Placeholders");
            EnsureFolder(Placeholders, "Materials");
            EnsureFolder(Placeholders, "Prefabs");

            var fire = GetMaterial("Fire", UnlitShader, new Color(4f, 1.5f, 0.3f));
            var ember = GetMaterial("Ember", UnlitShader, new Color(3f, 1f, 0.2f));
            var lightning = GetMaterial("Lightning", UnlitShader, new Color(0.6f, 1.5f, 4f));
            var water = GetMaterial("Water", UnlitShader, new Color(0.5f, 0.9f, 2.5f));
            var cloud = GetMaterial("Cloud", LitShader, new Color(0.15f, 0.15f, 0.2f));
            var enemyBody = GetMaterial("EnemyBody", LitShader, new Color(0.8f, 0.1f, 0.1f));
            var enemyBurst = GetMaterial("EnemyBurst", UnlitShader, new Color(3f, 0.2f, 0.2f));

            var emberSpark = GetPrefab<Rigidbody>("Spark_Ember", () => Spark(PrimitiveType.Cube, Vector3.one * 0.08f, ember, 0.05f));
            var lightningSpark = GetPrefab<Rigidbody>("Spark_Lightning", () => Spark(PrimitiveType.Cube, Vector3.one * 0.06f, lightning, 0.05f));
            var waterSpark = GetPrefab<Rigidbody>("Spark_Water", () => Spark(PrimitiveType.Sphere, Vector3.one * 0.06f, water, 0.02f));
            var enemySpark = GetPrefab<Rigidbody>("Spark_Enemy", () => Spark(PrimitiveType.Cube, Vector3.one * 0.12f, enemyBurst, 0.1f));

            var explosion = GetPrefab<Explosion>("Explosion", () =>
            {
                var go = Burst(emberSpark, 40, 8f, 1.5f, new Color(4f, 2f, 0.4f), new Color(3f, 0.4f, 0.1f), fire, 1.5f);
                go.AddComponent<Explosion>();
                return go;
            });
            var beamImpact = GetPrefab<SparkBurst>("Burst_BeamImpact", () => Burst(lightningSpark, 15, 5f, 0.6f, Color.cyan * 3f, Color.white * 3f, lightning, 0.5f));
            var rainSplash = GetPrefab<SparkBurst>("Burst_RainSplash", () => Burst(waterSpark, 4, 2f, 0.5f, new Color(0.5f, 0.9f, 2.5f), Color.white * 2f, null, 0f));
            var enemyDeath = GetPrefab<SparkBurst>("Burst_EnemyDeath", () => Burst(enemySpark, 25, 6f, 1.2f, new Color(3f, 0.2f, 0.2f), new Color(1.5f, 0.1f, 0.1f), null, 0f));

            var fireball = GetPrefab<Fireball>("Fireball", () => BuildFireball(fire, ember, explosion));
            var lightningBeam = GetPrefab<LightningBeam>("LightningBeam", () => BuildLightningBeam(lightning, lightningSpark, beamImpact));
            var rainDrop = GetPrefab<RainDrop>("RainDrop", () => BuildRainDrop(water, rainSplash));
            var rainStorm = GetPrefab<RainStorm>("RainStorm", () => BuildRainStorm(cloud, rainDrop));
            var enemy = GetPrefab<Enemy>("Enemy", () => BuildEnemy(enemyBody, enemyDeath));

            AssetDatabase.SaveAssets();
            WireScene(fireball, lightningBeam, rainStorm, enemy);
        }

        static GameObject Spark(PrimitiveType shape, Vector3 scale, Material material, float mass)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.AddComponent<Rigidbody>().mass = mass;
            return go;
        }

        static GameObject Burst(Rigidbody spark, int count, float speed, float sparkLifetime, Color colorA, Color colorB, Material flashMaterial, float flashSize)
        {
            var go = flashMaterial ? VisualOnly(PrimitiveType.Sphere, flashMaterial) : new GameObject();
            if (flashMaterial) go.transform.localScale = Vector3.one * flashSize;
            var burst = go.AddComponent<SparkBurst>();
            burst.sparkPrefab = spark;
            burst.sparkCount = count;
            burst.sparkSpeed = speed;
            burst.sparkLifetime = sparkLifetime;
            burst.colorA = colorA;
            burst.colorB = colorB;
            return go;
        }

        static GameObject BuildFireball(Material fire, Material ember, Explosion explosion)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.localScale = Vector3.one * 0.4f;
            go.GetComponent<Renderer>().sharedMaterial = fire;
            go.GetComponent<Collider>().isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.35f;
            trail.endWidth = 0f;
            trail.sharedMaterial = ember;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<Fireball>().explosionPrefab = explosion;
            return go;
        }

        static GameObject BuildLightningBeam(Material lightning, Rigidbody spark, SparkBurst impact)
        {
            var go = new GameObject();
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 0.08f;
            line.numCapVertices = 2;
            line.sharedMaterial = lightning;
            line.shadowCastingMode = ShadowCastingMode.Off;
            var beam = go.AddComponent<LightningBeam>();
            beam.sparkPrefab = spark;
            beam.impactPrefab = impact;
            return go;
        }

        static GameObject BuildRainDrop(Material water, SparkBurst splash)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.localScale = new Vector3(0.04f, 0.35f, 0.04f);
            go.GetComponent<Renderer>().sharedMaterial = water;
            go.AddComponent<Rigidbody>().mass = 0.02f;
            go.AddComponent<RainDrop>().splashPrefab = splash;
            return go;
        }

        static GameObject BuildRainStorm(Material cloud, RainDrop drop)
        {
            var go = new GameObject();
            var storm = go.AddComponent<RainStorm>();
            storm.dropPrefab = drop;
            var cloudVisual = VisualOnly(PrimitiveType.Cylinder, cloud);
            cloudVisual.name = "Cloud";
            cloudVisual.transform.SetParent(go.transform, false);
            cloudVisual.transform.localPosition = Vector3.up * storm.height;
            cloudVisual.transform.localScale = new Vector3(storm.radius * 2f, 0.15f, storm.radius * 2f);
            return go;
        }

        static GameObject BuildEnemy(Material body, SparkBurst deathEffect)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.GetComponent<Renderer>().sharedMaterial = body;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<Enemy>().deathEffectPrefab = deathEffect;
            return go;
        }

        static GameObject VisualOnly(PrimitiveType shape, Material material)
        {
            var go = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static void WireScene(Fireball fireball, LightningBeam lightningBeam, RainStorm rainStorm, Enemy enemy)
        {
            var player = Object.FindFirstObjectByType<BBPlayerController>();
            if (!player)
            {
                Debug.LogError("Magic Prototype: no BB Witch player in the open scene. Run Tools > BB Witch > Build Playable Character first.");
                return;
            }

            Undo.RecordObject(player.gameObject, "Tag Player");
            player.gameObject.tag = "Player";

            var caster = player.GetComponent<SpellCaster>();
            if (!caster) caster = Undo.AddComponent<SpellCaster>(player.gameObject);
            Undo.RecordObject(caster, "Assign Spells");
            if (!caster.fireballPrefab) caster.fireballPrefab = fireball;
            if (!caster.lightningBeamPrefab) caster.lightningBeamPrefab = lightningBeam;
            if (!caster.rainStormPrefab) caster.rainStormPrefab = rainStorm;
            PrefabUtility.RecordPrefabInstancePropertyModifications(caster);

            var zone = Object.FindFirstObjectByType<EnemySpawnZone>();
            if (!zone) zone = CreateSpawnZone(player.transform, enemy);
            else if (!zone.enemyPrefab)
            {
                Undo.RecordObject(zone, "Assign Enemy");
                zone.enemyPrefab = enemy;
            }

            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            Selection.activeGameObject = zone.gameObject;
            Debug.Log("Magic Prototype: spells assigned to the player and an Enemy Spawn Zone is in the scene. Save the scene, then press Play.");
        }

        static EnemySpawnZone CreateSpawnZone(Transform player, Enemy enemy)
        {
            var go = new GameObject("Enemy Spawn Zone");
            Undo.RegisterCreatedObjectUndo(go, "Create Enemy Spawn Zone");
            var position = player.position + player.forward * 15f;
            var terrain = Terrain.activeTerrain;
            if (terrain) position.y = terrain.SampleHeight(position) + terrain.GetPosition().y;
            go.transform.position = position + Vector3.up * 2f;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(12f, 4f, 12f);
            go.AddComponent<Rigidbody>().isKinematic = true;
            var zone = go.AddComponent<EnemySpawnZone>();
            zone.enemyPrefab = enemy;
            return zone;
        }

        static T GetPrefab<T>(string name, Func<GameObject> build) where T : Component
        {
            var path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing.GetComponent<T>();
            var instance = build();
            instance.name = name;
            var asset = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return asset.GetComponent<T>();
        }

        static Material GetMaterial(string name, string shaderName, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var shader = Shader.Find(shaderName) ?? Shader.Find("Unlit/Color");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
