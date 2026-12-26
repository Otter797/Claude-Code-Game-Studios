using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Photographs every model the game shows in plain, even light, so a wrong one can be seen without
    /// walking the dark maps: each enemy as the game stands it (every clip, four sides, hand close-ups),
    /// each decor catalogue piece beside a 1.8 m figure, each weapon in the first-person hand, and each
    /// room and each placed piece of the built maps. Writes PNGs and report.txt into -auditDir.
    /// Run: -executeMethod Gravelight.EditorTools.ModelAudit.FromCommandLine -auditDir &lt;dir&gt;
    /// [-auditOnly enemies,catalog,held,scenes]. Changes nothing in the project.
    /// </summary>
    internal static class ModelAudit
    {
        private const string Config = "Assets/Gravelight/Config/";
        private const float DefaultEv = 14.6f;
        private static string _dir;
        private static StringBuilder _report;

        /// <summary>For -executeMethod: run the audit steps asked for, write the report, exit.</summary>
        public static void FromCommandLine()
        {
            _dir = Arg("-auditDir") ?? "Logs/model-audit";
            string[] steps = (Arg("-auditOnly") ?? "enemies,catalog,held,scenes").Split(',');
            Directory.CreateDirectory(_dir);
            _report = new StringBuilder();
            int code = 0;
            foreach (string step in steps)
            {
                try
                {
                    switch (step.Trim())
                    {
                        case "calib": Calibrate(); break;
                        case "enemies": Enemies(); break;
                        case "catalog": Catalog(); break;
                        case "held": Held(); break;
                        case "refill": Refill(); break;
                        case "decor":
                            DecorAssets.FillCatalog(AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset"));
                            AssetDatabase.SaveAssets();
                            break;
                        case "models": Models(); break;
                        case "probe": Probe(); break;
                        case "hound": Hound(); break;
                        case "houndfur": RefillHoundFur(); break;
                        case "closeups": Closeups(); break;
                        case "materials": Materials(); break;
                        case "cuttest": CutTest(); break;
                        case "solidtest": SolidTest(); break;
                        case "blendtest": BlendTest(); break;
                        case "scenes": Scenes(); break;
                        case "look": Look(); break;
                        case "plan": Plan(); break;
                        case "rays": Rays(); break;
                        case "litfires": LitFires(); break;
                        case "plain": Plain(); break;
                        case "lightunit": LightUnit(); break;
                        case "effects": Effects(); break;
                        default: _report.AppendLine("unknown step " + step); break;
                    }
                }
                catch (Exception e)
                {
                    _report.AppendLine($"!! {step} failed: {e}");
                    Debug.LogException(e);
                    code = 1;
                }
                File.WriteAllText(Path.Combine(_dir, "report.txt"), _report.ToString());
            }
            EditorApplication.Exit(code);
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        // What is shot, cast and set down, on a stone floor: each by itself, from near.
        private static void Effects()
        {
            string dir = Sub("effects");
            var stage = new Stage(true, true);
            var fx = Gravelight.Game.FxLibrary.Instance;
            stage.Shape(PrimitiveType.Cube, "Floor", null, new Vector3(0f, -0.05f, 0f), new Vector3(30f, 0.1f, 30f), new Color(0.23f, 0.21f, 0.19f));
            void Look(Vector3 from, Vector3 to, string name, float fov)
            {
                stage.Shoot(from, to, null, 1600, 900, fov);   // a material's first picture comes out white
                stage.Shoot(from, to, Path.Combine(dir, name + ".png"), 1600, 900, fov);
            }
            GameObject Put(GameObject prefab, Vector3 at, Quaternion turn, float scale)
            {
                GameObject go = UnityEngine.Object.Instantiate(prefab, at, turn, stage.Root.transform);
                go.transform.localScale *= scale;
                return go;
            }
            Quaternion lying = Quaternion.Euler(0f, 90f, 0f);
            Put(FlightModels.Arrow(), new Vector3(0f, 0.02f, 0f), lying, 1f);
            Put(FlightModels.Bolt(), new Vector3(0f, 0.02f, 0.12f), lying, 1f);
            Put(FlightModels.Bolt(), new Vector3(0.3f, 0.02f, 0.12f), lying, 0.75f);
            Put(FlightModels.Knife(), new Vector3(0f, 0.003f, 0.24f), lying * Quaternion.Euler(0f, 0f, 90f), 1f);
            Look(new Vector3(0f, 0.75f, 0.75f), new Vector3(0f, 0f, 0.1f), "flight_all", 46f);
            Look(new Vector3(0.12f, 0.16f, 0.42f), new Vector3(0.1f, 0.02f, 0.1f), "flight_heads", 46f);
            Look(new Vector3(-0.3f, 0.14f, 0.3f), new Vector3(-0.24f, 0.02f, 0.05f), "flight_feathers", 46f);
            Vector3 at0 = new Vector3(10f, 0f, 0f);
            for (int i = 0; i < fx.Ice.Length; i++) Put(fx.Ice[i], at0 + Vector3.right * (i - 1) * 0.55f, Quaternion.Euler(0f, i * 70f, 0f), 0.6f);
            Look(at0 + new Vector3(0f, 0.9f, 1.8f), at0 + Vector3.up * 0.2f, "ice", 46f);
            at0 = new Vector3(-10f, 0f, 0f);
            GameObject open = Put(fx.Snare, at0 + Vector3.left * 0.55f, Quaternion.identity, 1f), shut = Put(fx.Snare, at0 + Vector3.right * 0.55f, Quaternion.identity, 1f);
            Gravelight.Skills.SprungSnare.Pose(shut.transform, 1f);
            Look(at0 + new Vector3(0f, 1.0f, 1.35f), at0 + Vector3.up * 0.05f, "trap_both", 50f);
            Look(at0 + new Vector3(-0.45f, 0.42f, 0.55f), at0 + new Vector3(-0.55f, 0.02f, 0f), "trap_open", 50f);
            Look(at0 + new Vector3(0.75f, 0.3f, 0.7f), at0 + new Vector3(0.55f, 0.1f, 0f), "trap_shut", 50f);
            at0 = new Vector3(0f, 0f, 10f);
            for (int i = 0; i < 8; i++)
            {
                bool dry = i >= 4;
                var go = new GameObject("Splat");
                go.transform.SetParent(stage.Root.transform, false);
                go.transform.position = at0 + new Vector3((i % 4 - 1.5f) * 0.17f, 0.004f, dry ? 0.09f : -0.09f);
                go.transform.localScale = Vector3.one * 0.16f;
                go.AddComponent<MeshFilter>().sharedMesh = Gravelight.Game.FlatPicture.OnSheet(i % 4, dry ? 1 : 0, 4, 2);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = fx.Splats;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", dry ? new Color(0.64f, 0.61f, 0.51f) : new Color(0.34f, 0.016f, 0.016f));
                block.SetFloat("_Smoothness", dry ? 0.12f : 0.88f);
                r.SetPropertyBlock(block);
            }
            Look(at0 + new Vector3(0f, 0.55f, 0.45f), at0 + new Vector3(0f, 0f, 0.02f), "splats", 46f);
            at0 = new Vector3(0f, 0f, -12f);
            var frost = new GameObject("Frost");
            frost.transform.SetParent(stage.Root.transform, false);
            frost.transform.position = at0 + Vector3.up * 0.007f;
            frost.transform.localScale = Vector3.one * 7.3f;
            frost.AddComponent<MeshFilter>().sharedMesh = Gravelight.Game.FlatPicture.Whole;
            frost.AddComponent<MeshRenderer>().sharedMaterial = fx.Frost;
            Look(at0 + new Vector3(0f, 1.6f, 3.2f), at0 + new Vector3(0f, 0f, 0.6f), "frost", 60f);
        }

        private static string Sub(string name)
        {
            string path = Path.Combine(_dir, name);
            Directory.CreateDirectory(path);
            return path;
        }

        // ------------------------------------------------------------------ the stage

        /// <summary>A camera, plain lights and a fixed exposure, so every picture is lit the same.</summary>
        private sealed class Stage
        {
            public readonly Camera Cam;
            public readonly GameObject Root;
            public Exposure Exposure;
            private readonly HDAdditionalCameraData _hd;
            private RenderTexture _rt;
            private Texture2D _tex;
            private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();

            public Stage(bool newScene, bool shadows)
            {
                if (newScene) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Root = new GameObject("AuditStage");
                var camGo = new GameObject("AuditCamera");
                camGo.transform.SetParent(Root.transform, false);
                Cam = camGo.AddComponent<Camera>();
                Cam.nearClipPlane = 0.02f;
                Cam.farClipPlane = 300f;
                var hd = camGo.AddComponent<HDAdditionalCameraData>();
                hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
                _hd = hd;
                hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;

                AddLight("Key", new Vector3(42f, 200f, 0f), 3.0f, shadows);    // falls on what faces +Z, the side most pictures are taken from
                AddLight("Fill", new Vector3(28f, 20f, 0f), 1.3f, false);
                AddLight("SideA", new Vector3(18f, 290f, 0f), 0.9f, false);
                AddLight("SideB", new Vector3(18f, 110f, 0f), 0.9f, false);
                // -auditUnder <lux>: a light from straight below. Without one, whatever faces down draws pure black here
                // (the four lights above all miss it and the sky gives this stage no ambient light), which is not how the game lights it.
                if (float.TryParse(Arg("-auditUnder"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float under) && under > 0f)
                    AddLight("Under", new Vector3(-90f, 0f, 0f), under, false);

                var volGo = new GameObject("AuditVolume");
                volGo.transform.SetParent(Root.transform, false);
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 10000f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _owned.Add(profile);
                var exposure = profile.Add<Exposure>(true);
                exposure.mode.value = ExposureMode.Fixed;
                Exposure = exposure;
                SetExposure(float.TryParse(Arg("-auditEv"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ev) ? ev : DefaultEv);
                profile.Add<Bloom>(true).intensity.value = 0f;
                profile.Add<Fog>(true).enabled.value = false;
                profile.Add<Vignette>(true).intensity.value = 0f;
                profile.Add<Tonemapping>(true).mode.value = TonemappingMode.None;
                profile.Add<ColorAdjustments>(true);
                profile.Add<WhiteBalance>(true);
                var env = profile.Add<VisualEnvironment>(true);
                env.skyType.value = (int)SkyType.Gradient;
                env.skyAmbientMode.value = SkyAmbientMode.Dynamic;   // without it nothing reflects the sky and every metal draws black
                var sky = profile.Add<GradientSky>(true);
                sky.top.value = new Color(0.34f, 0.36f, 0.40f);
                sky.middle.value = new Color(0.30f, 0.31f, 0.33f);
                sky.bottom.value = new Color(0.20f, 0.20f, 0.20f);
                vol.sharedProfile = profile;
                for (int i = 0; i < 4; i++) Shoot(new Vector3(0f, 1f, 5f), Vector3.up, null, 64, 64, 30f);   // warm the pipeline up
            }

            /// <summary>Fixes the exposure. The backdrop colour is drawn as given, whatever the exposure.</summary>
            public void SetExposure(float ev)
            {
                Exposure.fixedExposure.value = ev;
                _hd.backgroundColorHDR = new Color(0.30f, 0.33f, 0.37f);
            }

            private void AddLight(string name, Vector3 euler, float lux, bool shadows)
            {
                var go = new GameObject(name);
                go.transform.SetParent(Root.transform, false);
                go.transform.rotation = Quaternion.Euler(euler);
                var l = go.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = lux;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            }

            public Material Flat(Color color)
            {
                var m = new Material(Shader.Find("HDRP/Lit")) { hideFlags = HideFlags.DontSave };
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", 0.1f);
                _owned.Add(m);
                return m;
            }

            public GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                go.name = name;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent != null ? parent : Root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().sharedMaterial = Flat(color);
                return go;
            }

            /// <summary>A floor whose top is y = 0.</summary>
            public GameObject Floor(float size) => Shape(PrimitiveType.Cube, "AuditFloor", null, new Vector3(0f, -0.05f, 0f), new Vector3(size, 0.1f, size), new Color(0.42f, 0.42f, 0.42f));

            /// <summary>A measuring pole: bands every 0.25 m, a red mark at 1.8 m.</summary>
            public void Pole(Vector3 at, float height)
            {
                var pole = new GameObject("AuditPole").transform;
                pole.SetParent(Root.transform, false);
                pole.position = at;
                for (int i = 0; i * 0.25f < height; i++)
                    Shape(PrimitiveType.Cube, "Band", pole, new Vector3(0f, i * 0.25f + 0.125f, 0f), new Vector3(0.04f, 0.25f, 0.04f),
                        i % 2 == 0 ? new Color(0.9f, 0.9f, 0.85f) : new Color(0.12f, 0.12f, 0.12f));
                Shape(PrimitiveType.Cube, "Mark180", pole, new Vector3(0f, 1.8f, 0f), new Vector3(0.22f, 0.02f, 0.06f), new Color(0.9f, 0.1f, 0.1f));
                Shape(PrimitiveType.Cube, "Mark100", pole, new Vector3(0f, 1.0f, 0f), new Vector3(0.14f, 0.015f, 0.06f), new Color(0.1f, 0.3f, 0.9f));
            }

            /// <summary>A plain 1.8 m figure to judge sizes against.</summary>
            public GameObject Figure()
            {
                var figure = new GameObject("AuditFigure");
                figure.transform.SetParent(Root.transform, false);
                var c = new Color(0.25f, 0.45f, 0.7f);
                Shape(PrimitiveType.Capsule, "Body", figure.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.42f, 0.78f, 0.26f), c);
                Shape(PrimitiveType.Sphere, "Head", figure.transform, new Vector3(0f, 1.68f, 0f), new Vector3(0.22f, 0.24f, 0.22f), c);
                return figure;
            }

            /// <summary>Renders one picture; a null path only renders (to settle the pipeline).</summary>
            public void Shoot(Vector3 from, Vector3 at, string path, int w, int h, float fov, float orthoSize = 0f)
            {
                Vector3 dir = at - from;
                if (dir.sqrMagnitude < 1e-8f) dir = Vector3.forward;
                Vector3 up = Mathf.Abs(Vector3.Dot(dir.normalized, Vector3.up)) > 0.985f ? Vector3.forward : Vector3.up;
                Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir, up));
                Cam.orthographic = orthoSize > 0f;
                Cam.orthographicSize = orthoSize;
                Cam.fieldOfView = fov;
                if (_rt == null || _rt.width != w || _rt.height != h)
                {
                    if (_rt != null) { Cam.targetTexture = null; _rt.Release(); UnityEngine.Object.DestroyImmediate(_rt); UnityEngine.Object.DestroyImmediate(_tex); }
                    _rt = new RenderTexture(w, h, 24);
                    _tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                }
                Cam.targetTexture = _rt;
                Cam.Render();
                if (path == null) return;
                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                _tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(path, _tex.EncodeToPNG());
            }

            public void Dispose()
            {
                Cam.targetTexture = null;
                if (_rt != null) { _rt.Release(); UnityEngine.Object.DestroyImmediate(_rt); UnityEngine.Object.DestroyImmediate(_tex); }
                UnityEngine.Object.DestroyImmediate(Root);
                foreach (UnityEngine.Object o in _owned) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            }
        }

        // ------------------------------------------------------------------ measuring

        /// <summary>The box around every mesh vertex under <paramref name="go"/> as it stands now, in world space (skinned meshes as posed).</summary>
        private static bool VertexBounds(GameObject go, out Bounds bounds, Func<Renderer, bool> use = null)
        {
            bool any = false;
            var b = new Bounds();
            var baked = new Mesh { indexFormat = IndexFormat.UInt32 };
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || (use != null && !use(r))) continue;
                Vector3[] verts = null;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    smr.BakeMesh(baked, true);
                    verts = baked.vertices;
                }
                else if (r is MeshRenderer && r.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh != null) verts = mf.sharedMesh.vertices;
                if (verts == null) continue;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                foreach (Vector3 v in verts)
                {
                    Vector3 p = m.MultiplyPoint3x4(v);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            UnityEngine.Object.DestroyImmediate(baked);
            bounds = b;
            return any;
        }

        private static string Pose(GameObject model, string clip, float at)
        {
            var animation = model.GetComponentInChildren<Animation>();
            if (animation == null) return "no Animation";
            if (string.IsNullOrEmpty(clip)) return "no clip named";
            AnimationState state = null;
            foreach (AnimationState s in animation)
            {
                s.enabled = false;
                s.weight = 0f;
                if (s.name.EndsWith(clip)) state = s;
            }
            if (state == null) return $"clip '{clip}' MISSING";
            state.enabled = true;
            state.weight = 1f;
            state.wrapMode = WrapMode.ClampForever;
            state.time = at < 0f ? -at : state.length * at;
            animation.Sample();
            return $"{state.name} at {state.time:0.00}/{state.length:0.00}s";
        }

        // One scene at a run of exposures, to choose the fixed one the other steps use.
        private static void Calibrate()
        {
            string dir = Sub("calib");
            var stage = new Stage(true, true);
            stage.Floor(9f);
            stage.Pole(new Vector3(-1.1f, 0f, 0f), 2.5f);
            stage.Figure();
            stage.Shape(PrimitiveType.Cube, "White", null, new Vector3(1f, 0.5f, 0f), Vector3.one * 0.6f, Color.white);
            stage.Shape(PrimitiveType.Cube, "Dark", null, new Vector3(1.8f, 0.5f, 0f), Vector3.one * 0.6f, new Color(0.08f, 0.08f, 0.08f));
            stage.Shape(PrimitiveType.Sphere, "Mid", null, new Vector3(-0.6f, 0.4f, 1f), Vector3.one * 0.8f, new Color(0.5f, 0.42f, 0.3f));
            for (int ev = 8; ev <= 15; ev++)
            {
                stage.SetExposure(ev);
                stage.Shoot(new Vector3(1.5f, 1.4f, 5.5f), new Vector3(0.3f, 0.9f, 0f), null, 480, 360, 40f);
                stage.Shoot(new Vector3(1.5f, 1.4f, 5.5f), new Vector3(0.3f, 0.9f, 0f), Path.Combine(dir, $"ev{ev + 2:00}_{ev}.png"), 480, 360, 40f);
            }
            stage.Dispose();
        }

        // ------------------------------------------------------------------ enemies

        private static void Enemies()
        {
            string dir = Sub("enemies");
            var stage = new Stage(true, true);
            // Loaded after the new scene: opening one unloads every asset no scene object holds.
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(Config + "EnemyRoster.asset");
            stage.Floor(9f);
            stage.Pole(new Vector3(-1.1f, 0f, 0f), 2.5f);
            _report.AppendLine("== ENEMIES (as the game stands them, facing +Z; floor at y = 0) ==");
            string only = Arg("-auditKinds");
            foreach (BanditConfig c in roster.Configs)
            {
                if (c == null) continue;
                string kind = c.Kind.ToString().ToLowerInvariant();
                if (only != null && !("," + only.ToLowerInvariant() + ",").Contains("," + kind + ",")) continue;
                if (c.Model == null) { _report.AppendLine($"{kind}: NO MODEL (greybox shapes)"); continue; }
                var poses = new List<(string label, string clip, float at)> { ("1idle", c.IdleClip, 0.25f), ("2walk", c.WalkClip, 0.3f), ("3attack", c.AttackClip, 0.45f) };
                var seen = new HashSet<string> { c.AttackClip ?? "" };
                if (c.Attacks != null)
                    foreach (EnemyAttack a in c.Attacks)
                        if (!string.IsNullOrEmpty(a.Clip) && seen.Add(a.Clip))
                            poses.Add(("4" + a.Clip.ToLowerInvariant(), a.Clip, a.ClipStrikeTime > 0f ? -a.ClipStrikeTime : 0.45f));
                poses.Add(("5hit", c.HitClip, 0.4f));
                poses.Add(("6death", c.DeathClip, 1f));
                _report.AppendLine($"{kind}: model {c.Model.name}, body scale {c.BodyScale}, length {c.ModelLength:0.###}, sink {c.ModelSink:0.###}, yaw {c.ModelYaw}");
                foreach ((string label, string clip, float at) in poses)
                {
                    var root = new GameObject(kind);
                    root.transform.localScale = Vector3.one * c.BodyScale;
                    GameObject model = EnemyModel.Place(c, root.transform);
                    string posed = Pose(model, clip, at);
                    // As EnemyModel.Settle does when the death clip has played out.
                    if (label == "6death" && c.ModelDeathRise > 0f)
                    {
                        model.transform.localPosition += Vector3.up * c.ModelDeathRise;
                        posed += $" (lifted {c.ModelDeathRise:0.000})";
                    }
                    bool skinned = VertexBounds(model, out Bounds body, r => r is SkinnedMeshRenderer);
                    var holders = model.GetComponentsInChildren<Transform>().Where(t => t.name == "Weapon" || t.name == "Sword" || t.name == "Shield").ToList();
                    var line = new StringBuilder($"   {label,-22} {posed,-44}");
                    if (skinned) line.Append($" body y {body.min.y:0.000}..{body.max.y:0.000} (height {body.size.y:0.00}), x {body.min.x:0.00}..{body.max.x:0.00}, z {body.min.z:0.00}..{body.max.z:0.00}");
                    foreach (Transform t in holders)
                        if (VertexBounds(t.gameObject, out Bounds hb)) line.Append($" | {t.name} y {hb.min.y:0.00}..{hb.max.y:0.00} long {Mathf.Max(hb.size.x, hb.size.y, hb.size.z):0.00}");
                    _report.AppendLine(line.ToString());

                    Vector3 look = new Vector3(0f, 1.1f, 0f);
                    string file = Path.Combine(dir, $"{kind}-{label}");
                    stage.Shoot(new Vector3(0f, 1.1f, 6.4f), look, file + "-a-front.png", 420, 540, 28f);
                    stage.Shoot(new Vector3(6.4f, 1.1f, 0f), look, file + "-b-right.png", 420, 540, 28f);
                    stage.Shoot(new Vector3(-6.4f, 1.1f, 0f), look, file + "-c-left.png", 420, 540, 28f);
                    stage.Shoot(new Vector3(0f, 1.1f, -6.4f), look, file + "-d-back.png", 420, 540, 28f);
                    if (label == "1idle" || label.StartsWith("3") || label.StartsWith("4"))
                        for (int i = 0; i < holders.Count; i++)
                        {
                            Vector3 p = holders[i].position;
                            float s = c.BodyScale;
                            string hand = Path.Combine(dir, $"{kind}-{label}-hand{i}-{holders[i].name.ToLowerInvariant()}");
                            stage.Shoot(p + new Vector3(0.5f, 0.3f, 0.8f) * s, p, hand + "-a.png", 400, 400, 30f);
                            stage.Shoot(p + new Vector3(-0.6f, 0.25f, -0.65f) * s, p, hand + "-b.png", 400, 400, 30f);
                            stage.Shoot(p + new Vector3(-0.1f, 0.9f, 0.15f) * s, p, hand + "-c-top.png", 400, 400, 30f);
                        }
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            stage.Dispose();
        }

        // Each enemy's idle stance in close-ups, band by band from the head down and from four sides: big enough to
        // show what a whole-body picture hides (the hound's fur drew as solid plates and no whole-body picture showed it).
        private static void Closeups()
        {
            string dir = Sub("closeups");
            var stage = new Stage(true, true);
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(Config + "EnemyRoster.asset");
            stage.Floor(9f);
            string only = Arg("-auditKinds");
            var bands = new (string name, float from, float to)[] { ("1head", 0.76f, 1.02f), ("2chest", 0.5f, 0.8f), ("3hips", 0.26f, 0.56f), ("4feet", -0.02f, 0.3f) };
            var views = new (string name, Vector3 from)[] { ("a-front", new Vector3(0f, 0.05f, 1f)), ("b-quarter", new Vector3(0.75f, 0.1f, 0.7f)), ("c-side", new Vector3(-1f, 0.05f, 0.05f)), ("d-back", new Vector3(0.1f, 0.05f, -1f)) };
            foreach (BanditConfig c in roster.Configs)
            {
                if (c == null || c.Model == null) continue;
                string kind = c.Kind.ToString().ToLowerInvariant();
                if (only != null && !("," + only.ToLowerInvariant() + ",").Contains("," + kind + ",")) continue;
                var root = new GameObject(kind);
                root.transform.localScale = Vector3.one * c.BodyScale;
                GameObject model = EnemyModel.Place(c, root.transform);
                Pose(model, c.IdleClip, 0.25f);
                if (VertexBounds(model, out Bounds b, r => r is SkinnedMeshRenderer))
                    foreach ((string band, float from, float to) in bands)
                    {
                        float y0 = b.min.y + from * b.size.y, y1 = b.min.y + to * b.size.y;
                        var look = new Vector3(b.center.x, (y0 + y1) * 0.5f, b.center.z);
                        float far = Mathf.Max((y1 - y0) * 0.5f, 0.12f) * 1.1f / Mathf.Tan(14f * Mathf.Deg2Rad);
                        foreach ((string view, Vector3 toCamera) in views)
                        {
                            // From outside the body: a hound is long from nose to tail, and a camera a band's height away would stand inside it.
                            Vector3 d = toCamera.normalized;
                            float through = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
                            stage.Shoot(look + d * (far + through), look, Path.Combine(dir, $"{kind}-{band}-{view}.png"), 640, 640, 28f);
                        }
                    }
                UnityEngine.Object.DestroyImmediate(root);
            }
            stage.Dispose();
        }

        // Does a cut-out material of -auditKinds (the bandit) really cut? Its head as placed, then with the cut raised, then
        // with every material validated afresh, and each shader's own list of keywords.
        private static void CutTest()
        {
            string dir = Sub("cuttest");
            var stage = new Stage(true, true);
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(Config + "EnemyRoster.asset");
            stage.Floor(9f);
            string kind = (Arg("-auditKinds") ?? "bandit").ToLowerInvariant();
            BanditConfig c = roster.Configs.FirstOrDefault(x => x != null && x.Kind.ToString().ToLowerInvariant() == kind);
            if (c == null || c.Model == null) { stage.Dispose(); return; }
            _report.AppendLine("== CUT TEST: " + kind + " ==");
            var made = new List<Material>();
            var variants = new List<(string name, Func<Material, Material> change)>
            {
                ("1-as-placed", null),
                ("2-cut-raised", m => { var x = new Material(m) { hideFlags = HideFlags.DontSave }; if (x.HasProperty("alphaCutoff") && x.GetFloat("alphaCutoff") > 0f) x.SetFloat("alphaCutoff", 0.85f); return x; }),
                ("3-validated", m => { var x = new Material(m) { hideFlags = HideFlags.DontSave }; HDMaterial.ValidateMaterial(x); return x; }),
                ("4-keyword-set", m => { var x = new Material(m) { hideFlags = HideFlags.DontSave }; if (x.HasProperty("alphaCutoff") && x.GetFloat("alphaCutoff") > 0f) { x.EnableKeyword("_ALPHATEST_ON"); x.SetFloat("_AlphaCutoffEnable", 1f); x.SetOverrideTag("RenderType", "TransparentCutout"); } return x; }),
            };
            var seen = new HashSet<Shader>();
            foreach ((string name, Func<Material, Material> change) in variants)
            {
                var root = new GameObject(kind);
                root.transform.localScale = Vector3.one * c.BodyScale;
                GameObject model = EnemyModel.Place(c, root.transform);
                Pose(model, c.IdleClip, 0.25f);
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    foreach (Material m in r.sharedMaterials)
                        if (m != null && seen.Add(m.shader))
                        {
                            _report.AppendLine($"   shader '{m.shader.name}' ({AssetDatabase.GetAssetPath(m.shader)}) keywords: {string.Join(" ", m.shader.keywordSpace.keywordNames)}");
                            for (int p = 0; p < m.shader.passCount; p++) _report.AppendLine($"      pass {p}: {m.GetPassName(p)}");
                        }
                    if (name == "1-as-placed")
                        foreach (Material m in r.sharedMaterials)
                            if (m != null) _report.AppendLine($"   {r.name} '{m.name}': IsKeywordEnabled(_ALPHATEST_ON) {m.IsKeywordEnabled("_ALPHATEST_ON")}, enabledKeywords [{string.Join(" ", m.enabledKeywords.Select(k => k.name))}], shaderKeywords [{string.Join(" ", m.shaderKeywords)}], queue {m.renderQueue}, RenderType '{m.GetTag("RenderType", false, "-")}'");
                    if (change != null)
                    {
                        r.sharedMaterials = r.sharedMaterials.Select(m => { if (m == null) return null; Material x = change(m); made.Add(x); return x; }).ToArray();
                    }
                }
                if (VertexBounds(model, out Bounds b, r => r is SkinnedMeshRenderer))
                {
                    var look = new Vector3(b.center.x, b.min.y + 0.92f * b.size.y, b.center.z);
                    stage.Shoot(look + new Vector3(0.45f, 0.05f, 1f).normalized * 0.9f, look, null, 800, 800, 28f);
                    stage.Shoot(look + new Vector3(0.45f, 0.05f, 1f).normalized * 0.9f, look, Path.Combine(dir, name + "-a-face.png"), 800, 800, 28f);
                    stage.Shoot(look + new Vector3(-1f, 0.25f, -0.35f).normalized * 0.9f, look, Path.Combine(dir, name + "-b-side.png"), 800, 800, 28f);
                    stage.Shoot(look + new Vector3(0.2f, 0.3f, -1f).normalized * 0.9f, look, Path.Combine(dir, name + "-c-back.png"), 800, 800, 28f);
                    // The eyes, from where the head looks: along the head bone's forward, level with them.
                    Transform head = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.EndsWith("Head") || t.name.Contains("Head_"));
                    if (head != null)
                    {
                        Vector3 eyes = head.position + Vector3.up * 0.075f * c.BodyScale;
                        Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                        if (Vector3.Dot(ahead, Vector3.forward) < 0f) ahead = -ahead;
                        _report.AppendLine($"   head bone '{head.name}' at {head.position}, forward {head.forward}, up {head.up}");
                        stage.Shoot(eyes + (ahead + Vector3.down * 0.25f).normalized * 0.5f, eyes, Path.Combine(dir, name + "-d-eyes.png"), 800, 800, 22f);
                        stage.Shoot(eyes + (ahead + Vector3.right * 0.6f + Vector3.down * 0.1f).normalized * 0.5f, eyes, Path.Combine(dir, name + "-e-eyes-side.png"), 800, 800, 22f);
                    }
                }
                UnityEngine.Object.DestroyImmediate(root);
            }
            foreach (Material m in made) UnityEngine.Object.DestroyImmediate(m);
            stage.Dispose();
        }

        // Every material the enemies, the wolf, the decor catalogue and the held weapons draw with, and whether it uses the
        // cut-out its picture carries: a picture with clear texels drawn by a material that cuts nothing shows as solid
        // plates (hair, lashes, fur, leaves). Also meshes made of many loose pieces drawn solid, which are often such cards.
        private static void Materials()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var users = new Dictionary<Material, List<string>>();
            var shown = new Dictionary<Material, List<(Mesh mesh, int part)>>();
            void Note(GameObject root, string user, bool hidden = true)
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hidden && (!r.enabled || !r.gameObject.activeInHierarchy)) continue;
                    Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>() is MeshFilter mf ? mf.sharedMesh : null;
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null) continue;
                        if (!users.TryGetValue(m, out List<string> list)) { users[m] = list = new List<string>(); shown[m] = new List<(Mesh, int)>(); }
                        string who = user + "/" + r.name;
                        if (!list.Contains(who)) list.Add(who);
                        if (mesh != null && !shown[m].Contains((mesh, Mathf.Min(i, mesh.subMeshCount - 1)))) shown[m].Add((mesh, Mathf.Min(i, mesh.subMeshCount - 1)));
                    }
                }
            }
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(Config + "EnemyRoster.asset");
            foreach (BanditConfig c in roster.Configs)
            {
                if (c == null || c.Model == null) continue;
                var root = new GameObject("m");
                EnemyModel.Place(c, root.transform);
                Note(root, "enemy " + c.Kind);
                UnityEngine.Object.DestroyImmediate(root);
            }
            var ranger = AssetDatabase.LoadAssetAtPath<RangerSkillsConfig>(Config + "RangerSkillsConfig.asset");
            if (ranger != null && ranger.WolfModel != null)
            {
                var root = new GameObject("m");
                GameObject model = ModelFit.Place(ranger.WolfModel, root.transform, ModelFit.Measure.LongestHorizontal, ranger.WolfModelLength, 0f, keepAnimation: true);
                ModelFit.Swap(model, ranger.WolfModelSwaps);
                Note(root, "the ranger's wolf");
                UnityEngine.Object.DestroyImmediate(root);
            }
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            DecorCatalog catalog = props != null ? props.Decor : null;
            if (catalog != null)
                foreach (DecorEntry e in catalog.Entries)
                {
                    if (e.Model == null) continue;
                    var root = new GameObject("m");
                    DecorBuilder.Build(root.transform, new[] { new DecorSpot(e.Id, 0f, 0f, 0f) }, catalog);
                    Note(root, "decor " + e.Id, false);
                    UnityEngine.Object.DestroyImmediate(root);
                }
            foreach (string guid in AssetDatabase.FindAssets("t:ClassConfig", new[] { "Assets/Gravelight/Config" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<ClassConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (c == null || c.Weapons == null) continue;
                foreach (WeaponConfig weapon in c.Weapons)
                {
                    if (weapon == null) continue;
                    ClassConfig armed = c.WithWeapon(weapon.ItemId);
                    if (armed.HeldModel != null)
                    {
                        var view = new GameObject("m");
                        HeldModel.Show(armed, view.transform);
                        Note(view, "held " + weapon.ItemId);
                        UnityEngine.Object.DestroyImmediate(view);
                    }
                    if (armed != c) UnityEngine.Object.DestroyImmediate(armed);
                }
            }
            // Every prefab the builders place that is not in the lists above (props, loot, doors, the kits).
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Gravelight/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) Note(prefab, "prefab " + path.Substring("Assets/Gravelight/Prefabs/".Length));
            }
            // Every other model a config names: loot, treasures, item showcases, torches, doors, chests.
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Gravelight/Config" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                // These show their models through swaps or fits of their own and are looked at above.
                if (asset == null || asset is BanditConfig || asset is RangerSkillsConfig || asset is DecorCatalog || asset is ClassConfig || asset is WeaponConfig) continue;
                SerializedProperty p = new SerializedObject(asset).GetIterator();
                bool enter = true;
                while (p.Next(enter))
                {
                    enter = p.propertyType != SerializedPropertyType.String;
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is GameObject model)
                        Note(model, $"config {Path.GetFileNameWithoutExtension(path)}.{p.propertyPath}");
                }
            }

            var alphas = new Dictionary<Texture, (byte[] alpha, int w, int h)>();
            (byte[] alpha, int w, int h) AlphaOf(Texture tex)
            {
                if (alphas.TryGetValue(tex, out (byte[], int, int) known)) return known;
                (byte[] alpha, int w, int h) got = (null, 0, 0);
                if (UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(tex.graphicsFormat))
                {
                    int w = Mathf.Min(tex.width, 512), h = Mathf.Min(tex.height, 512);
                    RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    Graphics.Blit(tex, rt);
                    RenderTexture before = RenderTexture.active;
                    RenderTexture.active = rt;
                    var read = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                    read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    read.Apply();
                    RenderTexture.active = before;
                    RenderTexture.ReleaseTemporary(rt);
                    Color32[] px = read.GetPixels32();
                    UnityEngine.Object.DestroyImmediate(read);
                    var a = new byte[px.Length];
                    for (int i = 0; i < px.Length; i++) a[i] = px[i].a;
                    got = (a, w, h);
                }
                alphas[tex] = got;
                return got;
            }
            int Pieces(Mesh mesh, int part)
            {
                int[] tris = mesh.GetTriangles(part);
                Vector3[] at = mesh.vertices;
                // Corners at one place are one corner, or every seam in the picture would split a piece in two.
                var first = new Dictionary<Vector3Int, int>();
                var parent = new int[at.Length];
                for (int i = 0; i < parent.Length; i++) parent[i] = i;
                int Root(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
                Bounds mb = mesh.bounds;
                float grain = Mathf.Max(mb.size.magnitude, 1e-6f) / 20000f;
                foreach (int i in tris)
                {
                    var key = Vector3Int.RoundToInt((at[i] - mb.min) / grain);
                    if (first.TryGetValue(key, out int same)) { int ra = Root(same), rb = Root(i); if (ra != rb) parent[rb] = ra; }
                    else first[key] = i;
                }
                for (int t = 0; t + 2 < tris.Length; t += 3)
                    for (int k = 1; k < 3; k++) { int ra = Root(tris[t]), rb = Root(tris[t + k]); if (ra != rb) parent[rb] = ra; }
                var roots = new HashSet<int>();
                foreach (int i in tris) roots.Add(Root(i));
                return roots.Count;
            }

            // Reports what was noted so far under "title" and forgets it.
            void Report(string title)
            {
            var flagged = new List<string>();
            var few = new List<string>();
            var cards = new List<string>();
            var needless = new List<string>();
            var plain = new List<string>();
            foreach (KeyValuePair<Material, List<string>> u in users.OrderBy(x => x.Key.name))
            {
                Material m = u.Key;
                Texture tex = null;
                foreach (string t in new[] { "baseColorTexture", "diffuseTexture", "_BaseColorMap", "_MainTex", "_BaseMap" })
                    if (m.HasProperty(t) && m.GetTexture(t) != null) { tex = m.GetTexture(t); break; }
                bool blend = m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || m.renderQueue >= 3000;
                float cutoff = m.HasProperty("alphaCutoff") ? m.GetFloat("alphaCutoff") : m.HasProperty("_AlphaCutoff") ? m.GetFloat("_AlphaCutoff") : 0f;
                float tint = m.HasProperty("baseColorFactor") ? m.GetVector("baseColorFactor").w : m.HasProperty("diffuseFactor") ? m.GetVector("diffuseFactor").w : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").a : 1f;
                // One that cuts only what is wholly clear and has no cover at all is a solid one, whatever it is called.
                bool asked = m.IsKeywordEnabled("_ALPHATEST_ON"), cut = asked && cutoff >= 0.02f;
                string how = blend ? "blended" : cut ? $"cut at {cutoff:0.##}" : asked ? $"cut at {cutoff:0.###}: solid" : "solid";
                string picture = "no picture";
                float clearFaces = 0f, partFaces = 0f, clearTexels = 0f;
                int faces = 0, lo = 0, mid = 0;
                if (tex != null)
                {
                    (byte[] alpha, int w, int h) = AlphaOf(tex);
                    if (alpha == null) picture = $"'{tex.name}' {tex.width}x{tex.height}, no alpha";
                    else
                    {
                        int clear = 0;
                        foreach (byte a in alpha) if (a < 128) clear++;
                        clearTexels = clear / (float)alpha.Length;
                        foreach ((Mesh mesh, int part) in shown[m])
                        {
                            if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0) || mesh.vertexCount > 600000) continue;
                            Vector2[] uv = mesh.uv;
                            int[] tris = mesh.GetTriangles(part);
                            for (int t = 0; t + 2 < tris.Length; t += 3)
                            {
                                Vector2 c = (uv[tris[t]] + uv[tris[t + 1]] + uv[tris[t + 2]]) / 3f;
                                int x = Mathf.Clamp(Mathf.FloorToInt((c.x - Mathf.Floor(c.x)) * w), 0, w - 1), y = Mathf.Clamp(Mathf.FloorToInt((c.y - Mathf.Floor(c.y)) * h), 0, h - 1);
                                byte a = alpha[y * w + x];
                                if (a < 128) lo++; else if (a < 242) mid++;
                                faces++;
                            }
                        }
                        if (faces > 0) { clearFaces = lo / (float)faces; partFaces = mid / (float)faces; }
                        picture = $"'{tex.name}' {tex.width}x{tex.height}, alpha: {clearTexels * 100f:0.#}% of texels clear; of {faces} faces {clearFaces * 100f:0.#}% lie on clear texels, {partFaces * 100f:0.#}% on part clear";
                    }
                }
                string line = $"   {m.name,-34} {how,-12} tint alpha {tint:0.##}  shader {m.shader.name}  {picture}\n         used by: {string.Join(", ", u.Value.Take(6))}{(u.Value.Count > 6 ? $" and {u.Value.Count - 6} more" : "")}";
                bool ignored = !cut && !blend && (clearFaces > 0.01f || partFaces > 0.05f);
                if (ignored) flagged.Add(line);
                else if (!cut && !blend && lo >= 4) few.Add(line + $"\n         {lo} faces lie on clear texels");
                else if (blend && tint > 0.98f && clearFaces < 0.002f && partFaces < 0.002f && !m.shader.name.Contains("Unlit")) needless.Add(line);
                else plain.Add(line);
                if (!cut && !blend)
                    foreach ((Mesh mesh, int part) in shown[m])
                    {
                        if (mesh.vertexCount > 600000 || !mesh.isReadable && mesh.vertexCount == 0) continue;
                        int pieces = Pieces(mesh, part);
                        int tris = mesh.GetTriangles(part).Length / 3;
                        if (pieces >= 40) cards.Add($"   {m.name,-34} mesh '{mesh.name}' part {part}: {pieces} loose pieces, {tris} faces ({tris / (float)pieces:0.#} a piece); used by {u.Value[0]}");
                    }
            }
            _report.AppendLine($"== MATERIALS {title} ({users.Count}) ==");
            _report.AppendLine($"-- {flagged.Count} draw solid though the faces lie on clear texels of the picture --");
            foreach (string s in flagged) _report.AppendLine(s);
            _report.AppendLine($"-- {few.Count} draw solid with a few faces on clear texels (lashes? a decal? or corners of the picture nothing was painted on) --");
            foreach (string s in few) _report.AppendLine(s);
            _report.AppendLine($"-- {cards.Count} solid meshes of many loose pieces (cards?) --");
            foreach (string s in cards) _report.AppendLine(s);
            _report.AppendLine($"-- {needless.Count} are blended though nothing they show is clear (they sort and light as glass does) --");
            foreach (string s in needless) _report.AppendLine(s);
            _report.AppendLine("-- the rest --");
            foreach (string s in plain) _report.AppendLine(s);
            users.Clear();
            shown.Clear();
            alphas.Clear();
            }

            Report("in use by enemies, the wolf, the catalogue, held weapons, prefabs and configs");
            // What each built map itself shows: its own copies, and whatever only the builders make.
            foreach ((string scenePath, string tag) in new[] { ("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", "manor"), ("Assets/Gravelight/Scenes/UndercityGreybox.unity", "undercity") })
            {
                if (!File.Exists(scenePath)) continue;
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                foreach (GameObject top in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    Note(top, $"{tag} {top.name}", false);
                Report("shown by the " + tag + " map as built");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // Every piece with a see-through material, from four sides: as placed, with those materials drawn solid, and
        // with them cut out at a half. Which of the three is right is for the eye: glass stays glass, cloth does not.
        private static void BlendTest()
        {
            string dir = Sub("blendtest");
            var stage = new Stage(true, true);
            stage.Floor(9f);
            string only = Arg("-auditPieces");
            string keep = Arg("-auditKeep");   // materials that stay as they came in every row
            float cutAt = float.TryParse(Arg("-auditCut"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float asked) ? asked : 0.5f;
            var pieces = new List<(string name, Func<Transform, GameObject> place)>();
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            foreach (DecorEntry e in props.Decor.Entries)
                if (e.Model != null)
                    pieces.Add(("decor-" + e.Id, root => { DecorBuilder.Build(root, new[] { new DecorSpot(e.Id, 0f, 0f, 0f) }, props.Decor); return root.gameObject; }));
            if (props.Lantern != null) pieces.Add(("lantern", root => ManorLighting.PlaceLantern(root, props, props.LanternHeight, 0f, AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravelight/Materials/Manor_Flame.mat"))));
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>(Config + "RaidConfig.asset");
            foreach (TreasureItem t in raid.LooseTreasures)
                if (t.Model != null)
                    pieces.Add(("treasure-" + t.ItemId, root => ManorBuilder.PlaceTreasure(t, root)));
            foreach ((string name, Func<Transform, GameObject> place) in pieces)
            {
                if (only != null && !System.Text.RegularExpressions.Regex.IsMatch(name, only)) continue;
                bool asPlaced = Arg("-auditAsPlaced") != null;   // only as the game places them, whether or not anything of them is see-through
                foreach (string how in asPlaced ? new[] { "1-as-placed" } : new[] { "1-as-placed", "2-solid", "3-cut" })
                {
                    var root = new GameObject(name);
                    place(root.transform);
                    var made = new List<Material>();
                    int glassy = 0;
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                        r.sharedMaterials = r.sharedMaterials.Select(m =>
                        {
                            // Also a material that cuts at nothing though its picture has clear parts (the hourglass).
                            if (m == null || !ModelMaterials.IsSeeThrough(m) && !(only != null && m.name.Contains("Glass"))) return m;
                            glassy++;
                            if (how == "1-as-placed" || keep != null && System.Text.RegularExpressions.Regex.IsMatch(m.name, keep)) return m;
                            var x = new Material(m) { hideFlags = HideFlags.DontSave, name = m.name };
                            made.Add(x);
                            try { if (how == "2-solid") ModelMaterials.MakeSolid(x); else ModelMaterials.MakeCutOut(x, cutAt); }
                            catch (InvalidOperationException e) { _report.AppendLine($"   {name} '{m.name}' {how}: {e.Message}"); return m; }
                            return x;
                        }).ToArray();
                    if ((glassy > 0 || asPlaced) && VertexBounds(root, out Bounds b))
                    {
                        if (how == "1-as-placed") _report.AppendLine($"   {name}: {glassy} see-through material slots");
                        float radius = Mathf.Max(b.extents.magnitude, 0.02f);
                        var sides = new (string tag, Vector3 dir)[] { ("a-front", new Vector3(0.25f, 0.25f, 1f)), ("b-right", new Vector3(1f, 0.25f, 0.1f)), ("c-back", new Vector3(-0.25f, 0.25f, -1f)), ("d-above", new Vector3(0.3f, 1.1f, 0.6f)) };
                        foreach ((string tag, Vector3 d) in sides)
                            stage.Shoot(b.center + d.normalized * (radius * 3.2f), b.center, Path.Combine(dir, $"{name}-{how}-{tag}.png"), 480, 480, 38f);
                    }
                    UnityEngine.Object.DestroyImmediate(root);
                    foreach (Material m in made) UnityEngine.Object.DestroyImmediate(m);
                    if (glassy == 0) break;
                }
            }
            stage.Dispose();
        }

        // A wall torch, a candle by a loot spot and a lantern, as the map builder makes them in a small hall and a tunnel
        // beside it, under the game's own exposure and camera look.
        private static void LitFires()
        {
            string dir = Sub("litfires");
            var stage = new Stage(true, false);
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            AtmosphereConfig a = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<AtmosphereConfig>(Config + "AtmosphereConfig.asset"));
            a.OpenRooms = new string[0];
            a.LanternsInUnlitRooms = true;
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            layout.Rooms = new[] { new ManorRoom("Hall", Vector2.zero, new Vector2(8f, 7f)), new ManorRoom("Tunnel", new Vector2(20f, 0f), new Vector2(5f, 5f)) };
            layout.Doors = layout.Exits = layout.PosternDoors = new ManorOpening[0];
            layout.UnlitRooms = new[] { "Tunnel" };
            layout.LootSpots = new[] { new LootSpot(LootKind.Safe, "Safe", new Vector3(0f, 0f, -2.5f), 0f) };
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) l.enabled = false;
            VolumeProfile look = GameObject.Find("AuditVolume").GetComponent<Volume>().sharedProfile;
            stage.SetExposure(a.ExposureEv100);
            if (look.TryGet(out Tonemapping tone)) tone.mode.value = TonemappingMode.ACES;
            if (look.TryGet(out Bloom bloom)) { bloom.intensity.value = a.Bloom; bloom.scatter.value = 0.6f; }
            if (look.TryGet(out GradientSky sky)) { sky.top.value *= 0.05f; sky.middle.value *= 0.05f; sky.bottom.value *= 0.05f; }
            foreach (ManorRoom room in layout.Rooms)
            {
                var mid = new Vector3(room.Center.x, 0f, room.Center.y);
                float t = layout.WallThickness, h = layout.WallHeight;
                stage.Shape(PrimitiveType.Cube, "Boards", null, mid + new Vector3(0f, -0.05f, 0f), new Vector3(room.Size.x, 0.1f, room.Size.y), new Color(0.2f, 0.14f, 0.09f));
                for (int side = -1; side <= 1; side += 2)
                {
                    stage.Shape(PrimitiveType.Cube, "Wall", null, mid + new Vector3(side * room.Size.x * 0.5f, h * 0.5f, 0f), new Vector3(t, h, room.Size.y + t), new Color(0.3f, 0.27f, 0.22f));
                    stage.Shape(PrimitiveType.Cube, "Wall", null, mid + new Vector3(0f, h * 0.5f, side * room.Size.y * 0.5f), new Vector3(room.Size.x + t, h, t), new Color(0.3f, 0.27f, 0.22f));
                }
            }
            var materials = new ArenaMaterials
            {
                Flame = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravelight/Materials/Manor_Flame.mat"), Roof = stage.Flat(new Color(0.12f, 0.09f, 0.07f)),
            };
            var root = new GameObject("Lit").transform;
            ManorLighting.Build(root, layout, a, materials, props);
            _report.AppendLine($"== LIT FIRES: lantern {props.LanternLumens}, candle {a.CandleLumens}, torch {a.TorchLumens}, glow {props.HolderGlowLumens} lm, EV {a.ExposureEv100}, flame {a.FlameNits} nits, bloom {a.Bloom} ==");
            foreach (Light l in root.GetComponentsInChildren<Light>()) _report.AppendLine($"  {l.transform.parent.name}/{l.name}: intensity {l.intensity:0.###}, range {l.range}, layers {l.renderingLayerMask}");
            foreach ((string named, string tag) in new[] { ("Lantern", "lantern"), ("Candle_", "candle"), ("Torch_Hall_0", "torch") })
            {
                Transform fire = null;
                foreach (Transform t in root.GetComponentsInChildren<Transform>()) if (fire == null && t.name.StartsWith(named)) fire = t;
                if (fire == null) { _report.AppendLine("  no " + named); continue; }
                Vector3 flame = fire.Find("Flame").position, foot = new Vector3(fire.position.x, 0f, fire.position.z);
                bool wall = tag == "torch";
                Vector3 middle = wall ? flame + Vector3.down * 0.25f : new Vector3(flame.x, flame.y * 0.85f, flame.z);
                Vector3 toward = wall ? fire.forward : (new Vector3(layout.Rooms[tag == "lantern" ? 1 : 0].Center.x, 0f, layout.Rooms[tag == "lantern" ? 1 : 0].Center.y) - foot).normalized;
                if (toward.sqrMagnitude < 0.01f) toward = Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, toward);
                var views = new (string view, Vector3 from, float fov)[]
                {
                    ("1-standing", foot + toward * 1.7f + side * 0.6f + Vector3.up * 1.65f, 45f), ("2-near", middle + toward * 0.85f + side * 0.35f + Vector3.up * (wall ? -0.3f : 0.4f), 40f),
                    ("3-level", middle + toward * 1.1f + side * 0.1f, 34f), ("4-corner", middle + (toward + side).normalized * 0.95f + Vector3.up * 0.1f, 34f), ("5-close", middle + toward * 0.45f + side * 0.08f, 36f),
                };
                foreach ((string view, Vector3 from, float fov) in views)
                {
                    for (int i = 0; i < 6; i++) stage.Shoot(from, middle, null, 640, 640, fov);
                    stage.Shoot(from, middle, Path.Combine(dir, $"{tag}-{view}.png"), 640, 640, fov);
                }
            }
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            UnityEngine.Object.DestroyImmediate(layout);
            UnityEngine.Object.DestroyImmediate(a);
            stage.Dispose();
        }

        // What a light's intensity means: a matt half-grey floor a metre under a point light of 100, no tonemapping, at EV 5.
        // In candela it is drawn at 0.41 of white (173 of 255 in the picture), in lumens at 0.03 (51).
        private static void LightUnit()
        {
            string dir = Sub("lightunit");
            var stage = new Stage(true, false);
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) l.enabled = false;
            VolumeProfile look = GameObject.Find("AuditVolume").GetComponent<Volume>().sharedProfile;
            if (look.TryGet(out Bloom bloom)) bloom.intensity.value = 0f;
            if (look.TryGet(out GradientSky sky)) sky.top.value = sky.middle.value = sky.bottom.value = Color.black;
            GameObject floor = stage.Shape(PrimitiveType.Cube, "Grey", null, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f), new Color(0.5f, 0.5f, 0.5f).gamma);
            Material grey = floor.GetComponent<Renderer>().sharedMaterial;
            grey.SetFloat("_Smoothness", 0f);
            grey.SetFloat("_SpecularHighlights", 0f);
            stage.SetExposure(5f);
            foreach (UnityEngine.Rendering.LightUnit unit in new[] { UnityEngine.Rendering.LightUnit.Lumen, UnityEngine.Rendering.LightUnit.Candela })
            {
                var go = new GameObject("Hundred");
                go.transform.position = Vector3.up;
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.lightUnit = unit;
                light.intensity = 100f;
                light.range = 20f;
                light.shadows = LightShadows.None;
                if (!go.TryGetComponent(out HDAdditionalLightData _)) go.AddComponent<HDAdditionalLightData>();
                for (int i = 0; i < 4; i++) stage.Shoot(new Vector3(0f, 3f, 0.4f), Vector3.zero, null, 256, 256, 20f);
                stage.Shoot(new Vector3(0f, 3f, 0.4f), Vector3.zero, Path.Combine(dir, unit + ".png"), 256, 256, 20f);
                _report.AppendLine($"== LIGHT UNIT: a point light set to 100 and shown in {unit}: intensity reads back {light.intensity} ==");
                UnityEngine.Object.DestroyImmediate(go);
            }
            stage.Dispose();
        }

        // Why a see-through material's solid copy stays see-through: each step of the copy, with what it leaves.
        private static void SolidTest()
        {
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            string State(Material m) => $"keywords [{string.Join(" ", m.shaderKeywords)}], queue {m.renderQueue} (raw {m.rawRenderQueue}), RenderType '{m.GetTag("RenderType", false, "?")}', " +
                $"_SurfaceType {(m.HasProperty("_SurfaceType") ? m.GetFloat("_SurfaceType").ToString("0") : "none")}, _ZWrite {(m.HasProperty("_ZWrite") ? m.GetFloat("_ZWrite").ToString("0") : "none")}, " +
                $"_DstBlend {(m.HasProperty("_DstBlend") ? m.GetFloat("_DstBlend").ToString("0") : "none")}, tags ShaderGraphShader '{m.GetTag("ShaderGraphShader", false, "none")}' ShaderGraphTargetId '{m.GetTag("ShaderGraphTargetId", false, "none")}'";
            foreach ((string id, string named) in ModelMaterials.DecorDrawnSolid)
            {
                int at = Array.FindIndex(props.Decor.Entries, e => e.Id == id);
                if (at < 0) continue;
                Material from = ModelMaterials.Named(props.Decor.Entries[at].Model, named);
                _report.AppendLine($"== {id} / {named}: {(from == null ? "not found" : "shader " + from.shader.name)} ==");
                if (from == null) continue;
                _report.AppendLine("   as it came:        " + State(from));
                var mat = new Material(from.shader);
                _report.AppendLine("   new of the shader: " + State(mat));
                mat.CopyPropertiesFromMaterial(from);
                _report.AppendLine("   copied:            " + State(mat));
                mat.SetFloat("_SurfaceType", 0f);
                mat.SetFloat("_BlendMode", 0f);
                mat.renderQueue = -1;
                _report.AppendLine("   set solid:         " + State(mat));
                bool did;
                try { did = HDMaterial.ValidateMaterial(mat); } catch (Exception e) { did = false; _report.AppendLine("   validate threw " + e); }
                _report.AppendLine($"   validated ({did}):  " + State(mat));
                UnityEngine.Object.DestroyImmediate(mat);
                var saved = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Gravelight/Materials/Decor/{named}_Solid.mat");
                if (saved != null) _report.AppendLine("   the saved copy:    " + State(saved));
            }
        }

        // Re-runs the wolf's asset builder alone (a map build does it too, minutes later). Changes assets.
        private static void RefillHoundFur()
        {
            var made = new StringBuilder();
            MaterialSwap[] swaps = HoundFur.Swaps(made);
            ModelAssets.Fill(AssetDatabase.LoadAssetAtPath<BanditConfig>(Config + "HoundConfig.asset"));
            ModelAssets.FillCompanion(AssetDatabase.LoadAssetAtPath<RangerSkillsConfig>(Config + "RangerSkillsConfig.asset"));
            AssetDatabase.SaveAssets();
            _report.AppendLine($"== hound fur refilled: {(swaps != null ? swaps.Length : 0)} swap(s) ==");
            _report.Append(made);
        }

        // The hound's attack pose as the game shows it, then with one thing changed at a time, to find what draws its fur black.
        private static void Hound()
        {
            string dir = Sub("hound");
            var stage = new Stage(true, true);
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(Config + "EnemyRoster.asset");
            stage.Floor(9f);
            BanditConfig c = roster.Configs.FirstOrDefault(x => x != null && x.Kind.ToString().ToLowerInvariant() == (Arg("-auditKinds") ?? "hound").ToLowerInvariant());
            if (c == null || c.Model == null) { _report.AppendLine("== HOUND: no config or model =="); stage.Dispose(); return; }
            _report.AppendLine("== HOUND MATERIALS ==");
            Light key = stage.Root.GetComponentsInChildren<Light>().First(l => l.name == "Key");
            var made = new List<Material>();

            Material Copy(Material from, Action<Material> change)
            {
                var m = new Material(from) { hideFlags = HideFlags.DontSave };
                change(m);
                HDMaterial.ValidateMaterial(m);
                made.Add(m);
                return m;
            }
            void Sides(Material m, float mode, Vector4 constants)
            {
                m.SetFloat("_DoubleSidedNormalMode", mode);
                m.SetVector("_DoubleSidedConstants", constants);
            }
            void OneSided(Material m, float cull)
            {
                m.SetFloat("_DoubleSidedEnable", 0f);
                m.SetFloat("_CullMode", cull);
                m.SetFloat("_CullModeForward", cull);
                m.DisableKeyword("_DOUBLESIDED_ON");
            }
            Material Grey(float mode, Vector4 constants)
            {
                Material m = stage.Flat(new Color(0.5f, 0.5f, 0.5f));
                m.SetFloat("_DoubleSidedEnable", 1f);
                Sides(m, mode, constants);
                HDMaterial.ValidateMaterial(m);
                return m;
            }

            var variants = new List<(string name, Action<GameObject> change)>
            {
                ("1-as-imported", null),
                ("2-no-shadows", null),
                ("3-body-only", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Fur")) r.enabled = false; }),
                ("4-fur-only", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Fur")) r.enabled = false; }),
                ("5-normals-not-flipped", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Copy(m, x => Sides(x, 2f, new Vector4(1f, 1f, 1f, 0f)))).ToArray(); }),
                ("6-normals-mirrored", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Copy(m, x => Sides(x, 1f, new Vector4(1f, 1f, -1f, 0f)))).ToArray(); }),
                ("7-front-faces-only", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Copy(m, x => OneSided(x, 2f))).ToArray(); }),
                ("8-back-faces-only", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Copy(m, x => OneSided(x, 1f))).ToArray(); }),
                ("9-grey-flipped", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Grey(0f, new Vector4(-1f, -1f, -1f, 0f))).ToArray(); }),
                ("10-grey-not-flipped", model => { foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => Grey(2f, new Vector4(1f, 1f, 1f, 0f))).ToArray(); }),
            };
            bool listed = false;
            foreach ((string name, Action<GameObject> change) in variants)
            {
                var root = new GameObject("hound");
                root.transform.localScale = Vector3.one * c.BodyScale;
                GameObject model = EnemyModel.Place(c, root.transform);
                Pose(model, c.AttackClip, 0.45f);
                if (!listed)
                {
                    listed = true;
                    foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    {
                        Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>() is MeshFilter mf ? mf.sharedMesh : null;
                        _report.AppendLine($"   {r.GetType().Name} '{r.name}' mesh {(mesh != null ? $"{mesh.name}: {mesh.vertexCount} vertices, {mesh.subMeshCount} part(s), normals {mesh.HasVertexAttribute(VertexAttribute.Normal)}, tangents {mesh.HasVertexAttribute(VertexAttribute.Tangent)}, uv0 {mesh.HasVertexAttribute(VertexAttribute.TexCoord0)}, uv1 {mesh.HasVertexAttribute(VertexAttribute.TexCoord1)}, colours {mesh.HasVertexAttribute(VertexAttribute.Color)}" : "none")}; shadows {r.shadowCastingMode}, receives {r.receiveShadows}");
                        foreach (Material m in r.sharedMaterials)
                        {
                            if (m == null) { _report.AppendLine("      material: none"); continue; }
                            _report.AppendLine($"      material '{m.name}' shader '{m.shader.name}' queue {m.renderQueue} keywords [{string.Join(" ", m.shaderKeywords)}]");
                            var values = new StringBuilder("         ");
                            foreach (string f in new[] { "_DoubleSidedEnable", "_DoubleSidedNormalMode", "_CullMode", "_CullModeForward", "_AlphaCutoffEnable", "_AlphaCutoff", "alphaCutoff", "_SurfaceType", "_BlendMode", "_ZWrite", "_ZTestGBuffer", "metallicFactor", "roughnessFactor", "normalTexture_scale", "occlusionTexture_strength", "_Metallic", "_Smoothness", "_ReceivesSSR", "_SupportDecals" })
                                if (m.HasProperty(f)) values.Append($"{f} {m.GetFloat(f):0.###}; ");
                            foreach (string v in new[] { "_DoubleSidedConstants", "baseColorFactor", "_BaseColor", "emissiveFactor", "baseColorTexture_ST" })
                                if (m.HasProperty(v)) values.Append($"{v} {m.GetVector(v)}; ");
                            _report.AppendLine(values.ToString());
                            foreach (string t in m.GetTexturePropertyNames())
                            {
                                Texture tex = m.GetTexture(t);
                                if (tex == null) continue;
                                string more = tex is Texture2D t2 ? $" {t2.format}, {t2.mipmapCount} mips, wrap {t2.wrapModeU}/{t2.wrapModeV}" : "";
                                _report.AppendLine($"         {t}: '{tex.name}' {tex.width}x{tex.height}{more} ({AssetDatabase.GetAssetPath(tex)})");
                            }
                        }
                    }
                }
                key.shadows = name == "2-no-shadows" ? LightShadows.None : LightShadows.Soft;
                change?.Invoke(model);
                VertexBounds(model, out Bounds b, r => r is SkinnedMeshRenderer);
                Vector3 look = b.center;
                float far = Mathf.Max(b.extents.magnitude, 0.3f) / Mathf.Sin(14f * Mathf.Deg2Rad) * 1.02f;
                string file = Path.Combine(dir, name);
                stage.Shoot(look + new Vector3(0f, 0.05f, 1f).normalized * far, look, null, 640, 640, 28f);
                stage.Shoot(look + new Vector3(0f, 0.05f, 1f).normalized * far, look, file + "-a-front.png", 640, 640, 28f);
                stage.Shoot(look + new Vector3(1f, 0.15f, 0.25f).normalized * far, look, file + "-b-right.png", 640, 640, 28f);
                stage.Shoot(look + new Vector3(-0.6f, 0.5f, -1f).normalized * far, look, file + "-c-back.png", 640, 640, 28f);
                stage.Shoot(look + new Vector3(0.3f, -0.1f, 1f).normalized * far, look, file + "-d-low.png", 640, 640, 28f);
                UnityEngine.Object.DestroyImmediate(root);
            }
            foreach (Material m in made) UnityEngine.Object.DestroyImmediate(m);
            stage.Dispose();
        }

        // -auditProbe "manor|undercity;x,y,z,r;x,y,z,r": lists every renderer whose bounds come within r of each point.
        private static void Probe()
        {
            string[] bits = (Arg("-auditProbe") ?? "").Split(';');
            string scene = bits[0].Trim() == "undercity" ? "Assets/Gravelight/Scenes/UndercityGreybox.unity" : "Assets/Gravelight/Scenes/AshfordManorGreybox.unity";
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            _report.AppendLine($"== PROBE {scene} ==");
            for (int i = 1; i < bits.Length; i++)
            {
                float[] v = bits[i].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var at = new Vector3(v[0], v[1], v[2]);
                _report.AppendLine($"   -- within {v[3]} of {at} --");
                foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(r => PathOf(r.transform)))
                {
                    if (!r.gameObject.activeInHierarchy) { if ((r.transform.position - at).magnitude > v[3] + 2f) continue; }
                    else if (r.bounds.SqrDistance(at) > v[3] * v[3]) continue;
                    Bounds b = r.bounds;
                    _report.AppendLine($"      {PathOf(r.transform)}{(r.gameObject.activeInHierarchy ? "" : " (INACTIVE)")}{(r.enabled ? "" : " (renderer off)")}  x {b.min.x:0.00}..{b.max.x:0.00}  y {b.min.y:0.00}..{b.max.y:0.00}  z {b.min.z:0.00}..{b.max.z:0.00}");
                }
            }
        }

        // ------------------------------------------------------------------ any model files, alone

        // -auditModels "Decor/winch.glb,DecorPH/x/x_1k.gltf[:part]" (under Assets/Gravelight/Models): each stood 1.5 m tall, from four sides.
        private static void Models()
        {
            string dir = Sub("models");
            var stage = new Stage(true, true);
            stage.Floor(14f);
            _report.AppendLine("== MODEL FILES (as the file lies, fitted to 1.5 m tall; front view looks along -Z) ==");
            foreach (string item in (Arg("-auditModels") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] bits = item.Split(':');
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/" + bits[0].Trim());
                string name = Path.GetFileNameWithoutExtension(bits[0]) + (bits.Length > 1 ? "-" + System.Text.RegularExpressions.Regex.Replace(bits[1], "[^A-Za-z0-9]+", "") : "");
                if (prefab == null) { _report.AppendLine($"   {item}: NOT FOUND"); continue; }
                var root = new GameObject("ModelFile");
                GameObject model = ModelFit.Place(prefab, root.transform, ModelFit.Measure.Height, 1.5f, 0f, keepOnly: bits.Length > 1 ? bits[1] : null);
                if (!VertexBounds(root, out Bounds b)) { _report.AppendLine($"   {item}: NO MESH"); UnityEngine.Object.DestroyImmediate(root); continue; }
                var parts = string.Join(", ", model.GetComponentsInChildren<Renderer>(true).Select(r => r.name + (r.gameObject.activeInHierarchy ? "" : " (off)") + $" [{string.Join("|", r.sharedMaterials.Select(m => m != null ? m.name : "-"))}]"));
                _report.AppendLine($"   {name,-26} {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} (w,h,d)  parts: {parts}");
                float r = Mathf.Max(b.extents.magnitude, 0.05f) / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
                stage.Shoot(b.center + new Vector3(0.35f, 0.3f, 1f).normalized * r, b.center, Path.Combine(dir, name + "-a-front.png"), 400, 400, 30f);
                stage.Shoot(b.center + new Vector3(1f, 0.3f, -0.35f).normalized * r, b.center, Path.Combine(dir, name + "-b-right.png"), 400, 400, 30f);
                stage.Shoot(b.center + new Vector3(-0.35f, 0.3f, -1f).normalized * r, b.center, Path.Combine(dir, name + "-c-back.png"), 400, 400, 30f);
                stage.Shoot(b.center + new Vector3(0.05f, 1f, 0.2f).normalized * r, b.center, Path.Combine(dir, name + "-d-top.png"), 400, 400, 30f);
                UnityEngine.Object.DestroyImmediate(root);
            }
            stage.Dispose();
        }

        // ------------------------------------------------------------------ the decor catalogue

        private static void Catalog()
        {
            string dir = Sub("catalog");
            var stage = new Stage(true, true);
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            DecorCatalog catalog = props != null ? props.Decor : null;
            if (catalog == null) { _report.AppendLine("== CATALOGUE: none =="); stage.Dispose(); return; }
            stage.Floor(14f);
            GameObject figure = stage.Figure();
            _report.AppendLine($"== DECOR CATALOGUE ({catalog.Entries.Length} entries; as DecorBuilder stands them at yaw 0, front to +Z) ==");
            Vector3 toCamera = new Vector3(0.5f, 0.4f, 1f).normalized;
            float half = Mathf.Tan(15f * Mathf.Deg2Rad);
            string only = Arg("-auditPieces");
            // "-auditLarge 900": each piece in full from the front, an end, behind and above, and close to, that many pixels a side.
            int large = int.TryParse(Arg("-auditLarge"), out int px) ? px : 0;
            foreach (DecorEntry e in catalog.Entries)
            {
                if (e.Model == null) { _report.AppendLine($"   {e.Id}: MODEL MISSING"); continue; }
                if (only != null && !System.Text.RegularExpressions.Regex.IsMatch(e.Id, only)) continue;
                var root = new GameObject("CatalogPiece");
                DecorBuilder.Build(root.transform, new[] { new DecorSpot(e.Id, 0f, 0f, 0f) }, catalog);
                // What holds a fire is on a light layer of its own (see FireHolder), which this stage's lamps do not reach: here it
                // is put back on the usual one, and the light it gives its room, which would then burn it white, is switched off.
                foreach (Renderer r0 in root.GetComponentsInChildren<Renderer>()) r0.renderingLayerMask |= 1u;
                foreach (Light own in root.GetComponentsInChildren<Light>()) own.enabled = own.name != "Light";
                if (!VertexBounds(root, out Bounds b)) { _report.AppendLine($"   {e.Id}: NO MESH"); UnityEngine.Object.DestroyImmediate(root); continue; }
                _report.AppendLine($"   {e.Id,-22} {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m (w,h,d)  bottom y {b.min.y:0.000}  centre x {b.center.x:0.00} z {b.center.z:0.00}  {(e.Solid ? "solid" : "")}");

                figure.SetActive(true);
                figure.transform.position = new Vector3(b.min.x - 0.5f, 0f, b.center.z);
                float left = b.min.x - 0.75f, right = b.max.x + 0.1f, top = Mathf.Max(b.max.y, 1.85f);
                var mid = new Vector3((left + right) * 0.5f, top * 0.5f, b.center.z);
                float span = Mathf.Max(right - left, top, b.size.z) * 1.25f;
                stage.Shoot(mid + toCamera * (span * 0.5f / half), mid, Path.Combine(dir, e.Id + "-1scale.png"), 360, 360, 30f);
                figure.SetActive(false);
                float r = Mathf.Max(b.extents.magnitude, 0.02f);
                stage.Shoot(b.center + toCamera * (r / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f), b.center, Path.Combine(dir, e.Id + "-2detail.png"), 360, 360, 30f);
                if (large > 0)
                {
                    float off = r / Mathf.Sin(15f * Mathf.Deg2Rad) * 0.86f;
                    foreach ((string view, Vector3 way) in new[] { ("a-front", new Vector3(0.15f, 0.2f, 1f)), ("b-end", new Vector3(1f, 0.25f, 0.35f)), ("c-behind", new Vector3(-0.4f, 0.35f, -1f)), ("d-above", new Vector3(0.1f, 1f, 0.6f)) })
                        stage.Shoot(b.center + way.normalized * off, b.center, Path.Combine(dir, $"{e.Id}-L-{view}.png"), large, large, 30f);
                    var near = new Vector3(b.center.x - b.extents.x * 0.45f, b.center.y + b.extents.y * 0.25f, b.max.z);
                    stage.Shoot(near + new Vector3(0.35f, 0.25f, 1f).normalized * (r * 1.1f), near, Path.Combine(dir, $"{e.Id}-L-e-near.png"), large, large, 38f);
                }
                UnityEngine.Object.DestroyImmediate(root);
            }
            stage.Dispose();
        }

        // Re-runs the class and weapon asset builders alone (a map build does it too, minutes later). Changes assets.
        private static void Refill()
        {
            var configs = new ArenaConfigs { Longsword = AssetDatabase.LoadAssetAtPath<LongswordConfig>(Config + "LongswordConfig.asset") };
            ClassAssets.Fill(ref configs);
            AssetDatabase.SaveAssets();
            _report.AppendLine("== class and weapon assets refilled ==");
        }

        // ------------------------------------------------------------------ weapons in the first-person hand

        private static void Held()
        {
            string dir = Sub("held");
            var stage = new Stage(true, false);
            // A wall and floor ahead, so a dark weapon shows against something.
            stage.Shape(PrimitiveType.Cube, "Wall", null, new Vector3(0f, 1.5f, 6f), new Vector3(14f, 5f, 0.2f), new Color(0.45f, 0.43f, 0.4f));
            stage.Floor(14f);
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(Config + "PropModels.asset");
            Transform cam = stage.Cam.transform;
            var eye = new Vector3(0f, 1.62f, 0f);
            float fov = Core.ViewAngle.Vertical(90f, Core.ViewAngle.ReferenceAspect);
            _report.AppendLine("== HELD WEAPONS (first person, at rest) ==");
            var armedWith = new List<(ClassConfig cls, WeaponConfig weapon)>();
            foreach (string guid in AssetDatabase.FindAssets("t:ClassConfig", new[] { "Assets/Gravelight/Config" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<ClassConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (c == null || c.Weapons == null) continue;
                foreach (WeaponConfig weapon in c.Weapons) if (weapon != null) armedWith.Add((c, weapon));
            }
            foreach ((ClassConfig cls, WeaponConfig w) in armedWith.OrderBy(x => x.weapon.ItemId))
            {
                // As SkillCaster.ApplyClass shows it: the class armed with the weapon, resting where it rests.
                ClassConfig armed = cls.WithWeapon(w.ItemId);
                var view = new GameObject("SwordViewModel").transform;
                view.SetParent(cam, false);
                view.localPosition = Player.LongswordAttack.RestPosition(armed.Held.Raise);
                view.localRotation = Player.LongswordAttack.RestRotation;
                string how;
                if (armed.HeldModel != null)
                {
                    HeldModel.Show(armed, view);
                    how = $"model {armed.HeldModel.name}, length {armed.HeldLength}, grip at {armed.HeldGripAt}, raised {armed.Held.Raise}"
                        + (armed.Held.Square ? ", squared" : "") + (armed.Held.Aimed ? ", aimed" : "") + (armed.HeldFlip ? ", flipped" : "")
                        + (armed.Visual.Twin ? ", a pair" : "") + (armed.Visual.Shield ? (armed.Held.OffHand != null ? ", shield model" : ", NO SHIELD MODEL") : "");
                }
                else if (armed.Visual.StandIn)
                {
                    WeaponStandIn.Build(armed.Visual, view);
                    how = "STAND-IN SHAPES" + (armed.Visual.Twin ? " (twin)" : "") + (armed.Visual.Shield ? " (shield)" : "");
                }
                else if (props != null && props.Longsword != null)
                {
                    GameObject sword = UnityEngine.Object.Instantiate(props.Longsword, view);
                    sword.transform.localPosition = props.LongswordOffset;
                    sword.transform.localRotation = Quaternion.Euler(props.LongswordEuler);
                    sword.transform.localScale = Vector3.one * props.LongswordScale;
                    how = "the shared longsword model";
                }
                else how = "GREYBOX SWORD PARTS";
                // What the blade is as long as (LongswordAttack.FitBladeToModel): the highest drawn point up the view model.
                float top = 0f;
                foreach (Renderer r in view.GetComponentsInChildren<Renderer>())
                {
                    Bounds lb = r.localBounds;
                    Matrix4x4 m = view.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                        top = Mathf.Max(top, m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))).y);
                }
                _report.AppendLine($"   {w.ItemId,-18} top {top:0.000}  {how}");
                stage.Shoot(eye, eye + Vector3.forward, Path.Combine(dir, w.ItemId + ".png"), 960, 540, fov);
                for (int i = cam.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(cam.GetChild(i).gameObject);
                if (armed != cls) UnityEngine.Object.DestroyImmediate(armed);
            }
            stage.Dispose();
        }

        // ------------------------------------------------------------------ the built maps

        // Looks round a map as it is lit, from places named on the command line:
        // -auditMap manor|undercity -auditLook "name:x,y,z,yaw,pitch;..." [-auditFov 70] [-auditEnemies]
        private static void Look()
        {
            string tag = Arg("-auditMap") ?? "manor", dir = Sub("look");
            EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{(tag == "manor" ? "AshfordManorGreybox" : "UndercityGreybox")}.unity", OpenSceneMode.Single);
            foreach (HDAdditionalReflectionData probe in UnityEngine.Object.FindObjectsByType<HDAdditionalReflectionData>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) probe.enabled = false;
            if (Arg("-auditEnemies") == null)
                foreach (BanditAI ai in UnityEngine.Object.FindObjectsByType<BanditAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
            foreach (Camera other in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) other.enabled = false;
            var eye = new GameObject("AuditEye");
            var cam = eye.AddComponent<Camera>();
            eye.AddComponent<HDAdditionalCameraData>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = float.Parse(Arg("-auditFov") ?? "62", System.Globalization.CultureInfo.InvariantCulture);
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            foreach (string look in (Arg("-auditLook") ?? "").Split(';'))
            {
                string[] parts = look.Split(':');
                if (parts.Length != 2) continue;
                float[] v = parts[1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                eye.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), Quaternion.Euler(v[4], v[3], 0f));
                for (int i = 0; i < 10; i++) cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{dir}/{parts[0]}.png", tex.EncodeToPNG());
            }
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(eye);
        }

        // How far it is to the wall from points along a line: -auditMap undercity -auditRays "x0,z0,x1,z1,steps,dirX,dirZ|0.2,1,2" (heights).
        private static void Rays()
        {
            string tag = Arg("-auditMap") ?? "undercity";
            EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{(tag == "manor" ? "AshfordManorGreybox" : "UndercityGreybox")}.unity", OpenSceneMode.Single);
            foreach (Transform group in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (group != null && group.name == "Decor") group.gameObject.SetActive(false);
            Physics.SyncTransforms();
            float[] Numbers(string s) => s.Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            foreach (string line in (Arg("-auditRays") ?? "").Split(';'))
            {
                string[] parts = line.Split('|');
                if (parts.Length != 2) continue;
                float[] v = Numbers(parts[0]);
                foreach (float high in Numbers(parts[1]))
                {
                    var found = new StringBuilder($"   h {high:0.00}: ");
                    for (int i = 0; i <= (int)v[4]; i++)
                    {
                        Vector3 from = Vector3.Lerp(new Vector3(v[0], high, v[1]), new Vector3(v[2], high, v[3]), i / v[4]), way = new Vector3(v[5], 0f, v[6]);
                        found.Append(Physics.Raycast(from, way, out RaycastHit hit, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? $"{hit.distance:0.000} " : "- ");
                    }
                    _report.AppendLine(found.ToString());
                }
            }
        }

        // Every room of a map from above with its ceiling off, square to the world, 60 pixels to the metre and half a metre round
        // it, and a list of what stands where, for drawing plans: -auditMap manor|undercity [-auditRooms "Crypt|Chapel"]
        private static void Plan()
        {
            string tag = Arg("-auditMap") ?? "manor", dir = Sub("plan"), only = Arg("-auditRooms");
            EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{(tag == "manor" ? "AshfordManorGreybox" : "UndercityGreybox")}.unity", OpenSceneMode.Single);
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>(Config + (tag == "manor" ? "ManorConfig.asset" : "UndercityLayout.asset"));
            var air = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>(Config + "AtmosphereConfig.asset");
            string N(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            var list = new StringBuilder();
            Transform map = UnityEngine.Object.FindFirstObjectByType<ManorNavigator>().transform;
            while (map.parent != null) map = map.parent;
            foreach (ManorRoom r in layout.Rooms) list.AppendLine($"room|{r.Name}|{N(r.Center.x)}|{N(r.Center.y)}|{N(r.Size.x)}|{N(r.Size.y)}");
            foreach (ManorOpening d in layout.AllDoors()) list.AppendLine($"door|{d.Name}|{N(d.Position.x)}|{N(d.Position.y)}|{N(layout.WidthOf(d))}|0");
            foreach (ManorOpening d in layout.Exits) list.AppendLine($"exit|{d.Name}|{N(d.Position.x)}|{N(d.Position.y)}|{N(layout.WidthOf(d))}|0");
            for (int i = 0; i < layout.Bandits.Length; i++) list.AppendLine($"enemy|{(i < layout.BanditKinds.Length ? layout.BanditKinds[i] : EnemyKind.Bandit)}|{N(layout.Bandits[i].x)}|{N(layout.Bandits[i].z)}|0|0");
            foreach (ManorRoom r in layout.Rooms)
                foreach (ManorLighting.TorchSpot t in ManorLighting.TorchSpots(layout, r, air)) list.AppendLine($"torch|{r.Name}|{N(t.Position.x)}|{N(t.Position.z)}|0|0");
            foreach (Transform group in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (group.name != "Decor" && group.name != "Loot" && group.name != "Dressing" && group.name != "Chests" && group.name != "Treasures") continue;
                foreach (Transform piece in group)
                {
                    Renderer[] shown = piece.GetComponentsInChildren<Renderer>().Where(x => x.enabled && !(x is ParticleSystemRenderer)).ToArray();
                    if (shown.Length == 0) continue;
                    Bounds b = shown[0].bounds;
                    foreach (Renderer x in shown) b.Encapsulate(x.bounds);
                    list.AppendLine($"{group.name}|{piece.name}|{N(b.min.x)}|{N(b.min.z)}|{N(b.max.x)}|{N(b.max.z)}|{N(b.min.y)}|{N(b.max.y)}|{N(piece.position.x)}|{N(piece.position.z)}|{N(piece.eulerAngles.y)}");
                }
            }
            foreach (Gravelight.Loot.Portcullis gate in UnityEngine.Object.FindObjectsByType<Gravelight.Loot.Portcullis>(FindObjectsInactive.Include, FindObjectsSortMode.None)) gate.Open();
            foreach (Gravelight.Raid.LockedDoor door in UnityEngine.Object.FindObjectsByType<Gravelight.Raid.LockedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Collider leaf in door.GetComponentsInChildren<Collider>()) leaf.enabled = false;
            Physics.SyncTransforms();
            ManorNavigator navigator = map.GetComponentInChildren<ManorNavigator>();
            navigator.FeelOut();
            navigator.Map.Finish();
            Gravelight.Core.WalkGrid grid = navigator.Map.Grid;
            list.AppendLine($"grid|{N(grid.MinX)}|{N(grid.MinZ)}|{N(grid.Cell)}|{grid.Columns}|{grid.Rows}");
            for (int row = 0; row < grid.Rows; row++)
                list.AppendLine("row|" + new string(Enumerable.Range(0, grid.Columns).Select(c => grid.IsFree(c, row) ? '.' : '#').ToArray()));
            File.WriteAllText($"{dir}/{tag}.txt", list.ToString());

            foreach (HDAdditionalReflectionData probe in UnityEngine.Object.FindObjectsByType<HDAdditionalReflectionData>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) probe.enabled = false;
            foreach (BanditAI ai in UnityEngine.Object.FindObjectsByType<BanditAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
            foreach (Camera other in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) other.enabled = false;
            var eye = new GameObject("AuditEye");
            var cam = eye.AddComponent<Camera>();
            eye.AddComponent<HDAdditionalCameraData>();
            cam.orthographic = true;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 6f;
            foreach (ManorRoom r in layout.Rooms)
            {
                if (only != null && !only.Split('|').Contains(r.Name)) continue;
                int w = Mathf.RoundToInt((r.Size.x + 1f) * 60f), h = Mathf.RoundToInt((r.Size.y + 1f) * 60f);
                var rt = new RenderTexture(w, h, 24);
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.orthographicSize = (r.Size.y + 1f) * 0.5f;
                eye.transform.SetPositionAndRotation(new Vector3(r.Center.x, 2.9f, r.Center.y), Quaternion.LookRotation(Vector3.down, Vector3.forward));
                for (int i = 0; i < 10; i++) cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"{dir}/{tag}-{r.Name.Replace("'", "").Replace(' ', '-')}.png", tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
            UnityEngine.Object.DestroyImmediate(eye);
        }

        private static void Scenes()
        {
            var maps = new[]
            {
                ("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", Config + "ManorConfig.asset", "manor"),
                ("Assets/Gravelight/Scenes/UndercityGreybox.unity", Config + "UndercityLayout.asset", "undercity"),
            };
            string onlyMap = Arg("-auditMap");
            string onlyPieces = Arg("-auditPieces");   // a pattern on "Loot/Winch", "Decor/frame_tall": only those pieces, each also from its side
            foreach ((string scenePath, string layoutPath, string tag) in maps)
            {
                if (onlyMap != null && onlyMap != tag) continue;
                if (!File.Exists(scenePath)) { _report.AppendLine($"== {tag}: no scene =="); continue; }
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>(layoutPath);
                string dir = Sub(tag);
                _report.AppendLine($"== MAP {tag} ==");

                // What is in it.
                foreach (GameObject top in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    _report.AppendLine($"   root {top.name} ({top.transform.childCount} children)");
                    foreach (Transform child in top.transform)
                    {
                        var names = new Dictionary<string, int>();
                        foreach (Transform g in child) { string bare = System.Text.RegularExpressions.Regex.Replace(g.name, @"[\d_\-\s\(\)]+$", ""); names[bare] = names.TryGetValue(bare, out int had) ? had + 1 : 1; }
                        string list = string.Join(", ", names.OrderByDescending(p => p.Value).Take(14).Select(p => p.Value > 1 ? $"{p.Key} x{p.Value}" : p.Key));
                        _report.AppendLine($"      {child.name} ({child.childCount}): {list}");
                    }
                }

                // Plain shapes still on show.
                _report.AppendLine("   -- plain shapes still drawn (GreyboxTint with its renderer on) --");
                foreach (GreyboxTint tint in UnityEngine.Object.FindObjectsByType<GreyboxTint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    var r = tint.GetComponent<Renderer>();
                    if (r == null || !r.enabled) continue;
                    _report.AppendLine($"      {PathOf(tint.transform)}  size {r.bounds.size.x:0.00} x {r.bounds.size.y:0.00} x {r.bounds.size.z:0.00} at {r.bounds.center.x:0.0},{r.bounds.center.y:0.0},{r.bounds.center.z:0.0}");
                }

                foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) l.enabled = false;
                foreach (Volume v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) v.enabled = false;
                foreach (BanditAI ai in UnityEngine.Object.FindObjectsByType<BanditAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
                var stage = new Stage(false, false);
                // The rooms' own reflection probes are switched off: outside play each one draws its six faces again
                // for every picture (40 s a picture). Without them a metal reflects the stage's plain sky.
                foreach (HDAdditionalReflectionData probe in UnityEngine.Object.FindObjectsByType<HDAdditionalReflectionData>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    probe.enabled = false;

                _report.AppendLine("   -- things off the floor outside Structure, City, Lighting and Decor (lowest point 0.2 to 2.3 m up) --");
                foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!r.enabled || r.bounds.min.y < 0.2f || r.bounds.min.y > 2.3f) continue;
                    string path = PathOf(r.transform);
                    if (System.Text.RegularExpressions.Regex.IsMatch(path, "/(Structure|City|Lighting|Decor)/")) continue;
                    _report.AppendLine($"      {path}  y {r.bounds.min.y:0.00}..{r.bounds.max.y:0.00} at {r.bounds.center.x:0.0},{r.bounds.center.z:0.0} size {r.bounds.size.x:0.00} x {r.bounds.size.y:0.00} x {r.bounds.size.z:0.00}");
                }

                ManorRoom[] rooms = layout != null ? layout.Rooms : new ManorRoom[0];
                var unlit = new HashSet<string>(layout != null && layout.UnlitRooms != null ? layout.UnlitRooms : new string[0]);
                ManorRoom? RoomAt(Vector3 p)
                {
                    foreach (ManorRoom r in rooms)
                        if (Mathf.Abs(p.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(p.z - r.Center.y) <= r.Size.y * 0.5f) return r;
                    return null;
                }
                string Slug(string s) => System.Text.RegularExpressions.Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

                // 1. Plans from above with everything overhead hidden.
                var overhead = new List<Renderer>();
                foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (r.enabled && r.bounds.min.y > 2.3f) { r.enabled = false; overhead.Add(r); }
                string plans = Sub(tag + "/plans");
                var seenRooms = new HashSet<string>();
                int index = 0;
                foreach (ManorRoom room in rooms)
                {
                    if (onlyPieces != null) break;
                    if (unlit.Contains(room.Name) || !seenRooms.Add(room.Name + room.Center)) continue;
                    float size = Mathf.Max(room.Size.x, room.Size.y) * 0.5f + 0.8f;
                    var centre = new Vector3(room.Center.x, 0f, room.Center.y);
                    stage.Shoot(centre + Vector3.up * 40f, centre, Path.Combine(plans, $"{index++:00}-{Slug(room.Name)}.png"), 900, 900, 30f, size);
                }
                foreach (Renderer r in overhead) r.enabled = true;

                // 2. Each wall of each room from the room's middle.
                string walls = Sub(tag + "/rooms");
                seenRooms.Clear();
                index = 0;
                foreach (ManorRoom room in rooms)
                {
                    if (onlyPieces != null) break;
                    if (unlit.Contains(room.Name) || !seenRooms.Add(room.Name + room.Center)) continue;
                    var centre = new Vector3(room.Center.x, 1.6f, room.Center.y);
                    var sides = new (string name, Vector3 dir, float away)[]
                    {
                        ("n", Vector3.forward, room.Size.y * 0.5f), ("e", Vector3.right, room.Size.x * 0.5f),
                        ("s", Vector3.back, room.Size.y * 0.5f), ("w", Vector3.left, room.Size.x * 0.5f),
                    };
                    foreach ((string name, Vector3 d, float away) in sides)
                    {
                        // Stand back from the wall: at most 7 m from it, so its pieces stay readable.
                        Vector3 from = centre + d * Mathf.Max(0f, away - 7f) - d * Mathf.Min(1.5f, away * 0.4f);
                        stage.Shoot(from, centre + d * away - Vector3.up * 0.5f, Path.Combine(walls, $"{index:00}-{Slug(room.Name)}-{name}.png"), 960, 600, 62f);
                    }
                    index++;
                }

                // 3. Each placed piece where it stands, from its front.
                string pieces = Sub(tag + "/pieces");
                var report = new List<string>();
                int n = 0;
                foreach (Transform holder in PlacedThings())
                {
                    string what = (holder.parent != null ? holder.parent.name : "") + "/" + holder.name;
                    if (onlyPieces != null && !System.Text.RegularExpressions.Regex.IsMatch(what, onlyPieces)) { n++; continue; }
                    if (!VertexBounds(holder.gameObject, out Bounds b)) continue;
                    ManorRoom? room = RoomAt(b.center);
                    string roomName = room.HasValue ? Slug(room.Value.Name) : "outside";
                    float r = Mathf.Max(b.extents.magnitude, 0.3f);
                    Vector3 from = b.center + holder.forward * (r * 2.4f + 0.7f) + holder.right * (r * 0.9f) + Vector3.up * (r * 0.7f + 0.3f);
                    from.y = Mathf.Clamp(from.y, 0.5f, 2.5f);
                    if (room.HasValue)
                    {
                        ManorRoom rm = room.Value;
                        from.x = Mathf.Clamp(from.x, rm.Center.x - rm.Size.x * 0.5f + 0.35f, rm.Center.x + rm.Size.x * 0.5f - 0.35f);
                        from.z = Mathf.Clamp(from.z, rm.Center.y - rm.Size.y * 0.5f + 0.35f, rm.Center.y + rm.Size.y * 0.5f - 0.35f);
                    }
                    string kind = holder.parent != null ? holder.parent.name : "";
                    stage.Shoot(from, b.center, Path.Combine(pieces, $"{roomName}-{Slug(kind)}-{Slug(holder.name)}-{n:000}.png"), 400, 400, 48f);
                    if (onlyPieces != null)
                    {
                        // From the side, close to the wall behind it: shows what it rests on.
                        Vector3 side = b.center + holder.right * (r * 1.5f + 0.6f) + holder.forward * (r * 0.35f + 0.2f) + Vector3.up * 0.2f;
                        if (room.HasValue)
                        {
                            ManorRoom rm = room.Value;
                            side.x = Mathf.Clamp(side.x, rm.Center.x - rm.Size.x * 0.5f + 0.35f, rm.Center.x + rm.Size.x * 0.5f - 0.35f);
                            side.z = Mathf.Clamp(side.z, rm.Center.y - rm.Size.y * 0.5f + 0.35f, rm.Center.y + rm.Size.y * 0.5f - 0.35f);
                        }
                        stage.Shoot(side, b.center, Path.Combine(pieces, $"{roomName}-{Slug(kind)}-{Slug(holder.name)}-{n:000}-side.png"), 400, 400, 48f);
                    }
                    report.Add($"      {n:000} {roomName,-18} {kind + "/" + holder.name,-34} at {holder.position.x,6:0.00},{holder.position.y,5:0.00},{holder.position.z,7:0.00} yaw {holder.eulerAngles.y,4:0}  " +
                        $"size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}  bottom y {b.min.y:0.000}  top y {b.max.y:0.00}");
                    n++;
                }
                _report.AppendLine($"   -- {n} placed things --");
                foreach (string line in report) _report.AppendLine(line);
                stage.Dispose();
            }
        }

        // Every plain shape (Unity's own cube, ball, tube, card) left in the two maps, the hidden ones too: a hint may show to one class only.
        private static void Plain()
        {
            foreach (string scene in new[] { "AshfordManorGreybox", "UndercityGreybox" })
            {
                EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{scene}.unity", OpenSceneMode.Single);
                var found = new SortedDictionary<string, (int shown, int hidden, string where)>(StringComparer.Ordinal);
                foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Mesh mesh = r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                    if (mesh == null || !AssetDatabase.GetAssetPath(mesh).StartsWith("Library/", StringComparison.Ordinal)) continue;
                    string bare = System.Text.RegularExpressions.Regex.Replace(r.name, @"[\d_\-\s\(\)]+$", "");
                    string key = $"{mesh.name,-9} {bare,-22} {(r.sharedMaterial != null ? r.sharedMaterial.name : "no material"),-24}{(r.GetComponent<GreyboxTint>() != null ? " tinted" : "")}";
                    found.TryGetValue(key, out (int shown, int hidden, string where) had);
                    bool on = r.enabled && r.gameObject.activeInHierarchy;
                    found[key] = (had.shown + (on ? 1 : 0), had.hidden + (on ? 0 : 1), had.where ?? $"{PathOf(r.transform)} size {r.bounds.size.x:0.00} x {r.bounds.size.y:0.00} x {r.bounds.size.z:0.00}");
                }
                _report.AppendLine($"== PLAIN SHAPES in {scene} ==");
                foreach (KeyValuePair<string, (int shown, int hidden, string where)> k in found)
                    _report.AppendLine($"   {k.Key,-66} shown {k.Value.shown,4}, hidden {k.Value.hidden,4}   e.g. {k.Value.where}");
            }
        }

        // Every decor piece, loot visual, chest, dressing prop and exit in the open scene: one transform each.
        private static IEnumerable<Transform> PlacedThings()
        {
            var seen = new HashSet<Transform>();
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(t => PathOf(t)))
            {
                Transform parent = t.parent;
                if (parent == null) continue;
                bool decor = parent.name == "Decor";
                bool loot = t.name == "Visual" && parent.GetComponent<Loot.LootInteractable>() != null;
                bool prop = parent.name == "Dressing" || parent.name == "Chests" || parent.name == "Treasures" || parent.name == "Exits" || parent.name == "Torches" || parent.name == "Doors";
                if ((decor || loot || prop) && seen.Add(t)) yield return loot ? parent : t;
            }
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (Transform at = t; at != null; at = at.parent) parts.Add(at.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
