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
using OpenRA.Platforms.Default;
using OpenRA.Primitives;

namespace OpenRA.Web
{
	public sealed class WebPlatform : IPlatform
	{
		public IPlatformWindow CreateWindow(
			Size size, WindowMode windowMode, float scaleModifier, int vertexBatchSize, int indexBatchSize, int videoDisplay, GLProfile profile)
		{
			return new WebWindow(scaleModifier);
		}

		public ISoundEngine CreateSound(string device) { return new WebAudioSoundEngine(); }
		public IFont CreateFont(byte[] data) { return new StbFont(data); }
	}

	sealed class WebCursor : IHardwareCursor
	{
		public readonly int Id;
		public WebCursor(int id) { Id = id; }
		public void Dispose() { WebWindow.DeleteCursor(Id); }
	}

	sealed partial class WebWindow : IPlatformWindow
	{
		public enum InputType { MouseDown = 1, MouseUp, MouseMove, Wheel, KeyDown, KeyUp, Text, Focus, Modifiers }
		readonly record struct InputEvent(InputType Type, int A, int B, int C, int D);

		static readonly Queue<InputEvent> Events = [];
		static Modifiers modifiers;
		static int2 lastMouse;
		static MouseButton heldButtons;

		[JSImport("canvasSize", "page")]
		[return: JSMarshalAs<JSType.Array<JSType.Number>>]
		internal static partial double[] CanvasSize();

		[JSImport("createCursor", "page")]
		internal static partial int CreateCursor(int width, int height, [JSMarshalAs<JSType.MemoryView>] Span<byte> bgra, int hotX, int hotY, int scale);

		[JSImport("deleteCursor", "page")]
		internal static partial void DeleteCursor(int id);

		[JSImport("setCursor", "page")]
		static partial void SetCursor(int id);

		[JSImport("getClipboard", "page")]
		internal static partial string GetClipboard();

		[JSImport("setClipboard", "page")]
		static partial void SetClipboard(string text);

		[JSImport("openUrl", "page")]
		static partial void OpenUrl(string url);

		// The interface needs at least this much room; a smaller window shows it scaled down
		const float MinWidth = 1024, MinHeight = 600;

		static WebWindow current;

		float pixelRatio;
		float windowScale;
		float scaleModifier;
		int2? lockedMouse;

		public IGraphicsContext Context { get; }
		public Size SurfaceSize { get; private set; }
		public Size NativeWindowSize => new((int)(SurfaceSize.Width / windowScale), (int)(SurfaceSize.Height / windowScale));
		public Size EffectiveWindowSize => new((int)(SurfaceSize.Width / EffectiveWindowScale), (int)(SurfaceSize.Height / EffectiveWindowScale));
		public float NativeWindowScale => windowScale;
		public float EffectiveWindowScale => windowScale * scaleModifier;
		public int DisplayCount => 1;
		public int CurrentDisplay => 0;
		public bool HasInputFocus { get; private set; } = true;
		public bool IsSuspended => false;
		public GLProfile GLProfile => GLProfile.Embedded;
		public GLProfile[] SupportedGLProfiles => [GLProfile.Embedded];

		public event Action<float, float, float, float> OnWindowScaleChanged = (oldNative, oldEffective, newNative, newEffective) => { };

		public WebWindow(float scaleModifier)
		{
			this.scaleModifier = scaleModifier;
			current = this;
			ReadSize();
			Context = new WebGraphicsContext(this);
		}

		void ReadSize()
		{
			var size = CanvasSize();
			SurfaceSize = new Size((int)size[0], (int)size[1]);
			pixelRatio = (float)size[2];
			windowScale = FittingScale();
		}

		float FittingScale()
		{
			return Math.Min(pixelRatio, Math.Min(SurfaceSize.Width / MinWidth, SurfaceSize.Height / MinHeight) / scaleModifier);
		}

		/// <summary>Takes on the canvas's new size. Only to be called between frames.</summary>
		public static void Resize()
		{
			var w = current;
			if (w == null)
				return;

			var old = w.windowScale;
			w.ReadSize();
			OpenGL.glViewport(0, 0, w.SurfaceSize.Width, w.SurfaceSize.Height);
			OpenGL.CheckGLError();

			if (old != w.windowScale)
				w.OnWindowScaleChanged(old, old * w.scaleModifier, w.windowScale, w.windowScale * w.scaleModifier);
		}

		public static void AddInput(int type, int a, int b, int c, int d)
		{
			Events.Enqueue(new InputEvent((InputType)type, a, b, c, d));
		}

		// The page gives positions in canvas pixels
		int2 Position(int x, int y)
		{
			return new int2((int)(x / EffectiveWindowScale), (int)(y / EffectiveWindowScale));
		}

		public void PumpInput(IInputHandler handler)
		{
			handler.ModifierKeys(modifiers);
			MouseInput? motion = null;

			void FlushMotion()
			{
				if (motion != null)
					handler.OnMouseInput(motion.Value);

				motion = null;
			}

			while (Events.TryDequeue(out var e))
			{
				switch (e.Type)
				{
					case InputType.Modifiers:
						modifiers = (Modifiers)e.A;
						handler.ModifierKeys(modifiers);
						break;

					case InputType.Focus:
						HasInputFocus = e.A != 0;
						break;

					case InputType.MouseDown:
					case InputType.MouseUp:
					{
						FlushMotion();
						var button = (MouseButton)e.A;
						var pos = lockedMouse ?? Position(e.B, e.C);
						if (e.Type == InputType.MouseDown)
						{
							heldButtons |= button;
							handler.OnMouseInput(new MouseInput(MouseInputEvent.Down, button, pos, int2.Zero, modifiers,
								MultiTapDetection.DetectFromMouse((byte)e.A, pos)));
						}
						else
						{
							heldButtons &= ~button;
							handler.OnMouseInput(new MouseInput(MouseInputEvent.Up, button, pos, int2.Zero, modifiers,
								MultiTapDetection.InfoFromMouse((byte)e.A)));
						}

						break;
					}

					case InputType.MouseMove:
					{
						var pos = Position(e.A, e.B);
						var delta = pos - lastMouse;
						lastMouse = pos;

						// Keep every movement, as only the last position is passed on
						if (motion != null)
							delta += motion.Value.Delta;

						motion = new MouseInput(MouseInputEvent.Move, heldButtons, lockedMouse ?? pos, delta, modifiers, 0);
						break;
					}

					case InputType.Wheel:
						FlushMotion();
						handler.OnMouseInput(new MouseInput(MouseInputEvent.Scroll, MouseButton.None, Position(e.A, e.B), new int2(0, e.C), modifiers, 0));
						break;

					case InputType.Text:
						handler.OnTextInput(char.ConvertFromUtf32(e.A));
						break;

					case InputType.KeyDown:
					case InputType.KeyUp:
					{
						var key = (Keycode)e.A;
						var down = e.Type == InputType.KeyDown;
						handler.OnKeyInput(new KeyInput
						{
							Event = down ? KeyInputEvent.Down : KeyInputEvent.Up,
							Key = key,
							Modifiers = modifiers,
							UnicodeChar = (char)e.C,
							MultiTapCount = down ? MultiTapDetection.DetectFromKeyboard(key, modifiers) : MultiTapDetection.InfoFromKeyboard(key, modifiers),
							IsRepeat = e.B != 0
						});

						break;
					}
				}
			}

			FlushMotion();
		}

		public string GetClipboardText() { return GetClipboard(); }

		public bool SetClipboardText(string text)
		{
			SetClipboard(text);
			return true;
		}

		public bool TryOpenUrl(string url)
		{
			OpenUrl(url);
			return true;
		}

		public void GrabWindowMouseFocus() { }
		public void ReleaseWindowMouseFocus() { }

		public IHardwareCursor CreateHardwareCursor(string name, Size size, byte[] data, int2 hotspot, bool pixelDouble)
		{
			return new WebCursor(CreateCursor(size.Width, size.Height, data, hotspot.X, hotspot.Y, pixelDouble ? 2 : 1));
		}

		public void SetHardwareCursor(IHardwareCursor cursor) { SetCursor(cursor is WebCursor c ? c.Id : 0); }
		public void SetWindowTitle(string title) { }
		public void SetRelativeMouseMode(bool mode) { lockedMouse = mode ? lastMouse : null; }

		public void SetScaleModifier(float scale)
		{
			var old = scaleModifier;
			var oldWindowScale = windowScale;
			scaleModifier = scale;
			windowScale = FittingScale();
			OnWindowScaleChanged(oldWindowScale, oldWindowScale * old, windowScale, windowScale * scaleModifier);
		}

		public void Dispose() { }
	}
}
