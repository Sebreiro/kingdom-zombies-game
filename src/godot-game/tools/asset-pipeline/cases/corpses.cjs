'use strict';
// `appearance.corpses` and `appearance.crowds`: rig humanoids in the corpse and crowd previews.
// A compiled harness loads the built game assembly and drives CorpsePreview and CrowdPreview directly; the layers
// each rig shows are then compared with the fits document here.
const fs = require('node:fs'), path = require('node:path'), equal = require('node:util').isDeepStrictEqual;
const runner = require('../check.cjs');
const {ROOT, inside, bytes, document, write, hash, need} = require('../content.cjs');
const rig = require('./animation.cjs');

const {BODIES} = rig;
const OWN = ['src/godot-game/core/population/AppearanceState.cs', 'src/godot-game/inspection/CorpsePreview.cs',
  'src/godot-game/content/packs/corpses-wildlife.json', 'src/godot-game/tests/verification/AppearanceStateTests.cs',
  'tools/phase4/cases/corpses.cjs', 'src/godot-game/inspection/CrowdPreview.cs',
  'src/godot-game/content/fixtures/crowds.json', 'src/godot-game/content/packs/player-identities.json',
  'src/godot-game/assets/characters/identity-wildlife.png', 'src/godot-game/content/packs/ui-identity.json',
  'src/godot-game/content/packs/items-25-29.json', 'src/godot-game/assets/characters/rig/icons.svg',
  'src/godot-game/inspection/rig/RigFigure.cs', 'src/godot-game/inspection/rig/RigScenes.cs'];
const FULL = {torso: 'IT-13', headwear: 'IT-18', backpack: 'IT-24', left: 'IT-03', right: 'IT-04'};

function files() {
  return [...new Set([...rig.files(), ...OWN])];
}

function fingerprint() {
  return files().map(file => ({file, sha256: hash(bytes(ROOT, file, 67108864))}));
}

const HARNESS = String.raw`using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
namespace KingdomZombies.AppearanceProof;
public sealed partial class AppearanceHarness : Node
{
 private Assembly _assembly=null!;
 private readonly List<object> _appearanceChecks=new();
 private readonly List<object> _corpseSamples=new();
 private readonly List<object> _sourceRows=new();
 private readonly List<object> _crowdChecks=new();
 private readonly List<object> _crowdRows=new();
 private readonly List<object> _wildlifeRows=new();
 private readonly List<object> _definitionRows=new();
 private static void Check(bool pass,string id){if(!pass)throw new InvalidOperationException("APPEARANCE_OBSERVATION "+id);}
 private void A(bool pass,string id){_appearanceChecks.Add(new{id,pass});Check(pass,"appearance-"+id);}
 private void Q(bool pass,string id){_crowdChecks.Add(new{id,pass});Check(pass,"crowd-"+id);}
 private static JsonElement Read(string path){using var doc=JsonDocument.Parse(FileAccess.GetFileAsBytes("res://"+path));return doc.RootElement.Clone();}
 private Type CorpseType()=>_assembly.GetType("KingdomZombies.Inspection.CorpsePreview",true)!;
 private Type CrowdType()=>_assembly.GetType("KingdomZombies.Inspection.CrowdPreview",true)!;
 private object C(object owner,string name,params object[] args)=>CorpseType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(owner,args)!;
 private object D(object owner,string name,params object[] args)=>CrowdType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(owner,args)!;
 private JsonElement CS(object owner)=>(JsonElement)CorpseType().GetProperty("Snapshot",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(owner)!;
 private static JsonElement Equipment(params (string slot,string item)[] entries)=>JsonSerializer.SerializeToElement(entries.ToDictionary(x=>x.slot,x=>x.item,StringComparer.Ordinal));
 private object OpenCorpse(Node2D root,Func<string,byte[]?>? read=null){var gateway=Activator.CreateInstance(_assembly.GetType("KingdomZombies.Proofs.MainThreadGateway")!,true)!;read??=file=>FileAccess.GetFileAsBytes("res://"+file);return CorpseType().GetMethod("Open",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{root,gateway,read})!;}
 // The pile and meat icons of an owner.
 private static Sprite2D[] Loot(Node root)=>root.FindChildren("*","Sprite2D",true,false).OfType<Sprite2D>().Where(x=>x.HasMeta("item")).ToArray();
 // The rig of a humanoid owner and the equipment layers it shows, in draw order.
 private static Node2D? Rig(Node root)=>root.GetNodeOrNull<Node2D>("Visual/Rig");
 private static Polygon2D[] Shown(Node root)=>Rig(root) is { } rig?rig.GetNode("Art").GetChildren().OfType<Polygon2D>().Where(x=>x.HasMeta("slot")&&x.Visible).ToArray():Array.Empty<Polygon2D>();
 private static string Slot(Polygon2D layer)=>layer.GetMeta("slot").AsString();
 private static string Layers(Node root)=>Rig(root)!.GetMeta("layers").AsString();
 private static bool Crowned(Node root)=>Layers(root).Split(',').Contains("Crown");
 private static int BodyLayers(Node root)=>Rig(root)!.GetNode("Art").GetChildren().OfType<Polygon2D>().Count(x=>!x.HasMeta("slot")&&x.Visible&&x.Texture is not null);
 private static float[] Pose(Node root)=>Rig(root)!.GetNode("Skeleton").FindChildren("*","Bone2D",true,false).OfType<Bone2D>().SelectMany(x=>new[]{x.Rotation,x.Position.Y}).ToArray();
 private static bool Differs(float[] a,float[] b)=>a.Length!=b.Length||a.Zip(b,(x,y)=>Math.Abs(x-y)).Max()>.01f;
 private static (double time,float[] pose) Stage(Node root,string clip){Check(Rig(root)!.GetMeta("clip").AsString()==clip,"stage-clip-"+clip);return (Rig(root)!.GetMeta("time").AsDouble(),Pose(root));}
 // The rig wears exactly the given equipment: every entry has a shown layer, no other layer is shown, and each
 // shown layer is textured and skinned to the skeleton of this rig.
 private static void GearSet(Action<bool,string> check,Node root,JsonElement gear,string id){
  var shown=Shown(root);var skeleton=Rig(root)!.GetNode("Skeleton");
  check(string.Join(",",shown.Select(x=>x.Name.ToString()))==Layers(root),id+"-layers-are-the-shown-polygons");
  foreach(var entry in gear.EnumerateObject())check(shown.Any(x=>Slot(x)==entry.Name&&x.GetMeta("item").AsString()==(entry.Name is "crown"?"crown":entry.Value.GetString())),id+"-present-"+entry.Name);
  check(shown.All(x=>gear.TryGetProperty(Slot(x),out var item)&&x.GetMeta("item").AsString()==(Slot(x) is "crown"?"crown":item.GetString())),id+"-no-stale-gear");
  check(shown.All(x=>x.Texture is not null&&x.Polygon.Length>=3&&x.GetNodeOrNull(x.Skeleton)==skeleton),id+"-skinned-source-layers");
  check(BodyLayers(root)>0&&Rig(root)!.GetChildren().OfType<AnimationMixer>().Count()==0,id+"-frozen-body");
 }
 private async Task Corpses(){
  var root=new Node2D();AddChild(root);var neighbour=new Node2D();AddChild(neighbour);var subject=OpenCorpse(root);var other=OpenCorpse(neighbour);
  var full=Equipment(("torso","IT-13"),("headwear","IT-18"),("backpack","IT-24"),("left","IT-03"),("right","IT-04"));
  C(other,"Restore","CH-01","corpse",full,false,1);string neighbourSample=CS(other).GetRawText(),neighbourLayers=Layers(neighbour);float[] neighbourPose=Pose(neighbour);
  var borrowed=Rig(neighbour)!.GetNode<Polygon2D>("Art/Body_Torso").Texture;using var saved=borrowed.GetImage();byte[] pixels=saved.GetData();
  foreach(string body in Enumerable.Range(1,8).Select(i=>"CH-0"+i))foreach(int facing in new[]{-1,1}){
   string id=body+(facing<0?"-left":"-right");
   var crowned=Equipment(("torso","IT-13"),("headwear","IT-18"),("backpack","IT-24"),("left","IT-03"),("right","IT-04"),("crown","K21"));
   C(subject,"Reset");C(subject,"Restore",body,"alive",crowned,true,facing);
   A(Rig(root)!.GetMeta("body").AsString()==body&&Math.Sign(Rig(root)!.Scale.X)==facing&&Rig(root)!.Scale.Y>0,id+"-live-rig-of-the-body");
   GearSet(A,root,crowned,id+"-live");A(Crowned(root),id+"-live-crown");
   var standing=Stage(root,"idle");bool outlineDrawn;int outlineHeight;using(var outline=root.GetNode<Sprite2D>("Visual/SelectedOutline").Texture.GetImage()){outlineDrawn=!outline.IsInvisible();outlineHeight=outline.GetUsedRect().Size.Y;}
   A(outlineDrawn&&outlineHeight>=30&&outlineHeight<=60,id+"-selected-rig-outline-"+outlineHeight);
   A(root.HasNode("Visual/SelectedMarker")&&root.HasNode("Visual/ContactShadow"),id+"-selected-marker");
   C(subject,"TriggerDeath");A(!Crowned(root),id+"-no-crown-loot");
   var first=Stage(root,"death");C(subject,"Advance",.36);var second=Stage(root,"death");C(subject,"Advance",.35);var third=Stage(root,"death");
   A(first.time>0&&first.time<second.time&&second.time<third.time,id+"-collapse-advances");
   A(Differs(standing.pose,first.pose)&&Differs(first.pose,second.pose)&&Differs(second.pose,third.pose),id+"-collapse-poses");
   C(subject,"Advance",5d);var rest=Stage(root,"death");A(rest.time==third.time&&!Differs(rest.pose,third.pose),id+"-corpse-pose-stays");
   GearSet(A,root,full,id+"-stable");
   A(CS(subject).GetProperty("persistent").GetBoolean()&&!CS(subject).GetProperty("transientVisible").GetBoolean()&&CS(subject).GetProperty("eventCount").GetInt64()==1,id+"-persistent-after-expiry");
   A(root.HasNode("Visual/SelectedMarker"),id+"-selected-corpse-marker");
   using(var lying=root.GetNode<Sprite2D>("Visual/SelectedOutline").Texture.GetImage())A(!lying.IsInvisible()&&lying.GetUsedRect().Size.X>=28&&lying.GetUsedRect().Size.Y<=26&&lying.GetUsedRect().Size.Y<outlineHeight,id+"-selected-corpse-outline-lies-flat-"+lying.GetUsedRect().Size);
   foreach(string removed in new[]{"backpack","torso","headwear","left","right"}){
    var remaining=JsonSerializer.SerializeToElement(full.EnumerateObject().Where(x=>x.Name!=removed).ToDictionary(x=>x.Name,x=>x.Value.GetString(),StringComparer.Ordinal));
    C(subject,"Restore",body,"corpse",remaining,false,facing);GearSet(A,root,remaining,id+"-remove-"+removed);
    A(!Shown(root).Any(x=>Slot(x)==removed),id+"-retired-"+removed);A(!root.HasNode("Visual/SelectedOutline")&&!root.HasNode("Visual/SelectedMarker"),id+"-unselected-no-outline-"+removed);
   }
   C(subject,"Restore",body,"corpse",Equipment(),false,facing);A(Shown(root).Length==0&&Layers(root).Length==0&&BodyLayers(root)>0,id+"-no-default-coat");
   C(subject,"Restore",body,"corpse",full,false,facing);GearSet(A,root,full,id+"-repopulated");
   _corpseSamples.Add(new{body,facing,scale=Rig(root)!.Scale.X,clip=Rig(root)!.GetMeta("clip").AsString(),time=Rig(root)!.GetMeta("time").AsDouble(),stages=new[]{first.time,second.time,third.time},layers=Layers(root),bodyLayers=BodyLayers(root),selectedOutlineDrawn=outlineDrawn,gear=CS(subject).GetProperty("equipment"),persistent=true});
   C(subject,"Reset");await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
  }
  foreach(string body in new[]{"rabbit","deer"}){var meat=Equipment(("meat","IT-10"));C(subject,"Restore",body,"wildlife-alive",meat,true,1);C(subject,"TriggerDeath");C(subject,"Advance",3d);var sprite=root.GetNode<Sprite2D>("Visual/Wildlife");string endpoint=body=="rabbit"?"common.r.9577":"common.r.10791";A(sprite.GetMeta("source").AsString()==endpoint,body+"-final-endpoint");var resource=Read("content/packs/common.json").GetProperty("resources").EnumerateArray().Single(x=>x.GetProperty("id").GetString()==endpoint);using var source=new Image();A(source.LoadPngFromBuffer(FileAccess.GetFileAsBytes("res://assets/common/donor-kit.png"))==Error.Ok,body+"-source-load");var rect=resource.GetProperty("atlasRect");using var expected=source.GetRegion(new Rect2I(rect[0].GetInt32(),rect[1].GetInt32(),rect[2].GetInt32(),rect[3].GetInt32()));using var actual=sprite.Texture.GetImage();A(VisibleSame(actual,expected),body+"-actual-retained-endpoint-pixels");A(Rig(root) is null&&Loot(root).Length==1&&Loot(root)[0].GetMeta("item").AsString()=="IT-10",body+"-actual-meat-carrier");C(subject,"Restore",body,"wildlife",Equipment(),false,-1);A(Loot(root).Length==0&&root.HasNode("Visual/Wildlife"),body+"-looted-carcass-remains");}
  C(subject,"Restore","pile","pile",Equipment(),true,1);A(!CS(subject).GetProperty("selectable").GetBoolean()&&Loot(root).Length==0&&Rig(root) is null&&!root.HasNode("Visual/SelectedOutline"),"empty-pile");
  C(subject,"Restore","pile","pile",full,true,1);A(Loot(root).Length==5&&Rig(root) is null&&root.HasNode("Visual/SelectedMarker"),"nonempty-selected-actual-loot");using(var outline=root.GetNode<Sprite2D>("Visual/SelectedOutline").Texture.GetImage())A(!outline.IsInvisible(),"pile-nonempty-pixel-outline");
  C(subject,"Restore","pile","pile",Equipment(("backpack","IT-23")),true,1);A(Loot(root).Length==1&&Loot(root)[0].GetMeta("item").AsString()=="IT-23","repopulated-pile-authority");
  // The tools and the potatoes of the camp lie in a pile with their icons, and a corpse holds them with their drawings.
  foreach(var held in new[]{Equipment(("left","IT-25"),("right","IT-26")),Equipment(("left","IT-28"),("right","IT-26"))}){
   string pair=held.GetProperty("left").GetString()+"-"+held.GetProperty("right").GetString();C(subject,"Restore","pile","pile",held,true,1);
   A(Loot(root).Select(x=>x.GetMeta("item").AsString()).SequenceEqual(held.EnumerateObject().Select(x=>x.Value.GetString()!),StringComparer.Ordinal)&&Loot(root).All(Icon),"camp-item-icons-"+pair);
   using(var outline=root.GetNode<Sprite2D>("Visual/SelectedOutline").Texture.GetImage())A(!outline.IsInvisible(),"camp-item-outline-"+pair);
   C(subject,"Restore","CH-01","corpse",held,true,1);A(Loot(root).Length==0&&Shown(root).Length>=2,"camp-item-held-"+pair);GearSet(A,root,held,"camp-item-corpse-"+pair);
  }
  C(subject,"Restore","guard","structural",Equipment(),true,1);C(subject,"TriggerDeath");C(subject,"Advance",1d);A(Rig(root) is null&&root.FindChildren("*","Sprite2D",true,false).Count==0&&!CS(subject).GetProperty("persistent").GetBoolean(),"structural-no-character-corpse-inventory-loot");
  for(int repeat=0;repeat<12;repeat++){C(subject,"Reset");C(subject,"Restore","CH-07","corpse",full,true,1);C(subject,"Restore","CH-07","corpse",full,true,1);C(subject,"Advance",6d);A(CS(subject).GetProperty("eventCount").GetInt64()==0&&CS(subject).GetProperty("currentLoops").GetInt32()==0&&!CS(subject).GetProperty("transientVisible").GetBoolean(),"H17-silent-"+repeat);A(root.GetChildCount()==1&&root.GetNode("Visual").GetChildren().Count(x=>x.Name.ToString().StartsWith("Rig",StringComparison.Ordinal))==1&&Rig(root)!.GetMeta("clip").AsString()=="death"&&root.FindChildren("*","AnimationMixer",true,false).Count==0&&root.FindChildren("*","Control",true,false).Count==0&&root.FindChildren("*","AudioStreamPlayer",true,false).Count==0,"H17-one-current-rig-no-replayed-players-"+repeat);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
  bool workerRejected=await Task.Run(()=>{try{C(subject,"Advance",0d);return false;}catch(TargetInvocationException error){return error.InnerException is InvalidOperationException;}});A(workerRejected,"worker-clock-rejected-before-native-or-state");
  foreach(string defect in new[]{"missing","hash","set","path"}){var invalid=JsonNode.Parse(FileAccess.GetFileAsBytes("res://content/packs/corpses-wildlife.json"))!.AsObject();if(defect is "set")invalid["sourceBindings"]!.AsArray().RemoveAt(0);if(defect is "hash")invalid["sourceBindings"]![0]!["sha256"]=new string('0',64);if(defect is "path")invalid["sourceBindings"]![0]!["file"]="content/../escape.json";Func<string,byte[]?> read=file=>file=="content/packs/corpses-wildlife.json"?JsonSerializer.SerializeToUtf8Bytes(invalid):file=="content/packs/common.json"&&defect is "missing"?null:FileAccess.GetFileAsBytes("res://"+file);var failedRoot=new Node2D();AddChild(failedRoot);string? message=null;try{OpenCorpse(failedRoot,read);}catch(TargetInvocationException error)when(error.InnerException is System.IO.InvalidDataException){message=error.InnerException.Message;}A(message is not null&&failedRoot.GetChildCount()==0,"binding-"+defect);_sourceRows.Add(new{id="binding-"+defect,message});failedRoot.QueueFree();}
  // A body whose rig sources are missing or changed is refused by name, and the same preview still shows other bodies.
  foreach(string defect in new[]{"bodies-missing","scene-missing","scene-changed"}){Func<string,byte[]?> read=file=>file=="content/packs/bodies-c.json"&&defect is "bodies-missing"?null:file=="assets/characters/rig/ch06.tscn"&&defect is "scene-missing"?null:file=="assets/characters/rig/ch06.tscn"&&defect is "scene-changed"?FileAccess.GetFileAsBytes("res://"+file).Append((byte)10).ToArray():FileAccess.GetFileAsBytes("res://"+file);var failedRoot=new Node2D();AddChild(failedRoot);var failed=OpenCorpse(failedRoot,read);string? message=null;try{C(failed,"Restore","CH-06","corpse",full,false,1);}catch(TargetInvocationException error)when(error.InnerException is System.IO.InvalidDataException){message=error.InnerException.Message;}A(message is not null&&Rig(failedRoot) is null,"rig-"+defect);C(failed,"Restore","CH-01","corpse",full,false,1);GearSet(A,failedRoot,full,"rig-"+defect+"-other-body");_sourceRows.Add(new{id="rig-"+defect,message});C(failed,"Close");failedRoot.QueueFree();}
  using(var current=borrowed.GetImage())A(current.GetData().SequenceEqual(pixels)&&CS(other).GetRawText()==neighbourSample&&Layers(neighbour)==neighbourLayers&&!Differs(Pose(neighbour),neighbourPose),"borrowed-neighbour-immutable");
  C(subject,"Close");bool closed=false;try{C(subject,"Advance",1d);}catch(TargetInvocationException error){closed=error.InnerException is InvalidOperationException;}A(closed&&!root.HasNode("Visual"),"closed-late-clock-fence");C(other,"Close");root.QueueFree();neighbour.QueueFree();
 }
 private static bool VisibleSame(Image a,Image b){if(a.GetSize()!=b.GetSize())return false;for(int y=0;y<a.GetHeight();y++)for(int x=0;x<a.GetWidth();x++){var p=a.GetPixel(x,y);var q=b.GetPixel(x,y);if(p.A!=q.A||(p.A>0&&(p.R!=q.R||p.G!=q.G||p.B!=q.B)))return false;}return true;}
 private static bool Icon(Sprite2D sprite){
  string item=sprite.GetMeta("item").AsString();int number=int.Parse(item[3..],System.Globalization.CultureInfo.InvariantCulture);
  var pack=Read("content/packs/items-"+(number<=10?"01-10":number<=24?"11-24":"25-29")+".json");string atlas=pack.GetProperty("atlas").GetProperty("path").GetString()!;
  string key=pack.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetString()==item).GetProperty("canonicalIcon").GetString()!;
  if(!atlas.EndsWith(".svg",StringComparison.Ordinal))return sprite.Scale==Vector2.One&&Pixels(sprite,pack,atlas,key);
  // The engine rasterizes the vector sheet, so its icon is proven by the sheet, the cell and the size on screen.
  var r=pack.GetProperty("parts").EnumerateArray().Single(p=>p.GetProperty("key").GetString()==key).GetProperty("atlasRect");
  using var image=sprite.Texture.GetImage();return sprite.Texture is AtlasTexture part&&part.Atlas.ResourcePath=="res://"+atlas&&part.Region==new Rect2(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32())&&sprite.Scale==new Vector2(0.125f,0.125f)&&!image.IsInvisible();
 }
 private static bool Pixels(Sprite2D sprite,JsonElement pack,string atlas,string key){
  var part=pack.GetProperty("parts").EnumerateArray().Single(p=>p.GetProperty("key").GetString()==key);var r=part.GetProperty("atlasRect");using var source=new Image();Check(source.LoadPngFromBuffer(FileAccess.GetFileAsBytes("res://"+atlas))==Error.Ok,"source-image");using var expected=source.GetRegion(new Rect2I(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32()));using var actual=sprite.Texture.GetImage();return VisibleSame(actual,expected);
 }
 private void DefinitionControl(string id,Action<JsonObject> mutate,string diagnostic,bool accepted=false,bool bind=true){
  const string identityPath="content/packs/player-identities.json";
  var identity=JsonNode.Parse(utf8Json:FileAccess.GetFileAsBytes(path:"res://"+identityPath))!.AsObject();
  var fixture=JsonNode.Parse(utf8Json:FileAccess.GetFileAsBytes(path:"res://content/fixtures/crowds.json"))!.AsObject();
  mutate(obj:identity);
  byte[] data=JsonSerializer.SerializeToUtf8Bytes(value:identity);
  string digest=Convert.ToHexStringLower(inArray:SHA256.HashData(source:data));
  if(bind){foreach(JsonNode? row in fixture["bindings"]!.AsArray()){if(StringComparer.Ordinal.Equals(x:row!["file"]!.GetValue<string>(),y:identityPath)){row["sha256"]=digest;}}}
  bool parentMatches=fixture["bindings"]!.AsArray().Any(predicate:row=>StringComparer.Ordinal.Equals(x:row!["file"]!.GetValue<string>(),y:identityPath)&&StringComparer.Ordinal.Equals(x:row["sha256"]!.GetValue<string>(),y:digest));
  var reads=new List<string>();
  Func<string,byte[]?> read=file=>{reads.Add(item:file);return StringComparer.Ordinal.Equals(x:file,y:identityPath)?data:StringComparer.Ordinal.Equals(x:file,y:"content/fixtures/crowds.json")?JsonSerializer.SerializeToUtf8Bytes(value:fixture):FileAccess.GetFileAsBytes(path:"res://"+file);};
  var root=new Node2D();AddChild(node:root);
  var gateway=Activator.CreateInstance(type:_assembly.GetType(name:"KingdomZombies.Proofs.MainThreadGateway",throwOnError:true)!,nonPublic:true)!;
  bool actualAccepted=false;string? exception=null,message=null;
  try{object subject=Activator.CreateInstance(type:CrowdType(),bindingAttr:BindingFlags.Instance|BindingFlags.NonPublic,binder:null,args:new object[]{root,gateway,read},culture:System.Globalization.CultureInfo.InvariantCulture)!;actualAccepted=true;D(owner:subject,name:"Close");}
  catch(TargetInvocationException error){exception=error.InnerException?.GetType().FullName;message=error.InnerException?.Message;}
  bool detached=root.GetChildCount()==0;
  bool pathSafe=reads.All(predicate:file=>!file.Contains(value:"escape",comparisonType:StringComparison.Ordinal));
  Q(pass:parentMatches==bind&&detached&&pathSafe&&(accepted?actualAccepted:!actualAccepted&&StringComparer.Ordinal.Equals(x:exception,y:"System.IO.InvalidDataException")&&StringComparer.Ordinal.Equals(x:message,y:diagnostic)),id:"definition-"+id);
  _definitionRows.Add(item:new{id,expectedAccepted=accepted,actualAccepted,parentMatches,detached,pathSafe,exception,message});
  root.QueueFree();
 }
 private void DefinitionControls(){
  DefinitionControl(id:"valid-baseline",mutate:p=>{},diagnostic:"",accepted:true);
  DefinitionControl(id:"outside-rect",mutate:p=>p["parts"]![0]!["atlasRect"]=new JsonArray(1024,0,16,16),diagnostic:"CROWD_PART_RECT");
  DefinitionControl(id:"duplicate-part",mutate:p=>p["parts"]!.AsArray().Add(item:p["parts"]![0]!.DeepClone()),diagnostic:"CROWD_PART_DUPLICATE");
  DefinitionControl(id:"zero-stop",mutate:p=>p["clips"]![1]!["stop"]=0,diagnostic:"CROWD_CLIP_STOP");
  DefinitionControl(id:"missing-frame-part",mutate:p=>p["clips"]![1]!["frames"]![0]!["part"]="common.r.missing",diagnostic:"CROWD_FRAME_PART");
  DefinitionControl(id:"unsorted-times",mutate:p=>p["clips"]![2]!["frames"]![0]!["time"]=.5,diagnostic:"CROWD_FRAME_ORDER");
  DefinitionControl(id:"wrong-parent-hash",mutate:p=>p["parts"]![0]!["atlasRect"]=new JsonArray(1024,0,16,16),diagnostic:"CROWD_BINDING_HASH content/packs/player-identities.json",bind:false);
  foreach(string field in new[]{"width","height"}){
   DefinitionControl(id:"dimension-mismatch-"+field,mutate:p=>p["atlas"]![field]=1,diagnostic:"CROWD_ATLAS_DIMENSIONS");
   DefinitionControl(id:"dimension-fraction-"+field,mutate:p=>p["atlas"]![field]=.5,diagnostic:"CROWD_ATLAS_DIMENSIONS");
   DefinitionControl(id:"dimension-missing-"+field,mutate:p=>p["atlas"]!.AsObject().Remove(propertyName:field),diagnostic:"CROWD_IDENTITY_FIELD "+field);
  }
  foreach(string target in new[]{"../escape.png","assets/characters/../escape.png","assets/characters/identity-wildlife.png/escape","/escape.png","assets\\escape.png","assets/characters/IDENTITY-wildlife.png"})DefinitionControl(id:"canonical-path-"+target,mutate:p=>p["atlas"]!["path"]=target,diagnostic:"CROWD_ATLAS_PATH");
  DefinitionControl(id:"bad-atlas-hash",mutate:p=>p["atlas"]!["sha256"]=new string(c:'0',count:64),diagnostic:"CROWD_ATLAS_HASH");
  foreach(JsonArray rect in new[]{new JsonArray(0,0,0,1),new JsonArray(-1,0,1,1),new JsonArray(0,0,1,-1),new JsonArray(0,108,1,1),new JsonArray(int.MaxValue,0,int.MaxValue,1),new JsonArray(0,0,.5,1),new JsonArray(0,0,"1",1),new JsonArray(0,0,1),new JsonArray(0,0,1,1,1)})DefinitionControl(id:"invalid-rect-"+rect.ToJsonString(),mutate:p=>p["parts"]![0]!["atlasRect"]=rect.DeepClone(),diagnostic:"CROWD_PART_RECT");
  DefinitionControl(id:"missing-rect",mutate:p=>p["parts"]![0]!.AsObject().Remove(propertyName:"atlasRect"),diagnostic:"CROWD_IDENTITY_FIELD atlasRect");
  DefinitionControl(id:"empty-parts",mutate:p=>p["parts"]=new JsonArray(),diagnostic:"CROWD_IDENTITY_COUNT parts");
  DefinitionControl(id:"bounded-part-count",mutate:p=>p["parts"]=new JsonArray(items:Enumerable.Range(start:0,count:4097).Select(selector:_=>(JsonNode)new JsonObject()).ToArray()),diagnostic:"CROWD_IDENTITY_COUNT parts");
  DefinitionControl(id:"empty-part-id",mutate:p=>p["parts"]![0]!["id"]="",diagnostic:"CROWD_IDENTITY_TEXT id");
  DefinitionControl(id:"long-part-id",mutate:p=>p["parts"]![0]!["id"]=new string(c:'a',count:161),diagnostic:"CROWD_IDENTITY_TEXT id");
  foreach(JsonArray offset in new[]{new JsonArray(0),new JsonArray(0,0,0),new JsonArray(513,0),new JsonArray(0,-513),new JsonArray("NaN",0),new JsonArray(1e100,0)})DefinitionControl(id:"invalid-offset-"+offset.ToJsonString(),mutate:p=>p["parts"]![0]!["registration"]!["offsetTopLeftExact"]=offset.DeepClone(),diagnostic:"CROWD_PART_OFFSET");
  DefinitionControl(id:"missing-offset",mutate:p=>p["parts"]![0]!["registration"]!.AsObject().Remove(propertyName:"offsetTopLeftExact"),diagnostic:"CROWD_IDENTITY_FIELD offsetTopLeftExact");
  DefinitionControl(id:"duplicate-clip",mutate:p=>p["clips"]!.AsArray().Add(item:p["clips"]![0]!.DeepClone()),diagnostic:"CROWD_CLIP_DUPLICATE");
  DefinitionControl(id:"long-clip-name",mutate:p=>p["clips"]![0]!["name"]=new string(c:'a',count:161),diagnostic:"CROWD_IDENTITY_TEXT name");
  foreach(double stop in new[]{-1d,60.01,1e100})DefinitionControl(id:"invalid-stop-"+stop.ToString(provider:System.Globalization.CultureInfo.InvariantCulture),mutate:p=>p["clips"]![0]!["stop"]=stop,diagnostic:"CROWD_CLIP_STOP");
  DefinitionControl(id:"nonboolean-loop",mutate:p=>p["clips"]![0]!["loop"]="true",diagnostic:"CROWD_CLIP_LOOP");
  DefinitionControl(id:"missing-loop",mutate:p=>p["clips"]![0]!.AsObject().Remove(propertyName:"loop"),diagnostic:"CROWD_CLIP_LOOP");
  DefinitionControl(id:"empty-frames",mutate:p=>p["clips"]![0]!["frames"]=new JsonArray(),diagnostic:"CROWD_IDENTITY_COUNT frames");
  DefinitionControl(id:"bounded-frame-count",mutate:p=>p["clips"]![0]!["frames"]=new JsonArray(items:Enumerable.Range(start:0,count:4097).Select(selector:_=>(JsonNode)new JsonObject()).ToArray()),diagnostic:"CROWD_IDENTITY_COUNT frames");
  foreach(double time in new[]{-1d,2d,1e100})DefinitionControl(id:"invalid-time-"+time.ToString(provider:System.Globalization.CultureInfo.InvariantCulture),mutate:p=>p["clips"]![0]!["frames"]![0]!["time"]=time,diagnostic:"CROWD_FRAME_TIME");
  DefinitionControl(id:"missing-first-zero",mutate:p=>p["clips"]![0]!["frames"]![0]!["time"]=.5,diagnostic:"CROWD_FRAME_ORDER");
  DefinitionControl(id:"equal-times",mutate:p=>p["clips"]![2]!["frames"]![1]!["time"]=0,diagnostic:"CROWD_FRAME_ORDER");
  foreach(string body in new[]{"rabbit","deer"}){
   foreach(string action in new[]{"idle","death","corpse"})DefinitionControl(id:"unknown-action-reference-"+body+action,mutate:p=>p["wildlife"]![body]![action]="missing",diagnostic:"CROWD_WILDLIFE_REFERENCE "+body+"/"+action);
   DefinitionControl(id:"missing-action-"+body,mutate:p=>p["wildlife"]![body]!.AsObject().Remove(propertyName:"idle"),diagnostic:"CROWD_IDENTITY_FIELD idle");
  }
  foreach(string shape in new[]{"square","triangle","diamond","cross"})DefinitionControl(id:"missing-polygon-"+shape,mutate:p=>p["shapePolygons"]!.AsObject().Remove(propertyName:shape),diagnostic:"CROWD_IDENTITY_FIELD "+shape);
  DefinitionControl(id:"polygon-too-few",mutate:p=>p["shapePolygons"]!["square"]=new JsonArray(new JsonArray(0,0),new JsonArray(1,0)),diagnostic:"CROWD_IDENTITY_COUNT square");
  DefinitionControl(id:"polygon-too-many",mutate:p=>p["shapePolygons"]!["square"]=new JsonArray(items:Enumerable.Range(start:0,count:4097).Select(selector:_=>(JsonNode)new JsonArray(0,0)).ToArray()),diagnostic:"CROWD_IDENTITY_COUNT square");
  foreach(JsonArray point in new[]{new JsonArray(0),new JsonArray(0,0,0),new JsonArray(513,0),new JsonArray(0,-513),new JsonArray("NaN",0),new JsonArray(1e100,0)})DefinitionControl(id:"polygon-point-"+point.ToJsonString(),mutate:p=>p["shapePolygons"]!["square"]![0]=point.DeepClone(),diagnostic:"CROWD_POLYGON_POINT square");
  DefinitionControl(id:"polygon-zero-area",mutate:p=>p["shapePolygons"]!["square"]=new JsonArray(new JsonArray(0,0),new JsonArray(1,0),new JsonArray(2,0)),diagnostic:"CROWD_POLYGON_AREA square");
  DefinitionControl(id:"polygon-crossing",mutate:p=>p["shapePolygons"]!["square"]=new JsonArray(new JsonArray(0,0),new JsonArray(4,4),new JsonArray(0,3),new JsonArray(4,0)),diagnostic:"CROWD_POLYGON_SIMPLE square");
  DefinitionControl(id:"polygon-duplicate",mutate:p=>p["shapePolygons"]!["square"]![1]=p["shapePolygons"]!["square"]![0]!.DeepClone(),diagnostic:"CROWD_POLYGON_SIMPLE square");
  DefinitionControl(id:"valid-boundaries-fractional-registration",mutate:p=>{p["parts"]![0]!["atlasRect"]=new JsonArray(511,107,1,1);p["parts"]![0]!["registration"]!["offsetTopLeftExact"]=new JsonArray(-512,.25);p["clips"]![0]!["stop"]=60;p["clips"]![0]!["frames"]!.AsArray().Add(item:new JsonObject{["time"]=60,["part"]=p["parts"]![0]!["id"]!.GetValue<string>()});},diagnostic:"",accepted:true);
  DefinitionControl(id:"valid-restored",mutate:p=>{},diagnostic:"",accepted:true);
 }
 private async Task Crowds(){
  DefinitionControls();
  var root=new Node2D();AddChild(root);var gateway=Activator.CreateInstance(_assembly.GetType("KingdomZombies.Proofs.MainThreadGateway")!,true)!;Func<string,byte[]?> read=file=>FileAccess.GetFileAsBytes("res://"+file);var crowd=Activator.CreateInstance(CrowdType(),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{root,gateway,read},System.Globalization.CultureInfo.InvariantCulture)!;D(crowd,"Attach");var surface=root.GetNode<Node2D>("Crowd");
  var actors=surface.GetChildren().OfType<Node2D>().Where(n=>n.HasMeta("actor_id")).ToArray();Q(actors.Length==600,"actual600-native-owners");int survivors=0,zombies=0,corpses=0,piles=0;
  foreach(var actor in actors){
   using var parsed=JsonDocument.Parse(actor.GetMeta("appearance").AsString());var s=parsed.RootElement;string id=actor.GetMeta("actor_id").AsString(),kind=s.GetProperty("kind").GetString()!,body=s.GetProperty("body").GetString()!;var loot=Loot(actor);
   if(kind is "pile"){
    piles++;Q(Rig(actor) is null&&loot.Length>=5&&loot.All(g=>g.Visible&&g.Texture is not null),id+"-actual-pile-icons");
    foreach(var icon in loot){string item=icon.GetMeta("item").AsString();Q(Icon(icon),id+"-independent-actual-icon-source-"+item);}
    _crowdRows.Add(new{id,body,kind,clip="",layers="",bodyLayers=0,facing=0f,loot=loot.Select(g=>new{slot=g.GetMeta("slot").AsString(),item=g.GetMeta("item").AsString()}).ToArray()});continue;
   }
   Q(Rig(actor) is not null&&loot.Length==0&&Rig(actor)!.GetMeta("body").AsString()==body,id+"-one-rig-of-its-body");
   GearSet(Q,actor,s.GetProperty("equipment"),id);Q(Shown(actor).Length>=5,id+"-real-current-gear-visible");
   Q(Rig(actor)!.GetMeta("clip").AsString()==(kind is "corpse"?"death":"idle"),id+"-pose-of-its-kind");
   if(kind is "corpse")corpses++;else if(body is "CH-01")survivors++;else zombies++;
   _crowdRows.Add(new{id,body,kind,clip=Rig(actor)!.GetMeta("clip").AsString(),layers=Layers(actor),bodyLayers=BodyLayers(actor),facing=Rig(actor)!.Scale.X,loot=Array.Empty<object>()});
  }
  Q(survivors==100&&zombies==300&&corpses==100&&piles==100,"independent-native100-300-200-counts");Q(surface.FindChildren("ContactShadow","Polygon2D",true,false).Count==600,"quiet-actual-contact-shadows");Q(surface.FindChildren("SelectedMarker","Polygon2D",true,false).Count==1&&surface.HasNode("corpse-000/Visual/SelectedMarker"),"selected-only-one-marker");
  var p=Read("content/packs/player-identities.json");foreach(var player in p.GetProperty("players").EnumerateArray()){int index=int.Parse(player.GetProperty("number").GetString()![1..],System.Globalization.CultureInfo.InvariantCulture)-1;var actor=surface.GetNode<Node2D>("survivor-"+index.ToString("D3",System.Globalization.CultureInfo.InvariantCulture));foreach(string form in new[]{"World","Teammate","Minimap"}){var shape=actor.GetNode<Polygon2D>("Visual/Identity/"+form+"/Shape");var name=actor.GetNode<Label>("Visual/Identity/"+form+"/Name");Q(shape.Polygon.Length>=3&&shape.Color==new Color(player.GetProperty("color").GetString()!)&&name.Text.Contains(player.GetProperty("number").GetString()!,StringComparison.Ordinal)&&name.Text.Contains(player.GetProperty("name").GetString()!,StringComparison.Ordinal),player.GetProperty("number").GetString()+"-redundant-"+form);}}
  Q(surface.GetNode("survivor-002/Visual/Identity").GetMeta("identity").AsString().Contains("diamond",StringComparison.Ordinal)&&surface.GetNode("survivor-003/Visual/Identity").GetMeta("identity").AsString().Contains("cross",StringComparison.Ordinal),"duplicate-Alex-distinct-number-shape");
  var leader=surface.GetNode<Node2D>("survivor-000");var heir=surface.GetNode<Node2D>("survivor-001");Q(Crowned(leader)&&!Crowned(heir),"K21-starts-on-the-leader");string heirGear=Layers(heir);D(crowd,"TransferControl","survivor-000","survivor-001");
  Q(!Crowned(leader)&&Crowned(heir)&&Shown(heir).Any(g=>Slot(g)=="headwear")&&string.Join(",",Layers(heir).Split(',').Where(x=>x!="Crown"))==heirGear,"real-K21-transfer-with-current-headgear");var crown=Shown(heir).Single(g=>g.Name.ToString()=="Crown");Q(crown.Texture is not null&&Slot(crown)=="crown"&&crown.GetMeta("item").AsString()=="crown","K21-actual-crown-layer");
  int visible=surface.FindChildren("*","CanvasItem",true,false).OfType<CanvasItem>().Count(x=>x.Visible);Color day=surface.Modulate;D(crowd,"SetNight",true);Q(surface.Modulate!=day&&surface.FindChildren("*","CanvasItem",true,false).OfType<CanvasItem>().Count(x=>x.Visible)==visible,"actual-night-no-gear-hidden");D(crowd,"SetNight",false);Q(surface.Modulate==day,"day-restored");
  var first=surface.GetNode<Node2D>("corpse-000");var second=surface.GetNode<Node2D>("corpse-001");Q(Math.Abs(first.Position.X-second.Position.X)<=4&&first.Position.Y==second.Position.Y,"actual-overlap-pair");string firstGear=Layers(first);D(crowd,"Select","corpse-001");Q(!first.HasNode("Visual/SelectedMarker")&&second.HasNode("Visual/SelectedMarker")&&surface.FindChildren("SelectedMarker","Polygon2D",true,false).Count==1&&Layers(first)==firstGear&&Shown(first).Length>=5,"overlap-selection-current-generation");using(var chosen=second.GetNode<Sprite2D>("Visual/SelectedOutline").Texture.GetImage())Q(!chosen.IsInvisible()&&!first.HasNode("Visual/SelectedOutline"),"selected-rig-outline-only-on-the-selection");var remaining=Equipment(("torso","IT-11"),("headwear","IT-14"),("left","IT-03"),("right","IT-04"));D(crowd,"RestoreRemaining","corpse-001",remaining);GearSet(Q,second,remaining,"remaining-gear");Q(!Shown(second).Any(g=>Slot(g)=="backpack")&&Shown(first).Any(g=>Slot(g)=="backpack")&&Layers(first)==firstGear,"remaining-gear-only-current-target");
  foreach(string body in new[]{"rabbit","deer"})foreach(var action in p.GetProperty("wildlife").GetProperty(body).EnumerateObject()){
   string actionId=action.Name;if(actionId is "corpse"){D(crowd,"Wildlife",body,actionId,12d,-1,true);var animal=surface.GetNode<Sprite2D>("Wildlife_"+body+"/Animal");Q(StringComparer.Ordinal.Equals(animal.GetMeta("source").AsString(),action.Value.GetString()),body+"-persistent-retained-final");continue;}
   var clip=p.GetProperty("clips").EnumerateArray().Single(x=>StringComparer.Ordinal.Equals(x.GetProperty("name").GetString(),action.Value.GetString()));foreach(var frame in clip.GetProperty("frames").EnumerateArray())foreach(int facing in new[]{-1,1}){double time=frame.GetProperty("time").GetDouble();D(crowd,"Wildlife",body,actionId,time,facing,true);var animal=surface.GetNode<Sprite2D>("Wildlife_"+body+"/Animal");string part=animal.GetMeta("source").AsString();var definition=p.GetProperty("parts").EnumerateArray().Single(x=>StringComparer.Ordinal.Equals(x.GetProperty("id").GetString(),part));var r=definition.GetProperty("atlasRect");using var atlas=new Image();Q(atlas.LoadPngFromBuffer(FileAccess.GetFileAsBytes("res://assets/characters/identity-wildlife.png"))==Error.Ok,"wildlife-source-atlas");using var expected=atlas.GetRegion(new Rect2I(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32()));using var actual=animal.Texture.GetImage();Q(VisibleSame(actual,expected)&&surface.HasNode("Wildlife_"+body+"/SelectedOutline")&&StringComparer.Ordinal.Equals(part,actionId is "death"&&time>=clip.GetProperty("stop").GetDouble()?body is "rabbit"?"common.r.9577":"common.r.10791":frame.GetProperty("part").GetString()),body+"-actual-cycle-pixels-"+actionId);_wildlifeRows.Add(new{body,action=actionId,time,facing,part});}
   if(actionId is "death"){D(crowd,"Wildlife",body,"death",clip.GetProperty("stop").GetDouble()+1,1,true);Q(StringComparer.Ordinal.Equals(surface.GetNode<Sprite2D>("Wildlife_"+body+"/Animal").GetMeta("source").AsString(),body is "rabbit"?"common.r.9577":"common.r.10791"),body+"-death-to-final-not-loop-start");}
  }
  D(crowd,"Wildlife","deer","idle",0d,1,false);Vector2 idle=surface.GetNode<Sprite2D>("Wildlife_deer/Animal").Position;D(crowd,"Wildlife","deer","hit",0d,1,false);Q(surface.GetNode<Sprite2D>("Wildlife_deer/Animal").Position==idle-new Vector2(1,0),"hit-small-visual-only-flinch");bool worker=await Task.Run(()=>{try{D(crowd,"SetNight",true);return false;}catch(TargetInvocationException e){return e.InnerException is InvalidOperationException;}});Q(worker,"worker-rejected");foreach(string defect in new[]{"count","identity","atlas"}){var fixture=JsonNode.Parse(FileAccess.GetFileAsBytes("res://content/fixtures/crowds.json"))!.AsObject();var identities=JsonNode.Parse(FileAccess.GetFileAsBytes("res://content/packs/player-identities.json"))!.AsObject();if(defect is "count")fixture["actors"]!.AsArray().RemoveAt(0);if(defect is "identity"){identities["players"]![0]!["color"]="#000000";foreach(var b in fixture["bindings"]!.AsArray())if(StringComparer.Ordinal.Equals(b!["file"]!.GetValue<string>(),"content/packs/player-identities.json"))b["sha256"]=Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(identities)));}Func<string,byte[]?> invalid=file=>StringComparer.Ordinal.Equals(file,"content/fixtures/crowds.json")?JsonSerializer.SerializeToUtf8Bytes(fixture):StringComparer.Ordinal.Equals(file,"content/packs/player-identities.json")?JsonSerializer.SerializeToUtf8Bytes(identities):defect is "atlas"&&StringComparer.Ordinal.Equals(file,"assets/characters/identity-wildlife.png")?new byte[]{1,2}:FileAccess.GetFileAsBytes("res://"+file);if(defect is not "identity")invalid=file=>StringComparer.Ordinal.Equals(file,"content/fixtures/crowds.json")?JsonSerializer.SerializeToUtf8Bytes(fixture):defect is "atlas"&&StringComparer.Ordinal.Equals(file,"assets/characters/identity-wildlife.png")?new byte[]{1,2}:FileAccess.GetFileAsBytes("res://"+file);bool rejected=false;try{Activator.CreateInstance(CrowdType(),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{root,gateway,invalid},System.Globalization.CultureInfo.InvariantCulture);}catch(TargetInvocationException e){rejected=e.InnerException is System.IO.InvalidDataException;}Q(rejected,"independent-negative-"+defect);}D(crowd,"Close");bool late=false;try{D(crowd,"SetNight",true);}catch(TargetInvocationException e){late=e.InnerException is InvalidOperationException;}Q(late&&!root.HasNode("Crowd"),"closed-late-command-rejected");root.QueueFree();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
 }
 // A wrapper finalized during engine shutdown crashes the process: docs/workflow/engine-defects.md.
 public override void _ExitTree(){GC.Collect();GC.WaitForPendingFinalizers();}
 public override async void _Ready(){try{await Run();}catch(Exception error){GD.PrintErr(error.ToString());GetTree().Quit(1);}}
 private async Task Run(){
  var context=AssemblyLoadContext.GetLoadContext(GetType().Assembly)!;var core=context.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.Core.dll"));_assembly=context.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.dll"));
  await Corpses();if(OS.GetEnvironment("APPEARANCE_PROOF_CROWDS")=="1")await Crowds();
  var result=new{pid=OS.GetProcessId(),nonce=OS.GetEnvironment("APPEARANCE_PROOF_NONCE"),assemblySha256=Convert.ToHexStringLower(SHA256.HashData(System.IO.File.ReadAllBytes(_assembly.Location))),coreSha256=Convert.ToHexStringLower(SHA256.HashData(System.IO.File.ReadAllBytes(core.Location))),coreOwningAlc=ReferenceEquals(AssemblyLoadContext.GetLoadContext(core),context),owningAlc=ReferenceEquals(AssemblyLoadContext.GetLoadContext(_assembly),context),appearanceChecks=_appearanceChecks,corpseSamples=_corpseSamples,sourceRows=_sourceRows,crowdChecks=_crowdChecks,crowdRows=_crowdRows,wildlifeRows=_wildlifeRows,definitionRows=_definitionRows};
  using(var file=FileAccess.Open("res://native-results.json",FileAccess.ModeFlags.Write)){file.StoreString(JsonSerializer.Serialize(result));}GD.Print("APPEARANCE_NATIVE_COMPLETE "+result.nonce);GetTree().Quit();
 }
}
`;

const PROJECT = 'config_version=5\n[application]\nconfig/name="AppearanceProof"\n[dotnet]\n'
  + 'project/assembly_name="AppearanceProof"\n[display]\nwindow/size/viewport_width=1280\n'
  + 'window/size/viewport_height=720\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n';
const CSPROJ = '<Project Sdk="Godot.NET.Sdk/4.7.2"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
  + '<AssemblyName>AppearanceProof</AssemblyName><Nullable>enable</Nullable>'
  + '<TreatWarningsAsErrors>true</TreatWarningsAsErrors><EnableDynamicLoading>true</EnableDynamicLoading>'
  + '</PropertyGroup></Project>';

/** Builds the harness beside a copy of the built game assemblies and the game content, then runs it headless. */
async function native(context, crowds) {
  const project = inside(context.directory, 'appearance-native');
  fs.mkdirSync(project);
  write(project, 'Directory.Build.props', Buffer.from('<Project />'));
  write(project, 'Directory.Build.targets', Buffer.from('<Project />'));
  const game = inside(ROOT, 'src/godot-game/game'), original = path.join(game, '.godot/mono/temp/bin/Debug');
  fs.cpSync(original, inside(project, 'subjects'), {recursive: true});
  const closure = fs.readdirSync(original).filter(name => fs.statSync(path.join(original, name)).isFile())
    .map(file => ({file, sha256: hash(fs.readFileSync(path.join(original, file)))}));
  write(context.directory, 'appearance-assemblies.json', closure);
  write(project, 'AppearanceProof.csproj', Buffer.from(CSPROJ));
  write(project, 'AppearanceHarness.cs', Buffer.from(HARNESS));
  write(project, 'project.godot', Buffer.from(PROJECT));
  for (const folder of ['content', 'assets']) fs.cpSync(path.join(game, folder), path.join(project, folder), {recursive: true});
  write(project, 'probe.gd', Buffer.from('extends SceneTree\nfunc _initialize():\n'
    + ' root.add_child(load("res://AppearanceHarness.cs").new())\n'));
  const build = await runner.command(context, 'appearance-harness-build', 'dotnet', ['build',
    inside(project, 'AppearanceProof.csproj'), '--disable-build-servers', '-p:UseSharedCompilation=false',
    '-nodeReuse:false', '-p:NuGetAudit=false', '-p:RestoreIgnoreFailedSources=true', '-v:q'], {env: rig.isolated()});
  need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout), 'APPEARANCE_HARNESS_CLEAN');
  const executable = require('../case-support.cjs').nativeEngine();
  const env = {...rig.isolated(), APPEARANCE_PROOF_NONCE: context.nonce, APPEARANCE_PROOF_CROWDS: crowds ? '1' : '0'};
  await runner.command(context, 'appearance-native-import', executable,
    ['--headless', '--path', project, '--editor', '--import', '--quit'], {env});
  const child = await runner.command(context, 'appearance-native-run', executable,
    ['--headless', '--path', project, '--script', 'res://probe.gd', '--quit-after', '20000'], {env});
  need(!/ERROR:|SCRIPT ERROR:|FATAL/i.test(child.stdout + child.stderr)
    && child.stdout.includes('APPEARANCE_NATIVE_COMPLETE ' + context.nonce), 'APPEARANCE_NATIVE_MARKER');
  const result = document(project, 'native-results.json');
  need(result.pid === child.pid && result.nonce === context.nonce && result.owningAlc && result.coreOwningAlc
    && result.coreSha256 === closure.find(entry => entry.file === 'KingdomZombies.Core.dll').sha256
    && result.assemblySha256 === closure.find(entry => entry.file === 'KingdomZombies.dll').sha256,
  'APPEARANCE_NATIVE_IDENTITY');
  write(context.directory, 'appearance-observation.json', result);
  return result;
}

/** The layers the fits document gives a rig that wears the given equipment; the crown is the K21 prop. */
function fitted(d, equipment) {
  return rig.worn(d, Object.fromEntries(Object.entries(equipment).map(([slot, item]) =>
    [slot, slot === 'crown' ? 'crown' : item]))).join(',');
}

function bodyLayers(d, body) {
  return d.scenes[body].layers.filter(layer => layer.slot === undefined && !layer.hidden).length;
}

const SOURCE_DIAGNOSTICS = {
  'binding-missing': 'CORPSE_BINDING_MISSING content/packs/common.json',
  'binding-hash': 'CORPSE_BINDING_HASH content/packs/common.json',
  'binding-set': 'CORPSE_BINDING_SET',
  // A binding that leaves the content tree is no longer one of the required sources, so the set check names it.
  'binding-path': 'CORPSE_BINDING_SET',
  'rig-bodies-missing': 'RIG_BODIES_MISSING c',
  'rig-scene-missing': 'RIG_SCENE_MISSING assets/characters/rig/ch06.tscn',
  'rig-scene-changed': 'RIG_SCENE_HASH assets/characters/rig/ch06.tscn',
};

/** Holds the corpse rows of the harness to the delivered documents. */
function corpseObservation(d, result) {
  need(result.appearanceChecks.length > 1000 && result.appearanceChecks.every(check => check.pass),
    'APPEARANCE_NATIVE_CONTROLS');
  need(equal(result.corpseSamples.map(sample => [sample.body, sample.facing]),
    BODIES.flatMap(body => [[body, -1], [body, 1]])), 'APPEARANCE_CORPSE_SAMPLES');
  const death = d.library.clips.death.seconds;
  for (const sample of result.corpseSamples) {
    const id = sample.body + ' ' + sample.facing;
    need(equal(sample.gear, FULL) && sample.layers === fitted(d, FULL) && sample.layers.length > 0,
      'APPEARANCE_CORPSE_LAYERS', id);
    need(sample.bodyLayers === bodyLayers(d, sample.body), 'APPEARANCE_CORPSE_BODY', id);
    need(sample.clip === 'death' && sample.time === death && Math.sign(sample.scale) === sample.facing
      && sample.stages.every((time, index) => Math.abs(time - death * (index + 1) / 3) < 1e-9),
    'APPEARANCE_CORPSE_POSE', id);
  }
  need(equal(Object.fromEntries(result.sourceRows.map(row => [row.id, row.message])), SOURCE_DIAGNOSTICS),
    'APPEARANCE_SOURCE_CONTROLS', JSON.stringify(result.sourceRows));
  return {samples: result.corpseSamples.length, checks: result.appearanceChecks.length,
    sourceControls: result.sourceRows.length,
    selectedOutlineDrawn: result.corpseSamples.filter(sample => sample.selectedOutlineDrawn).length};
}

async function run(context) {
  const before = fingerprint();
  write(context.directory, 'appearance-inputs.json', before);
  const d = rig.delivery();
  await rig.strictBuild(context, 'appearance-strict-build');
  const result = await native(context, false);
  const observation = corpseObservation(d, result);
  observation.compiled = await rig.compiled(context, 'appearance-compiled', ['--filter-class', '*AppearanceStateTests'], 12);
  need(equal(before, fingerprint()), 'APPEARANCE_INPUT_CHANGED');
  return observation;
}

runner.registerCase('appearance.corpses', {
  group: 'characters', title: 'Persistent equipped corpses and remaining loot without past effects',
  importance: 'Critical', rationale: 'Losing current corpse/loot or replaying past events breaks inspection integrity',
  needsGameWindow: false, runGroup: 'G0', order: 54, requirements: ['ASSET-02', 'ASSET-03'],
  acceptance: ['AC-07', 'AC-14', 'AC-19'],
  setup: 'Strict current build, the rig scenes with the fits document, the item and common sources and the owning '
    + 'Core and game assemblies',
  actions: ['Collapse all 8 rig bodies in both facings through the death clip to the persistent corpse',
    'Remove and repopulate the current gear, the selected pile and the wildlife meat, and hold the hammer, the axe '
      + 'and potatoes in both',
    'Repeat silent resets and restores and enforce lifetime and resource isolation',
    'Refuse changed corpse bindings and missing or changed rig sources by name'],
  expected: 'Each corpse is one frozen rig of its body that shows exactly the fitted layers of its remaining gear '
    + 'after the transient expiry; no default coat, crown loot, structural corpse or past effects',
  reset: 'Reset and close owned native previews; no window/input/listening',
  evidence: ['appearance-inputs.json', 'appearance-observation.json', 'appearance-assemblies.json',
    'compiled/tests.xml', 'result.json'],
}, run);

/** Holds the crowd rows of the harness to the fixture and the fits document. */
function crowdObservation(d, result) {
  const fixture = document(ROOT, 'src/godot-game/content/fixtures/crowds.json');
  need(result.crowdRows.length === 600 && equal(result.crowdRows.map(row => row.id), fixture.actors.map(row => row.id)),
    'CROWD_ROWS');
  const count = {rigs: 0, piles: 0};
  for (const [index, row] of result.crowdRows.entries()) {
    const actor = fixture.actors[index];
    need(row.body === actor.body && row.kind === actor.kind, 'CROWD_ROW_IDENTITY', row.id);
    if (row.kind === 'pile') {
      need(equal(row.loot, Object.entries(actor.equipment).map(([slot, item]) => ({slot, item}))) && row.layers === '',
        'CROWD_PILE_LOOT', row.id);
      count.piles++;
      continue;
    }
    need(row.layers === fitted(d, actor.equipment) && row.layers.length > 0 && row.loot.length === 0,
      'CROWD_RIG_LAYERS', row.id);
    need(row.bodyLayers === bodyLayers(d, row.body) && Math.sign(row.facing) === actor.facing
      && row.clip === (row.kind === 'corpse' ? 'death' : 'idle'), 'CROWD_RIG_BODY', row.id);
    count.rigs++;
  }
  need(count.rigs === 500 && count.piles === 100, 'CROWD_COUNTS');
  need(result.crowdChecks.filter(check => !check.id.startsWith('definition-')).length > 4000
    && result.crowdChecks.every(check => check.pass) && result.wildlifeRows.length === 166, 'CROWD_NATIVE_CONTROLS');
  need(result.definitionRows.length >= 80
    && result.definitionRows.every(row => row.detached && row.pathSafe && row.expectedAccepted === row.actualAccepted),
  'CROWD_DEFINITION_CONTROLS');
  return {actors: result.crowdRows.length, ...count, checks: result.crowdChecks.length,
    wildlifeRows: result.wildlifeRows.length, definitionControls: result.definitionRows.length};
}

async function crowdRun(context) {
  const before = fingerprint();
  write(context.directory, 'crowd-inputs.json', before);
  await runner.command(context, 'identity-wildlife-source-replay', require('../python.cjs').PYTHON, ['-c',
    IDENTITY_REPLAY, ROOT, inside(context.directory, 'identity-replay.png'),
    inside(context.directory, 'identity-replay.json')]);
  const expected = document(ROOT, 'src/godot-game/content/packs/player-identities.json');
  const actual = document(context.directory, 'identity-replay.json');
  need(equal(actual.atlas, expected.atlas) && equal(actual.parts, expected.parts)
    && hash(bytes(context.directory, 'identity-replay.png')) === expected.atlas.sha256, 'IDENTITY_WILDLIFE_REPLAY');
  const source = document(ROOT, 'src/godot-game/content/packs/common.json');
  const ui = document(ROOT, 'src/godot-game/content/packs/ui-identity.json');
  need(equal(expected.players, ui.players), 'CROWD_EXACT_EXISTING_PLAYERS');
  need(equal(expected.clips, source.clips.filter(clip => /bunny|deer/i.test(clip.name)).map(clip => ({name: clip.name,
    stop: clip.stop, loop: clip.loop, frames: clip.layers[0].keys.map(key => ({time: key.time, part: key.sprite}))}))),
  'CROWD_EXACT_SOURCE_CLIPS');
  const d = rig.delivery();
  await rig.strictBuild(context, 'crowd-strict-build');
  const result = await native(context, true);
  const observation = {corpses: corpseObservation(d, result), ...crowdObservation(d, result)};
  need(equal(before, fingerprint()), 'CROWD_INPUT_CHANGED');
  return observation;
}

runner.registerCase('appearance.crowds', {
  group: 'characters', title: 'Actual equipped100survivors300zombies200persistent resources and four identities',
  importance: 'High', rationale: 'Metadata counts and color-only identities cannot establish actual resource production',
  needsGameWindow: false, runGroup: 'G0', order: 55, requirements: ['ASSET-02', 'ASSET-03', 'ASSET-04'],
  acceptance: ['AC-07', 'AC-09', 'AC-14'],
  setup: 'Actual 600 native equipped owners on rig bodies, the retained wildlife atlas and the exact existing '
    + 'four-player palette',
  actions: ['Instantiate 100 survivors and 300 zombies as rigs and 200 nonempty equipped corpses and piles',
    'Select an overlapping target and change its remaining gear without hiding neighbours',
    'Transfer the K21 crown layer with headgear and inspect all four name/number/shape/color forms',
    'Sample every retained wildlife cycle/final endpoint and day/night'],
  expected: 'Every humanoid is one rig of its body showing exactly the fitted layers of its gear; real source-bound '
    + 'pile, identity and wildlife resources; no FPS/LAN/endurance inference',
  reset: 'Close owned native crowd, preserving immutable borrowed resources; no actual game window',
  evidence: ['crowd-inputs.json', 'identity-replay.json', 'appearance-observation.json',
    'appearance-assemblies.json', 'result.json'],
}, crowdRun);

// Rebuilds the identity and wildlife atlas from the donor kit, to compare with the delivered one.
const IDENTITY_REPLAY="import sys,json,hashlib,io,math\nfrom pathlib import Path\nfrom PIL import Image\nroot=Path(sys.argv[1]); pack=json.loads((root/'src/godot-game/game/content/packs/common.json').read_text()); atlas=Image.open(root/'src/godot-game/game/assets/common/donor-kit.png').convert('RGBA'); sha=lambda b:hashlib.sha256(b).hexdigest()\nselected=set(pack['families']['K12']['selected']+pack['families']['K13']['selected']+['common.s0.7985'])\nresources=sorted([r for r in pack['resources'] if r['id'] in selected],key=lambda r:r['id'])\nwidth=512; output=Image.new('RGBA',(width,256),(0,0,0,0)); x=y=2; row=0; parts=[]\nfor r in resources:\n  sx,sy,w,h=r['atlasRect']; image=atlas.crop((sx,sy,sx+w,sy+h))\n  operation='unchanged RGBA'\n  if 'K12' in r.get('families',[]):\n   gradient=pack['deerRecolor']['gradients']['deerColorA']; a=gradient['key0'];b=gradient['key1'];color=[a[k]*.65+b[k]*.35 for k in ['r','g','b']]\n   pixels=image.load()\n   for py in range(h):\n    for px in range(w):\n     red,green,blue,alpha=pixels[px,py];pixels[px,py]=tuple(int(math.floor(red*c+.5)) for c in color)+(alpha,)\n   operation='deerColorA lerp(key0,key1,0.35) times source red/255, round half up; alpha unchanged'\n  if x+w+2>width:x=2;y+=row+2;row=0\n  assert y+h+2<=256\n  output.paste(image,(x,y));parts.append({'id':r['id'],'name':r['name'],'sourceRect':r['atlasRect'],'atlasRect':[x,y,w,h],'registration':r['registration'],'member':r['member'],'memberSha256':r['pngSha256'],'rgbaSha256':sha(image.tobytes()),'operation':operation});x+=w+2;row=max(row,h)\noutput=output.crop((0,0,width,y+row+2)); target=Path(sys.argv[2]);output.save(target)\nresult={'atlas':{'path':'assets/characters/identity-wildlife.png','sha256':sha(target.read_bytes()),'width':output.width,'height':output.height,'rgbaSha256':sha(output.tobytes())},'parts':parts,'recipe':{'mode':'deterministic donor palette adaptation and packing','source':'content/packs/common.json and assets/common/donor-kit.png','selectedFamilies':['K12','K13'],'crown':'common.s0.7985','padding':2,'width':512,'recolor':'deerColorA lerp(key0,key1,0.35) times source red; round half up; preserve exact alpha; rabbits and K21 unchanged','newMaster':False}}\nPath(sys.argv[3]).write_text(json.dumps(result,indent=2)+'\\n')\nprint(json.dumps({'parts':len(parts),'size':output.size,'sha256':result['atlas']['sha256']}))\n";

module.exports = {files, fingerprint, HARNESS, native, run, crowdRun};
