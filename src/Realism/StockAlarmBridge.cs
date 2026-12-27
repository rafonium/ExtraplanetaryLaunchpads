using System;
using UnityEngine;

namespace ExtraplanetaryLaunchpads
{
    /// <summary>
    /// Native KSP 1.12.5 Stock Alarm Clock integration (AlarmClockScenario / AlarmTypeRaw).
    /// Works out of the box without requiring legacy Kerbal Alarm Clock.
    /// </summary>
    public static class StockAlarmBridge
    {
        public static bool IsAvailable => AlarmClockScenario.Instance != null;

        public static uint CreateOrUpdateBuildAlarm(uint existingId, Vessel vessel, string craftName, double etaSeconds)
        {
            if (!IsAvailable || etaSeconds <= 5.0 || double.IsNaN(etaSeconds) || double.IsInfinity(etaSeconds))
            {
                return existingId;
            }

            try
            {
                DeleteAlarm(existingId);

                double targetUT = Planetarium.GetUniversalTime() + etaSeconds;
                var alarm = new AlarmTypeRaw
                {
                    title = $"EL Build Complete: {craftName}",
                    description = vessel != null
                        ? $"Construction of {craftName} at {vessel.vesselName} has finished and is ready to finalize."
                        : $"Construction of {craftName} has finished.",
                    ut = targetUT,
                    timeEntry = etaSeconds,
                    vesselId = vessel != null ? vessel.persistentId : 0u,
                    linkToVessel = vessel != null,
                };

                alarm.actions.warp = AlarmActions.WarpEnum.KillWarp;
                alarm.actions.message = AlarmActions.MessageEnum.Yes;

                if (AlarmClockScenario.AddAlarm(alarm))
                {
                    Debug.Log($"[EL Realism] Created stock alarm #{alarm.Id} for '{craftName}' at UT={targetUT:F0} (+{etaSeconds:F0}s).");
                    return alarm.Id;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EL Realism] Failed to create stock alarm: {ex.Message}");
            }
            return 0u;
        }

        public static void DeleteAlarm(uint alarmId)
        {
            if (alarmId == 0u || !IsAvailable) return;
            try
            {
                if (AlarmClockScenario.AlarmExists(alarmId))
                {
                    AlarmClockScenario.DeleteAlarm(alarmId);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EL Realism] Failed to delete stock alarm #{alarmId}: {ex.Message}");
            }
        }
    }
}
