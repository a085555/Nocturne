// Keep binary data out of PowerShell's text pipeline. Run via film.ps1.
const {spawn, execFileSync} = require('node:child_process')
const {readFileSync, writeFileSync, statSync} = require('node:fs')
const {resolve} = require('node:path')
const {pipeline} = require('node:stream/promises')
const {once} = require('node:events')

async function render() {
    const args = process.argv.slice(2, 12)
    const name = args[0]
    if (!/^[A-Za-z0-9_-]+$/.test(name)) throw new Error('Invalid film name')
    const [start, frames, w, h] = args.slice(1, 5).map(Number)
    const [gray, nvenc, rawFrame] = process.argv.slice(12).map(Number)
    const target = name + '.mp4'
    const begin = Date.now()
    const codec = nvenc
        ? ['-c:v','h264_nvenc','-preset','p6','-tune','hq','-rc','vbr','-cq','14','-b:v','0','-multipass','fullres']
        : ['-c:v','libx264','-preset','veryfast','-crf','12','-threads','6']
    const filter = 'scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=accurate_rnd+full_chroma_int,format=yuv420p,setsar=1'
        + (gray ? ',hue=s=0' : '')
    const source = spawn(resolve('film.exe'), args, {windowsHide:true, stdio:['ignore','pipe','inherit']})
    const sink = spawn('ffmpeg', ['-nostdin','-loglevel','error','-y','-f','rawvideo','-pixel_format','bgr0',
        '-video_size',w+'x'+h,'-framerate','60','-i','pipe:0','-an','-filter_threads','3','-vf',filter,
        '-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709', ...codec, '-g','120',
        '-movie_timescale','60000','-movflags','+faststart',target], {windowsHide:true, stdio:['pipe','ignore','inherit']})

    // Tee only the requested uncompressed frame, even across arbitrary pipe boundaries.
    const stride = w*h*4
    const offset = (rawFrame-start)*stride
    const reference = rawFrame >= 0 ? Buffer.alloc(stride) : null
    let bytes = 0
    source.stdout.on('data', chunk => {
        if (reference && bytes < offset+stride && bytes+chunk.length > offset) {
            chunk.copy(reference, Math.max(0,bytes-offset), Math.max(0,offset-bytes))
        }
        bytes += chunk.length
    })
    const [[capture], [encode]] = await Promise.all([
        once(source,'close'), once(sink,'close'), pipeline(source.stdout,sink.stdin)
    ])
    if (capture !== 0 || encode !== 0 || bytes !== stride*frames) {
        throw new Error('Capture '+capture+' encoder '+encode+' expected '+stride*frames+' bytes, received '+bytes)
    }
    if (reference) writeFileSync(name+'.bgr0', reference)
    const info = execFileSync('ffprobe', ['-v','error','-show_streams','-of','json',target], {windowsHide:true})
    const [video] = JSON.parse(info).streams
    if (+video.nb_frames !== frames || video.width !== w || video.height !== h || video.avg_frame_rate !== '60/1'
        || +video.start_time !== 0 || Math.abs(+video.duration - frames/60) > 1e-6) throw new Error('Stream check failed')
    const samples = readFileSync(name+'-paint.csv','utf8').trim().split(/\r?\n/).slice(1)
    if (samples.length !== frames) throw new Error('Missing render timings')
    const paint = samples.map(row => Number(row.split(',')[1])).sort((a,b) => a-b)
    const ms = p => (paint[Math.floor((frames-1)*p)]/1000).toFixed(3)
    console.log(target+' '+frames+' frames '+w+'x'+h+' @ 60fps '+(statSync(target).size/1e6).toFixed(1)+' MB '
        +((Date.now()-begin)/1000).toFixed(2)+' s elapsed')
    console.log('Artwork ms p50='+ms(.5)+' p95='+ms(.95)+' p99='+ms(.99)+' max='+ms(1))
}
render().catch(error => { console.error(error); process.exitCode=1 })
