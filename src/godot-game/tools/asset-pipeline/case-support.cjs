'use strict';
// Helpers shared by several case modules. This module sits outside cases/, so case discovery never loads it as a case.
// The runner and case modules are required lazily, inside the functions that use them.
const fs=require('node:fs'),path=require('node:path');
const {ROOT,need,document,hash,sharedFile}=require('./content.cjs');
const workspace=require('../workspace-paths.cjs');

/** Reads a 16-bit stereo 44.1 kHz PCM WAV file and returns its format, frame count and PCM hash. */
function pcm(value){
  need(value.length>44&&value.toString('ascii',0,4)==='RIFF'&&value.readUInt32LE(4)+8===value.length&&
    value.toString('ascii',8,12)==='WAVE','WAV_HEADER');
  let offset=12,format,data;
  while(offset+8<=value.length){
    const id=value.toString('ascii',offset,offset+4),size=value.readUInt32LE(offset+4),start=offset+8;
    need(start+size<=value.length,'WAV_TRUNCATED');
    if(id==='fmt '){need(!format&&size>=16,'WAV_FORMAT');format={encoding:value.readUInt16LE(start),channels:value.readUInt16LE(start+2),
      rate:value.readUInt32LE(start+4),byteRate:value.readUInt32LE(start+8),align:value.readUInt16LE(start+12),bits:value.readUInt16LE(start+14)};}
    if(id==='data'){need(!data,'WAV_DATA_DUPLICATE');data=value.subarray(start,start+size);}
    offset=start+size+(size%2);
  }
  need(format&&data&&format.encoding===1&&format.channels===2&&format.rate===44100&&format.bits===16&&
    format.align===4&&format.byteRate===176400&&data.length>0&&data.length%4===0,'WAV_PCM');
  return {...format,frames:data.length/4,pcmBytes:data.length,pcmSha256:hash(data)};
}

/** Returns the non-console Godot executable after checking it against the pinned downloaded archive entry. */
async function authenticate(context){
 const runner=require('./check.cjs');
 const tool=require('./cases/items.cjs').engine(),pin=document(ROOT,'src/godot-game/tools/verification/toolchain.json').archives['win32-x64'];
 const archive=sharedFile('downloads',pin.file);need(fs.statSync(archive).size<=268435456&&hash(fs.readFileSync(archive))===pin.sha256,'BODY_ARCHIVE_PIN');
 const result=await runner.command(context,'body-native-origin','powershell.exe',['-NoProfile','-NonInteractive','-Command',"Add-Type -AssemblyName System.IO.Compression.FileSystem; $zip=[IO.Compression.ZipFile]::OpenRead('"+sharedFile('downloads','Godot_v4.7.2-stable_mono_win64.zip').replaceAll("'","''")+"'); try { $entry=$zip.Entries | Where-Object { $_.FullName -ceq 'Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe' }; if(@($entry).Count -ne 1){throw 'ARCHIVE_ENTRY'}; $stream=$entry.Open(); try { $sha=[Security.Cryptography.SHA256]::Create(); [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant() } finally { $stream.Dispose() } } finally { $zip.Dispose() }"]);
 const executable=path.join(path.dirname(tool.executable),pin.executable.replace('_console.exe','.exe'));need(hash(fs.readFileSync(executable))===result.stdout.trim()&&!executable.endsWith('_console.exe'),'BODY_NONCONSOLE_PIN');return executable;
}

/** The isolated child environment for dotnet and Godot children of a case. */
function isolated(){return {...workspace.isolationEnv(ROOT),PHASE1_ROOT:ROOT};}

// The defense and building inputs that world cases fingerprint before and after a run.
const DEFENSE_INPUTS=['src/godot-game/assets/buildings/defenses.png','src/godot-game/content/packs/defenses.json',
  'src/godot-game/content/packs/common.json','src/godot-game/content/packs/main-buildings.json'];
const STATE_OWN=['src/godot-game/assets/characters/structural-guard.png','src/godot-game/content/packs/guards.json','src/godot-game/content/world/defense-assemblies.json','src/godot-game/inspection/BuildingPreview.cs'];
function stateFiles(){return [...new Set([...DEFENSE_INPUTS,...STATE_OWN,...require('./cases/animation.cjs').files(),...require('./cases/main-buildings.cjs').STATE_FILES])];}

// Python helpers for the image verifiers. A verifier imports Image itself (from PIL import Image) and then includes
// this text. The verifiers run on the pinned Python, whose Pillow version the documented setup installs and checks.
const IMAGE_HELPERS=String.raw`import hashlib,json,types,warnings
Image.MAX_IMAGE_PIXELS=16777216
warnings.simplefilter('error',Image.DecompressionBombWarning)
def _need(ok,code):
 if not ok:raise ValueError(code)
def _sha(value):return hashlib.sha256(value).hexdigest()
def _digest(file):
 with file.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def _loads(value):
 def pairs(items):
  result={}
  for key,item in items:
   _need(key not in result and key not in ('__proto__','constructor','prototype'),'JSON_KEY');result[key]=item
  return result
 return json.loads(value.decode('utf-8',errors='strict'),object_pairs_hook=pairs,parse_constant=lambda _:_need(False,'JSON_NUMBER'))
def _image_info(image):
 rgba=image.convert('RGBA');alpha=rgba.getchannel('A')
 return {'width':rgba.width,'height':rgba.height,'rgbaSha256':_sha(rgba.tobytes()),'alphaBBox':list(alpha.getbbox()) if alpha.getbbox() else None,'alphaValues':sorted(set(alpha.tobytes())),'visiblePixels':sum(x>0 for x in alpha.tobytes())}
m=types.SimpleNamespace(need=_need,sha=_sha,digest=_digest,loads=_loads,image_info=_image_info)
`;

module.exports={pcm,authenticate,isolated,STATE_OWN,stateFiles,IMAGE_HELPERS};
