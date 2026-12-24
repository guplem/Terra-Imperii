# Draws the icon in each size that Windows and Linux want. `icon.ts` starts it.
# Each size comes from the drawing itself, so also the smallest one is sharp.
extends SceneTree

func _init() -> void:
	var words := OS.get_cmdline_user_args()
	var drawing := FileAccess.get_file_as_string(words[0])
	for word in words.slice(2):
		var image := Image.new()
		# The drawing is 128 units wide.
		if image.load_svg_from_string(drawing, float(word) / 128.0) != OK:
			quit(1)
			return
		image.convert(Image.FORMAT_RGBA8)
		image.save_png("%s/%s.png" % [words[1], word])
		FileAccess.open("%s/%s.rgba" % [words[1], word], FileAccess.WRITE).store_buffer(image.get_data())
	quit()
