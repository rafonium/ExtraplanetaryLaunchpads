using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KodeUI;

[KSPAddon(KSPAddon.Startup.Instantly, false)]
public class KodeUI_Loader : MonoBehaviour
{
	public class Loader : LoadingSystem
	{
		public bool done;

		public override bool IsReady()
		{
			return done;
		}

		public override float ProgressFraction()
		{
			return 0f;
		}

		public override string ProgressTitle()
		{
			return "KodeUI Resources";
		}

		private IEnumerator Load()
		{
			yield return StartCoroutine(SpriteLoader.LoadSprites());
			yield return StartCoroutine(ImageLoader.LoadImages());
			yield return StartCoroutine(Skin.LoadSkins());
			done = true;
		}

		public override void StartLoad()
		{
			done = false;
			StartCoroutine(Load());
		}
	}

	private void Awake()
	{
		List<LoadingSystem> loaders = LoadingScreen.Instance.loaders;
		if (loaders == null)
		{
			return;
		}
		for (int i = 0; i < loaders.Count; i++)
		{
			if (loaders[i] is Loader)
			{
				(loaders[i] as Loader).done = false;
				return;
			}
		}
		for (int j = 0; j < loaders.Count; j++)
		{
			if (loaders[j] is PartLoader)
			{
				Loader item = new GameObject("KodeUI_Loader").AddComponent<Loader>();
				loaders.Insert(j + 1, item);
				break;
			}
		}
	}
}
