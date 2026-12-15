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

using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices.JavaScript;
using OpenRA.Mods.Cnc.FileSystem;
using OpenRA.Network;
using OpenRA.Support;
using OpenRA.Traits;

namespace OpenRA.Web
{
	public static partial class Program
	{
		const string EngineDir = "/openra";
		const string SupportDir = "/support";

		const string HostName = "the-host";

		static void Main() { }

		static int Unpack(byte[] zip, string folder)
		{
			using var archive = new ZipArchive(new MemoryStream(zip));
			var count = 0;
			foreach (var entry in archive.Entries)
			{
				if (entry.FullName.EndsWith('/') || entry.FullName.Contains(".."))
					continue;

				var path = Path.Combine(folder, entry.FullName);
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				using var from = entry.Open();
				using var to = File.Create(path);
				from.CopyTo(to);
				count++;
			}

			return count;
		}

		/// <summary>OpenRA's own files: rules, maps, interface art.</summary>
		[JSExport]
		internal static int AddEngineFiles(byte[] zip) { return Unpack(zip, EngineDir); }

		/// <summary>The original game's files, as OpenRA's quick install has them.</summary>
		[JSExport]
		internal static int AddGameFiles(byte[] zip, string folder) { return Unpack(zip, SupportDir + "/Content/" + folder); }

		/// <summary>The original game's music. Before Start, or at any time after it: then it plays from the next match.</summary>
		[JSExport]
		internal static void AddMusic(byte[] mix, string folder)
		{
			var path = $"{SupportDir}/Content/{folder}/scores.mix";
			var mounted = File.Exists(path);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			if (mounted)
				return;

			File.WriteAllBytes(path, mix);
			(Game.ModData?.DefaultFileSystem as OpenRA.FileSystem.FileSystem)?.Mount("content|scores.mix");
		}

		/// <summary>Where a file is inside a mix, worked out from the mix's first part: offset and length, or nothing.</summary>
		[JSExport]
		[return: JSMarshalAs<JSType.Array<JSType.Number>>]
		internal static double[] FindInMix(byte[] start, string filename)
		{
			return MixLoader.MixFile.TryFind(new MemoryStream(start), filename, out var offset, out var length) ? [offset, length] : [];
		}

		[JSImport("manageContent", "page")]
		static partial void ManageContent();

		[JSExport]
		internal static void Start(string mod, bool canAddMusic, string[] args)
		{
			Directory.CreateDirectory(SupportDir);
			Game.PlatformFactory = () => new WebPlatform();

			Game.ManageWebContent = canAddMusic ? ManageContent : null;

			// The host is always peer 0 to a guest
			Game.LinkFactory = target => target.ToString().StartsWith(HostName) ? WebLink.Open(0) : null;
			Game.InitializeForFrames(["Game.Mod=" + mod, "Engine.EngineDir=" + EngineDir, "Engine.SupportDir=" + SupportDir,
				// Nothing is sent to or fetched from OpenRA's servers
				"Debug.SendSystemInformation=False", "Debug.SystemInformationVersionPrompt=1000", "Debug.CheckVersion=False", "Game.FetchNews=False",
				"Server.DiscoverNatDevices=False", "Server.AdvertiseOnline=False", "Server.AdvertiseOnLocalNetwork=False",
				"Server.QueryMapRepository=False", "Server.EnableGeoIP=False", .. args]);
		}

		[JSExport]
		internal static bool Frame(bool visible) { return Game.RunFrame(visible); }

		/// <summary>The page has changed the canvas's size, which also cleared it: call Frame straight after.</summary>
		[JSExport]
		internal static void Resized() { Game.ResizeWindow(WebWindow.Resize); }

		[JSExport]
		internal static void Input(int type, int a, int b, int c, int d) { WebWindow.AddInput(type, a, b, c, d); }

		/// <summary>Whether this browser has a multiplayer lobby open (1), a match running (2) or neither (0).</summary>
		[JSExport]
		internal static int Hosting() { return Game.HostingLobby ? 1 : Game.HostingMatch ? 2 : 0; }

		/// <summary>Host: a player wants to come in. False if there is no lobby open.</summary>
		[JSExport]
		internal static bool PeerJoined(int id)
		{
			if (!Game.HostingLobby)
				return false;

			return Game.AddRemoteClient(WebLink.Open(id));
		}

		[JSExport]
		internal static void PeerData(int id, byte[] data) { WebLink.Received(id, data); }

		[JSExport]
		internal static void PeerLeft(int id) { WebLink.Ended(id); }

		/// <summary>Guest: go to the host's lobby. False if the player is in the middle of something else.</summary>
		[JSExport]
		internal static bool JoinHost()
		{
			if (Game.WebWorld == null || Game.WebWorld.Type != WorldType.Shellmap || Game.InLobby)
				return false;

			Game.RunAfterTick(() => Game.RemoteDirectConnect(new ConnectionTarget(HostName, 1)));
			return true;
		}

		[JSExport]
		internal static string ReadSettings()
		{
			var path = SupportDir + "/settings.yaml";
			return File.Exists(path) ? File.ReadAllText(path) : "";
		}

		[JSExport]
		internal static void WriteSettings(string text)
		{
			Directory.CreateDirectory(SupportDir);
			File.WriteAllText(SupportDir + "/settings.yaml", text);
		}

		/// <summary>Average milliseconds from the engine's own counters, for measuring speed.</summary>
		[JSExport]
		internal static string Stats()
		{
			var s = "";
			foreach (var (name, item) in PerfHistory.Items)
				s += $"{name}={item.Average(100):F2} ";

			var world = Game.WebWorld;
			if (world != null)
				s += $"actors={world.Actors.Count()} tick={world.WorldTick} map={world.Map.Title} players={world.Players.Length}";

			return s + $" heap={GC.GetTotalMemory(false) >> 20}MB gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)}";
		}

		/// <summary>For testing: starts a game at once, with a bot in every other place.</summary>
		[JSExport]
		internal static string Skirmish(string mapTitle, string bot, bool watch)
		{
			var map = Game.ModData.MapCache.First(m => m.Status == MapStatus.Available && m.Title == mapTitle);
			var slots = map.Players.Players.Where(p => p.Value.Playable).Select(p => p.Key).ToList();
			var orders = slots.Skip(watch ? 0 : 1).Select(s => Order.Command($"slot_bot {s} 0 {bot}")).ToList();
			if (watch)
			{
				orders.Insert(0, Order.Command("spectate"));
				orders.Add(Order.Command("option fog False"));
			}

			orders.Add(Order.Command($"state {Session.ClientState.Ready}"));
			Game.CreateAndStartLocalServer(map.Uid, orders);
			return $"{map.Title}: {slots.Count} places, {map.Bounds.Width}x{map.Bounds.Height}";
		}

		[JSExport]
		internal static string Maps()
		{
			return string.Join("\n", Game.ModData.MapCache.Where(m => m.Status == MapStatus.Available && m.Visibility.HasFlag(MapVisibility.Lobby))
				.Select(m => $"{m.Title}|{m.PlayerCount}|{m.Bounds.Width}x{m.Bounds.Height}"));
		}

		[JSExport]
		internal static void ClockSpeed(double speed) { Game.SetClockSpeed(speed); }

		/// <summary>Ticks, ms in them, the worst, frames drawn, ms in them, units and buildings; counted since the last call.</summary>
		[JSExport]
		[return: JSMarshalAs<JSType.Array<JSType.Number>>]
		internal static double[] Speed()
		{
			double[] r = [Game.Ticks, Game.TickTime, Game.WorstTick, Game.Draws, Game.DrawTime, Game.WebWorld?.Actors.Count() ?? 0, Game.WebWorld?.WorldTick ?? 0];
			Game.Ticks = Game.Draws = 0;
			Game.TickTime = Game.DrawTime = Game.WorstTick = 0;
			return r;
		}

		/// <summary>For testing: what the lobby's buttons send, such as "state Ready" or "startgame".</summary>
		[JSExport]
		internal static void Command(string command) { Game.IssueCommand(command); }

		/// <summary>For testing: world tick, its fingerprint (all players must agree on it), out of sync, players left.</summary>
		[JSExport]
		internal static string SyncState()
		{
			var w = Game.WebWorld;
			return w == null ? "" : $"{w.Type} {w.WorldTick} {w.SyncHash():X8} {Game.OutOfSync} {w.Players.Where(p => p.Playable).Select(p => $"{p.PlayerName}:{p.WinState}:{p.IsBot}").JoinWith(",")}";
		}

		/// <summary>For testing: the track that is playing.</summary>
		[JSExport]
		internal static string Music() { return Game.Sound.MusicPlaying ? Game.Sound.CurrentMusic.Title : ""; }

		[JSExport]
		internal static string ReadLog(string name)
		{
			var path = SupportDir + "/Logs/" + name + ".log";
			return File.Exists(path) ? File.ReadAllText(path) : "";
		}
	}
}
