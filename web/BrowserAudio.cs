#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

// From Redline Wars (https://github.com/Randynamic/redlinewars), GPL-3.0-or-later.

using System;
using System.Runtime.InteropServices.JavaScript;

namespace OpenRA.Web
{
	public static partial class BrowserAudio
	{
		[JSImport("init", "audio")]
		internal static partial void Init();

		[JSImport("createBuffer", "audio")]
		internal static partial int CreateBuffer(
			int channels,
			int sampleBits,
			int sampleRate,
			[JSMarshalAs<JSType.MemoryView>] Span<byte> data);

		[JSImport("deleteBuffer", "audio")]
		internal static partial void DeleteBuffer(int buffer);

		[JSImport("play", "audio")]
		internal static partial int Play(
			int buffer,
			bool looping,
			bool relative,
			float x,
			float y,
			float z,
			float volume,
			bool deferUntilUnlock);

		[JSImport("deleteSound", "audio")]
		internal static partial void DeleteSound(int sound);

		[JSImport("pauseSound", "audio")]
		internal static partial void PauseSound(int sound, bool paused);

		[JSImport("pauseAll", "audio")]
		internal static partial void PauseAll(bool paused);

		[JSImport("stopSound", "audio")]
		internal static partial void StopSound(int sound);

		[JSImport("stopAll", "audio")]
		internal static partial void StopAll();

		[JSImport("setLooping", "audio")]
		internal static partial void SetLooping(int sound, bool looping);

		[JSImport("setSoundPosition", "audio")]
		internal static partial void SetSoundPosition(int sound, float x, float y, float z);

		[JSImport("getSoundVolume", "audio")]
		internal static partial float GetSoundVolume(int sound);

		[JSImport("setSoundVolume", "audio")]
		internal static partial void SetSoundVolume(int sound, float volume);

		[JSImport("getSeek", "audio")]
		internal static partial float GetSeek(int sound);

		[JSImport("isComplete", "audio")]
		internal static partial bool IsComplete(int sound);

		[JSImport("drainCompleted", "audio")]
		internal static partial int DrainCompleted([JSMarshalAs<JSType.MemoryView>] Span<int> sounds);

		[JSImport("setListener", "audio")]
		internal static partial void SetListener(float x, float y, float z);

		[JSImport("setMasterVolume", "audio")]
		internal static partial void SetMasterVolume(float volume);

		[JSImport("dispose", "audio")]
		internal static partial void Dispose();
	}
}
