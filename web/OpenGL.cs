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
using System.Runtime.InteropServices;
using System.Text;

namespace OpenRA.Platforms.Default
{
	/// <summary>
	/// Replaces OpenRA.Platforms.Default/OpenGL.cs: the same names, linked straight to WebGL 2.
	/// Anything that would make the page wait for the graphics process is answered from here instead.
	/// </summary>
	static unsafe class OpenGL
	{
		const string Lib = "webgl";

		public enum GLFeatures { None = 0, ESReadFormatBGRA = 2 }

		public const GLProfile Profile = GLProfile.Embedded;
		public const GLFeatures Features = GLFeatures.None;
		public static string Version { get; private set; }

		public const int GL_FALSE = 0;
		public const int GL_COLOR_BUFFER_BIT = 0x4000;
		public const int GL_DEPTH_BUFFER_BIT = 0x0100;
		public const int GL_STENCIL_BUFFER_BIT = 0x0400;
		public const int GL_UNSIGNED_BYTE = 0x1401;
		public const int GL_UNSIGNED_INT = 0x1405;
		public const int GL_FLOAT = 0x1406;
		public const int GL_NO_ERROR = 0;
		public const int GL_INVALID_ENUM = 0x0500;
		public const int GL_INVALID_VALUE = 0x0501;
		public const int GL_INVALID_OPERATION = 0x0502;
		public const int GL_STACK_OVERFLOW = 0x0503;
		public const int GL_STACK_UNDERFLOW = 0x0504;
		public const int GL_OUT_OF_MEMORY = 0x0505;
		public const int GL_INVALID_FRAMEBUFFER_OPERATION = 0x0506;
		public const int GL_CONTEXT_LOST = 0x0507;
		public const int GL_TABLE_TOO_LARGE = 0x8031;
		public const int GL_POINTS = 0;
		public const int GL_LINES = 0x0001;
		public const int GL_TRIANGLES = 0x0004;
		public const int GL_ALPHA_TEST = 0x0BC0;
		public const int GL_BLEND = 0x0BE2;
		public const int GL_STENCIL_TEST = 0x0B90;
		public const int GL_DEPTH_TEST = 0x0B71;
		public const int GL_SCISSOR_TEST = 0x0C11;
		public const int GL_UNPACK_ROW_LENGTH = 0x0CF2;
		public const int GL_UNPACK_SKIP_ROWS = 0x0CF3;
		public const int GL_UNPACK_SKIP_PIXELS = 0x0CF4;
		public const int GL_TEXTURE_2D = 0x0DE1;
		public const int GL_TEXTURE_WRAP_S = 0x2802;
		public const int GL_TEXTURE_WRAP_T = 0x2803;
		public const int GL_TEXTURE_MAG_FILTER = 0x2800;
		public const int GL_TEXTURE_MIN_FILTER = 0x2801;
		public const int GL_NEAREST = 0x2600;
		public const int GL_LINEAR = 0x2601;
		public const int GL_DEPTH_COMPONENT = 0x1902;
		public const int GL_LEQUAL = 0x0203;
		public const int GL_ZERO = 0;
		public const int GL_ONE = 1;
		public const int GL_SRC_COLOR = 0x0300;
		public const int GL_ONE_MINUS_SRC_COLOR = 0x0301;
		public const int GL_SRC_ALPHA = 0x0302;
		public const int GL_ONE_MINUS_SRC_ALPHA = 0x0303;
		public const int GL_DST_ALPHA = 0x0304;
		public const int GL_ONE_MINUS_DST_ALPHA = 0x0305;
		public const int GL_DST_COLOR = 0x0306;
		public const int GL_ONE_MINUS_DST_COLOR = 0x0307;
		public const int GL_FUNC_ADD = 0x8006;
		public const int GL_FUNC_SUBTRACT = 0x800A;
		public const int GL_FUNC_REVERSE_SUBTRACT = 0x800B;
		public const int GL_BLEND_COLOR = 0x8005;
		public const int GL_CLIENT_PIXEL_STORE_BIT = 0x0001;
		public const int GL_RGBA = 0x1908;
		public const int GL_BGRA = 0x80E1;
		public const int GL_RGBA8 = 0x8058;
		public const int GL_CLAMP_TO_EDGE = 0x812F;
		public const int GL_TEXTURE_BASE_LEVEL = 0x813C;
		public const int GL_TEXTURE_MAX_LEVEL = 0x813D;
		public const int GL_ARRAY_BUFFER = 0x8892;
		public const int GL_ELEMENT_ARRAY_BUFFER = 0x8893;
		public const int GL_STATIC_DRAW = 0x88E4;
		public const int GL_DYNAMIC_DRAW = 0x88E8;
		public const int GL_TEXTURE0 = 0x84C0;
		public const int GL_DEPTH_COMPONENT16 = 0x81A5;
		public const int GL_FRAGMENT_SHADER = 0x8B30;
		public const int GL_VERTEX_SHADER = 0x8B31;
		public const int GL_SAMPLER_2D = 0x8B5E;
		public const int GL_COMPILE_STATUS = 0x8B81;
		public const int GL_LINK_STATUS = 0x8B82;
		public const int GL_INFO_LOG_LENGTH = 0x8B84;
		public const int GL_ACTIVE_UNIFORMS = 0x8B86;
		public const int GL_RGBA16F = 0x881A;
		public const int GL_DEBUG_OUTPUT = 0x92E0;
		public const int GL_DEBUG_OUTPUT_SYNCHRONOUS = 0x8242;
		public const int GL_DEBUG_SOURCE_API = 0x8246;
		public const int GL_DEBUG_SOURCE_WINDOW_SYSTEM = 0x8247;
		public const int GL_DEBUG_SOURCE_SHADER_COMPILER = 0x8248;
		public const int GL_DEBUG_SOURCE_THIRD_PARTY = 0x8249;
		public const int GL_DEBUG_SOURCE_APPLICATION = 0x824A;
		public const int GL_DEBUG_SOURCE_OTHER = 0x824B;
		public const int GL_DEBUG_TYPE_ERROR = 0x824C;
		public const int GL_DEBUG_TYPE_DEPRECATED_BEHAVIOR = 0x824D;
		public const int GL_DEBUG_TYPE_UNDEFINED_BEHAVIOR = 0x824E;
		public const int GL_DEBUG_TYPE_PORTABILITY = 0x824F;
		public const int GL_DEBUG_TYPE_PERFORMANCE = 0x8250;
		public const int GL_DEBUG_TYPE_MARKER = 0x8268;
		public const int GL_DEBUG_TYPE_PUSH_GROUP = 0x8269;
		public const int GL_DEBUG_TYPE_POP_GROUP = 0x826A;
		public const int GL_DEBUG_TYPE_OTHER = 0x8251;
		public const int GL_DEBUG_SEVERITY_HIGH = 0x9146;
		public const int GL_DEBUG_SEVERITY_MEDIUM = 0x9147;
		public const int GL_DEBUG_SEVERITY_LOW = 0x9148;
		public const int GL_DEBUG_SEVERITY_NOTIFICATION = 0x826B;
		public const int GL_PACK_ROW_LENGTH = 0x0D02;
		public const int GL_PACK_ALIGNMENT = 0x0D05;
		public const int GL_VIEWPORT = 0x0BA2;
		public const int GL_VENDOR = 0x1F00;
		public const int GL_RENDERER = 0x1F01;
		public const int GL_VERSION = 0x1F02;
		public const int GL_EXTENSIONS = 0x1F03;
		public const int GL_NUM_EXTENSIONS = 0x821D;
		public const int GL_SHADING_LANGUAGE_VERSION = 0x8B8C;
		public const int GL_FRAMEBUFFER = 0x8D40;
		public const int GL_RENDERBUFFER = 0x8D41;
		public const int GL_COLOR_ATTACHMENT0 = 0x8CE0;
		public const int GL_DEPTH_ATTACHMENT = 0x8D00;
		public const int GL_FRAMEBUFFER_COMPLETE = 0x8CD5;
		public const int GL_FRAMEBUFFER_BINDING = 0x8CA6;

		[DllImport(Lib)]
		public static extern void glClear(int mask);

		[DllImport(Lib)]
		public static extern void glClearColor(float r, float g, float b, float a);

		[DllImport(Lib)]
		public static extern uint glCreateProgram();

		[DllImport(Lib)]
		public static extern void glUseProgram(uint program);

		[DllImport(Lib)]
		public static extern void glGetProgramiv(uint program, int pname, out int param);

		[DllImport(Lib, EntryPoint = "glGetShaderiv")]
		static extern void glGetShaderiv_(uint shader, int pname, out int param);

		public static void glGetShaderiv(uint shader, int pname, out int param) { glGetShaderiv_(Shaders[shader], pname, out param); }

		[DllImport(Lib, EntryPoint = "glAttachShader")]
		static extern void glAttachShader_(uint program, uint shader);

		public static void glAttachShader(uint program, uint shader) { glAttachShader_(program, Shaders[shader]); }

		[DllImport(Lib)]
		public static extern void glLinkProgram(uint program);

		[DllImport(Lib)]
		public static extern void glUniform1i(int location, int v0);

		[DllImport(Lib)]
		public static extern void glUniform1f(int location, float v0);

		[DllImport(Lib)]
		public static extern void glUniform2f(int location, float v0, float v1);

		[DllImport(Lib)]
		public static extern void glUniform3f(int location, float v0, float v1, float v2);

		[DllImport(Lib)]
		public static extern void glUniform1fv(int location, int count, IntPtr value);

		[DllImport(Lib)]
		public static extern void glUniform2fv(int location, int count, IntPtr value);

		[DllImport(Lib)]
		public static extern void glUniform3fv(int location, int count, IntPtr value);

		[DllImport(Lib)]
		public static extern void glUniform4fv(int location, int count, IntPtr value);

		[DllImport(Lib)]
		public static extern void glGenBuffers(int n, out uint buffers);

		[DllImport(Lib)]
		public static extern void glBindBuffer(int target, uint buffer);

		[DllImport(Lib)]
		public static extern void glGenVertexArrays(int n, out uint arrays);

		[DllImport(Lib)]
		public static extern void glBindVertexArray(uint array);

		[DllImport(Lib)]
		public static extern void glBufferData(int target, IntPtr size, IntPtr data, int usage);

		[DllImport(Lib)]
		public static extern void glBufferSubData(int target, IntPtr offset, IntPtr size, IntPtr data);

		[DllImport(Lib)]
		public static extern void glDeleteBuffers(int n, ref uint buffers);

		[DllImport(Lib)]
		public static extern void glVertexAttribIPointer(int index, int size, int type, int stride, IntPtr pointer);

		[DllImport(Lib)]
		public static extern void glEnableVertexAttribArray(int index);

		[DllImport(Lib)]
		public static extern void glDrawArrays(int mode, int first, int count);

		[DllImport(Lib)]
		public static extern void glDrawElements(int mode, int count, int type, IntPtr indices);

		[DllImport(Lib)]
		public static extern void glEnable(int cap);

		[DllImport(Lib)]
		public static extern void glDisable(int cap);

		[DllImport(Lib)]
		public static extern void glBlendEquation(int mode);

		[DllImport(Lib)]
		public static extern void glBlendEquationSeparate(int modeRGB, int modeAlpha);

		[DllImport(Lib)]
		public static extern void glBlendFunc(int sfactor, int dfactor);

		[DllImport(Lib)]
		public static extern void glDepthFunc(int func);

		[DllImport(Lib)]
		public static extern void glScissor(int x, int y, int width, int height);

		[DllImport(Lib)]
		public static extern void glReadPixels(int x, int y, int width, int height, int format, int type, IntPtr data);

		[DllImport(Lib)]
		public static extern void glBindTexture(int target, uint texture);

		[DllImport(Lib)]
		public static extern void glActiveTexture(int texture);

		[DllImport(Lib)]
		public static extern void glTexParameteri(int target, int pname, int param);

		[DllImport(Lib)]
		public static extern void glTexParameterf(int target, int pname, float param);

		[DllImport(Lib)]
		public static extern void glGenFramebuffers(int n, out uint framebuffers);

		[DllImport(Lib)]
		public static extern void glFramebufferTexture2D(int target, int attachment, int textarget, uint texture, int level);

		[DllImport(Lib)]
		public static extern void glDeleteFramebuffers(int n, ref uint framebuffers);

		[DllImport(Lib)]
		public static extern void glGenRenderbuffers(int n, out uint renderbuffers);

		[DllImport(Lib)]
		public static extern void glBindRenderbuffer(int target, uint renderbuffer);

		[DllImport(Lib)]
		public static extern void glRenderbufferStorage(int target, int internalformat, int width, int height);

		[DllImport(Lib)]
		public static extern void glDeleteRenderbuffers(int n, ref uint renderbuffers);

		[DllImport(Lib)]
		public static extern void glFramebufferRenderbuffer(int target, int attachment, int renderbuffertarget, uint renderbuffer);

		[DllImport(Lib)]
		public static extern int glCheckFramebufferStatus(int target);

		static class Native
		{
			[DllImport(Lib)]
			public static extern void glViewport(int x, int y, int width, int height);

			[DllImport(Lib)]
			public static extern void glUniformMatrix4fv(int location, int count, int transpose, IntPtr value);

			[DllImport(Lib)]
			public static extern void glVertexAttribPointer(int index, int size, int type, int normalized, int stride, IntPtr pointer);

			[DllImport(Lib)]
			public static extern void glGenTextures(int n, out uint textures);

			[DllImport(Lib)]
			public static extern void glDeleteTextures(int n, ref uint textures);

			[DllImport(Lib)]
			public static extern void glBindFramebuffer(int target, uint framebuffer);

			[DllImport(Lib)]
			public static extern void glTexImage2D(int target, int level, int internalFormat, int width, int height, int border, int format, int type, IntPtr pixels);

			[DllImport(Lib)]
			public static extern void glCopyTexImage2D(int target, int level, int internalFormat, int x, int y, int width, int height, int border);

			[DllImport(Lib)]
			public static extern void glGetShaderInfoLog(uint shader, int maxLength, out int length, byte* log);

			[DllImport(Lib)]
			public static extern void glGetProgramInfoLog(uint program, int maxLength, out int length, byte* log);

			[DllImport(Lib)]
			public static extern int glGetUniformLocation(uint program, byte* name);

			[DllImport(Lib)]
			public static extern void glGetActiveUniform(uint program, int index, int bufSize, out int length, out int size, out int type, byte* name);

			[DllImport(Lib)]
			public static extern void glBindAttribLocation(uint program, int index, byte* name);

			[DllImport(Lib)]
			public static extern byte* glGetString(int name);

			[DllImport(Lib)]
			public static extern int web_create_context();

			[DllImport(Lib)]
			public static extern void web_tex_image_bgra(int width, int height, IntPtr data);

			[DllImport(Lib)]
			public static extern void web_tex_sub_image_bgra(int x, int y, int width, int height, int stride, IntPtr data);

			[DllImport(Lib)]
			public static extern uint web_compile_shader(int type, byte* code);
		}

		static readonly HashSet<uint> Textures = [];
		static readonly int[] CurrentViewport = new int[4];
		static readonly Dictionary<uint, int> ShaderTypes = [];
		static uint currentFramebuffer;
		static uint nextShader;
		static readonly Dictionary<uint, uint> Shaders = [];
		static int unpackRowLength;

		public static void Initialize()
		{
			if (Native.web_create_context() == 0)
				throw new InvalidOperationException("This browser can't start WebGL 2.");

			Version = Marshal.PtrToStringUTF8((IntPtr)Native.glGetString(GL_VERSION));
		}

		public static void CheckGLError() { }
		public static void WriteGraphicsLog(string message) { Log.Write("graphics", message); }
		public static void glFlush() { }

		static byte[] Utf8(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

		public static void glViewport(int x, int y, int width, int height)
		{
			(CurrentViewport[0], CurrentViewport[1], CurrentViewport[2], CurrentViewport[3]) = (x, y, width, height);
			Native.glViewport(x, y, width, height);
		}

		public static void glGetIntegerv(int pname, out int param)
		{
			if (pname == GL_FRAMEBUFFER_BINDING)
				param = (int)currentFramebuffer;
			else if (pname == GL_VIEWPORT)
			{
				// The caller passes the first of four
				param = 0;
				fixed (int* p = &param)
					for (var i = 0; i < 4; i++)
						p[i] = CurrentViewport[i];
			}
			else
				throw new NotSupportedException($"glGetIntegerv {pname:X}");
		}

		public static void glBindFramebuffer(int target, uint framebuffer)
		{
			currentFramebuffer = framebuffer;
			Native.glBindFramebuffer(target, framebuffer);
		}

		public static void glGenTextures(int n, out uint texture)
		{
			Native.glGenTextures(n, out texture);
			Textures.Add(texture);
		}

		public static void glDeleteTextures(int n, ref uint texture)
		{
			Textures.Remove(texture);
			Native.glDeleteTextures(n, ref texture);
		}

		public static bool glIsTexture(uint texture) { return Textures.Contains(texture); }

		public static void glPixelStorei(int name, int value)
		{
			// The skips always match the offsets given to glTexSubImage2D
			if (name == GL_UNPACK_ROW_LENGTH)
				unpackRowLength = value;
		}

		public static void glTexImage2D(int target, int level, int internalFormat, int width, int height, int border, int format, int type, IntPtr pixels)
		{
			if (format == GL_BGRA)
				Native.web_tex_image_bgra(width, height, pixels);
			else
				Native.glTexImage2D(target, level, internalFormat, width, height, border, format, type, pixels);
		}

		public static void glTexSubImage2D(int target, int level, int x, int y, int width, int height, int format, int type, IntPtr pixels)
		{
			Native.web_tex_sub_image_bgra(x, y, width, height, unpackRowLength, pixels);
		}

		public static void glCopyTexImage2D(int target, int level, int internalFormat, int x, int y, int width, int height, int border)
		{
			Native.glCopyTexImage2D(target, level, GL_RGBA8, x, y, width, height, border);
		}

		public static void glGetTexImage(int target, int level, int format, int type, IntPtr pixels) { throw new NotSupportedException(); }
		public static void glBindFragDataLocation(uint program, int color, string name) { throw new NotSupportedException(); }

		// Shaders are made and compiled in one go, when the source arrives
		public static uint glCreateShader(int type)
		{
			ShaderTypes[++nextShader] = type;
			return nextShader;
		}

		public static void glShaderSource(uint shader, int count, string[] code, IntPtr length)
		{
			fixed (byte* p = Utf8(code[0]))
				Shaders[shader] = Native.web_compile_shader(ShaderTypes[shader], p);
		}

		public static void glCompileShader(uint shader) { }

		static string InfoLog(uint id, int length, bool program)
		{
			var buffer = new byte[length + 1];
			int written;
			fixed (byte* p = buffer)
				if (program)
					Native.glGetProgramInfoLog(id, length, out written, p);
				else
					Native.glGetShaderInfoLog(id, length, out written, p);

			return Encoding.UTF8.GetString(buffer, 0, written);
		}

		public static void glGetShaderInfoLog(uint shader, int maxLength, out int length, StringBuilder log)
		{
			var text = InfoLog(Shaders[shader], maxLength, false);
			Console.WriteLine(text);
			log.Append(text);
			length = text.Length;
		}

		public static void glGetProgramInfoLog(uint program, int maxLength, out int length, StringBuilder log)
		{
			var text = InfoLog(program, maxLength, true);
			Console.WriteLine(text);
			log.Append(text);
			length = text.Length;
		}

		public static int glGetUniformLocation(uint program, string name)
		{
			fixed (byte* p = Utf8(name))
				return Native.glGetUniformLocation(program, p);
		}

		public static void glGetActiveUniform(uint program, int index, int bufSize, out int length, out int size, out int type, StringBuilder name)
		{
			var buffer = new byte[bufSize];
			fixed (byte* p = buffer)
				Native.glGetActiveUniform(program, index, bufSize, out length, out size, out type, p);

			name.Append(Encoding.UTF8.GetString(buffer, 0, length));
		}

		public static void glBindAttribLocation(uint program, int index, string name)
		{
			fixed (byte* p = Utf8(name))
				Native.glBindAttribLocation(program, index, p);
		}

		public static void glUniformMatrix4fv(int location, int count, bool transpose, IntPtr value)
		{
			Native.glUniformMatrix4fv(location, count, transpose ? 1 : 0, value);
		}

		public static void glVertexAttribPointer(int index, int size, int type, bool normalized, int stride, IntPtr pointer)
		{
			Native.glVertexAttribPointer(index, size, type, normalized ? 1 : 0, stride, pointer);
		}
	}
}
