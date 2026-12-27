using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtraplanetaryLaunchpads
{
    /// <summary>
    /// Physical envelope evaluation comparing a selected craft's bounding dimensions and dry mass
    /// against an ELLaunchpad's configured structural clearance limits.
    /// </summary>
    public sealed class BuildEnvelopeReport
    {
        public Vector3 Size = Vector3.zero;          // (width X, length Y, depth Z) in metres
        public float CraftDiameter;                  // circumscribed cylindrical diameter in XZ plane (m)
        public float CraftLength;                    // axial height along +Y (m)
        public double CraftDryMass;                  // tonnes
        public int PartCount;

        public float MaxDiameter;                    // 0 = unlimited
        public float MaxLength;                      // 0 = unlimited
        public float MaxMass;                        // 0 = unlimited

        public bool FitsDiameter = true;
        public bool FitsLength = true;
        public bool FitsMass = true;
        public bool Fits => FitsDiameter && FitsLength && FitsMass;

        public string ViolationReason { get; private set; } = "";
        public string SummaryLine { get; private set; } = "";

        public static BuildEnvelopeReport Evaluate(Box bounds, double dryMass, int partCount, ELLaunchpad pad)
        {
            var r = new BuildEnvelopeReport
            {
                CraftDryMass = Math.Max(0.0, dryMass),
                PartCount = partCount
            };

            if (bounds != null)
            {
                Vector3 sz = bounds.max - bounds.min;
                r.Size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z));
                // Radial envelope in XZ plane around craft center
                r.CraftDiameter = Mathf.Sqrt(r.Size.x * r.Size.x + r.Size.z * r.Size.z);
                // Use bounding box max axis span if strictly narrower than diagonal for rectangular ships,
                // weighted conservatively toward cylindrical clearance:
                float maxXZ = Mathf.Max(r.Size.x, r.Size.z);
                r.CraftDiameter = Mathf.Max(maxXZ, r.CraftDiameter * 0.88f);
                r.CraftLength = r.Size.y;
            }

            if (pad != null)
            {
                r.MaxDiameter = pad.MaxBuildDiameter;
                r.MaxLength = pad.MaxBuildLength;
                r.MaxMass = pad.MaxBuildMass;
            }

            var reasons = new List<string>();
            if (r.MaxDiameter > 0f && r.CraftDiameter > r.MaxDiameter + 0.02f)
            {
                r.FitsDiameter = false;
                reasons.Add($"Diameter {r.CraftDiameter:F2} m > {r.MaxDiameter:F2} m limit");
            }
            if (r.MaxLength > 0f && r.CraftLength > r.MaxLength + 0.02f)
            {
                r.FitsLength = false;
                reasons.Add($"Length {r.CraftLength:F2} m > {r.MaxLength:F2} m limit");
            }
            if (r.MaxMass > 0f && r.CraftDryMass > r.MaxMass + 0.01)
            {
                r.FitsMass = false;
                reasons.Add($"Dry mass {r.CraftDryMass:F2} t > {r.MaxMass:F2} t limit");
            }

            r.ViolationReason = string.Join("; ", reasons);
            string limitTag = r.MaxDiameter > 0f ? $" / max Ø {r.MaxDiameter:F1} m" : "";
            string fitTag = r.Fits ? "<color=#7CFF9B>CLEARANCE OK</color>" : "<color=#FF6B6B>EXCEEDS ENVELOPE</color>";
            r.SummaryLine = $"Envelope: Ø {r.CraftDiameter:F2} m × {r.CraftLength:F2} m{limitTag} | Dry {r.CraftDryMass:F2} t ({r.PartCount} parts) — {fitTag}";
            return r;
        }

        public void Save(ConfigNode node)
        {
            node.AddValue("size", KSPUtil.WriteVector(Size));
            node.AddValue("craftDiameter", CraftDiameter);
            node.AddValue("craftLength", CraftLength);
            node.AddValue("craftDryMass", CraftDryMass);
            node.AddValue("partCount", PartCount);
            node.AddValue("maxDiameter", MaxDiameter);
            node.AddValue("maxLength", MaxLength);
            node.AddValue("maxMass", MaxMass);
            node.AddValue("fitsDiameter", FitsDiameter);
            node.AddValue("fitsLength", FitsLength);
            node.AddValue("fitsMass", FitsMass);
            node.AddValue("violationReason", ViolationReason ?? "");
            node.AddValue("summaryLine", SummaryLine ?? "");
        }

        public void Load(ConfigNode node)
        {
            node.TryGetValue("size", ref Size);
            node.TryGetValue("craftDiameter", ref CraftDiameter);
            node.TryGetValue("craftLength", ref CraftLength);
            node.TryGetValue("craftDryMass", ref CraftDryMass);
            node.TryGetValue("partCount", ref PartCount);
            node.TryGetValue("maxDiameter", ref MaxDiameter);
            node.TryGetValue("maxLength", ref MaxLength);
            node.TryGetValue("maxMass", ref MaxMass);
            node.TryGetValue("fitsDiameter", ref FitsDiameter);
            node.TryGetValue("fitsLength", ref FitsLength);
            node.TryGetValue("fitsMass", ref FitsMass);
            ViolationReason = node.GetValue("violationReason") ?? "";
            SummaryLine = node.GetValue("summaryLine") ?? "";
        }
    }

    /// <summary>
    /// Lightweight 3D holographic wireframe cage + progressive assembly scanline + active weld-point
    /// indicator rendered around the craft preview on the launchpad.
    /// </summary>
    public sealed class ELBuildHologram : MonoBehaviour
    {
        private readonly List<LineRenderer> boxLines = new List<LineRenderer>();
        private readonly List<LineRenderer> padLimitLines = new List<LineRenderer>();
        private GameObject guides;
        private LineRenderer scanRing;
        private LineRenderer weldCrossA;
        private LineRenderer weldCrossB;
        private Material lineMat;
        private Material scanMat;
        private Material weldMat;

        private Vector3 localMin;
        private Vector3 localMax;
        private float padLimitRadius;
        private float padLimitLength;
        private bool envelopeFits = true;

        private double progress;
        private double lastOverlayProgress = -1.0;
        private bool lastOverlayWelding;
        private bool activelyWelding;
        private float weldPhase;

        public Vector3 LocalWeldPosition { get; private set; }
        public Vector3 WorldWeldPosition => transform.TransformPoint(LocalWeldPosition);

        public void Configure(Vector3 min, Vector3 max, BuildEnvelopeReport report)
        {
            localMin = min;
            localMax = max;
            envelopeFits = report == null || report.Fits;
            padLimitRadius = report != null && report.MaxDiameter > 0f ? report.MaxDiameter * 0.5f : 0f;
            padLimitLength = report != null && report.MaxLength > 0f ? report.MaxLength : Mathf.Max(2f, max.y - min.y);

            RebuildGeometry();
        }

        // Hide the planning cage and animated scan ring when user toggles Build Guide off
        // or when a physical steel frame is visible.
        internal void UpdatePreview(double buildProgress, bool welding, float dt, bool frameVisible, bool guideEnabled = true)
        {
            bool visible = guideEnabled && (!frameVisible || !envelopeFits);
            if (guides && guides.activeSelf != visible) guides.SetActive(visible);
            if (visible) UpdateProgress(buildProgress, welding && !frameVisible, dt);
        }

        public void UpdateProgress(double buildProgress, bool isWelding, float dt)
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, buildProgress));
            bool changed = isWelding || isWelding != lastOverlayWelding || Math.Abs(clamped - lastOverlayProgress) > 0.002;
            if (!changed) return;

            progress = clamped;
            lastOverlayProgress = clamped;
            lastOverlayWelding = isWelding;
            activelyWelding = isWelding;
            if (isWelding)
            {
                weldPhase += dt * 1.35f;
            }
            UpdateDynamicOverlays();
        }

        private void EnsureMaterials()
        {
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (lineMat == null)
            {
                lineMat = new Material(sh);
            }
            if (scanMat == null)
            {
                scanMat = new Material(sh);
                scanMat.color = new Color(0.20f, 0.92f, 1.0f, 0.90f);
            }
            if (weldMat == null)
            {
                weldMat = new Material(sh);
                weldMat.color = new Color(1.0f, 0.78f, 0.25f, 0.95f);
            }
            lineMat.color = envelopeFits
                ? new Color(0.22f, 0.95f, 0.55f, 0.72f)
                : new Color(1.0f, 0.24f, 0.22f, 0.88f);
        }

        private LineRenderer CreateLine(string label, Material mat, int count, float width, bool loop = false)
        {
            var go = new GameObject(label);
            if (!guides)
            {
                guides = new GameObject("EL_HologramGuides");
                guides.transform.SetParent(transform, false);
                guides.layer = gameObject.layer;
            }
            go.transform.SetParent(guides.transform, false);
            go.layer = gameObject.layer;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = mat;
            lr.positionCount = count;
            lr.loop = loop;
            lr.startWidth = lr.endWidth = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private void ClearLines(List<LineRenderer> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    Destroy(list[i].gameObject);
                }
            }
            list.Clear();
        }

        private void RebuildGeometry()
        {
            EnsureMaterials();
            ClearLines(boxLines);
            ClearLines(padLimitLines);

            Vector3 a = localMin;
            Vector3 b = localMax;
            Vector3[] c = new[]
            {
                new Vector3(a.x, a.y, a.z),
                new Vector3(b.x, a.y, a.z),
                new Vector3(b.x, a.y, b.z),
                new Vector3(a.x, a.y, b.z),
                new Vector3(a.x, b.y, a.z),
                new Vector3(b.x, b.y, a.z),
                new Vector3(b.x, b.y, b.z),
                new Vector3(a.x, b.y, b.z),
            };

            // Bottom rectangle, top rectangle, and 4 vertical corner struts
            var bottom = CreateLine("EL_Holo_Bottom", lineMat, 4, 0.032f, true);
            bottom.SetPositions(new[] { c[0], c[1], c[2], c[3] });
            boxLines.Add(bottom);

            var top = CreateLine("EL_Holo_Top", lineMat, 4, 0.032f, true);
            top.SetPositions(new[] { c[4], c[5], c[6], c[7] });
            boxLines.Add(top);

            for (int i = 0; i < 4; i++)
            {
                var strut = CreateLine("EL_Holo_Strut_" + i, lineMat, 2, 0.028f, false);
                strut.SetPosition(0, c[i]);
                strut.SetPosition(1, c[i + 4]);
                boxLines.Add(strut);
            }

            // Optional cylindrical drydock envelope guide rings when pad defines MaxBuildDiameter
            if (padLimitRadius > 0.1f)
            {
                const int segs = 48;
                Vector3 centerXZ = new Vector3((a.x + b.x) * 0.5f, 0f, (a.z + b.z) * 0.5f);
                float[] ringHeights = { a.y, a.y + padLimitLength * 0.5f, a.y + padLimitLength };
                for (int r = 0; r < ringHeights.Length; r++)
                {
                    var ring = CreateLine("EL_Holo_LimitRing_" + r, lineMat, segs, 0.022f, true);
                    for (int i = 0; i < segs; i++)
                    {
                        float ang = i * Mathf.PI * 2f / segs;
                        ring.SetPosition(i, new Vector3(
                            centerXZ.x + padLimitRadius * Mathf.Cos(ang),
                            ringHeights[r],
                            centerXZ.z + padLimitRadius * Mathf.Sin(ang)));
                    }
                    padLimitLines.Add(ring);
                }
            }

            if (scanRing == null)
            {
                scanRing = CreateLine("EL_Holo_ScanRing", scanMat, 48, 0.038f, true);
            }
            if (weldCrossA == null)
            {
                weldCrossA = CreateLine("EL_Holo_WeldA", weldMat, 2, 0.045f, false);
            }
            if (weldCrossB == null)
            {
                weldCrossB = CreateLine("EL_Holo_WeldB", weldMat, 2, 0.045f, false);
            }

            UpdateDynamicOverlays();
        }

        private void UpdateDynamicOverlays()
        {
            if (scanRing == null) return;

            float y = Mathf.Lerp(localMin.y, localMax.y, (float)progress);
            Vector3 center = (localMin + localMax) * 0.5f;
            float rx = Mathf.Max(0.25f, (localMax.x - localMin.x) * 0.5f);
            float rz = Mathf.Max(0.25f, (localMax.z - localMin.z) * 0.5f);

            bool showScan = activelyWelding || progress > 0.001;
            scanRing.enabled = showScan;
            if (showScan)
            {
                int n = scanRing.positionCount;
                for (int i = 0; i < n; i++)
                {
                    float ang = i * Mathf.PI * 2f / n;
                    scanRing.SetPosition(i, new Vector3(center.x + rx * Mathf.Cos(ang), y, center.z + rz * Mathf.Sin(ang)));
                }
            }

            // Active weld point orbits the current build layer perimeter
            Vector3 weldPos = new Vector3(
                center.x + rx * Mathf.Cos(weldPhase),
                y,
                center.z + rz * Mathf.Sin(weldPhase));
            LocalWeldPosition = weldPos;

            weldCrossA.enabled = activelyWelding;
            weldCrossB.enabled = activelyWelding;
            if (activelyWelding)
            {
                float s = 0.28f + 0.08f * Mathf.Sin(weldPhase * 11f);
                weldCrossA.SetPosition(0, weldPos + new Vector3(-s, 0f, -s));
                weldCrossA.SetPosition(1, weldPos + new Vector3(s, 0f, s));
                weldCrossB.SetPosition(0, weldPos + new Vector3(-s, s, 0f));
                weldCrossB.SetPosition(1, weldPos + new Vector3(s, -s, 0f));
            }
        }

        private void OnDestroy()
        {
            if (lineMat != null) Destroy(lineMat);
            if (scanMat != null) Destroy(scanMat);
            if (weldMat != null) Destroy(weldMat);
        }
    }
}
