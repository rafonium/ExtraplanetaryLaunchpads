using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtraplanetaryLaunchpads
{
    /// <summary>
    /// An open steel frame fitted to the planned craft envelope. Four reusable
    /// mesh batches, no physics, and an indexed seam shared with the manipulator.
    /// </summary>
    public sealed class ELProceduralShipSkeleton : MonoBehaviour
    {
        // A single mipmapped trim sheet shared across all active frames. Three strip widths keep
        // machined borders and socket heads legible on both plates and narrow stock.
        private static byte[] MillFinish()
        {
            var pixels = new byte[256 * 256 * 4];
            var random = new System.Random(913);
            for (int x=0; x<256; ++x)
            {
                int start = x < 144 ? 0 : x < 216 ? 144 : 216;
                int width = start == 0 ? 144 : start == 144 ? 72 : 40;
                int u = Math.Min(x-start, start+width-1-x);
                int grain = random.Next(-7,8);
                for (int y=0; y<256; ++y)
                {
                    int v = Math.Min(y, 255-y);
                    int index = 4*(256*y+x);
                    int line = Math.Min(u,v);
                    int value = 217 + grain + random.Next(-6,7) + ((x/9+y/33)%3)*2;
                    if (line <= 5) value -= 48;
                    if (line == 6) value = 251;
                    if (line == 7) value -= 12;
                    if (u==9 && width>40) value -= 24;
                    if (u==10 && width>40) value += 19;
                    if (u==width/2-1 && width==40) value -= 24;
                    // Stamped relief in the broad shear plates, sockets near each end.
                    if (width==144 && u>=26 && v>=31)
                    {
                        int edge = Math.Min(Math.Min(u-26,v-31),u+v-67);
                        if (edge==0 || edge==1) value = 107;
                        else if (edge==2) value = 255;
                        else if (edge>2) value -= 17;
                    }
                    int dx = u - (width==40 ? 20 : 17);
                    int dy = width==144 ? Math.Min(Math.Abs(v-17),Math.Abs(v-104)) : Math.Abs(v-21);
                    int rr = dx*dx + dy*dy;
                    if (rr<=16) value = rr>9 ? 101 : rr>2 ? (y<128 ? 249 : 193) : 62;
                    byte rgb = (byte)Mathf.Clamp(value, 0, 255);
                    byte alpha = (byte)Mathf.Clamp(value < 130 ? 50 : 156 + grain*3 + random.Next(-11,12), 0, 255);
                    pixels[index]=pixels[index+1]=pixels[index+2]=rgb;
                    pixels[index+3]=alpha;
                }
            }
            return pixels;
        }

        private sealed class MeshBuilder
        {
            public readonly List<Vector3> Verts = new List<Vector3>(2048);
            public readonly List<Vector3> Norms = new List<Vector3>(2048);
            public readonly List<Vector2> UV = new List<Vector2>(2048);
            public readonly List<int> Tris = new List<int>(3072);

            public void Clear()
            {
                Verts.Clear();
                Norms.Clear();
                UV.Clear();
                Tris.Clear();
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.sqrMagnitude < 1e-8f) n = Vector3.up;
                int idx = Verts.Count;
                float w = (b-a).sqrMagnitude, h = (d-a).sqrMagnitude;
                float ratio = Mathf.Max(w,h) / Mathf.Max(.00000001f, Mathf.Min(w,h));
                float u0 = (ratio < 6 ? 4 : ratio < 31 ? 148 : 220) / 256f;
                float u1 = (ratio < 6 ? 140 : ratio < 31 ? 212 : 252) / 256f;
                // Crop the unpunched centre of the strip on the narrow edges of sheet stock.
                float margin = ratio > 165 ? .15f : .016f;
                var p = new Vector2(u1, margin);
                var q = new Vector2(u0, 1-margin);
                UV.Add(new Vector2(u0,margin)); UV.Add(w > h ? q : p);
                UV.Add(new Vector2(u1,1-margin)); UV.Add(w > h ? p : q);
                Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
                Norms.Add(n); Norms.Add(n); Norms.Add(n); Norms.Add(n);
                Tris.Add(idx); Tris.Add(idx + 1); Tris.Add(idx + 2);
                Tris.Add(idx); Tris.Add(idx + 2); Tris.Add(idx + 3);
            }

            public void AddBeam(Vector3 p0, Vector3 p1, float halfWidth)
            {
                Vector3 dir = p1 - p0;
                float len = dir.magnitude;
                if (len < 1e-4f) return;
                dir /= len;
                Vector3 refUp = Mathf.Abs(dir.y) > 0.92f ? Vector3.right : Vector3.up;
                Vector3 u = Vector3.Cross(dir, refUp).normalized * halfWidth;
                Vector3 v = Vector3.Cross(dir, u).normalized * halfWidth;

                Prism(p0, p1, u, v);
            }

            public void Prism(Vector3 p0, Vector3 p1, Vector3 u, Vector3 v)
            {
                Vector3 a0 = p0 - u - v, b0 = p0 + u - v, c0 = p0 + u + v, d0 = p0 - u + v;
                Vector3 a1 = p1 - u - v, b1 = p1 + u - v, c1 = p1 + u + v, d1 = p1 - u + v;

                AddQuad(a0, b0, b1, a1);
                AddQuad(b0, c0, c1, b1);
                AddQuad(c0, d0, d1, c1);
                AddQuad(d0, a0, a1, d1);
                AddQuad(d0, c0, b0, a0);
                AddQuad(a1, b1, c1, d1);
            }

            public void ApplyTo(Mesh mesh)
            {
                if (mesh == null) return;
                mesh.Clear();
                if (Verts.Count == 0) return;
                mesh.SetVertices(Verts);
                mesh.SetNormals(Norms);
                mesh.SetUVs(0, UV);
                mesh.SetTriangles(Tris, 0);
                mesh.RecalculateBounds();
            }
        }

        private Vector3 localMin, centerXZ, seamA, seamB;
        private float halfX, halfZ, stock, sill, pitch;
        private int bays, seed;
        internal float FixtureDepth { get; set; }

        private Texture2D steelTrim;
        private MeshFilter mfRibs, mfTruss, mfWebs, mfPanels;
        private Mesh meshRibs, meshTruss, meshWebs, meshPanels;
        private Material matRibs, matTruss, matWebs, matPanels, matArc, matSparks;
        private GameObject weldArcObj, weldArcObjB;
        private ParticleSystem weldSparks, weldSparksB;

        private readonly MeshBuilder mbRibs = new MeshBuilder();
        private readonly MeshBuilder mbTruss = new MeshBuilder();
        private readonly MeshBuilder mbWebs = new MeshBuilder();
        private readonly MeshBuilder mbPanels = new MeshBuilder();
        private int lastRebuildQuantized = -1;
        private float rebuildCooldown;
        private float nextCamCheckTime;
        private bool withinVfxRange = true;
        private double currentProgress;
        private bool isWelding;
        private float weldTimer, arcTime;
        private bool driven, toolAligned, onSeam, positioned;
        private Vector3 secondaryWeldWorldPos;
        private bool secondaryWeldActive;

        public void SetManipulatorContact(bool aligned)
        {
            driven = true;
            toolAligned = aligned;
        }

        public void SetSecondaryWeld(Vector3 worldPos, bool active)
        {
            secondaryWeldWorldPos = worldPos;
            secondaryWeldActive = active;
        }

        public Vector3 LocalWeldPosition { get; private set; }
        public Vector3 WorldWeldPosition => transform.TransformPoint(LocalWeldPosition);
        public string BuildStageLabel { get; private set; } = "Fixture alignment";

        public void Configure(Vector3 min, Vector3 max, string craftName)
        {
            localMin = min;
            centerXZ = new Vector3((min.x + max.x) * .5f, 0, (min.z + max.z) * .5f);
            float height = Mathf.Max(1, max.y - min.y);
            float width = Mathf.Max(.6f, max.x - min.x), depth = Mathf.Max(.6f, max.z - min.z);
            float radius = Mathf.Clamp(Mathf.Max(width, depth) * .44f, .35f, 4.2f);
            // Scale both axes together. Reserve room for the projection of the shoes and flanges.
            float k = .85f * radius / Mathf.Sqrt(width * width + depth * depth);
            halfX = width * k;
            halfZ = depth * k;
            stock = Mathf.Min(.14f, Mathf.Min(halfX, halfZ) * .092f, height * .055f);
            float rise = Mathf.Min(height * .27f, Mathf.Max(.25f, radius * .25f));
            sill = min.y + rise;
            bays = Mathf.Clamp(Mathf.RoundToInt((height - rise) / Mathf.Clamp(radius, 1.5f, 2.45f)), 1, 8);
            pitch = (height - rise - stock) / bays;
            seed = 0;
            if (craftName != null)
                foreach (char c in craftName) seed = (seed * 31 + c) & 0xffff;
            EnsureSubObjects();
            positioned = onSeam = false;
            lastRebuildQuantized = -1;
            rebuildCooldown = 0f;
            UpdateConstruction(currentProgress, false, 0);
        }

        public void UpdateConstruction(double buildProgress, bool activeWelding, float dt)
        {
            currentProgress = Math.Max(0, Math.Min(1, buildProgress));
            isWelding = activeWelding;
            if (rebuildCooldown > 0f && dt > 0f) rebuildCooldown -= dt;
            int q = Mathf.Clamp(Mathf.RoundToInt((float)(currentProgress * 50)), 0, 50);
            bool forceEndpoint = q == 0 || q == 50 || lastRebuildQuantized < 0;
            if (q != lastRebuildQuantized && (forceEndpoint || rebuildCooldown <= 0f))
            {
                lastRebuildQuantized = q;
                rebuildCooldown = 0.04f;
                RebuildForProgress(q * .02f);
                UpdateStageLabel();
            }
            UpdateWeldPointAndVFX(dt);
        }

        private Material Steel(Shader shader, float value, float gloss)
        {
            var m = new Material(shader) { color = new Color(value, value + .012f, value + .022f, 1) };
            m.mainTexture = steelTrim;
            if (m.HasProperty("_Shininess")) m.SetFloat("_Shininess", gloss);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", .58f);
            if (m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", new Color(.36f,.37f,.38f,1));
            return m;
        }

        private static Texture2D sharedSteelTrim;

        private static Texture2D GetSharedSteelTrim()
        {
            if (sharedSteelTrim == null)
            {
                byte[] raw = MillFinish();
                var colors = new Color32[256 * 256];
                for (int i = 0, p = 0; i < colors.Length; i++, p += 4)
                {
                    colors[i] = new Color32(raw[p], raw[p + 1], raw[p + 2], raw[p + 3]);
                }
                sharedSteelTrim = new Texture2D(256, 256, TextureFormat.RGBA32, true);
                sharedSteelTrim.name = "EL_MillFinish";
                sharedSteelTrim.wrapMode = TextureWrapMode.Clamp;
                sharedSteelTrim.SetPixels32(colors);
                sharedSteelTrim.Apply(true, true);
            }
            return sharedSteelTrim;
        }

        private void EnsureSubObjects()
        {
            Shader lit = Shader.Find("KSP/Specular") ?? Shader.Find("Standard") ?? Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse");
            Shader unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");

            if (!steelTrim)
            {
                steelTrim = GetSharedSteelTrim();
            }
            if (matRibs == null) matRibs = Steel(lit, .405f, .34f);
            if (matTruss == null) matTruss = Steel(lit, .735f, .53f);
            if (matWebs == null) matWebs = Steel(lit, .245f, .27f);
            if (matPanels == null) matPanels = Steel(lit, .57f, .39f);
            if (matArc == null)
            {
                matArc = new Material(unlit) { color = new Color(0.65f, 0.95f, 1.0f, 0.95f) };
            }

            if (mfRibs == null) mfRibs = CreateMeshChild("EL_Skel_Ribs", matRibs, out meshRibs);
            if (mfTruss == null) mfTruss = CreateMeshChild("EL_Skel_Truss", matTruss, out meshTruss);
            if (mfWebs == null) mfWebs = CreateMeshChild("EL_Skel_Webs", matWebs, out meshWebs);
            if (mfPanels == null) mfPanels = CreateMeshChild("EL_Skel_Panels", matPanels, out meshPanels);

            if (matSparks == null)
            {
                matSparks = new Material(unlit) { color = Color.white };
            }
            if (weldArcObj == null)
            {
                CreateWeldEmitter("EL_WeldArcCore", "EL_WeldSparks", 16, out weldArcObj, out weldSparks);
            }
            if (weldArcObjB == null)
            {
                CreateWeldEmitter("EL_WeldArcCoreB", "EL_WeldSparksB", 14, out weldArcObjB, out weldSparksB);
            }
        }

        private void CreateWeldEmitter(string coreName, string sparkName, int maxParticles, out GameObject arcObj, out ParticleSystem sparks)
        {
            arcObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            arcObj.name = coreName;
            arcObj.transform.SetParent(transform, false);
            arcObj.transform.localScale = Vector3.one * 0.16f;
            var col = arcObj.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = arcObj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matArc;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            arcObj.SetActive(false);

            var psGo = new GameObject(sparkName);
            psGo.transform.SetParent(arcObj.transform, false);
            sparks = psGo.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.075f);
            main.maxParticles = maxParticles;
            main.gravityModifier = 0f; // microgravity orbital sparks
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.92f, 0.82f, 1f),
                new Color(0.72f, 0.87f, 1.0f, 1f));

            var emission = sparks.emission;
            emission.rateOverTime = 16f;

            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;

            var pr = psGo.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = matSparks;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private MeshFilter CreateMeshChild(string name, Material mat, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mesh = new Mesh { name = name + "_Mesh" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mf;
        }

        // In face coordinates the third dimension points out of the workpiece.
        private static void Block(MeshBuilder batch, Vector3 c, Vector3 n, float w, float h, float d)
        {
            Vector3 v = Vector3.up * (.5f * h);
            batch.Prism(c - v, c + v, n * (.5f * d), Vector3.Cross(Vector3.up, n) * (.5f * w));
        }

        private Vector3 Corner(int i)
        {
            return centerXZ + new Vector3(i == 0 || i == 3 ? halfX : -halfX, 0, i < 2 ? halfZ : -halfZ);
        }

        private void Cradle()
        {
            float s = stock;
            Vector3 up = Vector3.up, n = Vector3.forward;
            Vector3 foot = up * localMin.y;
            if (FixtureDepth > 0)
            {
                // Index the sole to the pad axis. Only the upper shoes follow
                // the craft offset. Even at 45 degrees the 2.34 m sole has
                // 95 mm to spare inside the 3.50 m recessed bed.
                float span = Mathf.Clamp(.58f + 1.06f * Mathf.Max(halfX, halfZ), .86f, 2.34f);
                float depth = FixtureDepth;
                Block(mbWebs, foot - up * (.8f * depth), n, span, .4f * depth, span);
                Block(mbPanels, foot - up * (.37f * depth), n, span * .94f, .46f * depth, span * .94f);
                Block(mbTruss, foot - up * (.04f * depth), n, span * .99f, .2f * depth, span * .99f);

                // Four boxed clevises on the sole, each carrying a deep
                // compression web with a wider, light-coloured top flange.
                float gauge = Mathf.Max(.044f, s);
                for (int i = 0; i < 4; ++i)
                {
                    Vector3 joint = Corner(i) + up * sill;
                    Vector3 bearing = foot + new Vector3(i == 0 || i == 3 ? 1 : -1, 0, i < 2 ? 1 : -1) * (.36f * span);
                    Block(mbRibs, bearing + up * (.06f * depth + .4f * gauge), n, 2.7f * gauge, .8f * gauge, 2.7f * gauge);
                    Vector3 start = bearing + up * (.06f * depth + .65f * gauge);
                    // On small or offset craft an inward brace can pass
                    // over the first floor weld. Drop its heel far enough
                    // to put the whole flange below the exposed edge.
                    bool inward = Vector3.Dot(joint - bearing, bearing - foot) < 0;
                    float drop = inward || gauge > s ? .86f * s + 1.1f * gauge : 1.15f * s;
                    Vector3 end = joint - up * drop;
                    Vector3 axis = (end - start).normalized;
                    Vector3 across = Vector3.Cross(axis, Vector3.up);
                    if (across.sqrMagnitude < .0001f) across = Vector3.Cross(axis, Vector3.right);
                    across.Normalize();
                    Vector3 normal = Vector3.Cross(across, axis);
                    mbRibs.Prism(start, end, normal * (.82f * gauge), across * (.92f * gauge));
                    Vector3 flange = normal * (.96f * gauge);
                    mbTruss.Prism(start + flange, end + flange, normal * (.14f * gauge), across * (1.12f * gauge));
                    float heel = drop + .21f * s;
                    Block(mbWebs, joint - up * (.5f * heel), n, 2.36f * s, heel + .42f * s, 2.36f * s);
                    Block(mbPanels, joint - up * heel, n, 3 * s, .54f * s, 3 * s);
                }
                return;
            }
            float pad = Mathf.Min(1.18f, 3 * Mathf.Min(halfX, halfZ));
            float rise = sill - localMin.y;
            float h = rise * .35f;
            Block(mbWebs, foot + up * ((h - FixtureDepth) * .5f), n, pad, h + FixtureDepth, pad);
            Block(mbTruss, foot + up * (.54f * h), n, pad * 1.08f, .42f * h, pad * 1.08f);
            Block(mbRibs, foot + up * h, n, pad * 1.03f, .55f * h, pad * 1.03f);
            for (int i = 0; i < 4; ++i)
            {
                var joint = Corner(i) + up * sill;
                var start = foot + up * (.74f * h) + (Corner(i) - centerXZ).normalized * (.34f * pad);
                // Deep compression struts between the spindle and the four captive shoes.
                mbRibs.AddBeam(start, joint - up * (.55f * s), 1.03f * s);
                mbTruss.AddBeam(start + up * (.5f * h), joint, .69f * s);
                Block(mbWebs, joint - up * (.47f * s), n, s * 2.65f, s * 2.2f, s * 2.65f);
                Block(mbPanels, joint - up * (1.36f * s), n, s * 3, s * .54f, s * 3);
            }
        }

        private void FloorFrame(int level)
        {
            float s = stock, y = sill + pitch * level;
            Vector3 up = Vector3.up;
            for (int i = 0; i < 4; ++i)
            {
                Vector3 a = Corner(i) + up * y, b = Corner((i+1)%4) + up * y;
                Vector3 n = Vector3.Cross(up, b-a).normalized;
                Vector3 mid = (a+b) * .5f;
                float w = (b-a).magnitude;
                // Rolled members with projecting lips and a deeply recessed web.
                Block(mbRibs, mid, n, w, 1.53f*s, 1.23f*s);
                Block(mbTruss, mid + up*.78f*s, n, w, .32f*s, 2.05f*s);
                Block(mbPanels, mid - up*.78f*s, n, w, .32f*s, 2.05f*s);
                Block(mbPanels, a, n, 2.47f*s, 2*s, 2.47f*s);
                // Collar around the splice. The lower shoe already has a heavy heel.
                if (level>0) Block(mbWebs, a, n, 2.57f*s, .43f*s, 2.57f*s);
                Block(mbWebs, mid+n*.68f*s, n, w*.31f, .86f*s, .22f*s);
            }
            // Exposed floor joists. Leave the central shaft open through all levels.
            for (int i = -1; i <= 1; i+=2)
            {
                var c = centerXZ + up*y + Vector3.right * (.41f*i*halfX);
                Block(mbRibs, c, Vector3.forward, s*1.22f, s*1.44f, halfZ*2);
                Block(mbTruss, c + up*(.68f*s), Vector3.forward, s*1.8f, s*.22f, halfZ*2);
            }
        }

        private void Bay(int level, int side, float finish)
        {
            float s = stock;
            Vector3 up = Vector3.up;
            Vector3 a = Corner(side) + up * (sill + level * pitch);
            Vector3 b = Corner((side+1)%4) + up * a.y;
            Vector3 t = (b-a).normalized, n = Vector3.Cross(up, t);
            Vector3 mid = (a+b+up*pitch)*.5f;
            float w = (b-a).magnitude;
            Vector3 post = a + up*(pitch*.5f);
            Block(mbWebs, post, n, 1.67f*s, pitch, 1.67f*s);
            Block(mbTruss, post + n*.85f*s, n, 1.74f*s, pitch-1.82f*s, .37f*s);
            Block(mbPanels, post - t*.85f*s, n, .38f*s, pitch-1.82f*s, 1.7f*s);
            // Alternating shear webs and open diagonal bays break up the silhouette.
            bool reverse = ((level+side+seed)&1) != 0;
            var heel = (reverse ? b : a) - n*(.52f*s);
            var head = (reverse ? a : b) - n*(.52f*s) + up*pitch;
            mbRibs.AddBeam(heel, head, .61f*s);
            if (finish < 0) return;
            Vector3 span = (head-heel).normalized;
            Vector3 cross = Vector3.Cross(span,n);
            mbTruss.Prism(heel + n*.62f*s, head + n*.62f*s, n*.13f*s, cross*.87f*s);
            // Splice straps bridge the post to the horizontal flange.
            float clear = pitch - 2*s;
            Block(mbPanels, post-up*(clear*.345f)+n*1.04f*s, n, s*1.42f, clear*.31f, s*.29f);
            if (finish < .5f) return;
            float sign = reverse ? 1 : -1;
            float length = w * (((seed+side+level*3)%4==0) ? .61f : .34f);
            var seat = mid + t * (sign * ((w-length)*.5f - 1.16f*s));
            // Flat plate stock has a folded return, exposed cut edge and recessed slots.
            Block(mbPanels, seat, n, length, clear + .32f*s, .62f*s);
            var lip = seat - t*(sign*(length*.5f - .27f*s));
            Block(mbTruss, lip + n*.52f*s, n, .57f*s, clear+.14f*s, .78f*s);
            if (finish < .83f) return;
            var service = seat + up*(sign*.255f*clear) + n*.36f*s;
            Block(mbWebs, service, n, length*.75f, clear*.18f, .19f*s);
            Block(mbTruss, service+n*.115f*s, n, length*.69f, clear*.089f, .13f*s);
        }

        private void RebuildForProgress(float progress)
        {
            mbRibs.Clear(); mbTruss.Clear(); mbWebs.Clear(); mbPanels.Clear();
            Cradle();
            FloorFrame(0);
            int count = Mathf.Clamp((int)(progress * bays / .56f + .5f), 0, bays);
            float finishing = (progress - .56f) * bays / .44f;
            for (int j=0; j<count; ++j)
            {
                FloorFrame(j+1);
                for (int face=0; face<4; ++face)
                    Bay(j, face, (finishing-j)*1.5f - .16f*face);
            }
            // Register the tool on the exposed vertical arris of a real corner flange.
            // The torch follows the advancing frame, then makes a second pass on the splice plates.
            int bay = progress < .56f ? count-1 : Mathf.Min((int)finishing, bays-1);
            int i = ((seed & 3) + Mathf.Max(0, bay)/2 + (progress >= .56f ? 1 : 0)) % 4;
            Vector3 corner = Corner(i);
            Vector3 outside = new Vector3(Mathf.Sign(corner.x-centerXZ.x), 0, Mathf.Sign(corner.z-centerXZ.z));
            if (bay < 0)
            {
                var edge = corner + outside*(1.235f*stock);
                seamA = edge + Vector3.up*(sill-.8f*stock);
                seamB = edge + Vector3.up*(sill+.8f*stock);
            }
            else
            {
                Vector3 n = Vector3.Cross(Vector3.up, Corner((i+1)%4)-corner).normalized;
                var edge = corner + (outside*.87f + n*.165f)*stock;
                seamA = edge + Vector3.up*(sill + bay*pitch + 1.19f*stock);
                seamB = edge + Vector3.up*(sill + (bay+1)*pitch - 1.19f*stock);
            }
            mbRibs.ApplyTo(meshRibs);
            mbTruss.ApplyTo(meshTruss);
            mbWebs.ApplyTo(meshWebs);
            mbPanels.ApplyTo(meshPanels);
        }

        private void UpdateStageLabel()
        {
            BuildStageLabel = lastRebuildQuantized >= 50 ? "Structure complete" :
                lastRebuildQuantized >= 28 ? "Shear plates and splice welds" :
                lastRebuildQuantized > 0 ? "Frame and floor joists" : "Fixture alignment";
        }

        private void UpdateWeldPointAndVFX(float dt)
        {
            if (isWelding)
            {
                arcTime += dt;
                if (!driven || (toolAligned && onSeam)) weldTimer += dt;
            }
            float sweep = .5f + .48f * Mathf.Sin(weldTimer * (driven ? .34f : 1.1f));
            Vector3 targetLocal = Vector3.Lerp(seamA, seamB, sweep);
            if (!positioned || !driven)
            {
                LocalWeldPosition = targetLocal;
                positioned = true;
            }
            else
            {
                // Traverse a cylindrical arc between panels instead of cutting through the ship.
                Vector3 a = LocalWeldPosition - centerXZ, b = targetLocal - centerXZ;
                float yaw = Mathf.MoveTowardsAngle(Mathf.Atan2(a.z,a.x) * Mathf.Rad2Deg,
                    Mathf.Atan2(b.z,b.x) * Mathf.Rad2Deg, 9f * dt) * Mathf.Deg2Rad;
                float radius = Mathf.MoveTowards(Mathf.Sqrt(a.x*a.x + a.z*a.z),
                    Mathf.Sqrt(b.x*b.x + b.z*b.z), 0.65f * dt);
                LocalWeldPosition = centerXZ + new Vector3(radius * Mathf.Cos(yaw),
                    Mathf.MoveTowards(a.y, b.y, 0.85f * dt), radius * Mathf.Sin(yaw));
            }
            onSeam = (LocalWeldPosition-targetLocal).sqrMagnitude < .0001f;
            if (weldArcObj != null)
            {
                weldArcObj.transform.localPosition = LocalWeldPosition;
                bool showVfx = isWelding && (!driven || (toolAligned && onSeam));
                if (showVfx)
                {
                    float now = Time.unscaledTime;
                    if (now >= nextCamCheckTime)
                    {
                        nextCamCheckTime = now + 0.25f;
                        var cam = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
                        withinVfxRange = cam == null || (cam.transform.position - WorldWeldPosition).sqrMagnitude <= 160f * 160f;
                    }
                    if (!withinVfxRange) showVfx = false;
                }
                bool flash = showVfx && Mathf.Sin(arcTime * 41f) > -0.35f;
                if (weldArcObj.activeSelf != showVfx) weldArcObj.SetActive(showVfx);
                if (showVfx)
                {
                    float scale = flash ? (0.14f + 0.08f * Mathf.Abs(Mathf.Sin(arcTime * 29f))) : 0.06f;
                    weldArcObj.transform.localScale = Vector3.one * scale;
                    if (weldSparks != null && !weldSparks.isPlaying) weldSparks.Play();
                }
                else
                {
                    if (weldSparks != null && weldSparks.isPlaying) weldSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                if (weldArcObjB != null)
                {
                    bool showVfxB = isWelding && secondaryWeldActive && withinVfxRange;
                    if (showVfxB)
                    {
                        weldArcObjB.transform.position = secondaryWeldWorldPos;
                    }
                    if (weldArcObjB.activeSelf != showVfxB) weldArcObjB.SetActive(showVfxB);
                    if (showVfxB)
                    {
                        bool flashB = Mathf.Sin(arcTime * 37f + 1.9f) > -0.35f;
                        float scaleB = flashB ? (0.14f + 0.08f * Mathf.Abs(Mathf.Sin(arcTime * 31f + 1.1f))) : 0.06f;
                        weldArcObjB.transform.localScale = Vector3.one * scaleB;
                        if (weldSparksB != null && !weldSparksB.isPlaying) weldSparksB.Play();
                    }
                    else
                    {
                        if (weldSparksB != null && weldSparksB.isPlaying) weldSparksB.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (meshRibs != null) Destroy(meshRibs);
            if (meshTruss != null) Destroy(meshTruss);
            if (meshWebs != null) Destroy(meshWebs);
            if (meshPanels != null) Destroy(meshPanels);
            if (matRibs != null) Destroy(matRibs);
            if (matTruss != null) Destroy(matTruss);
            if (matWebs != null) Destroy(matWebs);
            if (matPanels != null) Destroy(matPanels);
            if (matArc != null) Destroy(matArc);
            if (matSparks != null) Destroy(matSparks);
        }
    }
}
