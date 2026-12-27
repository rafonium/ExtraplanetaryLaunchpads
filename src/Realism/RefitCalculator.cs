using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtraplanetaryLaunchpads
{
    /// <summary>
    /// Computes delta build cost and scrap recovery for Drydock Refit / Overhaul mode:
    /// compares a currently docked sub-vessel against a revised target craft blueprint so players
    /// only fabricate the net difference while recycling removed mass into ScrapMetal.
    /// </summary>
    public sealed class RefitCandidate
    {
        public ModuleDockingNode DockingPort;
        public Part DockedRootPart;
        public string VesselName;
        public List<Part> SubVesselParts = new List<Part>();
        public double DryMass;
        public int CrewCount;
    }

    public static class RefitCalculator
    {
        public const double ReuseEfficiency = 0.90; // 90% direct component reuse on unchanged mass

        /// <summary>
        /// Finds docked sub-vessels currently berthed to docking ports on the station
        /// (excluding the pad's own root branch).
        /// </summary>
        public static List<RefitCandidate> FindDockedVessels(Vessel station, Part padPart)
        {
            var results = new List<RefitCandidate>();
            if (station == null || padPart == null) return results;

            var visited = new HashSet<Part>();
            var ports = station.FindPartModulesImplementing<ModuleDockingNode>();
            for (int i = 0; i < ports.Count; i++)
            {
                var port = ports[i];
                if (port == null || port.otherNode == null || port.otherNode.part == null) continue;
                if (port.vesselInfo == null && port.otherNode.vesselInfo == null) continue;

                // Pick the docking port whose parent is closer to station root, so otherNode.part is the child sub-tree
                Part otherPart = port.otherNode.part;
                if (otherPart.parent != port.part) continue;
                if (visited.Contains(otherPart)) continue;

                var subParts = CollectSubtree(otherPart);
                if (subParts.Contains(padPart)) continue; // never dismantle the drydock itself!

                visited.UnionWith(subParts);
                double dry = 0.0;
                int crew = 0;
                for (int p = 0; p < subParts.Count; p++)
                {
                    dry += subParts[p].mass;
                    crew += subParts[p].protoModuleCrew.Count;
                }

                string name = port.vesselInfo != null && !string.IsNullOrEmpty(port.vesselInfo.name)
                    ? port.vesselInfo.name
                    : otherPart.partInfo != null ? otherPart.partInfo.title : otherPart.name;

                results.Add(new RefitCandidate
                {
                    DockingPort = port,
                    DockedRootPart = otherPart,
                    VesselName = name,
                    SubVesselParts = subParts,
                    DryMass = dry,
                    CrewCount = crew
                });
            }
            return results;
        }

        private static List<Part> CollectSubtree(Part root)
        {
            var list = new List<Part>();
            var stack = new Stack<Part>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                Part cur = stack.Pop();
                list.Add(cur);
                for (int i = 0; i < cur.children.Count; i++)
                {
                    stack.Push(cur.children[i]);
                }
            }
            return list;
        }

        /// <summary>
        /// Computes the delta CostReport required to refit <paramref name="oldParts"/> into <paramref name="targetCost"/>,
        /// and returns surplus recycled ScrapMetal units (at 90% recovery).
        /// </summary>
        public static CostReport ComputeDeltaCost(
            List<Part> oldParts,
            CostReport targetCost,
            out double scrapMetalRecovered,
            out double reusedMassTonnes)
        {
            scrapMetalRecovered = 0.0;
            reusedMassTonnes = 0.0;

            var oldBuild = new BuildCost();
            for (int i = 0; i < oldParts.Count; i++)
            {
                oldBuild.addPart(oldParts[i]);
            }
            CostReport oldCost = oldBuild.cost;

            var oldMap = new Dictionary<string, BuildResource>();
            for (int i = 0; i < oldCost.required.Count; i++)
            {
                oldMap[oldCost.required[i].name] = oldCost.required[i];
            }

            var delta = new CostReport();
            // Copy optional resources unchanged from target craft
            for (int i = 0; i < targetCost.optional.Count; i++)
            {
                var opt = targetCost.optional[i];
                delta.optional.Add(new BuildResource(opt.name, opt.amount));
            }

            double scrapDensity = 0.004; // fallback EL ScrapMetal density
            var scrapDef = PartResourceLibrary.Instance?.GetDefinition("ScrapMetal");
            if (scrapDef != null && scrapDef.density > 0) scrapDensity = scrapDef.density;

            var handled = new HashSet<string>();
            for (int i = 0; i < targetCost.required.Count; i++)
            {
                var req = targetCost.required[i];
                handled.Add(req.name);

                double oldAmt = 0.0;
                if (oldMap.TryGetValue(req.name, out var oldRes))
                {
                    oldAmt = oldRes.amount;
                }

                double reusable = Math.Min(req.amount, oldAmt * ReuseEfficiency);
                double needed = Math.Max(req.amount * 0.10, req.amount - reusable); // at least 10% refit labor/fit-out work
                reusedMassTonnes += reusable * req.density;

                if (oldAmt > req.amount)
                {
                    double excessMass = (oldAmt - req.amount) * req.density * ReuseEfficiency;
                    scrapMetalRecovered += excessMass / scrapDensity;
                }

                delta.required.Add(new BuildResource(req.name, needed));
            }

            // Any old resource not needed in the new design converts to ScrapMetal
            foreach (var kv in oldMap)
            {
                if (handled.Contains(kv.Key)) continue;
                double excessMass = kv.Value.amount * kv.Value.density * ReuseEfficiency;
                scrapMetalRecovered += excessMass / scrapDensity;
            }

            return delta;
        }
    }
}
