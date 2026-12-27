/*
This file is part of Extraplanetary Launchpads.

Extraplanetary Launchpads is free software: you can redistribute it and/or
modify it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

Extraplanetary Launchpads is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with Extraplanetary Launchpads.  If not, see
<http://www.gnu.org/licenses/>.
*/
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;

using KSP.Localization;

namespace ExtraplanetaryLaunchpads {

	public class ELBuildControl : ELWorkSink
	{
		public static readonly EventData<ELBuildControl> onBuildStateChanged = new EventData<ELBuildControl> ("onBuildStateChanged");
		public static readonly EventData<ELBuildControl, string, string> onPadRenamed = new EventData<ELBuildControl, string, string> ("onPadRenamed");

		public interface IBuilder
		{
			void Highlight (bool on);
			void UpdateMenus (bool visible);
			void SetCraftMass (double craft_mass);
			void SetShipTransform (Transform shipTransform, Part rootPart);
			Transform PlaceShip (Transform shipTransform, Box vessel_bounds);
			void RepositionShip (Vessel ship);
			void PostBuild (Vessel craftVessel);

			bool canBuild { get; }
			bool capture { get; }
			Vessel vessel { get; }
			Part part { get; }
			ELBuildControl control { get; }
			string Name { get; set; }
			string LandedAt { get; }
			string LaunchedFrom { get; }

			uint ID { get; }
		}

		public IBuilder builder { get; private set; }

		public enum State { Idle, Planning, Building, Canceling, Dewarping, Complete, Transfer };

		public ELCraftType craftType = ELCraftType.VAB;

		public string filename { get; private set; }
		public string flagname { get; set; }
		public string thumbPath { get; private set; }
		public bool lockedParts { get; private set; }
		public ConfigNode craftConfig { get; private set; }
		public CraftHull craftHull { get; private set; }
		public GameObject craftHullObject { get; private set; }
		public ELBuildHologram buildHologram { get; private set; }
		public ELProceduralShipSkeleton buildSkeleton { get; private set; }
		public BuildEnvelopeReport envelopeReport { get; private set; }
		MeshRenderer[] cachedHullRenderers;
		Color lastHullColor;
		bool lastHullVisible = true;

		// Live Realism & Robotics Telemetry API (readable directly or via reflection by drydock parts)
		public uint stockAlarmID;
		public bool RealismBlocked { get; private set; }
		public string RealismStatusNote { get; private set; } = "";
		public double LastBuildPowerDrawEC { get; private set; }
		public float LastBuildHeatKW { get; private set; }
		public float LastThermalEfficiency { get; private set; } = 1f;
		public float LastGravityFactor { get; private set; } = 1f;
		public bool UmbilicalPumping { get; private set; }
		public bool IsRefitBuild { get; private set; }
		public double RefitReusedTonnes { get; private set; }

		public double BuildProgress
		{
			get {
				if (state == State.Complete || state == State.Transfer) return 1.0;
				if (buildCost == null || builtStuff == null || buildCost.required.Count == 0) return 0.0;
				double totalReq = 0.0;
				double totalRem = 0.0;
				for (int i = 0; i < buildCost.required.Count; i++) {
					var req = buildCost.required[i];
					var rem = FindResource (builtStuff.required, req.name);
					double weight = Math.Max (0.001, req.kerbalHours);
					totalReq += req.amount * weight;
					if (rem != null) totalRem += Math.Max (0.0, rem.amount) * weight;
				}
				if (totalReq <= 1e-6) return 1.0;
				return Math.Max (0.0, Math.Min (1.0, (totalReq - totalRem) / totalReq));
			}
		}

		public bool HasActiveWeldTarget => isActive && state == State.Building && !RealismBlocked && (buildSkeleton != null || buildHologram != null);
		public Vector3 CurrentWeldWorldPos => buildSkeleton != null ? buildSkeleton.WorldWeldPosition : (buildHologram != null ? buildHologram.WorldWeldPosition : (builder?.part != null ? builder.part.transform.position : Vector3.zero));
		public Vector3 CurrentWeldLocalPos => buildSkeleton != null ? buildSkeleton.LocalWeldPosition : (buildHologram != null ? buildHologram.LocalWeldPosition : Vector3.zero);
		public string BuildSkeletonStage => buildSkeleton != null ? buildSkeleton.BuildStageLabel : "";
		public float ActiveCraftRadius => envelopeReport != null && envelopeReport.CraftDiameter > 0f ? envelopeReport.CraftDiameter * 0.5f : 2.0f;
		public float ActiveCraftLength => envelopeReport != null && envelopeReport.CraftLength > 0f ? envelopeReport.CraftLength : 5.0f;
		string _heatSourceID;
		string HeatSourceID => _heatSourceID ?? (_heatSourceID = $"ELBuild_{builder.ID}");
		float nextRealismSampleTime;
		float lastAppliedThermalEff = 1f;
		float lastAppliedLoopT;
		float lastAppliedNomT = 550f;
		double lastPadMass = -1.0;

		bool IsBuildGuideEnabled
		{
			get {
				var pad = builder as ELLaunchpad;
				return pad == null || pad.ShowBuildGuide;
			}
		}
		RMResourceManager padResourceManager;
		public RMResourceSet padResources
		{
			get {
				if (padResourceManager != null) {
					return padResourceManager.masterSet;
				}
				return null;
			}
		}
		RMResourceManager craftResourceManager;
		public RMResourceSet craftResources
		{
			get {
				if (craftResourceManager != null) {
					return craftResourceManager.masterSet;
				}
				return null;
			}
		}
		public List<string> craftBoM { get; private set; }
		public bool craftBoMdirty { get; private set; }
		public CostReport buildCost { get; private set; }
		public CostReport builtStuff { get; private set; }
		State _state;
		public State state {
			get { return _state; }
			private set {
				_state = value;
				onBuildStateChanged.Fire (this);
			}
		}
		public bool paused { get; private set; }
		public string KACalarmID = "";

		public ELVesselWorkNet workNet { get; set; }

		public bool ready { get { return padResources != null; } }

		public double productivity
		{
			get {
				if (workNet != null) {
					return workNet.Productivity;
				}
				return 0;
			}
		}

		public DockedVesselInfo vesselInfo { get; private set; }
		public Part craftRoot { get; private set; }
		ModuleGroundPart groundPartModule;
		public string craftName
		{
			get {
				if (vesselInfo != null) {
					return vesselInfo.name;
				} else if (craftConfig != null) {
					return craftConfig.GetValue ("ship");
				} else {
					return "";
				}
			}
			set {
				if (vesselInfo != null) {
					vesselInfo.name = value;
				} else if (craftConfig != null) {
					craftConfig.SetValue ("ship", value);
				}
			}
		}

		string _savesPath;
		string savesPath
		{
			get {
				if (_savesPath == null) {
					_savesPath = EL_Utils.ApplicationRootPath + "saves/";
					_savesPath += HighLogic.SaveFolder;
				}
				return _savesPath;
			}
		}

		public void CancelBuild ()
		{
			if (state == State.Building || state == State.Complete) {
				ClearRealismState ();
				StockAlarmBridge.DeleteAlarm (stockAlarmID);
				stockAlarmID = 0;
				state = State.Canceling;
			}
		}

		public void UnCancelBuild ()
		{
			if (state == State.Canceling) {
				state = State.Building;
			}
		}

		public void PauseBuild ()
		{
			if (state == State.Building || state == State.Canceling) {
				if (!paused) {
					paused = true;
					ClearRealismState ();
					onBuildStateChanged.Fire (this);
				}
			}
		}

		public void ResumeBuild ()
		{
			if (paused) {
				paused = false;
				RealismBlocked = false;
				RealismStatusNote = "";
				onBuildStateChanged.Fire (this);
			}
		}

		void ClearRealismState ()
		{
			RealismBlocked = false;
			LastBuildPowerDrawEC = 0;
			LastBuildHeatKW = 0;
			LastThermalEfficiency = 1f;
			lastAppliedThermalEff = 1f;
			nextRealismSampleTime = 0f;
			if (builder != null) {
				SystemHeatBridge.ClearHeat (builder.part, builder.vessel, HeatSourceID);
			}
		}

		public double EstimateRemainingSeconds ()
		{
			if (state != State.Building || productivity <= 1e-6) return 0;
			double remHours = CalculateWork ();
			return (remHours / productivity) * 3600.0;
		}

		public void ScheduleStockAlarm ()
		{
			if (!ELSettings.UseStockAlarm) return;
			double eta = EstimateRemainingSeconds ();
			if (eta > 5.0) {
				stockAlarmID = StockAlarmBridge.CreateOrUpdateBuildAlarm (stockAlarmID, builder?.vessel, craftName, eta);
			}
		}

		public void ToggleUmbilicalPump ()
		{
			if (state != State.Transfer) {
				UmbilicalPumping = false;
				return;
			}
			UmbilicalPumping = !UmbilicalPumping;
			onBuildStateChanged.Fire (this);
		}

		internal void TickVisualAndRealism (float dt)
		{
			bool welding = state == State.Building && !paused && !RealismBlocked;
			double prog = BuildProgress;

			if (buildSkeleton != null) {
				bool showSkel = ELSettings.ShowProceduralShip
					&& (state == State.Building || state == State.Canceling || state == State.Complete || state == State.Dewarping);
				if (buildSkeleton.gameObject.activeSelf != showSkel) {
					buildSkeleton.gameObject.SetActive (showSkel);
				}
				if (showSkel) {
					buildSkeleton.UpdateConstruction (prog, welding, dt);
				}
			}

			if (buildHologram != null) {
				bool guideOn = IsBuildGuideEnabled;
				buildHologram.UpdatePreview (prog, welding, dt, buildSkeleton != null && buildSkeleton.gameObject.activeSelf, guideOn);
				UpdateHullMaterialProgress ();
			}

			if (state != State.Building || paused) {
				if (LastBuildHeatKW > 0f) {
					ClearRealismState ();
				}
			}

			if (state == State.Transfer && UmbilicalPumping && buildCost != null && padResources != null && craftResources != null) {
				StepUmbilicalPump (dt);
			}
		}

		void UpdateHullMaterialProgress ()
		{
			if (cachedHullRenderers == null) return;
			bool skelActive = buildSkeleton != null && buildSkeleton.gameObject.activeSelf;
			bool showHullMesh = !skelActive && IsBuildGuideEnabled;
			double prog = BuildProgress;
			bool fits = envelopeReport == null || envelopeReport.Fits;
			Color c;
			if (!fits) {
				c = new Color (0.95f, 0.25f, 0.20f, 0.30f);
			} else if (state == State.Building) {
				c = Color.Lerp (new Color (0.18f, 0.85f, 1.0f, 0.14f), new Color (0.30f, 0.95f, 0.55f, 0.42f), (float)prog);
			} else if (state == State.Complete) {
				c = new Color (0.30f, 0.95f, 0.55f, 0.48f);
			} else {
				c = new Color (0.20f, 0.85f, 0.95f, 0.20f);
			}

			// Zero per-frame overhead: only touch Unity renderers when visibility or color meaningfully changed!
			if (showHullMesh == lastHullVisible && (!showHullMesh || (c - lastHullColor).maxColorComponent < 0.005f)) {
				return;
			}
			lastHullVisible = showHullMesh;
			lastHullColor = c;
			for (int i = 0; i < cachedHullRenderers.Length; i++) {
				var r = cachedHullRenderers[i];
				if (r == null) continue;
				r.enabled = showHullMesh;
				if (showHullMesh && r.material != null) {
					r.material.color = c;
				}
			}
		}

		void StepUmbilicalPump (double dt)
		{
			var pad = builder as ELLaunchpad;
			double massBudget = Math.Max (0.25, pad != null ? pad.UmbilicalTransferRate : 2.5) * dt;
			bool anyRemaining = false;

			for (int i = 0; i < buildCost.optional.Count; i++) {
				var br = buildCost.optional[i];
				if (br.amount <= 1e-6) continue;
				double craftHas = craftResources.ResourceAmount (br.name);
				double craftCap = craftResources.ResourceCapacity (br.name);
				double target = Math.Min (br.amount, craftCap);
				double need = target - craftHas;
				if (need <= 1e-5) continue;

				double padAvail = padResources.ResourceAmount (br.name);
				if (padAvail <= 1e-5) continue;

				anyRemaining = true;
				double density = br.density > 1e-6 ? br.density : 0.005;
				double maxUnits = Math.Min (need, Math.Min (padAvail, massBudget / density));
				if (maxUnits <= 0) continue;

				double pulled = -padResources.TransferResource (br.name, -maxUnits);
				if (pulled > 0) {
					double leftover = craftResources.TransferResource (br.name, pulled);
					if (leftover > 0) {
						padResources.TransferResource (br.name, leftover);
					}
					massBudget -= (pulled - leftover) * density;
					if (massBudget <= 0) break;
				}
			}

			if (!anyRemaining) {
				UmbilicalPumping = false;
				RealismStatusNote = "Umbilical fueling complete";
				onBuildStateChanged.Fire (this);
			} else {
				RealismStatusNote = "Pumping umbilicals...";
			}
		}

		public bool isActive
		{
			get {
				return ((state == State.Building || state == State.Canceling)
						&& !paused);
			}
		}

		static BuildResource FindResource (List<BuildResource> reslist, string name)
		{
			return reslist.Where(r => r.name == name).FirstOrDefault ();
		}

		public double CalculateWork ()
		{
			if (paused) {
				return 0;
			}
			double hours = 0;
			var built = builtStuff.required;
			var cost = buildCost.required;
			if (state == State.Building) {
				for (int i = built.Count; i-- > 0; ) {
					var res = built[i];
					hours += res.kerbalHours * res.amount;
				}
			} else if (state == State.Canceling) {
				for (int i = built.Count; i-- > 0; ) {
					var res = built[i];
					var cres = FindResource (cost, res.name);
					hours += res.kerbalHours * (cres.amount - res.amount);
				}
			}
			return hours;
		}

		public void DestroyPad ()
		{
			state = State.Idle;
			builder.part.explosionPotential = 0.1f;
			builder.part.explode ();
		}

		private IEnumerator DewarpAndBuildCraft ()
		{
			state = State.Dewarping;
			Debug.Log (String.Format ("[EL Launchpad] dewarp"));
			TimeWarp.SetRate (0, false);
			while (builder.vessel.packed) {
				yield return null;
			}
			if (!builder.vessel.LandedOrSplashed) {
				while (builder.vessel.geeForce > 0.1) {
					yield return null;
				}
			}
			state = State.Complete;
		}

		void SetPadMass ()
		{
			double mass = 0;
			if (builtStuff != null && buildCost != null) {
				var built = builtStuff.required;
				var cost = buildCost.required;

				foreach (var bres in built) {
					var cres = FindResource (cost, bres.name);
					mass += (cres.amount - bres.amount) * bres.density;
				}
			}
			if (Math.Abs (mass - lastPadMass) > 0.0005 || mass == 0.0) {
				lastPadMass = mass;
				builder.SetCraftMass (mass);
			}
		}

		private void DoWork_Build (double kerbalHours)
		{
			if (builtStuff == null) {
				Debug.Log ("DoWork_Build: builtStuff null");
				return;
			}
			var required = builtStuff.required;
			if (required == null) {
				Debug.Log ("DoWork_Build: required null");
				return;
			}

			// 1. Orbital Attitude Stability check (only when unpacked in orbit)
			if (ELSettings.EnforceAttitudeStability && builder?.vessel != null
				&& !builder.vessel.LandedOrSplashed && !builder.vessel.packed) {
				double angSpeed = builder.vessel.angularVelocity.magnitude;
				if (angSpeed > ELSettings.MaxBuildAngularVelocity) {
					RealismBlocked = true;
					RealismStatusNote = $"Stabilize rotation ({angSpeed * Mathf.Rad2Deg:F1}°/s > {ELSettings.MaxBuildAngularVelocity * Mathf.Rad2Deg:F1}°/s)";
					LastBuildPowerDrawEC = 0;
					LastBuildHeatKW = 0;
					SystemHeatBridge.ClearHeat (builder.part, builder.vessel, HeatSourceID);
					return;
				}
			}

			// 2. Gravity build-speed modifier (microgravity bonus vs high-G crane penalty)
			float gravFactor = 1f;
			if (ELSettings.EnableGravityModifier && builder?.vessel != null) {
				double g = builder.vessel.geeForce;
				var pad = builder as ELLaunchpad;
				if (!builder.vessel.LandedOrSplashed && g < 0.05) {
					gravFactor = (pad != null && pad.OrbitalDrydock) ? 1.15f : 1.10f;
				} else if (g > 0.40) {
					gravFactor = Mathf.Max (0.55f, 1f / (1f + 0.25f * (float)(g - 0.40)));
				}
			}
			LastGravityFactor = gravFactor;

			// 3. ElectricCharge consumption proportional to active productivity
			double dt = Math.Max (TimeWarp.fixedDeltaTime, 0.001);
			double effProd = Math.Max (0.0, kerbalHours * 3600.0 / dt);
			double powerRatio = 1.0;
			if (ELSettings.RequireBuildPower && ELSettings.BuildECPerProductivity > 0 && effProd > 1e-6 && builder?.part != null) {
				double ecPerSec = effProd * ELSettings.BuildECPerProductivity;
				double ecNeeded = ecPerSec * dt;
				double ecGot = builder.part.RequestResource ("ElectricCharge", ecNeeded);
				LastBuildPowerDrawEC = ecGot / dt;
				powerRatio = ecNeeded > 1e-6 ? Math.Min (1.0, ecGot / ecNeeded) : 1.0;
				if (powerRatio < 0.02) {
					RealismBlocked = true;
					RealismStatusNote = $"Low ElectricCharge ({ecPerSec:F1} EC/s required)";
					LastBuildHeatKW = 0;
					SystemHeatBridge.ClearHeat (builder.part, builder.vessel, HeatSourceID);
					return;
				}
			} else {
				LastBuildPowerDrawEC = 0;
			}

			// 4. SystemHeat waste heat injection & thermal throttling (throttled to 4 Hz — zero per-frame reflection/GC)
			float now = Time.unscaledTime;
			bool sampleDue = now >= nextRealismSampleTime || RealismBlocked;
			float thermEff = lastAppliedThermalEff;
			if (ELSettings.EnableSystemHeat && ELSettings.BuildHeatKWPerProductivity > 0 && effProd > 1e-6 && builder != null) {
				float heatKw = (float)(effProd * ELSettings.BuildHeatKWPerProductivity * powerRatio);
				LastBuildHeatKW = heatKw;
				if (sampleDue) {
					nextRealismSampleTime = now + 0.25f;
					thermEff = SystemHeatBridge.ApplyHeat (builder.part, builder.vessel, HeatSourceID, heatKw, 550f, out lastAppliedLoopT, out lastAppliedNomT);
					lastAppliedThermalEff = thermEff;
					LastThermalEfficiency = thermEff;
					if (thermEff <= 0.01f) {
						RealismBlocked = true;
						RealismStatusNote = $"Thermal shutdown ({lastAppliedLoopT:F0}K / {lastAppliedNomT:F0}K)";
						return;
					}
					if (thermEff < 0.99f) {
						RealismStatusNote = $"Thermal throttling ({thermEff * 100f:F0}% @ {lastAppliedLoopT:F0}K)";
					} else if (powerRatio < 0.95) {
						RealismStatusNote = $"Brownout ({powerRatio * 100.0:F0}% power)";
					} else {
						RealismStatusNote = $"Welding ({LastBuildPowerDrawEC:F1} EC/s, {heatKw:F0} kW, {gravFactor:F2}× G)";
					}
				} else if (thermEff <= 0.01f) {
					RealismBlocked = true;
					return;
				}
			} else {
				LastBuildHeatKW = 0f;
				LastThermalEfficiency = 1f;
				lastAppliedThermalEff = 1f;
				if (sampleDue) {
					nextRealismSampleTime = now + 0.25f;
					RealismStatusNote = powerRatio < 0.95
						? $"Brownout ({powerRatio * 100.0:F0}% power)"
						: $"Welding ({gravFactor:F2}× G)";
				}
			}

			RealismBlocked = false;
			kerbalHours *= gravFactor * powerRatio * thermEff;

			bool did_work;
			int count;

			for (int i = required.Count; i-- > 0; ) {
				required[i].deltaAmount = 0;
			}

			do {
				//Debug.LogFormat ("[EL Launchpad] KerbalHours: {0}", kerbalHours);
				count = 0;
				for (int i = required.Count; i-- > 0; ) {
					var res = required[i];
					if (res == null) {
						Debug.Log ($"DoWork_Build: res {i} null");
					}
					if (padResources == null) {
						Debug.Log ($"DoWork_Build: padResources null");
					}
					if (res.amount > 0
						&& padResources.ResourceAmount (res.name) > 0) {
						count++;
					}
				}
				if (kerbalHours == 0) {
					break;
				}
				if (count == 0)
					break;
				did_work = false;
				for (int i = required.Count; i-- > 0; ) {
					var res = required[i];
					if (res == null) {
						Debug.Log ($"DoWork_Build: res {i} null");
					}
					if (res.amount == 0) {
						continue;
					}
					double avail = padResources.ResourceAmount (res.name);
					if (avail == 0) {
						continue;
					}
					double work = kerbalHours / count--;
					double amount = work / res.kerbalHours;
					double base_amount = Math.Abs (amount);

					if (amount > res.amount)
						amount = res.amount;
					if (amount > avail)
						amount = avail;
					//Debug.LogFormat ("[EL Launchpad] work:{0}:{1}:{2}:{3}:{4}",
					//				 res.name, res.kerbalHours, res.amount, avail, amount);
					if (amount <= 0)
						continue;
					kerbalHours -= work;
					did_work = true;
					// do only the work required to process the actual amount
					// of consumed resource
					double dkH = work * amount / base_amount;
					if (dkH > work) {
						dkH = work;
					}
					work -= dkH;
					// return any unused kerbal-hours to the pool
					kerbalHours += work;
					res.amount -= amount;
					//Debug.Log($"add delta: {amount}");
					res.deltaAmount += amount;
					padResources.TransferResource (res.name, -amount);
				}
				//Debug.LogFormat ("[EL Launchpad] work:{0}:{1}", did_work, kerbalHours);
			} while (did_work);

			SetPadMass ();

			// recount resources that still need to be processed into the build (zero-GC loop)
			count = 0;
			for (int i = required.Count; i-- > 0; ) {
				if (required[i].amount > 0) {
					count++;
				}
			}
			if (count == 0) {
				ClearRealismState ();
				StockAlarmBridge.DeleteAlarm (stockAlarmID);
				stockAlarmID = 0;
				RealismStatusNote = "Assembly complete — ready to finalize";
				(builder as PartModule).StartCoroutine (DewarpAndBuildCraft ());
				KACalarmID = "";
			}
		}

		int CountResources (List<BuildResource> built, List<BuildResource> cost)
		{
			int count = 0;
			foreach (var bres in built) {
				var cres = FindResource (cost, bres.name);
				if (cres.amount - bres.amount > 0) {
					count++;
				}
			}
			return count;
		}

		private void DoWork_Cancel (double kerbalHours)
		{
			var built = builtStuff.required;
			var cost = buildCost.required;

			for (int i = built.Count; i-- > 0; ) {
				built[i].deltaAmount = 0;
			}

			bool did_work;
			int count;
			do {
				count = CountResources (built, cost);
				if (kerbalHours == 0) {
					break;
				}
				if (count == 0) {
					break;
				}

				did_work = false;
				foreach (var bres in built) {
					var cres = FindResource (cost, bres.name);
					double remaining = cres.amount - bres.amount;
					if (remaining <= 0) {
						continue;
					}
					double work = kerbalHours / count--;
					double amount = work / bres.kerbalHours;
					double base_amount = Math.Abs (amount);

					if (amount > remaining) {
						amount = remaining;
					}
					kerbalHours -= work;
					did_work = true;
					// do only the work required to process the actual amount
					// of returned or disposed resource
					double dkH = work * amount / base_amount;
					if (dkH > work) {
						dkH = work;
					}
					work -= dkH;
					// return any unused kerbal-hours to the pool
					kerbalHours += work;

					bres.amount += amount;
					//Debug.Log("remove delta: "+amount);
					bres.deltaAmount += amount;

					double capacity = padResources.ResourceCapacity (bres.name)
									- padResources.ResourceAmount (bres.name);
					if (amount > capacity) {
						amount = capacity;
					}
					if (amount <= 0)
						continue;
					padResources.TransferResource (bres.name, amount);
				}
			} while (did_work);

			// recount resources that still need to be taken from the build
			count = CountResources (built, cost);
			if (count == 0) {
				state = State.Planning;
				KACalarmID = "";
				builtStuff = null;	// ensure pad mass gets reset
			}

			SetPadMass ();
		}

		public void DoWork (double kerbalHours)
		{
			if (state == State.Building) {
				DoWork_Build (kerbalHours);
			} else if (state == State.Canceling) {
				DoWork_Cancel (kerbalHours);
			}
		}

		internal void SetupCraftResources (Vessel vsl)
		{
			Part rootPart = vsl.parts[0].localRoot;
			craftResourceManager = new RMResourceManager (vsl.parts, rootPart,
														  false);
			foreach (var br in buildCost.optional) {
				var amount = craftResources.ResourceAmount (br.name);
				craftResources.TransferResource (br.name, -amount);
			}
		}

		private void TransferResources ()
		{
			foreach (var br in buildCost.optional) {
				var a = padResources.TransferResource (br.name, -br.amount);
				a += br.amount;
				var b = craftResources.TransferResource (br.name, a);
				padResources.TransferResource (br.name, b);
			}
		}

		static ConfigNode orbit (Orbit orb)
		{
			var snap = new OrbitSnapshot (orb);
			var node = new ConfigNode ();
			snap.Save (node);
			return node;
		}

		public Vector3 GetVesselWorldCoM (Vessel v)
		{
			var com = v.localCoM;
			return v.rootPart.partTransform.TransformPoint (com);
		}

		private void SetCraftOrbit (Vessel craftVessel, OrbitDriver.UpdateMode mode)
		{
			craftVessel.orbitDriver.SetOrbitMode (mode);

			var craftCoM = GetVesselWorldCoM (craftVessel);
			var vesselCoM = GetVesselWorldCoM (builder.vessel);
			var offset = (Vector3d.zero + craftCoM - vesselCoM).xzy;

			var corb = craftVessel.orbit;
			var orb = builder.vessel.orbit;
			var UT = Planetarium.GetUniversalTime ();
			var body = orb.referenceBody;
			corb.UpdateFromStateVectors (orb.pos + offset, orb.vel, body, UT);

			Debug.Log (String.Format ("[EL] {0} {1}", orbit(orb), orb.pos));
			Debug.Log (String.Format ("[EL] {0} {1}", orbit(corb), corb.pos));
		}

		private void CoupleWithCraft (Vessel craftVessel)
		{
			craftRoot = craftVessel.rootPart;
			vesselInfo = new DockedVesselInfo ();
			vesselInfo.name = craftVessel.vesselName;
			vesselInfo.vesselType = craftVessel.vesselType;
			vesselInfo.rootPartUId = craftRoot.flightID;
			craftRoot.Couple (builder.part);

			if (builder.vessel != FlightGlobals.ActiveVessel) {
				FlightGlobals.ForceSetActiveVessel (builder.vessel);
			}
		}

		public delegate void PostCaptureDelegate ();
		public PostCaptureDelegate PostCapture = () => { };

		void HookGroundPartPickup ()
		{
			groundPartModule = craftRoot.FindModuleImplementing<ModuleGroundPart> ();
			if (groundPartModule != null) {
				// craft with ModuleGroundPart should have only the one part as
				// properly configured deployable parts do not allow attachment
				// in the editor and KIS refuses to touch them
				ELGroundPart.HookPickup (groundPartModule, this);
			}
		}

		private IEnumerator CaptureCraft (Vessel craftVessel)
		{
			FlightGlobals.overrideOrbit = true;
			bool waitedAfterStart = false;
			while (true) {
				Debug.Log($"[EL] Waiting to capture {craftVessel.vesselName}");
				bool partsInitialized = true;
				foreach (Part p in craftVessel.parts) {
					if (!p.started) {
						partsInitialized = false;
						break;
					}
				}
				builder.RepositionShip (craftVessel);
				if (partsInitialized) {
					if (!waitedAfterStart) {
						// Yield one extra frame so OnStartFinished (B9PartSwitch, TweakScale, etc.) completes.
						waitedAfterStart = true;
						SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.UPDATE);
						OrbitPhysicsManager.HoldVesselUnpack (2);
						yield return null;
						continue;
					}
					var pad = builder as ELLaunchpad;
					if (pad != null && pad.ReseatCraft (craftVessel)) {
						builder.RepositionShip (craftVessel);
					}
					SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.UPDATE);
					break;
				}
				SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.UPDATE);
				OrbitPhysicsManager.HoldVesselUnpack (2);
				yield return null;
			}

			FlightGlobals.overrideOrbit = false;
			SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.UPDATE);
			craftVessel.GoOffRails ();

			builder.SetCraftMass (0);

			CoupleWithCraft (craftVessel);
			HookGroundPartPickup ();
			state = State.Transfer;
			PostCapture ();
		}

		Collider[] get_colliders (Part p)
		{
			var o = p.transform.Find("model");
			return o.GetComponentsInChildren<Collider> ();
		}

		Box GetVesselBox (ShipConstruct ship)
		{
			RotateLaunchClamps (ship);

			PartHeightQuery phq = null;
			Box box = null;
			for (int i = 0; i < ship.parts.Count; i++) {
				Part p = ship[i];
				var colliders = get_colliders (p);
				for (int j = 0; j < colliders.Length; j++) {
					var col = colliders[j];
					if (col.gameObject.layer != 21 && col.enabled && !col.isTrigger && col.GetType ().Name != "WheelCollider") {
						if (box == null) {
							box = new Box (col.bounds);
						} else {
							box.Add (col.bounds);
						}

						float min_y = col.bounds.min.y;
						if (phq == null) {
							phq = new PartHeightQuery (min_y);
						}
						phq.lowestPoint = Mathf.Min (phq.lowestPoint, min_y);

						if (!phq.lowestOnParts.ContainsKey (p)) {
							phq.lowestOnParts.Add (p, min_y);
						}
						phq.lowestOnParts[p] = Mathf.Min (phq.lowestOnParts[p], min_y);
					}
				}
			}
			Part root = ship.parts[0].localRoot;
			Debug.Log ($"[EL] GetVesselBox {root.transform.position} {box}");
			Debug.Log ($"[EL]   {root.transform.InverseTransformPoint(box.min)} {root.transform.InverseTransformPoint(box.max)}");
			for (int i = 0; i < ship.parts.Count; i++) {
				Part p = ship[i];
				p.SendMessage ("OnPutToGround", phq,
							   SendMessageOptions.DontRequireReceiver);
			}
			return box;
		}

		IEnumerator FixAirstreamShielding (Vessel v)
		{
			yield return null;
			int num_parts = v.parts.Count;
			var AS = new AirstreamShield (builder);
			for (int i = 0; i < num_parts; i++) {
				v.parts[i].AddShield (AS);
			}
			yield return null;
			for (int i = 0; i < num_parts; i++) {
				v.parts[i].RemoveShield (AS);
			}
		}

		void UpdateAttachNode (Part p, AttachNode vnode)
		{
			var pnode = p.FindAttachNode (vnode.id);
			if (pnode != null) {
				pnode.originalPosition = vnode.originalPosition;
				pnode.position = vnode.position;
				pnode.size = vnode.size;
			}
		}

		void ApplyNodeVariants (ShipConstruct ship)
		{
			for (int i = 0; i < ship.parts.Count; i++) {
				var p = ship.parts[i];
				var pv = p.FindModulesImplementing<ModulePartVariants> ();
				for (int j = 0; j < pv.Count; j++) {
					var variant = pv[j].SelectedVariant;
					for (int k = 0; k < variant.AttachNodes.Count; k++) {
						var vnode = variant.AttachNodes[k];
						UpdateAttachNode (p, vnode);
					}
				}
			}
		}

		void RotateLaunchClamps (ShipConstruct ship)
		{
			for (int i = 0; i < ship.parts.Count; i++) {
				var p = ship.parts[i];
				var elc = p.FindModulesImplementing<ELExtendingLaunchClamp> ();
				for (int j = 0; j < elc.Count; j++) {
					elc[j].RotateTower ();
				}
				if (elc.Count < 1) {
					if (p.Modules.GetModule("ModuleRestockLaunchClamp") != null) {
						p.SendMessage("RotateTower", SendMessageOptions.DontRequireReceiver);
					}
				}
			}
		}

		void EnableExtendingLaunchClamps (ShipConstruct ship)
		{
			for (int i = 0; i < ship.parts.Count; i++) {
				var p = ship.parts[i];
				var elc = p.FindModulesImplementing<ELExtendingLaunchClamp> ();
				for (int j = 0; j < elc.Count; j++) {
					elc[j].EnableExtension ();
				}
				if (p.name == "launchClamp1") {
					// ReStock replaces the stock module with its own, which is
					// derived from the stock module. However,
					// ReplaceLaunchClamps will not do any replacement because
					// the module uses a different name. Thus this will pick up
					// the ReStock module.
					var lc = p.Modules.GetModule("ModuleRestockLaunchClamp");
					if (lc != null) {
						(lc as LaunchClamp).EnableExtension ();
					}
				}
			}
		}

		internal void BuildAndLaunchCraft ()
		{
			DestroyCraftHullVisuals ();
			// build craft
			ShipConstruct nship = new ShipConstruct ();
			nship.LoadShip (craftConfig);

			ApplyNodeVariants (nship);

			string landedAt = "";
			string flag = flagname;
			Game game = FlightDriver.FlightStateCache;
			VesselCrewManifest crew = new VesselCrewManifest ();

			Box vessel_bounds = GetVesselBox (nship);
			var rootPart = nship.parts[0].localRoot;
			var ro = rootPart.gameObject;
			var od = ro.GetComponent<OrbitDriver> () ?? ro.AddComponent<OrbitDriver> ();
			od.orbit = new Orbit(builder.vessel.orbit);
			var shipTransform = rootPart.transform;
			builder.SetShipTransform (shipTransform, rootPart);
			builder.PlaceShip (shipTransform, vessel_bounds);

			EnableExtendingLaunchClamps (nship);
			ShipConstruction.AssembleForLaunch (nship, landedAt, landedAt,
												flag, game, crew);
			var craftVessel = nship.parts[0].localRoot.GetComponent<Vessel> ();
			craftVessel.launchedFrom = builder.LaunchedFrom;
			od.vessel = craftVessel;

			FlightGlobals.ForceSetActiveVessel (craftVessel);
			SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.IDLE);
			builder.PostBuild (craftVessel);
			if (builder.capture) {
				craftVessel.Splashed = craftVessel.Landed = false;
			} else {
				bool loaded = craftVessel.loaded;
				bool packed = craftVessel.packed;
				craftVessel.loaded = true;
				craftVessel.packed = false;
				// The default situation for new vessels is PRELAUNCH, but
				// that is not so good for bases because contracts check for
				// LANDED. XXX should this be selectable?
				craftVessel.situation = Vessel.Situations.LANDED;
				craftVessel.GetHeightFromTerrain ();
				Debug.Log ($"[ELBuildControl] height from terrain {craftVessel.heightFromTerrain}");
				craftVessel.loaded = loaded;
				craftVessel.packed = packed;
			}

			SetupCraftResources (craftVessel);

			KSP.UI.Screens.StageManager.BeginFlight ();

			builtStuff = null;	// ensure pad mass gets reset
			SetPadMass ();
			if (builder.capture) {
				var b = builder as PartModule;
				b.StartCoroutine (CaptureCraft (craftVessel));
			} else {
				CleanupAfterRelease ();
			}
		}

		void ReplaceLaunchClamps (ConfigNode craft)
		{
			foreach (ConfigNode node in craft.nodes) {
				if (node.name == "PART") {
					string name = ShipTemplate.GetPartName (node);
					string id = ShipTemplate.GetPartId (node);
					if (name == "launchClamp1") {
						foreach (ConfigNode subnode in node.nodes) {
							if (subnode.name == "MODULE") {
								string modname = subnode.GetValue ("name");
								if (modname == "LaunchClamp") {
									subnode.SetValue ("name", "ELExtendingLaunchClamp");
									node.SetValue ("part", "ELExtendingLaunchClamp_" + id);
								}
							}
						}
					}
				}
			}
		}

		public void LoadCraft (string filename, string flagname, string thumbPath)
		{
			DestroyCraftHull ();
			this.filename = filename;
			this.flagname = flagname;
			this.thumbPath = thumbPath;

			if (!File.Exists (filename)) {
				Debug.LogWarning ($"File '{filename}' does not exist");
				return;
			}

			string craftText = File.ReadAllText(filename);
			ConfigNode craft = ConfigNode.Parse(craftText);
			ReplaceLaunchClamps(craft);

			craftName = Localizer.Format(craft.GetValue("ship"));
			if ((buildCost = getBuildCost(craft, craftText)) != null) {
				craftConfig = craft;
			}
			PlaceCraftHull();
			state = State.Planning;
			craftBoMdirty = true;
		}

		public void UnloadCraft ()
		{
			craftConfig = null;
			craftBoM = null;
			buildCost = null;
			DestroyCraftHull ();
			CleanupAfterRelease ();
		}

		public bool CreateBoM ()
		{
			string str;

			craftBoMdirty = false;
			if (craftConfig != null) {
				craftBoM = new List<string> ();
				var partCounts = new Dictionary<string, int> ();

				str = craftConfig.GetValue ("description");
				if (!string.IsNullOrEmpty (str)) {
					str = Localizer.Format(str).Replace ('¨', '\n');
					craftBoM.Add (str);
					craftBoM.Add ("");	// blank line
				}
				foreach (var part in craftConfig.GetNodes ("PART")) {
					string name = part.GetValue ("part").Split ('_')[0];
					if (!partCounts.ContainsKey (name)) {
						partCounts[name] = 0;
					}
					partCounts[name]++;
				}
				foreach (var key in partCounts.Keys) {
					var ap = PartLoader.getPartInfoByName (key);
					craftBoM.Add($"{partCounts[key]}x  {ap.title}");
				}
				return true;
			}
			craftBoM = null;
			return false;
		}

		public void BuildCraft ()
		{
			if (craftConfig != null) {
				if (ELSettings.EnforceBuildEnvelope && envelopeReport != null && !envelopeReport.Fits) {
					ScreenMessages.PostScreenMessage ($"[EL] Cannot build: {envelopeReport.ViolationReason}", 6f, ScreenMessageStyle.UPPER_CENTER);
					return;
				}
				IsRefitBuild = false;
				RefitReusedTonnes = 0;
				// Clone already-computed buildCost instead of re-spawning & destroying the entire ShipConstruct!
				if (buildCost != null && buildCost.required != null && buildCost.required.Count > 0 && craftHull != null) {
					var cloned = new CostReport ();
					for (int i = 0; i < buildCost.required.Count; i++) {
						var r = buildCost.required[i];
						cloned.required.Add (new BuildResource (r.name, r.amount));
					}
					if (buildCost.optional != null) {
						for (int i = 0; i < buildCost.optional.Count; i++) {
							var o = buildCost.optional[i];
							cloned.optional.Add (new BuildResource (o.name, o.amount));
						}
					}
					builtStuff = cloned;
				} else {
					builtStuff = getBuildCost (craftConfig);
				}
				nextRealismSampleTime = 0f;
				lastAppliedThermalEff = 1f;
				state = State.Building;
				paused = false;
				RealismBlocked = false;
				if (craftHull != null && (craftHullObject == null || buildSkeleton == null)) {
					PlaceCraftHull ();
				} else if (buildSkeleton != null && ELSettings.ShowProceduralShip) {
					buildSkeleton.gameObject.SetActive (true);
					buildSkeleton.UpdateConstruction (0.0, true, 0f);
				}
				ScheduleStockAlarm ();
			}
		}

		public bool StartRefitCraft (RefitCandidate candidate)
		{
			if (craftConfig == null || buildCost == null || candidate == null || candidate.DockedRootPart == null) {
				return false;
			}
			if (ELSettings.EnforceBuildEnvelope && envelopeReport != null && !envelopeReport.Fits) {
				ScreenMessages.PostScreenMessage ($"[EL] Refit blocked: {envelopeReport.ViolationReason}", 6f, ScreenMessageStyle.UPPER_CENTER);
				return false;
			}
			if (candidate.CrewCount > 0) {
				ScreenMessages.PostScreenMessage ($"[EL] Evacuate all {candidate.CrewCount} crew from '{candidate.VesselName}' before drydock refit!", 6f, ScreenMessageStyle.UPPER_CENTER);
				return false;
			}

			CostReport deltaCost = RefitCalculator.ComputeDeltaCost (
				candidate.SubVesselParts, buildCost, out double scrapRecovered, out double reusedTonnes);

			try {
				if (candidate.DockingPort != null) {
					candidate.DockingPort.Undock ();
				}
				Vessel oldVessel = candidate.DockedRootPart.vessel;
				if (oldVessel != null && oldVessel != builder.vessel) {
					oldVessel.Die ();
				}
			} catch (Exception ex) {
				Debug.LogError ($"[EL Realism] Refit dismantle failed: {ex.Message}");
				return false;
			}

			if (scrapRecovered > 0.01 && padResources != null) {
				double cap = padResources.ResourceCapacity ("ScrapMetal") - padResources.ResourceAmount ("ScrapMetal");
				double deposit = Math.Min (scrapRecovered, Math.Max (0.0, cap));
				if (deposit > 0.01) {
					padResources.TransferResource ("ScrapMetal", deposit);
				}
			}

			IsRefitBuild = true;
			RefitReusedTonnes = reusedTonnes;
			buildCost = deltaCost;
			builtStuff = new CostReport ();
			foreach (var r in deltaCost.required) {
				builtStuff.required.Add (new BuildResource (r.name, r.amount));
			}
			foreach (var o in deltaCost.optional) {
				builtStuff.optional.Add (new BuildResource (o.name, o.amount));
			}

			state = State.Building;
			paused = false;
			RealismBlocked = false;
			if (craftHull == null && craftConfig != null) {
				getBuildCost (craftConfig);
			}
			if (craftHull != null && (craftHullObject == null || buildSkeleton == null)) {
				PlaceCraftHull ();
			}
			ScheduleStockAlarm ();
			ScreenMessages.PostScreenMessage (
				$"[EL Refit] Overhauling '{candidate.VesselName}': reused {reusedTonnes:F2} t, recovered {scrapRecovered:F0} ScrapMetal.",
				6f, ScreenMessageStyle.UPPER_CENTER);
			return true;
		}

		public void Save (ConfigNode node)
		{
			if (filename != null) {
				node.AddValue ("filename", filename);
			}
			if (flagname != null) {
				node.AddValue ("flagname", flagname);
			}
			if (thumbPath != null) {
				node.AddValue ("thumbPath", thumbPath);
			}
			if (craftConfig != null) {
				craftConfig.name = "CraftConfig";
				node.AddNode (craftConfig);
			}
			if (craftHull != null) {
				var ch = node.AddNode ("CraftHull");
				craftHull.Save (ch);
			}
			if (buildCost != null) {
				var bc = node.AddNode ("BuildCost");
				buildCost.Save (bc);
			}
			if (builtStuff != null) {
				var bs = node.AddNode ("BuiltStuff");
				builtStuff.Save (bs);
			}
			node.AddValue ("state", state);
			node.AddValue ("paused", paused);
			node.AddValue ("KACalarmID", KACalarmID);
			node.AddValue ("stockAlarmID", stockAlarmID);
			node.AddValue ("isRefitBuild", IsRefitBuild);
			node.AddValue ("refitReusedTonnes", RefitReusedTonnes);
			if (envelopeReport != null) {
				envelopeReport.Save (node.AddNode ("EnvelopeReport"));
			}
			if (vesselInfo != null) {
				ConfigNode vi = node.AddNode ("DockedVesselInfo");
				vesselInfo.Save (vi);
			}
		}

		internal HashSet<Part> CraftParts ()
		{
			var part_set = new HashSet<Part> ();
			if (craftRoot != null) {
				var root = craftRoot;
				Debug.Log (String.Format ("[EL] CraftParts root {0}", root));
				part_set.Add (root);
				part_set.UnionWith (root.FindChildParts<Part> (true));
			}
			return part_set;
		}

		void FindVesselResources ()
		{
			var craft_parts = CraftParts ();
			var pad_parts = new HashSet<Part> (builder.vessel.parts);
			pad_parts.ExceptWith (craft_parts);
			//Debug.Log ($"[ELBuildControl] FindVesselResources pad {pad_parts.Count} craft {craft_parts.Count}");

			string vesselName = builder.vessel.vesselName;
			Part vesselRoot = builder.part.localRoot;
			//Debug.Log ($"[ELBuildControl] FindVesselResources pad");
			padResourceManager = new RMResourceManager (vesselName,
														pad_parts,
														vesselRoot,
														craft_parts,
														false);

			if (craft_parts.Count > 0) {
				//Debug.Log ($"[ELBuildControl] FindVesselResources craft");
				craftResourceManager = new RMResourceManager (craftName,
															  craft_parts,
															  craftRoot,
															  null,
															  false);
			}
		}

		IEnumerator WaitAndFindVesselResources ()
		{
			yield return null;
			if (builder.vessel != null) {
				FindVesselResources ();
			}
		}

		public void Load (ConfigNode node)
		{
			if (node.HasValue ("filename")) {
				filename = node.GetValue ("filename");
			}
			if (node.HasValue ("flagname")) {
				flagname = node.GetValue ("flagname");
			}
			if (node.HasValue ("thumbPath")) {
				thumbPath = node.GetValue ("thumbPath");
			}
			if (node.HasNode ("CraftConfig")) {
				craftConfig = node.GetNode ("CraftConfig");
			}
			if (node.HasNode ("CraftHull")) {
				craftHull = new CraftHull ();
				craftHull.Load (node.GetNode ("CraftHull"));
			}
			if (node.HasNode ("BuildCost")) {
				var bc = node.GetNode ("BuildCost");
				buildCost = new CostReport ();
				buildCost.Load (bc);
			}
			if (node.HasNode ("BuiltStuff")) {
				var bs = node.GetNode ("BuiltStuff");
				builtStuff = new CostReport ();
				builtStuff.Load (bs);
			}
			if (node.HasValue ("state")) {
				var s = node.GetValue ("state");
				_state = (State) Enum.Parse (typeof (State), s);
				if (_state == State.Dewarping) {
					// The game got saved while the Dewarping state was still
					// active. Rather than restarting the dewarp coroutine,
					// Just jump straight to the Complete state.
					// DO want to fire the state for switch to Complete
					state = State.Complete;
				}
			}
			if (node.HasValue ("paused")) {
				var s = node.GetValue ("paused");
				bool p = false;
				bool.TryParse (s, out p);
				paused = p;
			}
			if (node.HasValue ("KACalarmID")) {
				KACalarmID = node.GetValue ("KACalarmID");
			}
			if (node.HasValue ("stockAlarmID")) {
				uint.TryParse (node.GetValue ("stockAlarmID"), out stockAlarmID);
			}
			if (node.HasValue ("isRefitBuild")) {
				bool refit = false;
				bool.TryParse (node.GetValue ("isRefitBuild"), out refit);
				IsRefitBuild = refit;
			}
			if (node.HasValue ("refitReusedTonnes")) {
				double rt = 0;
				double.TryParse (node.GetValue ("refitReusedTonnes"), out rt);
				RefitReusedTonnes = rt;
			}
			if (node.HasNode ("EnvelopeReport")) {
				envelopeReport = new BuildEnvelopeReport ();
				envelopeReport.Load (node.GetNode ("EnvelopeReport"));
			}
			if (node.HasNode ("DockedVesselInfo")) {
				ConfigNode vi = node.GetNode ("DockedVesselInfo");
				vesselInfo = new DockedVesselInfo ();
				vesselInfo.Load (vi);
			}
		}

		public ELBuildControl (IBuilder builder)
		{
			this.builder = builder;
		}

		internal void OnStart ()
		{
			workNet = builder.vessel.FindVesselModuleImplementing<ELVesselWorkNet> ();
			GameEvents.onPartUnpack.Add (onPartUnpack);
			GameEvents.onVesselWasModified.Add (onVesselWasModified);
			GameEvents.onPartDie.Add (onPartDie);
			if (vesselInfo != null) {
				craftRoot = builder.vessel[vesselInfo.rootPartUId];
				if (craftRoot == null) {
					CleanupAfterRelease ();
				} else {
					HookGroundPartPickup ();
				}
			}
			PlaceCraftHull ();
			(builder as PartModule).StartCoroutine (WaitAndFindVesselResources ());
			SetPadMass ();
		}

		public void PlaceCraftHull ()
		{
			if (craftHull != null && (ELSettings.ShowCraftHull || ELSettings.ShowProceduralShip)) {
				if (craftHullObject == null) {
					if (!craftHull.HasMeshes && !craftHull.LoadHull (savesPath)) {
						craftHull.MakeBoxHull ();
					}
					craftHullObject = craftHull.CreateHull (craftName+":hull");
				}
				craftHullObject.transform.SetParent (null);
				craftHull.RestoreTransform (craftHullObject.transform);
				var sourceRotation = craftHullObject.transform.rotation;
				craftHull.PlaceHull (builder, craftHullObject);

				// Cache only the original quickhull MeshRenderers BEFORE attaching the procedural skeleton child!
				if (buildSkeleton == null) cachedHullRenderers = craftHullObject.GetComponentsInChildren<MeshRenderer> ();
				lastHullVisible = !lastHullVisible; // force refresh

				buildHologram = craftHullObject.GetComponent<ELBuildHologram> ()
					?? craftHullObject.AddComponent<ELBuildHologram> ();
				if (craftHull.Bounds != null) {
					try {
						Vector3 lmin = craftHull.Bounds.min - craftHull.BoundsOrigin;
						Vector3 lmax = craftHull.Bounds.max - craftHull.BoundsOrigin;
						buildHologram.Configure (lmin, lmax, envelopeReport);

						if (buildSkeleton == null) {
							var skelGo = new GameObject ("EL_ProceduralSkeleton");
							skelGo.transform.SetParent (craftHullObject.transform, false);
							skelGo.layer = craftHullObject.layer;
							buildSkeleton = skelGo.AddComponent<ELProceduralShipSkeleton> ();
						}
						// The construction envelope is measured in editor axes. Remove
						// root-part tilt but retain the selected pad yaw on the OA-5.
						var dock = builder as ELLaunchpad;
						if (dock != null && dock.SpawnTransform == "KWBuildOrigin") {
							var origin = dock.part.FindModelTransform (dock.SpawnTransform);
							if (origin != null) {
								var frame = buildSkeleton.transform;
								frame.localRotation = Quaternion.Inverse (sourceRotation);
								frame.position = origin.position - frame.TransformVector (Vector3.up * lmin.y);
								// A temporary shoe seats on both the detailed and distant square platen.
								buildSkeleton.FixtureDepth = 0.28f;
							}
						}
						buildSkeleton.Configure (lmin, lmax, craftName);
						bool showSkel = ELSettings.ShowProceduralShip
							&& (state == State.Building || state == State.Canceling || state == State.Complete || state == State.Dewarping);
						buildSkeleton.gameObject.SetActive (showSkel);
						if (showSkel) {
							buildSkeleton.UpdateConstruction (BuildProgress, state == State.Building && !paused, 0f);
						}
						buildHologram.UpdatePreview (BuildProgress, state == State.Building && !paused, 0f, showSkel, IsBuildGuideEnabled);
					} catch (Exception ex) {
						Debug.LogError ($"[EL Realism] Failed to initialize build preview/skeleton: {ex}");
					}
				}
				UpdateHullMaterialProgress ();
			}
		}

		void DestroyCraftHullVisuals ()
		{
			buildHologram = null;
			buildSkeleton = null;
			cachedHullRenderers = null;
			if (craftHullObject != null) {
				UnityEngine.Object.Destroy (craftHullObject);
				craftHullObject = null;
			}
		}

		void DestroyCraftHull ()
		{
			DestroyCraftHullVisuals ();
			envelopeReport = null;
			if (craftHull != null) {
				craftHull.Destroy();
				craftHull = null;
			}
		}

		internal void OnDestroy ()
		{
			ClearRealismState ();
			GameEvents.onPartUnpack.Remove (onPartUnpack);
			GameEvents.onVesselWasModified.Remove (onVesselWasModified);
			GameEvents.onPartDie.Remove (onPartDie);
			DestroyCraftHull ();
		}

		IEnumerator WaitAndStopCoroutines (MonoBehaviour behavior)
		{
			yield return null;
			behavior.StopAllCoroutines ();
		}

		void onPartUnpack (Part p)
		{
			if (p != builder.part) {
				return;
			}
			if (groundPartModule != null) {
				var b = builder as PartModule;
				b.StartCoroutine (WaitAndStopCoroutines (groundPartModule));
			}
		}

		public void OnRename (string oldName)
		{
			onPadRenamed.Fire (this, oldName, builder.Name);
		}

		void CleanupAfterRelease ()
		{
			ClearRealismState ();
			UmbilicalPumping = false;
			IsRefitBuild = false;
			RefitReusedTonnes = 0;
			craftRoot = null;
			groundPartModule = null;
			vesselInfo = null;
			builtStuff = null;	// ensure pad mass gets reset
			SetPadMass ();
			if (craftConfig != null) {
				DestroyCraftHullVisuals ();
				state = State.Planning;
				PlaceCraftHull ();
			} else {
				envelopeReport = null;
				state = State.Idle;
				DestroyCraftHull ();
			}
		}

		IEnumerator WaitAndSwitchVessel (Vessel vessel)
		{
			for (int count = 15; count-- > 0; ) {
				yield return null;
			}
			FlightGlobals.ForceSetActiveVessel (vessel);
		}

		IEnumerator ApplySoftReleaseImpulse (Vessel releasedVessel, Vessel stationVessel, Vector3 ejectDir, float deltaV)
		{
			yield return new WaitForFixedUpdate ();
			yield return new WaitForFixedUpdate ();
			if (releasedVessel == null || releasedVessel.packed || deltaV <= 0.001f) yield break;
			Vector3 impulse = ejectDir.normalized * deltaV;
			releasedVessel.ChangeWorldVelocity (impulse);
			if (stationVessel != null && !stationVessel.LandedOrSplashed && !stationVessel.packed) {
				double mCraft = releasedVessel.GetTotalMass ();
				double mStation = Math.Max (0.1, stationVessel.GetTotalMass ());
				double ratio = Math.Min (0.5, mCraft / mStation);
				stationVessel.ChangeWorldVelocity (-impulse * (float)ratio);
			}
		}

		public void ReleaseVessel (bool switchVessel = true)
		{
			UmbilicalPumping = false;
			if (!ELSettings.RealtimeUmbilicalTransfer) {
				TransferResources ();
			}

			var pad = builder as ELLaunchpad;
			float softDv = pad != null ? pad.SoftReleaseImpulse : 0f;
			Vector3 ejectDir = pad != null && pad.LaunchTransform != null
				? pad.LaunchTransform.up
				: builder.part.transform.up;
			Vessel stationVessel = builder.vessel;

			craftRoot.Undock (vesselInfo);
			var vesselCount = FlightGlobals.Vessels.Count;
			Vessel vsl = FlightGlobals.Vessels[vesselCount - 1];

			if (softDv > 0.005f && stationVessel != null && !stationVessel.LandedOrSplashed) {
				(builder as PartModule).StartCoroutine (ApplySoftReleaseImpulse (vsl, stationVessel, ejectDir, softDv));
			}

			if (switchVessel) {
				(builder as PartModule).StartCoroutine (WaitAndSwitchVessel (vsl));
			}
			vsl.StartCoroutine (FixAirstreamShielding (vsl));

			CleanupAfterRelease ();
		}

		bool InitializeB9Wings (Vessel v)
		{
			bool called = false;
			for (int i = 0; i < v.parts.Count; i++) {
				Part p = v.parts[i];
				PartModule moduleB9W;
				if (p.Modules.Contains ("WingProcedural")) {
					moduleB9W = p.Modules["WingProcedural"];
				} else {
					continue;
				}
				Type typeB9W = moduleB9W.GetType ();
				MethodInfo methodB9W = typeB9W.GetMethod ("CalculateAerodynamicValues");
				methodB9W.Invoke (moduleB9W, null);
				called = true;
			}
			return called;
		}

		bool InitializeFARSurfaces (Vessel v)
		{
			bool called = false;
			for (int i = 0; i < v.parts.Count; i++) {
				Part p = v.parts[i];
				PartModule moduleFAR;
				if (p.Modules.Contains ("FARControllableSurface")) {
					moduleFAR = p.Modules["FARControllableSurface"];
				} else if (p.Modules.Contains ("FARWingAerodynamicModel")) {
					moduleFAR = p.Modules["FARWingAerodynamicModel"];
				} else {
					continue;
				}
				Type typeFAR = moduleFAR.GetType ();
				MethodInfo methodFAR = typeFAR.GetMethod ("StartInitialization");
				methodFAR.Invoke (moduleFAR, null);
				called = true;
			}
			return called;
		}

		void SanitizePart(Part part) {
			// Remove module that triggers OrbitDriver and cause temporary vessel being despawned due to illegal orbit parameters
			if (part.Modules.Contains("kOSProcessor")) {
				var kos = part.Modules["kOSProcessor"];
				if (kos != null) {
					part.Modules.Remove(kos);
				}
			}
		}

		void RemoveFX(Part part)
		{
			for (int i = part.fxGroups.Count; i-- > 0; ) {
				var group = part.fxGroups[i];
				for (int j = group.fxEmittersNewSystem.Count; j-- > 0; ) {
					var psys = group.fxEmittersNewSystem[j];
					if (psys && psys.gameObject) {
						UnityEngine.Object.Destroy (psys.gameObject);
					}
				}
				group.fxEmittersNewSystem.Clear();
				for (int j = group.lights.Count; j-- > 0; ) {
					var light = group.lights[j];
					if (light && light.gameObject) {
						UnityEngine.Object.Destroy (light.gameObject);
					}
				}
				group.lights.Clear();
				if (group.sfx) {
					UnityEngine.Object.Destroy (group.sfx);
					group.sfx = null;
				}
				if (group.audio) {
					UnityEngine.Object.Destroy (group.audio);
					group.audio = null;
				}
			}
		}

		public CostReport getBuildCost (ConfigNode craft, string craftText = null)
		{
			lockedParts = false;
			ShipConstruct ship = new ShipConstruct ();
			if (!ship.LoadShip (craft)) {
				lockedParts = true;
				return null;
			}
			if (ship.vesselDeltaV != null) {
				// The delta-v module is not needed. It has its own gameObject
				// for ShipConstruct.
				UnityEngine.Object.Destroy (ship.vesselDeltaV.gameObject);
				ship.vesselDeltaV = null;
			}
			if (!ship.shipPartsUnlocked) {
				lockedParts = true;
			}
			GameObject ro = ship.parts[0].localRoot.gameObject;
			var od = ro.GetComponent<OrbitDriver> () ?? ro.AddComponent<OrbitDriver> ();
			od.orbit = new Orbit(builder.vessel.orbit);

			//EL_Utils.dumpxform (ro.transform, true);
			Vessel craftVessel = ro.AddComponent<Vessel>();
			craftVessel.vesselName = "EL craftVessel - " + craft.GetValue ("ship");
			craftVessel.Initialize (true);
			SetCraftOrbit (craftVessel, OrbitDriver.UpdateMode.IDLE);
			foreach (Part part in craftVessel.parts) {
				RemoveFX(part);
				SanitizePart(part);
				part.ModulesOnStart();
			}

			if (ELSettings.B9Wings_Present) {
				if (!InitializeB9Wings (craftVessel)
					&& ELSettings.FAR_Present) {
					InitializeFARSurfaces (craftVessel);
				}
			} else if (ELSettings.FAR_Present) {
				InitializeFARSurfaces (craftVessel);
			}

			BuildCost resources = new BuildCost ();
			double dryMass = 0.0;

			foreach (Part p in craftVessel.parts) {
				resources.addPart (p);
				dryMass += p.mass;
			}

			var rootPartForBounds = ship.parts[0].localRoot;
			var rootPos = rootPartForBounds.transform.position;
			Box vesselBox = GetVesselBox (ship);
			if (craftText != null) {
				envelopeReport = BuildEnvelopeReport.Evaluate (vesselBox, dryMass, ship.parts.Count, builder as ELLaunchpad);
			}

			if (craftText != null && ELSettings.ShowCraftHull) {
				Quickhull.dump_points = ELSettings.DebugCraftHull;
				Quickhull.points_path = savesPath;
				DestroyCraftHull ();
				craftHull = new CraftHull (craftText);
				craftHull.SetBox (vesselBox, rootPos);
				builder.SetShipTransform (rootPartForBounds.transform, rootPartForBounds);
				craftHull.SetTransform (rootPartForBounds.transform);
				if (ELSettings.DebugCraftHull
					|| !craftHull.LoadHull (savesPath)) {
					craftHull.BuildConvexHull (craftVessel);
					craftHull.SaveHull (savesPath);
				}
			}

			craftVessel.Die ();

			return resources.cost;
		}

		void onPartDie (Part p)
		{
			if (p == craftRoot) {
				CleanupAfterRelease ();
			}
		}

		void onVesselWasModified (Vessel v)
		{
			if (v == builder.vessel) {
				if (craftRoot != null && craftRoot.vessel != builder.vessel) {
					CleanupAfterRelease ();
				}
				(builder as PartModule).StartCoroutine (WaitAndFindVesselResources ());
			}
		}
	}

}
