"""Turns the frame sequences written by the game's -nsWorldTest run (worldtest/rec_*/f_0000.jpg ...) into mp4 files.
Usage: blender -b --factory-startup -P encode_recordings.py -- <worldtest dir> [<out dir>]"""
import bpy, os, sys

argv = sys.argv[sys.argv.index("--") + 1:]
src = argv[0]
out = argv[1] if len(argv) > 1 else src
os.makedirs(out, exist_ok=True)

for d in sorted(os.listdir(src)):
    folder = os.path.join(src, d)
    if not d.startswith("rec_") or not os.path.isdir(folder):
        continue
    frames = sorted(f for f in os.listdir(folder) if f.lower().endswith(".jpg"))
    if len(frames) < 2:
        continue
    scene = bpy.data.scenes.new(d)
    bpy.context.window.scene = scene
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 1280, 720, 100
    scene.render.fps = 30
    scene.frame_start, scene.frame_end = 1, len(frames)
    ed = scene.sequence_editor_create()
    strips = ed.strips if hasattr(ed, "strips") else ed.sequences
    strip = strips.new_image(name=d, filepath=os.path.join(folder, frames[0]), channel=1, frame_start=1)
    for f in frames[1:]:
        strip.elements.append(f)
    st = scene.render.image_settings
    try:
        st.media_type = 'VIDEO'
    except Exception:
        pass
    st.file_format = 'FFMPEG'
    ff = scene.render.ffmpeg
    ff.format = 'MPEG4'; ff.codec = 'H264'; ff.constant_rate_factor = 'HIGH'; ff.gopsize = 15
    ff.audio_codec = 'NONE'
    scene.render.filepath = os.path.join(out, d[4:] + ".mp4")
    scene.render.use_file_extension = False
    try:
        scene.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    bpy.ops.render.render(animation=True, scene=scene.name)
    print(f"[encode] {d}: {len(frames)} frames -> {scene.render.filepath}")
