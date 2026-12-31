"""Offline film mix. Original Foley is generated directly against the rig trace."""
import argparse
import csv
from pathlib import Path
import subprocess as sp
import wave

import numpy as np

import air
import steel

SR = 48000
FRAME = 800
SAMPLES = 3600 * FRAME
NAMES = ['ambience', 'movement', 'weapons', 'impacts', 'music']
ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT/'build'/'direction'


def write(path, audio):
    assert audio.shape == (SAMPLES, 2) and np.isfinite(audio).all()
    with wave.open(str(path), 'wb') as out:
        out.setparams((2, 2, SR, 0, 'NONE', ''))
        out.writeframes((np.clip(audio, -1, 1)*32767).round().astype('<i2').tobytes())


def at(rows, kind):
    return next(int(row['frame']) for row in rows if row['kind'] == kind)


def lantern(rows, loop, movement, impacts):
    rng = np.random.default_rng(1533)
    start = at(rows, 'bracket')

    def burst(stem, f, seconds, center, bandwidth, peak, attack, tail):
        t = np.arange(int(seconds*SR))/SR
        hz = np.fft.rfftfreq(len(t), 1/SR)
        shape = np.exp(-.5*((hz-center)/bandwidth)**2) * np.minimum(1, hz/120)
        y = np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*shape, n=len(t))
        y *= np.minimum(1, t/attack)*np.exp(-t/tail)*np.minimum(1, (seconds-t)/.018)
        x = int(rows[f]['lamp_x'])/100
        pan = .48 * np.clip(x/810, -.95, .95)
        stem[f*FRAME:f*FRAME+len(t)] += (y*peak/max(abs(y)))[:, None] * np.sqrt([1-pan, 1+pan])

    # A dry fibre snap, followed by a wobbling resonant frame.
    burst(impacts, start, .18, 3910, 2070, .17, .0004, .021)
    for i, pitch in enumerate([825, 542, 688]):
        burst(movement, start+2+6*i, .23, pitch, 39, .064/(1+i), .012, .052)
    if loop:
        for i, wait in enumerate([20, 62, 105, 148]):
            burst(movement, start+wait, .31, 710, 144, .055/(i+1), .03, .077)
        return
    wet = at(rows, 'splash')
    for i, f in enumerate(range(start+11, wet-8, 8)):
        burst(movement, f, .24, 1230-91*i, 421, .028+i*.005, .083, .06)
    burst(impacts, wet, .35, 214, 110, .22, .002, .065)
    burst(impacts, wet, .56, 1228, 634, .125, .007, .104)
    burst(movement, wet+5, .78, 5219, 2550, .079, .062, .16)
    for f in rng.integers(wet+4, wet+38, size=15):
        burst(impacts, int(f), .093, rng.uniform(1250, 3750), 151, .048, .001, .015)


def music(path, rows):
    raw = sp.check_output(['ffmpeg','-nostdin','-v','error','-i',str(path),
                           '-ar',str(SR),'-ac','2','-t','60','-f','f32le','-'])
    original = np.frombuffer(raw, '<f4').reshape((-1,2))
    if len(original) < SAMPLES-1:
        raise ValueError("Use a score covering the whole 60s timeline")
    # Start from air on the seam. Leave the last resonance to the weapons.
    score = np.zeros((SAMPLES,2), np.float32)
    opening = int(.82*SR)
    score[opening:] = original[:SAMPLES-opening]
    score *= min(.34/np.max(abs(score)), .043/np.sqrt(np.mean(score**2)))
    f = np.arange(SAMPLES)/FRAME
    level = np.interp(f,[0,35,600,2260,2490,2524,2578,2750,3040,3200,3300,3600],
                      [0,.87,1,.98,.83,.36,.36,.62,.58,.53,0,0])
    for row in rows:
        if row['kind'] in ('bind','parry','kick','deflect'):
            start = int(row['frame'])*FRAME
            level[start-8*FRAME:start+22*FRAME] *= np.interp(
                np.arange(-8*FRAME,22*FRAME)/FRAME,[-8,-1,5,22],[1,.55,.55,1])
    return score*level[:,None].astype('f')


def mix(args, ending):
    name = 'Moonlit-Duel-' + ending
    loop = ending == 'Loop'
    folder = WORK/('mix-'+ending)
    folder.mkdir(exist_ok=True)
    with (WORK/(name+'-trace.csv')).open(encoding='utf-8-sig', newline='') as csvfile:
        rows = list(csv.DictReader(csvfile))
    assert [int(r['frame']) for r in rows] == list(range(3600))
    ambient, motion = air.render(rows, loop)
    weapons, impacts = steel.render(rows, loop)
    lantern(rows, loop, motion, impacts)
    f = np.arange(SAMPLES)/FRAME
    last = at(rows,'climax')
    ambient *= np.interp(f-last, [-119,-55,-20,-1,16,68,140],
                         [1,.7,.12,.07,.14,.68,1])[:, None]
    motion *= np.interp(f-last, [-39,-14,0,16],[1,.18,.13,1])[:,None]
    # Very short early reflections keep the dry timber part of the same space.
    for channel, lag in enumerate((1230,1847)):
        motion[lag:,channel] += .074*motion[:-lag,channel]
    # The bank across the water is farther away than the first boards.
    # Decorrelated, dark reflections put the steel in the open valley.
    for channel in range(2):
        direct = weapons[:,channel].copy()
        dark = np.convolve(direct, np.hanning(14).astype('f')/6.5, 'same')
        for delay, gain in [(61,.116),(92,.077),(131,.062),(176,.041),(230,.027)]:
            shift = (delay + channel*(delay%11))*48
            weapons[shift:,channel] += gain*dark[:-shift]
    stems = [ambient, motion, weapons, impacts, music(args.score, rows)]
    master = np.zeros_like(motion)
    for stem, track in zip(NAMES, stems):
        write(folder/(stem+'.wav'), track)
        master += track*getattr(args,stem)
    peak = np.max(abs(master))
    master *= .735/max(.735,peak)
    if not loop:
        master[-4800:] *= np.linspace(1,0,4800)[:,None]
    write(folder/'master.wav',master)
    out = ROOT/'previews'/'Nocturne'
    out.mkdir(parents=True,exist_ok=True)
    sp.run(['ffmpeg','-v','error','-y','-nostdin','-i',str(WORK/(name+'.mp4')),
            '-i',str(folder/'master.wav'),'-map','0:v','-map','1:a','-c:v','copy',
            '-c:a','aac','-b:a','320k','-ar',str(SR),'-movie_timescale','60000',
            '-movflags','+faststart',str(out/(name+'.mp4'))],check=True)
    print(ending, 'peak',np.max(abs(master)),'rms',np.sqrt(np.mean(master**2)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--score',type=Path,required=True)
    parser.add_argument('--ending',choices=('Loop','Cinematic','Both'),default='Both')
    for name, gain in zip(NAMES,[.82,1.01,1.09,1.15,1.03]):
        parser.add_argument('--'+name,type=float,default=gain)
    opt = parser.parse_args()
    for version in (['Cinematic','Loop'] if opt.ending == 'Both' else [opt.ending]):
        mix(opt, version)
