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
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using OpenRA.Network;

namespace OpenRA.Web
{
	/// <summary>The page's end of a connection to another player. The page carries the bytes (net.js).</summary>
	sealed partial class WebLink : IByteLink
	{
		static readonly Dictionary<int, WebLink> Links = [];
		readonly Queue<byte[]> inbox = [];
		readonly int id;
		bool closed, remoteClosed;

		[JSImport("sendToPeer", "net")]
		static partial void SendToPeer(int id, [JSMarshalAs<JSType.MemoryView>] Span<byte> data);

		[JSImport("endSession", "net")]
		static partial void EndSession(int id);

		[JSImport("startSession", "net")]
		static partial void StartSession();

		WebLink(int id) { this.id = id; }

		public static WebLink Open(int id)
		{
			Ended(id);
			var link = Links[id] = new WebLink(id);

			// Guests open sessions; the host answers them
			if (id == 0)
				StartSession();

			return link;
		}

		public static void Received(int id, byte[] data)
		{
			if (Links.TryGetValue(id, out var link) && !link.closed)
				link.inbox.Enqueue(data);
		}

		/// <summary>The other side has gone, or has finished with this session.</summary>
		public static void Ended(int id)
		{
			if (Links.Remove(id, out var link))
				link.remoteClosed = true;
		}

		public bool IsOpen => !closed && (!remoteClosed || inbox.Count > 0);

		public bool TryReceive(out byte[] data)
		{
			data = null;
			return !closed && inbox.TryDequeue(out data);
		}

		public void Send(byte[] data)
		{
			if (!closed && !remoteClosed)
				SendToPeer(id, data);
		}

		public void Close()
		{
			if (closed)
				return;

			closed = true;
			if (!remoteClosed)
			{
				Links.Remove(id);
				EndSession(id);
			}
		}
	}
}
