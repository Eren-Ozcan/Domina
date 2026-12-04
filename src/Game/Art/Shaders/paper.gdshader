// The sheet everything is printed on, laid once over the whole screen: the light colours sink into
// warm washi instead of white, and the ink lies a little unevenly. Shared by every layer and every
// figure alike, so nothing reads as pasted on. Deterministic: the same frame always comes out the same.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_nearest;
uniform vec3 washi = vec3(0.93, 0.89, 0.79);
// How far the lightest colours are pulled into the paper.
uniform float paper_pull = 0.45;
// How uneven the ink lies.
uniform float mottle = 0.07;
// How visible the paper's fibres are.
uniform float fibre = 0.035;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
	           mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void fragment() {
	vec3 c = textureLod(screen_texture, SCREEN_UV, 0.0).rgb;
	vec2 p = FRAGCOORD.xy;

	float light = clamp((dot(c, vec3(0.333)) - 0.72) / 0.22, 0.0, 1.0);
	c = mix(c, c * washi / max(max(washi.r, washi.g), washi.b), light * paper_pull);

	float m = (value_noise(p / 14.0) - 0.5) * mottle + (value_noise(p / 3.0) - 0.5) * mottle * 0.6;
	float f = (value_noise(vec2(p.x / 1.5, p.y / 6.0)) - 0.5) * fibre;
	c *= 1.0 + m + f;

	COLOR = vec4(c, 1.0);
}
