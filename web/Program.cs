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
using OpenRA.Network;
using OpenRA.Support;
using OpenRA.Traits;

namespace OpenRA.Web
{
	public static partial class Program
	{
		const string EngineDir = "/openra";
		const string SupportDir = "/support";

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

		/// <summary>Red Alert's files, as OpenRA's quick install has them.</summary>
		[JSExport]
		internal static int AddGameFiles(byte[] zip) { return Unpack(zip, SupportDir + "/Content/ra/v2"); }

		[JSExport]
		internal static void Start(string[] args)
		{
			Directory.CreateDirectory(SupportDir);
			Game.PlatformFactory = () => new WebPlatform();
			Game.InitializeForFrames(["Game.Mod=ra", "Engine.EngineDir=" + EngineDir, "Engine.SupportDir=" + SupportDir,
				// Nothing is sent to or fetched from OpenRA's servers
				"Debug.SendSystemInformation=False", "Debug.SystemInformationVersionPrompt=1000", "Debug.CheckVersion=False", "Game.FetchNews=False",
				"Server.DiscoverNatDevices=False", .. args]);
		}

		[JSExport]
		internal static bool Frame(bool visible) { return Game.RunFrame(visible); }

		[JSExport]
		internal static void Input(int type, int a, int b, int c, int d) { WebWindow.AddInput(type, a, b, c, d); }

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

		[JSExport]
		internal static string ReadLog(string name)
		{
			var path = SupportDir + "/Logs/" + name + ".log";
			return File.Exists(path) ? File.ReadAllText(path) : "";
		}
	}
}
