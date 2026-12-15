// The few OpenGL calls that WebGL 2 can't do as OpenRA asks, plus the context itself.
#include <GLES3/gl3.h>
#include <emscripten/html5.h>
#include <stdint.h>
#include <stdlib.h>

int web_create_context(void)
{
	EmscriptenWebGLContextAttributes a;
	emscripten_webgl_init_context_attributes(&a);
	a.majorVersion = 2;
	a.alpha = 0;
	a.depth = 0;
	a.stencil = 0;
	a.antialias = 0;
	a.powerPreference = EM_WEBGL_POWER_PREFERENCE_HIGH_PERFORMANCE;
	EMSCRIPTEN_WEBGL_CONTEXT_HANDLE c = emscripten_webgl_create_context("#canvas", &a);
	if (c <= 0)
		return 0;

	emscripten_webgl_make_context_current(c);
	emscripten_webgl_enable_extension(c, "EXT_color_buffer_float");
	glPixelStorei(GL_UNPACK_ALIGNMENT, 1);
	return 1;
}

// WebGL has no BGRA textures, which is what all of OpenRA's are: swap red and blue on the way in.
static uint32_t *swapped;
static int swapped_size;

static const uint32_t *to_rgba(const uint32_t *src, int stride, int width, int height)
{
	if (width * height > swapped_size)
	{
		free(swapped);
		swapped_size = width * height;
		swapped = malloc(swapped_size * 4);
	}

	uint32_t *d = swapped;
	for (int y = 0; y < height; y++, d += width)
	{
		const uint32_t *s = src + (size_t)y * stride;
		for (int x = 0; x < width; x++)
		{
			uint32_t c = s[x];
			d[x] = (c & 0xFF00FF00u) | ((c >> 16) & 0xFF) | ((c & 0xFF) << 16);
		}
	}

	return swapped;
}

void web_tex_image_bgra(int width, int height, const uint32_t *data)
{
	glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, width, height, 0, GL_RGBA, GL_UNSIGNED_BYTE,
		data ? to_rgba(data, width, width, height) : 0);
}

// data is the whole texture, stride pixels wide
void web_tex_sub_image_bgra(int x, int y, int width, int height, int stride, const uint32_t *data)
{
	if (width > 0 && height > 0)
		glTexSubImage2D(GL_TEXTURE_2D, 0, x, y, width, height, GL_RGBA, GL_UNSIGNED_BYTE,
			to_rgba(data + (size_t)y * stride + x, stride, width, height));
}

uint32_t web_compile_shader(int type, const char *code)
{
	uint32_t s = glCreateShader(type);
	glShaderSource(s, 1, &code, 0);
	glCompileShader(s);
	return s;
}
