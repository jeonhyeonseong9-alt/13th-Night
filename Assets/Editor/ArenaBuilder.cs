using System.IO;
using ThirteenthNight.Combat;
using ThirteenthNight.Feel;
using ThirteenthNight.Field;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThirteenthNight.EditorTools
{
    // Builds the placeholder HD-2D arena scene from code, so the scene can always be regenerated.
    // Menu: Thirteenth Night > Build Arena Scene
    public static class ArenaBuilder
    {
        const string ScenePath = "Assets/Scenes/Arena.unity";
        const string MatDir = "Assets/Art/Materials";
        const string VolumePath = "Assets/Settings/ArenaVolume.asset";

        // Field camera: oblique quarter view, pulled well back from the hero.
        const float FieldPitch = 35f;
        const float FieldDistance = 18f;

        [MenuItem("Thirteenth Night/Build Arena Scene")]
        public static string Build()
        {
            Directory.CreateDirectory(PlaceholderSprites.Dir);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.DeleteAsset(PlaceholderSprites.Dir + "/hero.png"); // replaced by hero_side

            foreach (var old in new[] { "hero_back", "enemy_front", "enemy_front_overhead" })
                AssetDatabase.DeleteAsset(PlaceholderSprites.Dir + "/" + old + ".png"); // replaced by pose sets
            EnsureTmpEssentials();

            var heroSide = PlaceholderSprites.HeroSide();
            var heroPoses = PlaceholderSprites.HeroBackPoses();
            var enemySide = PlaceholderSprites.EnemySide();
            var enemyPoses = PlaceholderSprites.EnemyFrontPoses();
            var bladeTex = PlaceholderSprites.Blade();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            var floorMat = LitMat("Floor", Palette.Floor, 0.6f);
            var curbMat = LitMat("Curb", Color.Lerp(Palette.Floor, Palette.Props, 0.5f), 0.35f);
            var wallMat = LitMat("Walls", Palette.Walls, 0.15f);
            var propMat = LitMat("Props", Palette.Props, 0.3f);
            var neonMat = EmissiveMat("Neon", Palette.Accent, 2.2f);
            var windowMat = EmissiveMat("Window", Palette.Accent, 0.9f);
            AssetDatabase.DeleteAsset(MatDir + "/Hero.mat"); // replaced by the shared Sprite material
            var spriteMat = SpriteMat("Sprite", heroSide);
            var bladeMat = SpriteMat("Blade", bladeTex);
            var sparkMat = SparkMat();

            // Atmosphere
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Fog;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 60f;

            var env = new GameObject("Environment").transform;

            // Street floor and the curb along the back
            Box("Street", env, new Vector3(0f, -0.1f, 1f), new Vector3(48f, 0.2f, 16f), floorMat);
            Box("Curb", env, new Vector3(0f, 0.12f, 5.6f), new Vector3(48f, 0.25f, 2.2f), curbMat);

            // Buildings behind the lane: varied heights, neon window strips and signs
            float[] widths = { 5f, 4f, 6.5f, 4.5f, 5.5f, 4f, 6f, 5f, 4.5f };
            float[] heights = { 7f, 10f, 6f, 11.5f, 8f, 5.5f, 9.5f, 7.5f, 10.5f };
            float x = -24f;
            for (int i = 0; i < widths.Length; i++)
            {
                float w = widths[i], h = heights[i];
                float cx = x + w * 0.5f;
                float z = 8.5f + (i % 3) * 0.7f;
                var b = Box("Building" + i, env, new Vector3(cx, h * 0.5f, z), new Vector3(w - 0.3f, h, 3f), wallMat);
                // Window strips on every other floor
                for (float wy = 2.2f; wy < h - 0.8f; wy += 2.4f)
                {
                    if (((int)(wy * 10) + i) % 3 == 0) continue;
                    Box("Window", b.transform.parent, new Vector3(cx, wy, z - 1.52f), new Vector3(w * 0.55f, 0.18f, 0.05f), windowMat);
                }
                if (i % 2 == 1)
                {
                    float sy = Mathf.Min(h - 1.5f, 4.5f);
                    float sx = cx + (i % 4 == 1 ? -1f : 1f) * (w * 0.5f - 0.6f);
                    Box("NeonSign", env, new Vector3(sx, sy, z - 1.7f), new Vector3(0.35f, 2.2f, 0.12f), neonMat);
                    Light("NeonLight", env, new Vector3(sx, sy - 1f, z - 3f), Palette.Accent, 9f, 13f);
                }
                x += w;
            }

            // Props in the lane (scaled against the hero)
            Box("Crate", env, new Vector3(-8f, 0.45f, 2.6f), new Vector3(0.9f, 0.9f, 0.9f), propMat);
            Box("Crate", env, new Vector3(-7.2f, 0.35f, 3.1f), new Vector3(0.7f, 0.7f, 0.7f), propMat);
            Box("Barrel", env, new Vector3(10f, 0.55f, 3.4f), new Vector3(0.7f, 1.1f, 0.7f), propMat);
            // Street lamp with a neon head
            Box("LampPost", env, new Vector3(3.5f, 2f, 4.8f), new Vector3(0.18f, 4f, 0.18f), propMat);
            Box("LampHead", env, new Vector3(3.5f, 4.05f, 4.5f), new Vector3(0.9f, 0.14f, 0.5f), neonMat);
            Light("LampLight", env, new Vector3(3.5f, 3.6f, 3.6f), Palette.Accent, 8f, 11f);

            // Low foreground bollards close to the camera: they blur out to sell the diorama depth
            for (float rx = -21f; rx <= 21f; rx += 6f)
                Box("Bollard", env, new Vector3(rx, 0.3f, -6.2f), new Vector3(0.3f, 0.6f, 0.3f), propMat);

            // Moonlight key
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Palette.Moon;
            moon.intensity = 0.95f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(42f, 32f, 0f);

            // Hero
            var hero = new GameObject("Hero");
            hero.transform.position = new Vector3(0f, 0f, 0f);
            var heroSprite = Figure(hero.transform, spriteMat, heroSide, null, heroPoses[0]);
            var cc = hero.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.1f;
            var mover = hero.AddComponent<HeroMover>();
            Link(mover, "visual", heroSprite);
            var heroRig = Rig(hero, heroSprite, bladeMat, heroPoses, true, PoseLayout.HeroSize, new Vector2(0.45f, 0.9f), 1.25f);

            // Enemy: standing in the lane to the right
            var enemy = new GameObject("Enemy");
            enemy.transform.position = new Vector3(7f, 0f, 0.5f);
            var enemySprite = Figure(enemy.transform, spriteMat, enemySide, enemyPoses[0], null);
            var enemyRig = Rig(enemy, enemySprite, bladeMat, enemyPoses, false, PoseLayout.EnemySize, new Vector2(0.5f, 0.85f), 1.45f);
            // Camera brain: blends field <-> duel
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Shadow;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 90f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);
            camGo.AddComponent<AudioListener>();

            // Field camera: oblique quarter view following the hero
            var fieldGo = new GameObject("FieldCam");
            fieldGo.transform.rotation = Quaternion.Euler(FieldPitch, 0f, 0f);
            var fieldCam = fieldGo.AddComponent<CinemachineCamera>();
            fieldCam.Follow = hero.transform;
            fieldCam.Lens = MakeLens(fieldCam.Lens, 30f);
            fieldGo.AddComponent<CinemachineImpulseListener>();
            var follow = fieldGo.AddComponent<CinemachineFollow>();
            float rad = FieldPitch * Mathf.Deg2Rad;
            // Aim at the hero's chest, not the feet.
            follow.FollowOffset = new Vector3(0f, Mathf.Sin(rad) * FieldDistance + 1f, -Mathf.Cos(rad) * FieldDistance);
            var tracker = TrackerSettings.Default;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.6f, 0.4f, 0.6f);
            follow.TrackerSettings = tracker;
            fieldGo.transform.position = hero.transform.position + follow.FollowOffset;
            camGo.transform.SetPositionAndRotation(fieldGo.transform.position, fieldGo.transform.rotation);

            // Duel camera: placed by the DuelDirector when a duel starts (higher priority, off until then)
            var duelGo = new GameObject("DuelCam");
            var duelCam = duelGo.AddComponent<CinemachineCamera>();
            duelCam.Lens = MakeLens(duelCam.Lens, 34f);
            duelCam.Priority = 10;
            duelGo.AddComponent<CinemachineImpulseListener>();
            duelGo.SetActive(false);

            // Post-processing volume (HD-2D look)
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = MakeVolumeProfile();
            var dofFocus = volumeGo.AddComponent<DofFocus>();
            Link(dofFocus, "volume", volume);
            Link(dofFocus, "target", hero.transform);

            // Duel director, combatants and HUD
            var director = new GameObject("DuelDirector").AddComponent<DuelDirector>();
            Link(director, "hero", mover);
            Link(director, "heroRig", heroRig);
            Link(director, "enemy", enemy.transform);
            Link(director, "enemyRig", enemyRig);
            Link(director, "duelCam", duelCam);
            Link(director, "dofFocus", dofFocus);

            var heroDuel = hero.AddComponent<HeroDuel>();
            var enemyDuel = enemy.AddComponent<EnemyDuel>();
            Link(heroDuel, "director", director);
            Link(heroDuel, "rig", heroRig);
            Link(heroDuel, "enemy", enemyDuel);
            Link(enemyDuel, "director", director);
            Link(enemyDuel, "rig", enemyRig);
            Link(enemyDuel, "hero", heroDuel);

            var hud = new GameObject("DuelHud").AddComponent<DuelHud>();
            Link(hud, "director", director);
            Link(hud, "enemy", enemyDuel);
            Link(hud, "hero", heroDuel);

            // Feel: sparks and camera impulse
            var fxGo = new GameObject("Fx");
            var fx = fxGo.AddComponent<Fx>();
            var sparks = MakeSparks(fxGo.transform, sparkMat);
            var impulse = fxGo.AddComponent<CinemachineImpulseSource>();
            Link(fx, "sparks", sparks);
            Link(fx, "impulse", impulse);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneFirstInBuild(ScenePath);
            AssetDatabase.SaveAssets();
            return "Built " + ScenePath;
        }

        // A camera-facing pixel-sprite quad under `parent`, with side/front/back images.
        static SpriteBillboard Figure(Transform parent, Material mat, Texture2D side, Texture2D front, Texture2D back)
        {
            var visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Sprite";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(parent, false);
            var r = visual.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.TwoSided;
            var b = visual.AddComponent<SpriteBillboard>();
            Link(b, "sideTex", side);
            Link(b, "frontTex", front);
            Link(b, "backTex", back);
            // Editor-time size so the scene view shows the right scale before Play.
            visual.transform.localScale = new Vector3(side.width * 0.045f, side.height * 0.045f, 1f);
            visual.transform.localPosition = new Vector3(0f, side.height * 0.045f * 0.5f, 0f);
            return b;
        }

        static void Link(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static LensSettings MakeLens(LensSettings lens, float fov)
        {
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 90f;
            return lens;
        }

        // Duel rig: pose sprites plus a separate blade quad that swings on the hands.
        static FighterRig Rig(GameObject root, SpriteBillboard body, Material bladeMat, Texture2D[] poses,
                              bool isHero, Vector2 bodyPixels, Vector2 guardVec, float bladeLength)
        {
            var bladeGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bladeGo.name = "Blade";
            Object.DestroyImmediate(bladeGo.GetComponent<Collider>());
            bladeGo.transform.SetParent(root.transform, false);
            var br = bladeGo.GetComponent<MeshRenderer>();
            br.sharedMaterial = bladeMat;
            br.shadowCastingMode = ShadowCastingMode.Off;
            var blade = bladeGo.AddComponent<BladeRig>();
            Link(blade, "body", body);
            var bso = new SerializedObject(blade);
            bso.FindProperty("bodyPixels").vector2Value = bodyPixels;
            bso.FindProperty("length").floatValue = bladeLength;
            bso.ApplyModifiedPropertiesWithoutUndo();

            var rig = root.AddComponent<FighterRig>();
            Link(rig, "body", body);
            Link(rig, "blade", blade);
            var so = new SerializedObject(rig);
            var arr = so.FindProperty("duelPoses");
            arr.arraySize = poses.Length;
            for (int i = 0; i < poses.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = poses[i];
            so.FindProperty("isHero").boolValue = isHero;
            so.FindProperty("guardVec").vector2Value = guardVec;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rig;
        }

        static ParticleSystem MakeSparks(Transform parent, Material mat)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true; // sparks keep flying during hit-stop
            main.gravityModifier = 1.2f;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.5f;
            return ps;
        }

        static Material SparkMat()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) throw new System.Exception("URP particle shader not found");
            var m = new Material(shader) { name = "Sparks" };
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 2f);     // additive
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", Color.white * 2f);
            return Save(m);
        }

        static void EnsureTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void Light(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static Material NewLit(string name)
        {
            var baseMat = GraphicsSettings.currentRenderPipeline.defaultMaterial;
            var m = new Material(baseMat) { name = name };
            return m;
        }

        static Material Save(Material m)
        {
            string path = MatDir + "/" + m.name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material LitMat(string name, Color color, float smoothness)
        {
            var m = NewLit(name);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            return Save(m);
        }

        static Material EmissiveMat(string name, Color color, float intensity)
        {
            var m = NewLit(name);
            m.SetColor("_BaseColor", color * 0.3f);
            m.EnableKeyword("_EMISSION");
            // URP keeps _EMISSION on only while this flag is set (it rewrites keywords on import).
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.SetColor("_EmissionColor", color * intensity);
            return Save(m);
        }

        static Material SpriteMat(string name, Texture2D tex)
        {
            var m = NewLit(name);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            // URP keeps _EMISSION on only while the emission flag is set and the color is not black,
            // so the material carries a near-black emission. The flash and glint drive the real value
            // per renderer through a property block.
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.SetColor("_EmissionColor", Color.white * 0.005f);
            return Save(m);
        }

        static VolumeProfile MakeVolumeProfile()
        {
            AssetDatabase.DeleteAsset(VolumePath);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, VolumePath);

            var tone = p.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;

            var bloom = p.Add<Bloom>(true);
            bloom.intensity.value = 0.8f;
            bloom.threshold.value = 1.0f;
            bloom.scatter.value = 0.65f;

            var vig = p.Add<Vignette>(true);
            vig.intensity.value = 0.28f;
            vig.smoothness.value = 0.45f;

            var col = p.Add<ColorAdjustments>(true);
            col.contrast.value = 10f;
            col.saturation.value = -5f;
            col.postExposure.value = 0.5f;

            var dof = p.Add<DepthOfField>(true);
            dof.mode.value = DepthOfFieldMode.Bokeh;
            dof.focusDistance.value = 14f;
            dof.focalLength.value = 110f;
            dof.aperture.value = 3.5f;

            foreach (var c in p.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static void AddSceneFirstInBuild(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(path, true));
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != path) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
