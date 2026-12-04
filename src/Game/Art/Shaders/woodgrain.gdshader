// Wood grain pressed into a flat colour area, as the colour block's own grain shows in a print.
// Laid only on the large flat fills of the far layers (sky, water, cliff face): never on a figure,
// never on a line (the key block was planed smooth). Pinned to the screen, so it does not swim with
// perspective; the scene is side-on, so a horizontal grain stays horizontal.
shader_type canvas_item;

uniform float strength = 0.10;
uniform float streak_length = 90.0;
uniform float streak_height = 2.5;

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
	vec2 p = FRAGCOORD.xy;
	float grain = value_noise(vec2(p.x / streak_length, p.y / streak_height)) * 0.65
	            + value_noise(vec2(p.x / (streak_length * 0.3), p.y / (streak_height * 0.5))) * 0.35;
	COLOR.rgb *= 1.0 + (grain - 0.5) * strength * 2.0;
}
