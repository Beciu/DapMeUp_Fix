using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

[assembly: AssemblyTitle("DapMeUp_Fix")]
[assembly: AssemblyVersion("1.0.1.0")]

namespace DapMeUpFix;

// Fix for Dharsi's DapMeUp 1.0.1, shipped as a separate mod that needs the original installed.
// DapMeUp played the dap sound on whichever Character spawned last. Mushroom zombies and the
// Scoutmaster are Characters too, so the sound got bound to a zombie that the game later
// despawned, and from then on no dap played. This mod removes DapMeUp's Harmony patches and
// plays DapMeUp's own sounds on the local player instead. It contains none of DapMeUp's files.
[BepInPlugin(Id, Name, Version)]
[BepInDependency(DapMeUpId)]
public class DapMeUpFixPlugin : BaseUnityPlugin
{
	public const string Id = "beciu.dapmeup.fix";
	public const string Name = "DapMeUp_Fix";
	public const string Version = "1.0.1";
	public const string DapMeUpId = "com.dharsi.dapmeup";

	internal static ManualLogSource Log;
	internal static AudioClip[] Clips = Array.Empty<AudioClip>();

	private void Awake()
	{
		Log = Logger;
		if (!Chainloader.PluginInfos.TryGetValue(DapMeUpId, out PluginInfo dap))
		{
			Log.LogError("DapMeUp is not loaded, so there is nothing to fix.");
			return;
		}

		// BepInDependency makes BepInEx start DapMeUp first, so its patches are already applied.
		int removed = RemovePatchesFrom(FindAssembly(dap));
		LoadClips(Path.Combine(Path.GetDirectoryName(dap.Location), "assets"));
		new Harmony(Id).PatchAll(typeof(GraspPatch));
		Log.LogInfo($"{Name} {Version} loaded: removed {removed} DapMeUp patch(es), {Clips.Length} sound(s), DapMeUp {dap.Metadata.Version}");
	}

	private static Assembly FindAssembly(PluginInfo dap)
	{
		if (dap.Instance != null)
		{
			return dap.Instance.GetType().Assembly;
		}
		string location = Path.GetFullPath(dap.Location);
		return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a =>
			!a.IsDynamic && !string.IsNullOrEmpty(a.Location) &&
			string.Equals(Path.GetFullPath(a.Location), location, StringComparison.OrdinalIgnoreCase));
	}

	private int RemovePatchesFrom(Assembly assembly)
	{
		if (assembly == null)
		{
			Log.LogWarning("DapMeUp's assembly was not found; its patches stay in place.");
			return 0;
		}
		Harmony harmony = new Harmony(Id);
		int count = 0;
		foreach (MethodBase original in Harmony.GetAllPatchedMethods().ToList())
		{
			Patches info = Harmony.GetPatchInfo(original);
			if (info == null)
			{
				continue;
			}
			foreach (Patch patch in info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers).ToList())
			{
				if (patch.PatchMethod.DeclaringType?.Assembly == assembly)
				{
					harmony.Unpatch(original, patch.PatchMethod);
					Log.LogInfo($"Removed DapMeUp patch {patch.PatchMethod.DeclaringType.Name} on {original.DeclaringType?.Name}.{original.Name}");
					count++;
				}
			}
		}
		return count;
	}

	private void LoadClips(string folder)
	{
		if (!Directory.Exists(folder))
		{
			Log.LogError("DapMeUp's assets folder was not found: " + folder);
			return;
		}
		List<AudioClip> clips = new List<AudioClip>();
		foreach (string file in Directory.GetFiles(folder, "*.ogg"))
		{
			try
			{
				using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip("file://" + file, AudioType.OGGVORBIS);
				request.SendWebRequest();
				while (!request.isDone)
				{
				}
				if (request.result != UnityWebRequest.Result.Success)
				{
					Log.LogWarning("Skipped " + Path.GetFileName(file) + ": " + request.error);
					continue;
				}
				AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
				if (clip != null)
				{
					clips.Add(clip);
				}
			}
			catch (Exception ex)
			{
				Log.LogWarning("Skipped " + Path.GetFileName(file) + ": " + ex.Message);
			}
		}
		Clips = clips.ToArray();
	}

	[HarmonyPatch(typeof(GUIManager), "Grasp")]
	private static class GraspPatch
	{
		private static float lastErrorLogTime = -999f;

		private static void Postfix()
		{
			if (Clips.Length == 0)
			{
				return;
			}
			// A sound problem must never break the game's grab code.
			try
			{
				Character local = Character.localCharacter;
				if (local == null)
				{
					return;
				}
				// Unity objects need an explicit null check: ?? skips Unity's own null handling.
				DapSound sound = local.GetComponent<DapSound>();
				if (sound == null)
				{
					sound = local.gameObject.AddComponent<DapSound>();
					Log.LogInfo("Dap sound added to " + local.gameObject.name);
				}
				sound.Dap(local);
			}
			catch (Exception ex)
			{
				if (Time.unscaledTime - lastErrorLogTime > 5f)
				{
					lastErrorLogTime = Time.unscaledTime;
					Log.LogError("Dap failed: " + ex);
				}
			}
		}
	}
}

// Plays one dap per grab. GUIManager.Grasp fires every frame while a hand is held, so a new
// sound can only play after 1 second without grasping.
public class DapSound : MonoBehaviour
{
	private SFX_Instance sfx;
	private float sinceLastGrasp;
	private bool dapping;

	private void Awake()
	{
		sfx = ScriptableObject.CreateInstance<SFX_Instance>();
		sfx.clips = (AudioClip[])DapMeUpFixPlugin.Clips.Clone();
		sfx.settings = new SFX_Settings
		{
			volume = 0.5f,
			volume_Variation = 0.2f,
			pitch = 1f,
			pitch_Variation = 0.1f,
			spatialBlend = 1f,
			dopplerLevel = 1f,
			range = 150f,
			cooldown = 0.02f,
			maxInstances_NOT_IMPLEMENTED = 5
		};
	}

	private void Update()
	{
		if (dapping)
		{
			sinceLastGrasp += Time.deltaTime;
			if (sinceLastGrasp > 1f)
			{
				dapping = false;
			}
		}
	}

	public void Dap(Character character)
	{
		if (!dapping)
		{
			sfx.Play(character.Center);
		}
		dapping = true;
		sinceLastGrasp = 0f;
	}
}
