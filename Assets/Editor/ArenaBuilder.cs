using System.IO;
using ThirteenthNight.Combat;
using ThirteenthNight.EditorTools.Art;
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
    // Builds the town-square scene from code, so the scene can always be regenerated.
    // Menu: Thirteenth Night > Build Arena Scene
    public static class ArenaBuilder
    {
        const string ScenePath = "Assets/Scenes/Arena.unity";
        const string MatDir = "Assets/Art/Materials";
        const string VolumePath = "Assets/Settings/ArenaVolume.asset";

        // Field camera: oblique quarter view, far enough back to show the houses like a diorama.
        const float FieldPitch = 35f;
        const float FieldDistance = 24f;
        const float FieldFov = 38f;
        // The camera sits on a 35° line from the hero but looks a little higher (31°), so the hero stands
        // in the lower middle and the roofs fit in at the top, like a diorama.
        const float FieldLookPitch = 31f;

        [MenuItem("Thirteenth Night/Build Arena Scene")]
        public static string Build()
        {
            Directory.CreateDirectory(MatDir);
            // Retired art from the neon-city prototype.
            AssetDatabase.DeleteAsset("Assets/Art/Placeholders");
            foreach (var old in new[] { "Floor", "Curb", "Walls", "Props", "Neon", "Window", "Hero" })
                AssetDatabase.DeleteAsset(MatDir + "/" + old + ".mat");
            EnsureTmpEssentials();

            var heroSide = CharacterArt.HeroSideIdle();
            var heroWalk = CharacterArt.HeroWalk();
            var heroPoses = CharacterArt.HeroBackPoses();
            var knightSide = CharacterArt.KnightSide();
            var knightPoses = CharacterArt.KnightFrontPoses();
            var villagers = CharacterArt.Villagers();
            var bladeTex = CharacterArt.Blade();
            var shadowTex = CharacterArt.BlobShadow();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var spriteMat = SpriteMat("Sprite", heroSide);
            var bladeMat = SpriteMat("Blade", bladeTex);
            var shadowMat = ShadowMat(shadowTex);
            var sparkMat = SparkMat();

            // Atmosphere: late-morning sun, cool sky fill, a light warm haze.
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Fog;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 95f;

            TownBuilder.Build();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Sun;
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            // From the left, low and slightly behind the camera: fronts catch a raking light and trees,
            // lamps and people throw long shadows across the square to the right.
            sun.transform.rotation = Quaternion.Euler(40f, 60f, 0f);

            // Hero
            var hero = new GameObject("Hero");
            hero.transform.position = new Vector3(0f, 0f, 0f);
            var heroSprite = Figure(hero.transform, spriteMat, shadowMat, heroSide, null, heroPoses[0], SpriteView.Side, heroWalk);
            var cc = hero.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.1f;
            var mover = hero.AddComponent<HeroMover>();
            Link(mover, "visual", heroSprite);
            var heroRig = Rig(hero, heroSprite, bladeMat, heroPoses, true, PoseLayout.HeroSize, new Vector2(0.45f, 0.9f), 1.08f);

            // Enemy: a royal guard knight standing in the square
            var enemy = new GameObject("Enemy");
            enemy.transform.position = new Vector3(7f, 0f, 0.5f);
            var enemySprite = Figure(enemy.transform, spriteMat, shadowMat, knightSide, knightPoses[0], null, SpriteView.Side, null);
            var enemyRig = Rig(enemy, enemySprite, bladeMat, knightPoses, false, PoseLayout.EnemySize, new Vector2(0.5f, 0.85f), 1.15f);

            // Townsfolk going about their day (they block the hero but take no part in duels)
            var folk = new GameObject("Townsfolk").transform;
            var spots = new[] { new Vector3(-13.4f, 0f, 2.2f), new Vector3(-12.3f, 0f, 2.5f), new Vector3(-3.6f, 0f, 2.9f), new Vector3(1.6f, 0f, 3.0f),
                                new Vector3(-24f, 0f, 1.8f), new Vector3(12.4f, 0f, 2.6f) };
            int[] who = { 1, 3, 2, 0, 0, 2 };
            for (int i = 0; i < spots.Length; i++)
            {
                var v = new GameObject("Villager" + i);
                v.transform.SetParent(folk, false);
                v.transform.position = spots[i];
                Figure(v.transform, spriteMat, shadowMat, null, villagers[who[i]], null, SpriteView.Front, null);
                var col = v.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.3f;
                col.height = 1.8f;
            }

            // Camera brain: blends field <-> duel
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.fieldOfView = FieldFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 140f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);
            camGo.AddComponent<AudioListener>();

            // Field camera: oblique quarter view following the hero
            var fieldGo = new GameObject("FieldCam");
            fieldGo.transform.rotation = Quaternion.Euler(FieldLookPitch, 0f, 0f);
            var fieldCam = fieldGo.AddComponent<CinemachineCamera>();
            fieldCam.Follow = hero.transform;
            fieldCam.Lens = MakeLens(fieldCam.Lens, FieldFov);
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

        // A camera-facing pixel-sprite quad under `parent` with side/front/back images, plus a ground shadow.
        static SpriteBillboard Figure(Transform parent, Material mat, Material shadowMat, Texture2D side, Texture2D front, Texture2D back,
                                      SpriteView startView, Texture2D[] walk)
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
            var so = new SerializedObject(b);
            so.FindProperty("metersPerPixel").floatValue = PoseLayout.MetersPerPixel;
            so.FindProperty("startView").enumValueIndex = (int)startView;
            if (walk != null)
            {
                var arr = so.FindProperty("walkFrames");
                arr.arraySize = walk.Length;
                for (int i = 0; i < walk.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = walk[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            // Editor-time size so the scene view shows the right scale before Play.
            var shown = side != null ? side : front;
            float mpp = PoseLayout.MetersPerPixel;
            visual.transform.localScale = new Vector3(shown.width * mpp, shown.height * mpp, 1f);
            visual.transform.localPosition = new Vector3(0f, shown.height * mpp * 0.5f, 0f);

            // Soft contact shadow on the ground
            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sh.name = "BlobShadow";
            Object.DestroyImmediate(sh.GetComponent<Collider>());
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(1.1f, 0.55f, 1f);
            var sr = sh.GetComponent<MeshRenderer>();
            sr.sharedMaterial = shadowMat;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            return b;
        }

        static Material ShadowMat(Texture2D tex)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "BlobShadow" };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent - 10;
            return Save(m);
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
            lens.FarClipPlane = 140f;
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
            bso.FindProperty("width").floatValue = 0.18f;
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
            bloom.intensity.value = 0.45f;
            bloom.threshold.value = 0.95f;
            bloom.scatter.value = 0.7f;
            bloom.tint.value = Palette.LightShaft;

            var vig = p.Add<Vignette>(true);
            vig.intensity.value = 0.3f;
            vig.smoothness.value = 0.5f;
            vig.color.value = Palette.Shadow;

            var col = p.Add<ColorAdjustments>(true);
            col.contrast.value = 14f;
            col.saturation.value = 6f;
            col.postExposure.value = 0.15f;
            col.colorFilter.value = new Color(1f, 0.97f, 0.92f);

            // Warm lights, cool teal shade: the storybook look of the references.
            var split = p.Add<SplitToning>(true);
            split.shadows.value = new Color(0.36f, 0.5f, 0.58f);
            split.highlights.value = new Color(0.62f, 0.52f, 0.38f);
            split.balance.value = -10f;

            // Strong, shallow focus: the near balustrade and the far rooftops blur like a miniature.
            var dof = p.Add<DepthOfField>(true);
            dof.mode.value = DepthOfFieldMode.Bokeh;
            dof.focusDistance.value = 25f;
            dof.focalLength.value = 260f;
            dof.aperture.value = 2.2f;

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
