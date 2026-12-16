using System.IO;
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
        const string ArtDir = "Assets/Art/Placeholders";
        const string MatDir = "Assets/Art/Materials";
        const string HeroPng = ArtDir + "/hero.png";
        const string VolumePath = "Assets/Settings/ArenaVolume.asset";

        // Hero sprite: 32x48 pixels at 0.045 m per pixel (about 1.9 m tall).
        const int SpriteW = 32, SpriteH = 48;
        const float MetersPerPixel = 0.045f;

        [MenuItem("Thirteenth Night/Build Arena Scene")]
        public static string Build()
        {
            Directory.CreateDirectory(ArtDir);
            Directory.CreateDirectory(MatDir);

            var heroTex = MakeHeroTexture();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            var floorMat = LitMat("Floor", Palette.Floor, 0.6f);
            var curbMat = LitMat("Curb", Color.Lerp(Palette.Floor, Palette.Props, 0.5f), 0.35f);
            var wallMat = LitMat("Walls", Palette.Walls, 0.15f);
            var propMat = LitMat("Props", Palette.Props, 0.3f);
            var neonMat = EmissiveMat("Neon", Palette.Accent, 8f);
            var windowMat = EmissiveMat("Window", Palette.Accent, 2.5f);
            var heroMat = SpriteMat("Hero", heroTex);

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
            var visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Sprite";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(hero.transform, false);
            float hw = SpriteW * MetersPerPixel, hh = SpriteH * MetersPerPixel;
            visual.transform.localScale = new Vector3(hw, hh, 1f);
            visual.transform.localPosition = new Vector3(0f, hh * 0.5f, 0f);
            var vr = visual.GetComponent<MeshRenderer>();
            vr.sharedMaterial = heroMat;
            vr.shadowCastingMode = ShadowCastingMode.TwoSided;
            var billboard = visual.AddComponent<SpriteBillboard>();
            var cc = hero.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.1f;
            var mover = hero.AddComponent<HeroMover>();
            var so = new SerializedObject(mover);
            so.FindProperty("visual").objectReferenceValue = billboard;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Camera: Octopath-style oblique side view following the hero
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Shadow;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<AudioListener>();

            var vcamGo = new GameObject("FieldCam");
            vcamGo.transform.rotation = Quaternion.Euler(22f, 0f, 0f);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = hero.transform;
            var lens = vcam.Lens;
            lens.FieldOfView = 30f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 80f;
            vcam.Lens = lens;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 5.8f, -13f);
            var tracker = TrackerSettings.Default;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.6f, 0.4f, 0.6f);
            follow.TrackerSettings = tracker;
            vcamGo.transform.position = hero.transform.position + follow.FollowOffset;
            camGo.transform.SetPositionAndRotation(vcamGo.transform.position, vcamGo.transform.rotation);

            // Post-processing volume (HD-2D look)
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = MakeVolumeProfile();
            var dofFocus = volumeGo.AddComponent<DofFocus>();
            var dso = new SerializedObject(dofFocus);
            dso.FindProperty("volume").objectReferenceValue = volume;
            dso.FindProperty("target").objectReferenceValue = hero.transform;
            dso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneFirstInBuild(ScenePath);
            AssetDatabase.SaveAssets();
            return "Built " + ScenePath;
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
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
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

        // ---- Placeholder pixel sprite: the hero with a single-edged sword ----
        static Texture2D MakeHeroTexture()
        {
            var px = new Color[SpriteW * SpriteH];
            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < SpriteW && y >= 0 && y < SpriteH) px[y * SpriteW + x] = c;
            }
            Color coatShade = Color.Lerp(Palette.HeroPrimary, Palette.HeroSecondary, 0.35f);

            Rect(12, 0, 14, 1, Palette.Outline);           // boots
            Rect(17, 0, 19, 1, Palette.Outline);
            Rect(12, 2, 14, 12, Palette.HeroSecondary);    // legs
            Rect(17, 2, 19, 12, Palette.HeroSecondary);
            Rect(9, 10, 22, 17, Palette.HeroPrimary);      // coat tail flare
            Rect(9, 10, 10, 17, coatShade);
            Rect(10, 18, 21, 30, Palette.HeroPrimary);     // coat body
            Rect(10, 18, 11, 30, coatShade);
            Rect(10, 19, 21, 20, Palette.HeroSecondary);   // belt
            Rect(11, 29, 20, 32, Palette.HeroSecondary);   // scarf
            Rect(7, 24, 10, 30, Palette.HeroSecondary);    // scarf tail blowing back
            Rect(12, 33, 19, 40, Palette.Skin);            // face
            Rect(11, 38, 20, 43, Palette.Hair);            // hair
            Rect(11, 33, 13, 39, Palette.Hair);
            Rect(19, 41, 21, 42, Palette.Hair);            // fringe
            Rect(17, 36, 17, 37, Palette.Outline);         // eye
            Rect(20, 21, 22, 28, coatShade);               // front sleeve
            Rect(21, 19, 23, 21, Palette.Skin);            // hand
            Rect(22, 20, 24, 22, Palette.Props);           // hilt
            for (int i = 0; i < 9; i++)                    // blade, angled down and forward
                Rect(24 + i * 7 / 9, 21 - i * 2, 25 + i * 7 / 9, 22 - i * 2, Palette.Blade);

            // 1-pixel outline around the silhouette
            var outlined = (Color[])px.Clone();
            for (int y = 0; y < SpriteH; y++)
                for (int x = 0; x < SpriteW; x++)
                {
                    if (px[y * SpriteW + x].a > 0f) continue;
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge; dy++)
                        for (int dx = -1; dx <= 1 && !edge; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if ((dx == 0) == (dy == 0)) continue;
                            if (nx < 0 || ny < 0 || nx >= SpriteW || ny >= SpriteH) continue;
                            if (px[ny * SpriteW + nx].a > 0f) edge = true;
                        }
                    if (edge) outlined[y * SpriteW + x] = Palette.Outline;
                }

            var tex = new Texture2D(SpriteW, SpriteH, TextureFormat.RGBA32, false);
            tex.SetPixels(outlined);
            tex.Apply();
            File.WriteAllBytes(HeroPng, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(HeroPng, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(HeroPng);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(HeroPng);
        }
    }
}
