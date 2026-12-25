// The clock of `CanalView`, in seconds. It stands still while no canal changes.
uniform float canal_now = 0.0;

// `CanalView.LongestChange` is not shorter than these.
const float DIG_SECONDS = 1.6;
const float FILL_SECONDS = 2.4;

// How much of the ditch is there, for the moment when people were ready.
float dug_at(float since) {
	return smoothstep(0.0, DIG_SECONDS, canal_now - since);
}

// How much of the water is there.
float filled_at(float since) {
	return smoothstep(0.0, FILL_SECONDS, canal_now - since);
}
