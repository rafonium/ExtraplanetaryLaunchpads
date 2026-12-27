using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;

namespace ExtraplanetaryLaunchpads
{
    /// <summary>
    /// High-performance soft-reflection bridge to SystemHeat (ModuleSystemHeat).
    /// Compiles direct delegates once at init and caches per-part bindings for zero-GC runtime ticks.
    /// Zero hard dependency: gracefully degrades to stock thermal flux when SystemHeat is absent.
    /// </summary>
    public static class SystemHeatBridge
    {
        private sealed class HeatBinding
        {
            public PartModule Module;
            public Action<string, float, float, bool> AddFlux;
            public float NextRescanTime;
        }

        private static bool initialized;
        private static Type moduleSystemHeatType;
        private static MethodInfo addFluxMethod;
        private static Func<PartModule, float> getLoopTemp;
        private static Func<PartModule, float> getNominalTemp;
        private static readonly Dictionary<int, HeatBinding> bindingCache = new Dictionary<int, HeatBinding>(16);

        public static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return moduleSystemHeatType != null && addFluxMethod != null;
            }
        }

        private static Func<PartModule, float> CompileFloatFieldGetter(Type targetType, string fieldName)
        {
            FieldInfo fi = targetType.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            if (fi == null) return null;
            try
            {
                var param = Expression.Parameter(typeof(PartModule), "m");
                var cast = Expression.Convert(param, targetType);
                var field = Expression.Field(cast, fi);
                var toFloat = fi.FieldType == typeof(float) ? (Expression)field : Expression.Convert(field, typeof(float));
                return Expression.Lambda<Func<PartModule, float>>(toFloat, param).Compile();
            }
            catch
            {
                return null;
            }
        }

        private static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            try
            {
                foreach (var loaded in AssemblyLoader.loadedAssemblies)
                {
                    if (loaded.assembly == null) continue;
                    var t = loaded.assembly.GetType("SystemHeat.ModuleSystemHeat", false);
                    if (t != null)
                    {
                        moduleSystemHeatType = t;
                        addFluxMethod = t.GetMethod("AddFlux", new[] { typeof(string), typeof(float), typeof(float), typeof(bool) });
                        getLoopTemp = CompileFloatFieldGetter(t, "currentLoopTemperature");
                        getNominalTemp = CompileFloatFieldGetter(t, "nominalLoopTemperature");
                        Debug.Log("[EL Realism] SystemHeat bridge initialized (fast delegate mode).");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EL Realism] SystemHeat reflection init failed: {ex.Message}");
                moduleSystemHeatType = null;
                addFluxMethod = null;
            }
        }

        private static PartModule ScanHeatModule(Part part, Vessel vessel)
        {
            if (part != null)
            {
                var mods = part.Modules;
                for (int i = 0; i < mods.Count; i++)
                {
                    if (moduleSystemHeatType.IsInstanceOfType(mods[i]))
                    {
                        return mods[i];
                    }
                }
            }
            if (vessel != null && vessel.parts != null)
            {
                var parts = vessel.parts;
                for (int i = 0; i < parts.Count; i++)
                {
                    Part p = parts[i];
                    if (p == null) continue;
                    var mods = p.Modules;
                    for (int j = 0; j < mods.Count; j++)
                    {
                        if (moduleSystemHeatType.IsInstanceOfType(mods[j]))
                        {
                            return mods[j];
                        }
                    }
                }
            }
            return null;
        }

        private static HeatBinding GetBinding(Part part, Vessel vessel)
        {
            if (!IsAvailable || part == null) return null;

            int key = part.GetInstanceID();
            float now = Time.unscaledTime;
            if (bindingCache.TryGetValue(key, out HeatBinding cached))
            {
                if (cached.Module != null && cached.Module.vessel == vessel)
                {
                    return cached;
                }
                if (cached.Module == null && now < cached.NextRescanTime)
                {
                    return null;
                }
            }

            if (bindingCache.Count > 128)
            {
                bindingCache.Clear();
            }

            PartModule mod = ScanHeatModule(part, vessel);
            if (mod == null)
            {
                if (cached == null)
                {
                    cached = new HeatBinding();
                    bindingCache[key] = cached;
                }
                cached.Module = null;
                cached.AddFlux = null;
                cached.NextRescanTime = now + 5.0f;
                return null;
            }

            var del = Delegate.CreateDelegate(typeof(Action<string, float, float, bool>), mod, addFluxMethod, false)
                as Action<string, float, float, bool>;
            if (del == null) return null;

            if (cached == null)
            {
                cached = new HeatBinding();
                bindingCache[key] = cached;
            }
            cached.Module = mod;
            cached.AddFlux = del;
            cached.NextRescanTime = now + 5.0f;
            return cached;
        }

        /// <summary>
        /// Injects thermal flux (in kW) into ModuleSystemHeat (or stock thermalInternalFlux as fallback)
        /// and returns a smooth thermal efficiency multiplier in [0..1] based on loop overheating.
        /// </summary>
        public static float ApplyHeat(
            Part part,
            Vessel vessel,
            string sourceId,
            float heatKw,
            float sourceTempK,
            out float loopTempK,
            out float nominalTempK)
        {
            loopTempK = 0f;
            nominalTempK = sourceTempK;

            HeatBinding binding = GetBinding(part, vessel);
            if (binding != null && binding.AddFlux != null)
            {
                try
                {
                    binding.AddFlux(sourceId, sourceTempK, heatKw, heatKw > 0.01f);

                    if (getLoopTemp != null)
                    {
                        loopTempK = getLoopTemp(binding.Module);
                    }
                    if (getNominalTemp != null)
                    {
                        float nom = getNominalTemp(binding.Module);
                        if (nom > 100f) nominalTempK = nom;
                    }

                    if (heatKw <= 0.01f || loopTempK <= 1f)
                    {
                        return 1f;
                    }

                    float overheat = loopTempK - nominalTempK;
                    if (overheat <= 50f) return 1f;
                    if (overheat >= 300f) return 0f;
                    return Mathf.Lerp(1f, 0.15f, (overheat - 50f) / 250f);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[EL Realism] SystemHeat ApplyHeat failed: {ex.Message}");
                    binding.Module = null;
                    binding.AddFlux = null;
                    return 1f;
                }
            }

            // Fallback when SystemHeat is not installed: gentle stock internal thermal flux (kW)
            if (part != null && heatKw > 0.01f)
            {
                part.AddThermalFlux(heatKw);
                loopTempK = (float)part.temperature;
                nominalTempK = (float)(part.maxTemp * 0.72);
                if (loopTempK > nominalTempK)
                {
                    float frac = Mathf.InverseLerp(nominalTempK, (float)(part.maxTemp * 0.92), loopTempK);
                    return Mathf.Lerp(1f, 0.15f, frac);
                }
            }
            return 1f;
        }

        public static void ClearHeat(Part part, Vessel vessel, string sourceId)
        {
            HeatBinding binding = GetBinding(part, vessel);
            if (binding == null || binding.AddFlux == null) return;
            try
            {
                binding.AddFlux(sourceId, 0f, 0f, false);
            }
            catch
            {
                binding.Module = null;
                binding.AddFlux = null;
            }
        }
    }
}
