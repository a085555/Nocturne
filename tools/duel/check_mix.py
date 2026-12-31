"""Compare encoded cues against the 48 kHz mix stems, with AAC priming removed."""
import csv
from pathlib import Path
import subprocess as sp
import numpy as np

root = Path(__file__).resolve().parents[2]
work = root/'build'/'direction'


def samples(path):
    data = sp.check_output(['ffmpeg', '-nostdin', '-v', 'error', '-i', str(path),
                            '-vn', '-ar', '48000', '-ac', '2', '-f', 'f32le', '-'])
    x = np.frombuffer(data,'<f4').reshape((-1,2))
    assert len(x) >= 2880000 and np.max(np.abs(x)) < 1
    return x[:2880000]


for version in ('Cinematic', 'Loop'):
    name = 'Moonlit-Duel-' + version
    path = root/'previews'/'Nocturne'/(name+'.mp4')
    mix = samples(path)
    seam = np.abs(mix[0]-mix[-1]).max()
    print(version,'seam step', seam, 'ordinary p99', np.percentile(abs(np.diff(mix[:48000],axis=0)),99))
    if version == 'Loop':
        assert seam < .012
    mono = mix.mean(axis=1)
    master = samples(work/('mix-'+version)/'master.wav').mean(axis=1)
    with open(work/(name+'-trace.csv'),encoding='utf-8-sig') as src:
        for row in csv.DictReader(src):
            if row['kind'] not in ('parry','bind','climax','graze','kick','deflect','wood','splash'):
                continue
            start = int(row['frame'])*800
            # Search ± two frames of the decoded track against the signed
            # transient, not against a frame of silence or a second event.
            window = master[start:start+3200]
            corr = np.correlate(mono[start-1600:start+4800],window,'valid')
            lag = int(corr.argmax())-1600
            peak = np.abs(mono[start-800:start+2400]).argmax()-800
            print(row['id'], 'lag samples',lag,'peak offset frames',round(peak/800,3))
            assert abs(lag) < 800
            assert abs(peak) < 800
