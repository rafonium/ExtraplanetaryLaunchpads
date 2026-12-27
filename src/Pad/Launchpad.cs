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
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using KSP.IO;

namespace ExtraplanetaryLaunchpads {

	public class ELLaunchpad : PartModule, IModuleInfo, IPartMassModifier, ELBuildControl.IBuilder, ELControlInterface, ELWorkSink, ELRenameDialog.IRenamable
	{
		[KSPField (isPersistant = false)]
		public float SpawnHeightOffset = 0.0f;
		[KSPField (isPersistant = false)]
		public float FinalizeHeightOffset = 0.0f;
		[KSPField (isPersistant = false)]
		public string SpawnTransform;
		[KSPField (isPersistant = true, guiActive = true, guiName = "Pad name")]
		public string PadName = "";
		string oldName = "";

		[KSPField] public float EVARange = 0;

		[KSPField (isPersistant = true)]
		public bool Operational = true;

		// Realism & Drydock Physical Limits (0 = unlimited for backward compatibility)
		[KSPField (isPersistant = false)]
		public float MaxBuildDiameter = 0f;
		[KSPField (isPersistant = false)]
		public float MaxBuildLength = 0f;
		[KSPField (isPersistant = false)]
		public float MaxBuildMass = 0f;
		[KSPField (isPersistant = false)]
		public bool OrbitalDrydock = false;
		[KSPField (isPersistant = false)]
		public float UmbilicalTransferRate = 2.5f;
		[KSPField (isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Release Impulse", guiFormat = "F2", guiUnits = " m/s")]
		[UI_FloatRange (minValue = 0f, maxValue = 1.5f, stepIncrement = 0.05f, scene = UI_Scene.All)]
		public float SoftReleaseImpulse = 0.20f;
		[KSPField (isPersistant = true, guiActive = true, guiName = "Build Guide")]
		[UI_Toggle (disabledText = "Hidden", enabledText = "Visible", scene = UI_Scene.Flight)]
		public bool ShowBuildGuide = true;

		public float spawnOffset = 0;
		Transform launchTransform;
		double craft_mass;

		public int rotationIndex { get; private set; }

		static Quaternion []rotations = {
			new Quaternion(0, 0, 0, 1),
			new Quaternion(0, -0.707106781f, 0, 0.707106781f),
			new Quaternion(0, 1, 0, 0),
			new Quaternion(0, 0.707106781f, 0, 0.707106781f),
		};

		public override string GetInfo ()
		{
			var sb = new System.Text.StringBuilder ("Extraplanetary Launchpad");
			if (MaxBuildDiameter > 0f) {
				sb.AppendFormat ("\nMax Build Diameter: {0:F1} m", MaxBuildDiameter);
			}
			if (MaxBuildLength > 0f) {
				sb.AppendFormat ("\nMax Build Length: {0:F1} m", MaxBuildLength);
			}
			if (MaxBuildMass > 0f) {
				sb.AppendFormat ("\nMax Build Dry Mass: {0:F1} t", MaxBuildMass);
			}
			if (OrbitalDrydock) {
				sb.Append ("\nOrbital Drydock: +15% microgravity efficiency");
			}
			sb.AppendFormat ("\nUmbilical Pump Rate: {0:F1} t/s", UmbilicalTransferRate);
			return sb.ToString ();
		}

		public string GetPrimaryField ()
		{
			return null;
		}

		public string GetModuleTitle ()
		{
			return "EL Launchpad";
		}

		public Callback<Rect> GetDrawModulePanelCallback ()
		{
			return null;
		}

		public Transform LaunchTransform
		{
			get {
				if (launchTransform == null && !string.IsNullOrEmpty (SpawnTransform)) {
					launchTransform = part.FindModelTransform (SpawnTransform);
				}
				if (launchTransform == null) {
					launchTransform = part.FindModelTransform ("EL launch pos");
				}
				return launchTransform;
			}
		}

		public bool canBuild
		{
			get {
				if (!canOperate) {
					return false;
				}
				if (ELSettings.EnforceBuildEnvelope && control != null
					&& control.envelopeReport != null && !control.envelopeReport.Fits) {
					return false;
				}
				return true;
			}
		}

		public bool capture
		{
			get {
				return true;
			}
		}

		public ELBuildControl control
		{
			get;
			private set;
		}

		public new Vessel vessel
		{
			get {
				return base.vessel;
			}
		}

		public new Part part
		{
			get {
				return base.part;
			}
		}

		public string Name
		{
			get {
				return PadName;
			}
			set {
				PadName = value;
			}
		}

		public string LandedAt { get { return ""; } }
		public string LaunchedFrom { get { return ""; } }

		public uint ID { get { return part.flightID; } }

		public int RotateLeft ()
		{
			if (++rotationIndex > 3) {
				rotationIndex = 0;
			}
			control.PlaceCraftHull ();
			return rotationIndex;
		}

		public int RotateRight ()
		{
			if (--rotationIndex < 0) {
				rotationIndex = 3;
			}
			control.PlaceCraftHull ();
			return rotationIndex;
		}

		public void Highlight (bool on)
		{
			if (on) {
				part.SetHighlightColor (XKCDColors.LightSeaGreen);
				part.SetHighlight (true, false);
			} else {
				part.SetHighlightDefault ();
			}
		}

		public bool isBusy
		{
			get {
				return control.state > ELBuildControl.State.Planning;
			}
		}

		public bool canOperate
		{
			get { return Operational; }
			set { Operational = value; }
		}

		public void SetCraftMass (double mass)
		{
			craft_mass = mass;
		}

		public float GetModuleMass (float defaultMass, ModifierStagingSituation sit)
		{
			return (float) craft_mass;
		}

		public ModifierChangeWhen GetModuleMassChangeWhen ()
		{
			return ModifierChangeWhen.CONSTANTLY;
		}

		public void SetShipTransform (Transform shipTransform, Part rootPart)
		{
		}

		Quaternion relativeRotaion;
		Vector3 relativePosition;

		public Transform PlaceShip (Transform shipTransform, Box vessel_bounds)
		{
			if (SpawnTransform != "") {
				launchTransform = part.FindModelTransform (SpawnTransform);
				//Debug.Log (String.Format ("[EL] launchTransform:{0}:{1}",
				//						  launchTransform, SpawnTransform));
			}
			if (launchTransform == null) {
				launchTransform = part.FindModelTransform ("EL launch pos");
			}
			if (launchTransform == null) {
				Vector3 offset = Vector3.up * (SpawnHeightOffset + spawnOffset);
				Transform t = part.partTransform.Find("model");
				GameObject launchPos = new GameObject ("EL launch pos");
				launchPos.transform.SetParent (t, false);;
				launchPos.transform.localPosition = offset;
				launchTransform = launchPos.transform;
				//Debug.Log (String.Format ("[EL] launchPos {0}",
				//						  launchTransform));
			}

			float height = shipTransform.position.y - vessel_bounds.min.y;
			relativeRotaion = rotations[rotationIndex] * shipTransform.rotation;
			relativePosition = new Vector3 (0, height, 0);
			Quaternion rot = launchTransform.rotation * relativeRotaion;
			Vector3 pos = launchTransform.TransformPoint (relativePosition);
			shipTransform.rotation = rot;
			shipTransform.position = pos;
			return launchTransform;
		}

		public void RepositionShip (Vessel ship)
		{
			Quaternion rot = launchTransform.rotation * relativeRotaion;
			Vector3 pos = launchTransform.TransformPoint (relativePosition);
			ship.SetRotation (rot, false);
			ship.SetPosition (pos, true);
		}

		// Re-measure active colliders along launchTransform.up after all part modules
		// (B9PartSwitch, ModulePartVariants, TweakScale, shrouds) finish starting so
		// inactive variant colliders and world-AABB padding cannot leave the vessel floating.
		public bool ReseatCraft (Vessel ship)
		{
			if (ship == null || launchTransform == null || ship.parts == null) {
				return false;
			}
			Vector3 origin = launchTransform.position;
			Vector3 upVec = launchTransform.TransformVector (Vector3.up);
			float axisScale = upVec.magnitude;
			if (axisScale < 1e-4f) {
				return false;
			}
			Vector3 up = upVec / axisScale;

			float minProj = float.PositiveInfinity;
			bool found = false;

			for (int i = 0; i < ship.parts.Count; i++) {
				Part p = ship.parts[i];
				if (p == null) continue;
				Transform model = p.transform.Find ("model");
				if (model == null) continue;
				Collider[] cols = model.GetComponentsInChildren<Collider> (false);
				for (int j = 0; j < cols.Length; j++) {
					Collider col = cols[j];
					if (col == null || !col.enabled || col.isTrigger || col.GetType ().Name == "WheelCollider") continue;
					int layer = col.gameObject.layer;
					if (layer == 21 || layer == 2 || layer == 1) continue;

					Matrix4x4 l2w = col.transform.localToWorldMatrix;
					// dot(M * q + t - origin, up) = dot(q, M^T * up) + dot(t - origin, up)
					Vector3 n = new Vector3 (
						l2w.m00 * up.x + l2w.m10 * up.y + l2w.m20 * up.z,
						l2w.m01 * up.x + l2w.m11 * up.y + l2w.m21 * up.z,
						l2w.m02 * up.x + l2w.m12 * up.y + l2w.m22 * up.z
					);
					float tProj = Vector3.Dot (new Vector3 (l2w.m03, l2w.m13, l2w.m23) - origin, up);
					float localMin;

					if (col is BoxCollider bc) {
						Vector3 c = bc.center;
						Vector3 e = bc.size * 0.5f;
						localMin = Vector3.Dot (c, n) - (Mathf.Abs (e.x * n.x) + Mathf.Abs (e.y * n.y) + Mathf.Abs (e.z * n.z));
					} else if (col is SphereCollider sc) {
						localMin = Vector3.Dot (sc.center, n) - sc.radius * n.magnitude;
					} else if (col is CapsuleCollider cc) {
						float halfSeg = Mathf.Max (0f, cc.height * 0.5f - cc.radius);
						float axisDot = cc.direction == 0 ? n.x : (cc.direction == 1 ? n.y : n.z);
						localMin = Vector3.Dot (cc.center, n) - halfSeg * Mathf.Abs (axisDot) - cc.radius * n.magnitude;
					} else if (col is MeshCollider mc) {
						Mesh mesh = mc.sharedMesh;
						if (mesh == null) continue;
						if (mesh.isReadable) {
							Vector3[] verts = mesh.vertices;
							if (verts == null || verts.Length == 0) continue;
							localMin = float.PositiveInfinity;
							for (int k = 0; k < verts.Length; k++) {
								float d = verts[k].x * n.x + verts[k].y * n.y + verts[k].z * n.z;
								if (d < localMin) localMin = d;
							}
						} else {
							Bounds mb = mesh.bounds;
							Vector3 c = mb.center;
							Vector3 e = mb.extents;
							localMin = Vector3.Dot (c, n) - (Mathf.Abs (e.x * n.x) + Mathf.Abs (e.y * n.y) + Mathf.Abs (e.z * n.z));
						}
					} else {
						Bounds wb = col.bounds;
						if (wb.size == Vector3.zero) continue;
						Vector3 c = wb.center - origin;
						Vector3 e = wb.extents;
						float worldMin = Vector3.Dot (c, up) - (Mathf.Abs (e.x * up.x) + Mathf.Abs (e.y * up.y) + Mathf.Abs (e.z * up.z));
						if (worldMin < minProj) {
							minProj = worldMin;
							found = true;
						}
						continue;
					}

					float proj = tProj + localMin;
					if (proj < minProj) {
						minProj = proj;
						found = true;
					}
				}
			}

			if (!found) {
				return false;
			}

			// Keelworks pads place KWBuildOrigin 0.22 m above the platen rim (0.28 m above
			// the recessed bed) to accommodate the temporary procedural skeleton cradle.
			// Seat the finalized vessel 25 mm above the rim to stay flush without PhysX overlap.
			float targetLocal = (SpawnTransform == "KWBuildOrigin" && FinalizeHeightOffset == 0f)
				? -0.195f
				: FinalizeHeightOffset;
			float targetWorld = targetLocal * axisScale;
			float deltaWorld = minProj - targetWorld;
			if (Mathf.Abs (deltaWorld) < 0.002f) {
				return false;
			}

			relativePosition.y -= deltaWorld / axisScale;
			Debug.Log ($"[EL] ReseatCraft '{ship.vesselName}': minProj={minProj:F3}m target={targetWorld:F3}m shift={-deltaWorld:F3}m");
			return true;
		}

		public void PostBuild (Vessel craftVessel)
		{
		}

		public override void OnSave (ConfigNode node)
		{
			control.Save (node);
		}

		public override void OnLoad (ConfigNode node)
		{
			control.Load (node);
		}

		public override void OnAwake ()
		{
			control = new ELBuildControl (this);
		}

		public override void OnStart (PartModule.StartState state)
		{
			if (state == PartModule.StartState.None
				|| state == PartModule.StartState.Editor) {
				return;
			}
			if (EVARange > 0) {
				EL_Utils.SetupEVAEvent (Events["ShowRenameUI"], EVARange);
			}
			control.OnStart ();
			UpdateMenus (false);
		}

		void Update ()
		{
			if (HighLogic.LoadedSceneIsFlight && control != null) {
				if (control.state == ELBuildControl.State.Idle
					&& control.buildSkeleton == null
					&& control.buildHologram == null
					&& control.LastBuildHeatKW <= 0f) {
					return;
				}
				control.TickVisualAndRealism (Time.deltaTime);
			}
		}

		void OnDestroy ()
		{
			if (control != null) {
				control.OnDestroy ();
			}
		}

		[KSPEvent (guiActive = true, guiName = "Hide UI", active = false)]
		public void HideUI ()
		{
			ELWindowManager.HideBuildWindow ();
		}

		[KSPEvent (guiActive = true, guiName = "Show UI", active = false)]
		public void ShowUI ()
		{
			ELWindowManager.ShowBuildWindow (control);
		}

		[KSPEvent (guiActive = true, guiActiveEditor = true,
				   guiName = "Rename", active = true)]
		public void ShowRenameUI ()
		{
			oldName = PadName;
			ELRenameDialog.OpenDialog (ELLocalization.RenameLaunchpad, this);
		}

		public void UpdateMenus (bool visible)
		{
			Events["HideUI"].active = visible;
			Events["ShowUI"].active = !visible;
		}

		public void DoWork (double kerbalHours)
		{
			control.DoWork (kerbalHours);
		}

		public bool isActive
		{
			get {
				return control.isActive;
			}
		}

		public ELVesselWorkNet workNet
		{
			get {
				return control.workNet;
			}
			set {
				control.workNet = value;
			}
		}

		public bool ready { get { return control.ready; } }

		public double CalculateWork ()
		{
			return control.CalculateWork();
		}

		public void OnRename ()
		{
			control.OnRename (oldName);
		}

		void OnCollisionStay (Collision collision)
		{
			// force any vessels landed on the pad to share the same situation
			// works around a bug in KSP that sometimes glitches the landed
			// vessel to not-landed
			Part p = FlightGlobals.GetPartUpwardsCached (collision.collider.gameObject);
			if (p != null) {
				if (vessel.LandedOrSplashed) {
					p.vessel.Landed = vessel.Landed;
					p.vessel.Splashed = vessel.Splashed;
					p.vessel.SetLandedAt (vessel.landedAt, null, vessel.displaylandedAt);
				}
			}
		}
	}
}
