"""Decode both final MP4s. Compare the selected raw frame from film.ps1 -RawFrame."""
from fractions import Fraction
import json
from pathlib import Path
import re
import subprocess as sp

import numpy as np


ROOT = Path(__file__).resolve().parents[2]
WIDTH, HEIGHT = 1920, 1080
COUNT, FPS = 3600, 60


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def streams(path):
    probe = sp.check_output(['ffprobe', '-v', 'error', '-show_streams',
                             '-show_format', '-of', 'json', str(path)])
    info = json.loads(probe)
    video, = [s for s in info['streams'] if s['codec_type'] == 'video']
    audio, = [s for s in info['streams'] if s['codec_type'] == 'audio']
    for s in (video, audio):
        require(int(s['start_pts']) == 0 and
                int(s['duration_ts']) * Fraction(s['time_base']) == COUNT // FPS,
                f"Unexpected {s['codec_type']} start or duration")
    require(Fraction(info['format']['duration']) == 60, 'MP4 duration')
    require((audio['channels'], int(audio['sample_rate'])) == (2, 48000), 'Audio format')
    require((video['width'], video['height']) == (WIDTH, HEIGHT), 'Video dimensions')
    require(Fraction(video['avg_frame_rate']) == FPS and int(video['nb_frames']) == COUNT,
            'Video timing metadata')
    require(video['pix_fmt'] == 'yuv420p' and video['color_range'] == 'tv'
            and video['color_space'] == 'bt709', 'Expected limited BT.709 4:2:0')
    print(f"{path.stem}: {video['codec_name']} 1920x1080, {audio['codec_name']} 48 kHz stereo,"
          " both [0, 60.000 s)", flush=True)


def decode(path, index):
    # Check decoded PTS and all three plane checksums BEFORE selection. Pass
    # only the loop neighbours and the reference frame through the pipe.
    vf = f"showinfo,select='lt(n,4)+eq(n,{index})+gte(n,{COUNT-4})'"
    p = sp.run(['ffmpeg', '-nostdin', '-hide_banner', '-nostats', '-xerror',
                '-i', str(path), '-an', '-vf', vf, '-fps_mode', 'passthrough',
                '-pix_fmt', 'yuv420p', '-f', 'rawvideo', '-'], capture_output=True)
    log = p.stderr.decode(errors='replace')
    if p.returncode:
        raise RuntimeError(log[-1600:])
    tb = Fraction(re.search(r'config in time_base:\s*(\d+/\d+)', log)[1])
    rows = re.findall(r'n:\s*(\d+) pts:\s*(-?\d+).*?plane_checksum:\[([^]]+)\] mean:\[(\d+)', log)
    require(len(rows) == COUNT, f'Decoded {len(rows)} frames')
    for i, (n, pts, checksum, mean) in enumerate(rows):
        require(int(n) == i and int(pts) * tb == Fraction(i, FPS), f'PTS mismatch at {i}')
        require(int(mean) > 18, f'Black frame at {i}')
        if i:
            require(checksum != rows[i-1][2], f'Duplicate adjacent frames at {i}')
    print(f'  {COUNT} decoded, every PTS = n/{FPS}, no adjacent duplicates, '
          f'minimum mean Y = {min(int(r[3]) for r in rows)}')
    return np.frombuffer(p.stdout, np.uint8).reshape(9, HEIGHT*WIDTH*3//2)


def seam(frames):
    # Compare the cut in luma against the three preceding and following steps.
    y = frames[:, :WIDTH*HEIGHT]
    order = [5, 6, 7, 8, 0, 1, 2, 3]
    change = np.abs(np.diff(y[order].astype(np.int16), axis=0))
    deltas = change.mean(axis=1)
    normal = np.median(np.delete(deltas, 3))
    print(f'  loop Y mean absolute step {deltas[3]:.3f}, neighbours {normal:.3f} median, '
          f'preceding {deltas[2]:.3f}, following {deltas[4]:.3f}')
    # An I-frame changes low bits across otherwise quiet areas. Check for
    # larger local changes too, so that a shifting silhouette stands out.
    moved = (change > 8).mean(axis=1)
    print(f'  loop |delta Y| > 8 at {moved[3]:.3%} of pixels, '
          f'neighbour range {min(np.delete(moved, 3)):.3%} to {max(np.delete(moved, 3)):.3%}')
    require(deltas[3] > 0 and deltas[3] <= 2.5 * normal, 'Check the loop boundary')


def compare(name, frame, index, top):
    # Compare the fighters in a 960 x 540 crop, in full-range 8-bit units.
    # Reference chroma is averaged over the same 2x2 cells as the 4:2:0 file.
    raw = np.fromfile(ROOT/'build'/'direction'/(name+'.bgr0'), dtype=np.uint8)
    crop = np.s_[top:top+540, 480:1440]
    b, g, r = raw.reshape(HEIGHT, WIDTH, 4)[crop].astype(np.float32).transpose(2, 0, 1)[:3]
    y = .2126*r + .7152*g + .0722*b
    plane = frame[:WIDTH*HEIGHT].reshape(HEIGHT, WIDTH)[crop].astype(np.float32)
    error = (plane - 16)*(255/219) - y
    mae = np.abs(error).mean()
    psnr = 20*np.log10(255/max(1e-9, np.sqrt(np.mean(error**2))))
    uv = frame[WIDTH*HEIGHT:].reshape(2, HEIGHT//2, WIDTH//2)[:, top//2:top//2+270, 240:720]
    target = np.stack([(b-y)/1.8556, (r-y)/1.5748]).reshape(2, 270, 2, 480, 2).mean((2, 4))
    chroma = np.abs((uv.astype(np.float32)-128)*(255/224)-target).mean()
    print(f'  f{index} crop (480,{top}) 960x540 Y PSNR {psnr:.2f} dB, '
          f'Y MAE {mae:.3f}, bias {error.mean():+.3f}, CbCr MAE {chroma:.3f}')
    require(psnr > 32 and abs(error.mean()) < 2 and chroma < 6, 'Check reference crop quality')


if __name__ == '__main__':
    for version, index, top in [('Cinematic', 3360, 0), ('Loop', 2524, 360)]:
        path = ROOT/'previews'/'Nocturne'/f'Moonlit-Duel-{version}.mp4'
        streams(path)
        frames = decode(path, index)
        compare(path.stem, frames[4], index, top)
        if version == 'Loop':
            seam(frames)
