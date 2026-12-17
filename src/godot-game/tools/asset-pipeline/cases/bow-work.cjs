'use strict';
const fs=require('node:fs'),equal=require('node:util').isDeepStrictEqual;
const runner=require('../check.cjs'),{ROOT,inside,bytes,document,write,hash,need}=require('../content.cjs');
const animation=require('./animation.cjs'),bodies=require('./bodies-a.cjs');
function files(){return [...animation.files(),'tools/phase4/cases/bodies-a.cjs','tools/phase4/extract-media.py','tools/phase4/cases/bow-work.cjs','src/godot-game/tests/verification/CharacterBowTests.cs'];}
function fingerprint(){return files().map(file=>({file,sha256:hash(bytes(ROOT,file))}));}
const BOW_METHOD=String.raw`
 private object _bow=null!;
 private readonly List<object> _bowSamples=new();
 private readonly List<object> _bowBoundaries=new();
 private readonly List<object> _bowBindingControls=new();
 private readonly List<object> _guardSamples=new();
 private readonly List<object> _guardSustained=new();
 private readonly List<object> _guardAuthority=new();
 private readonly List<object> _bowExtra=new();
 private static bool SamePixels(Image actual,Image expected){
  if(actual.GetSize()!=expected.GetSize())return false;
  for(int y=0;y<actual.GetHeight();y++)for(int x=0;x<actual.GetWidth();x++){var a=actual.GetPixel(x,y);var b=expected.GetPixel(x,y);if(a.A!=b.A||(a.A!=0&&(a.R!=b.R||a.G!=b.G||a.B!=b.B)))return false;}return true;
 }
 private static Image SourceRect(string atlas,JsonElement rect){using var source=new Image();Check(source.LoadPngFromBuffer(FileAccess.GetFileAsBytes("res://"+atlas))==Error.Ok,"bow-source-image");return source.GetRegion(new Rect2I(rect[0].GetInt32(),rect[1].GetInt32(),rect[2].GetInt32(),rect[3].GetInt32()));}
 private static string Family(string body){return body is "CH-01" or "CH-02" or "CH-03"?"a":body is "CH-04" or "CH-05" or "CH-08"?"b":"c";}
 private static Image BodyPart(string family,string key){var pack=Read("content/packs/bodies-"+family+".json");var part=pack.GetProperty("parts").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("key").GetString(),key));return SourceRect("assets/characters/bodies-"+family+".png",part.GetProperty("atlasRect"));}
 private static Vector2 V(JsonElement pair){return new Vector2(pair[0].GetSingle(),pair[1].GetSingle());}
 private static void Mask(Image image,JsonElement rectangles){foreach(var r in rectangles.EnumerateArray())image.FillRect(new Rect2I(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32()),Colors.Transparent);}
 private static void FittedPixels(Sprite2D sprite,JsonElement fit,JsonElement body,string id,string component,int? length=null){
  var item=fit.GetProperty("items").EnumerateArray().Single(i=>StringComparer.Ordinal.Equals(i.GetProperty("id").GetString(),id));var layer=item.GetProperty("layers").EnumerateArray().Single(l=>StringComparer.Ordinal.Equals(l.GetProperty("component").GetString(),component));string atlas=item.GetProperty("atlas").GetString()!;var pack=Read(StringComparer.Ordinal.Equals(id,"IT-07")||StringComparer.Ordinal.Equals(id,"IT-02")?"content/packs/items-01-10.json":"content/packs/items-11-24.json");var p=pack.GetProperty("parts").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("key").GetString(),layer.GetProperty("part").GetString()));using var expected=SourceRect(atlas,p.GetProperty("atlasRect"));int width=layer.GetProperty("size")[0].GetInt32(),height=length??layer.GetProperty("size")[1].GetInt32();if(body.TryGetProperty("componentWidths",out var widths)&&widths.TryGetProperty(component,out var overrideWidth))width=overrideWidth.GetInt32();expected.Resize(width,height,Image.Interpolation.Nearest);using var actual=sprite.Texture.GetImage();Check(SamePixels(actual,expected),"bow-independent-fitted-source-"+id+"-"+component);
 }
 private void SpentArrow(Node2D root,string body,string hand,int facing,double radians){
  var arrow=root.GetNode<Sprite2D>("Art/SpentArrow");var items=Read("content/packs/items-01-10.json");var part=items.GetProperty("parts").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("key").GetString(),"IT_02_master"));
  Check(Pixels(arrow,items,"assets/equipment/items-01-10.png","IT_02_master"),"bow-spent-independent-source-pixels");Check(arrow.Texture is AtlasTexture atlas&&StringComparer.Ordinal.Equals(atlas.Atlas.ResourcePath,"res://"+items.GetProperty("atlas").GetProperty("path").GetString())&&atlas.Region==new Rect2(part.GetProperty("atlasRect")[0].GetSingle(),part.GetProperty("atlasRect")[1].GetSingle(),part.GetProperty("atlasRect")[2].GetSingle(),part.GetProperty("atlasRect")[3].GetSingle()),"bow-spent-independent-pack-atlas-owner");
  var fit=Read("content/animation/fits-"+Family(body)+".json");var idle=fit.GetProperty("bodies").EnumerateArray().Single(b=>StringComparer.Ordinal.Equals(b.GetProperty("id").GetString(),body)).GetProperty("poses").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("id").GetString(),"idle"));var sample=Sample(root);double fraction=sample.GetProperty("actionSeconds").GetDouble()/1.2;var at=V(idle.GetProperty("anchors").GetProperty(hand+"Shoulder"))+new Vector2((float)Math.Cos(radians),(float)Math.Sin(radians))*(float)(11*(1-(fraction-.5)*.5)+Math.Clamp((sample.GetProperty("actionSeconds").GetDouble()-.6)*100,0,36));at+=V(sample.GetProperty("lowerOffset"))+V(sample.GetProperty("upperOffset"))+new Vector2(sample.GetProperty("flinchOffset").GetSingle(),sample.GetProperty("transitionOffset").GetSingle());
  Check(arrow.Position.DistanceTo(new Vector2(facing==1?at.X:48-at.X,at.Y))<.001&&Math.Abs(arrow.Rotation-facing*radians)<.00001&&arrow.Scale==new Vector2(facing,1)&&!arrow.GetMeta("recoverable").AsBool()&&!arrow.GetMeta("gameplay").AsBool(),"bow-spent-independent-release-registration");
 }
 private static void OrdinaryBowPixels(Node2D root,string body,string bowHand,int facing,double radians){
  string family=Family(body);var fit=Read("content/animation/fits-"+family+".json");var b=fit.GetProperty("bodies").EnumerateArray().Single(b=>StringComparer.Ordinal.Equals(b.GetProperty("id").GetString(),body));var idle=b.GetProperty("poses").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("id").GetString(),"idle"));var aim=b.GetProperty("poses").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("id").GetString(),"aim"));var composition=Read("content/animation/bow.json").GetProperty("bodyComposition").EnumerateArray().Single(c=>StringComparer.Ordinal.Equals(c.GetProperty("id").GetString(),body));
  using var expected=BodyPart(family,idle.GetProperty("bodyParts").GetProperty("upper").GetString()!);Mask(expected,composition.GetProperty("retiredArms"));using var upper=root.GetNode<Sprite2D>("Art/Body_upper").Texture.GetImage();Check(SamePixels(upper,expected)&&root.GetNode<Sprite2D>("Art/Body_upper").Rotation==0,"bow-retired-arm-mask-and-normal-core");
  string head=idle.GetProperty("bodyParts").GetProperty("head").GetString()!;var pack=Read("content/packs/bodies-"+family+".json");Check(Pixels(root.GetNode<Sprite2D>("Art/Body_head"),pack,"assets/characters/bodies-"+family+".png",head)&&root.GetNode<Sprite2D>("Art/Body_head").Rotation==0,"bow-normal-source-head");
  using var skin=BodyPart(family,aim.GetProperty("bodyParts").GetProperty("upper").GetString()!);var r=composition.GetProperty("armRect");
  var sample=Sample(root);var lower=sample.GetProperty("lowerOffset");var upperOffset=sample.GetProperty("upperOffset");var offset=new Vector2(lower[0].GetSingle()+upperOffset[0].GetSingle()+sample.GetProperty("flinchOffset").GetSingle(),lower[1].GetSingle()+upperOffset[1].GetSingle()+sample.GetProperty("transitionOffset").GetSingle());
  foreach(string hand in new[]{"left","right"}){
   var shoulder=V(idle.GetProperty("anchors").GetProperty(hand+"Shoulder"));double reach=StringComparer.Ordinal.Equals(hand,bowHand)?11:5;var grip=shoulder+new Vector2((float)Math.Cos(radians),(float)Math.Sin(radians))*(float)reach;
   var arm=root.GetNode<Sprite2D>("Art/BowArm_"+hand);using var source=skin.GetRegion(new Rect2I(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32()));source.Resize((int)reach,3,Image.Interpolation.Nearest);using var actual=arm.Texture.GetImage();Check(!source.IsInvisible()&&SamePixels(actual,source),"bow-actual-arm-source-pixels-"+body+"-"+hand+"-"+radians.ToString(System.Globalization.CultureInfo.InvariantCulture));
   var held=Gear(root,hand).Single();var p=shoulder+offset;var g=grip+offset;Check(arm.Position.DistanceTo(new Vector2(facing==1?p.X:48-p.X,p.Y))<.001&&held.Position.DistanceTo(new Vector2(facing==1?g.X:48-g.X,g.Y))<.001,"bow-independent-registered-shoulder-grip");
   string surface=facing==1?"front":"rear";var sleeve=root.GetNode<Sprite2D>("Art/torso_sleeve-"+hand+"-"+surface);Check(Math.Abs(sleeve.Rotation-facing*(radians-Math.PI/2))<.001&&sleeve.Position.DistanceTo(arm.Position)<.001,"bow-actual-attached-sleeve");
   var glove=root.GetNode<Sprite2D>("Art/gloves_hand-"+hand+"-"+surface);Check(Math.Abs(glove.Rotation-facing*radians)<.001&&glove.Position.DistanceTo(held.Position)<.001,"bow-actual-attached-glove");
   FittedPixels(sleeve,fit,b,"IT-13","sleeve-"+hand+"-"+surface,(int)reach);FittedPixels(glove,fit,b,"IT-16","hand-"+hand+"-"+surface);FittedPixels(held,fit,b,StringComparer.Ordinal.Equals(hand,bowHand)?"IT-07":"IT-02","held");
  }
 }
 private void GuardPose(Node2D root,int facing,string hand,double radians,string stage){
  var bow=Read("content/animation/bow.json");var guard=bow.GetProperty("guard");var c=guard.GetProperty("composition");var frame=guard.GetProperty("frames").EnumerateArray().Single(f=>StringComparer.Ordinal.Equals(f.GetProperty("id").GetString(),"common.s0.8351"));using var source=SourceRect("assets/common/donor-kit.png",frame.GetProperty("atlasRect"));using var expected=source.Duplicate() as Image??throw new InvalidOperationException("guard-copy");Mask(expected,c.GetProperty("upperCutouts"));expected.FillRect(new Rect2I(0,18,20,5),Colors.Transparent);
  var torso=root.GetNode<Sprite2D>("Art/StructuralGuard");using var actual=torso.Texture.GetImage();var origin=new Vector2(24,8)+V(frame.GetProperty("offsetTopLeft"));Check(SamePixels(actual,expected)&&torso.Rotation==0&&torso.Position.DistanceTo(new Vector2(facing==1?origin.X:48-origin.X,origin.Y))<.001,"guard-fixed-source-core-and-retired-bow-mask");
  var s=Sample(root);double fraction=s.GetProperty("actionSeconds").GetDouble()/1.2,scale=Math.Min(1,.6+fraction/.15*.4);if(StringComparer.Ordinal.Equals(stage,"recovery"))scale*=1-(fraction-.5)*.5;var rect=c.GetProperty("armRect");var grip=origin;
  foreach(string logical in new[]{"left","right"}){int reach=Math.Max(1,(int)Math.Round((StringComparer.Ordinal.Equals(logical,hand)?7:3)*scale));var shoulder=origin+V(c.GetProperty("shoulders").GetProperty(logical));var arm=root.GetNode<Sprite2D>("Art/GuardArm_"+logical);using var armExpected=source.GetRegion(new Rect2I(rect[0].GetInt32(),rect[1].GetInt32(),rect[2].GetInt32(),rect[3].GetInt32()));armExpected.Resize(reach,2,Image.Interpolation.Nearest);using var armActual=arm.Texture.GetImage();Check(!armExpected.IsInvisible()&&SamePixels(armActual,armExpected)&&Math.Abs(arm.Rotation-facing*radians)<.001&&arm.Position.DistanceTo(new Vector2(facing==1?shoulder.X:48-shoulder.X,shoulder.Y))<.001,"guard-actual-rotated-source-arms");if(StringComparer.Ordinal.Equals(logical,hand))grip=shoulder+new Vector2((float)Math.Cos(radians),(float)Math.Sin(radians))*reach;}
  rect=c.GetProperty("bowRect");using var bowExpected=source.GetRegion(new Rect2I(rect[0].GetInt32(),rect[1].GetInt32(),rect[2].GetInt32(),rect[3].GetInt32()));bowExpected.FillRect(new Rect2I(0,6,4,1),Colors.Transparent);var held=root.GetNode<Sprite2D>("Art/GuardBow");using var bowActual=held.Texture.GetImage();Check(SamePixels(bowActual,bowExpected)&&Math.Abs(held.Rotation-facing*radians)<.001&&held.Position.DistanceTo(new Vector2(facing==1?grip.X:48-grip.X,grip.Y))<.001&&held.Offset==-V(c.GetProperty("bowGrip")),"guard-actual-source-bow-grip");
  var clip=guard.GetProperty("locomotion").EnumerateArray().Single(c=>StringComparer.Ordinal.Equals(c.GetProperty("movement").GetString(),"walk"));double t=s.GetProperty("strideSeconds").GetDouble()/.24;var lowerFrame=clip.GetProperty("frames").EnumerateArray().Last(f=>f.GetProperty("seconds").GetDouble()<=t);using var lowerSource=SourceRect("assets/common/donor-kit.png",lowerFrame.GetProperty("atlasRect"));var off=V(lowerFrame.GetProperty("offsetTopLeft"));int y=27-(int)MathF.Round(off.Y);using var lowerExpected=lowerSource.GetRegion(new Rect2I(0,y,lowerSource.GetWidth(),lowerSource.GetHeight()-y));var lower=root.GetNode<Sprite2D>("Art/GuardLower");using var lowerActual=lower.Texture.GetImage();Check(SamePixels(lowerActual,lowerExpected)&&lower.Position.DistanceTo(new Vector2(facing==1?24+off.X:24-off.X,8+off.Y+y))<.001,"guard-independent-registered-lower-stride");
  bool released=s.GetProperty("released").GetBoolean();var arrow=root.GetNode<Sprite2D>(released?"Art/SpentArrow":"Art/GuardArrow");var items=Read("content/packs/items-01-10.json");Check(Pixels(arrow,items,"assets/equipment/items-01-10.png","IT_02_master")&&!arrow.GetMeta("recoverable").AsBool(),"guard-real-arrow-no-pickup");
  _guardSamples.Add(new{facing,hand,aim=radians,stage,pixels=true,grip=true,retiredPixelsRemoved=true,lower=lowerFrame.GetProperty("id").GetString(),sample=s});
 }
 private void GuardMatrix(Node2D root,object preview){
  Select(root,"BowSubject","Structural guard");
  foreach(int facing in new[]{1,-1})foreach(string hand in new[]{"left","right"})foreach(double aim in new[]{-90.0,-61.3,-30,0,13.7,60,90}){
   Select(root,"Action","None");Select(root,"Movement","Idle");Select(root,"Condition","Usable");Select(root,"Ammunition","12");Select(root,"Facing",facing==1?"Right":"Left");Select(root,"left",StringComparer.Ordinal.Equals(hand,"left")?"IT-07":"IT-02");Select(root,"right",StringComparer.Ordinal.Equals(hand,"right")?"IT-07":"IT-02");Select(root,"Movement","Walk");Select(root,"Action","Bow");root.GetNode<HSlider>("Controls/Slots/ContinuousAim").Value=aim;
   double radians=aim*Math.PI/180;GuardPose(root,facing,hand,radians,"prepare");Invoke(preview,"Tick",.2);GuardPose(root,facing,hand,radians,"aim");Invoke(preview,"Tick",.401);GuardPose(root,facing,hand,radians,"recovery");Invoke(preview,"Tick",.299);GuardPose(root,facing,hand,radians,"recovery");
  }
  foreach(var pair in new[]{("Idle","common.clip.777",.24),("Faster","common.clip.780",.16),("Walk","common.clip.804",.24)}){
   var common=Read("content/packs/common.json");var clip=common.GetProperty("clips").EnumerateArray().Single(c=>StringComparer.Ordinal.Equals(c.GetProperty("id").GetString(),pair.Item2));var keys=clip.GetProperty("layers")[0].GetProperty("keys").EnumerateArray().ToArray();
   for(int i=0;i<keys.Length;i++){Select(root,"Action","None");Select(root,"Movement",StringComparer.Ordinal.Equals(pair.Item1,"Idle")?"Walk":"Idle");Select(root,"Movement",pair.Item1);Select(root,"Action","Bow");double next=i+1<keys.Length?keys[i+1].GetProperty("time").GetDouble():clip.GetProperty("stop").GetDouble();double t=(keys[i].GetProperty("time").GetDouble()+next)/2/clip.GetProperty("stop").GetDouble()*pair.Item3;Invoke(preview,"Tick",t);string id=keys[i].GetProperty("sprite").GetString()!;var source=common.GetProperty("resources").EnumerateArray().Single(r=>StringComparer.Ordinal.Equals(r.GetProperty("id").GetString(),id));var lower=root.GetNode<Sprite2D>("Art/GuardLower");using var all=SourceRect("assets/common/donor-kit.png",source.GetProperty("atlasRect"));var off=V(source.GetProperty("registration").GetProperty("offsetTopLeftExact"));int y=27-(int)MathF.Round(off.Y);using var expected=all.GetRegion(new Rect2I(0,y,all.GetWidth(),all.GetHeight()-y));using var actual=lower.Texture.GetImage();Check(StringComparer.Ordinal.Equals(lower.GetMeta("source").AsString(),id)&&SamePixels(actual,expected),"guard-all-lower-source-frames-"+id);_bowExtra.Add(new{id="guard-lower-"+pair.Item1+"-"+id,pass=true});}
  }
  Select(root,"Action","None");Select(root,"left","Empty");Select(root,"right","Empty");Select(root,"Ammunition","0");Select(root,"Condition","Broken");Select(root,"Action","Bow");Check(Sample(root).GetProperty("nocked").GetBoolean()&&root.HasNode("Art/GuardBow")&&root.HasNode("Art/GuardArrow")&&Gear(root,"left").Length==0&&Gear(root,"right").Length==0&&!root.GetNode<Sprite2D>("Art/StructuralGuard").GetMeta("loot").AsBool(),"H14-intrinsic-guard-no-inventory-loot");_bowExtra.Add(new{id="H14-intrinsic-guard-empty-broken-zero",pass=true});
  Select(root,"Action","None");Select(root,"BowSubject","Ordinary");Select(root,"Condition","Usable");
 }
 private static object BowPresentation(object preview){return preview.GetType().GetField("_presentation",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(preview)!;}
 private static bool Release(object preview,long generation){var state=BowPresentation(preview);return (bool)state.GetType().GetMethod("TryRelease")!.Invoke(state,new object[]{generation})!;}
 private static JsonElement BowSnapshot(object preview){var state=BowPresentation(preview);return (JsonElement)state.GetType().GetProperty("Snapshot")!.GetValue(state)!;}
 private void GuardSustained(Node2D root,object preview){
  Select(root,"Action","None");Select(root,"BowSubject","Structural guard");Select(root,"Movement","Walk");Select(root,"left","Empty");Select(root,"right","Empty");Select(root,"Ammunition","0");Select(root,"Condition","Broken");
  foreach(int facing in new[]{1,-1}){
   Select(root,"Action","None");Select(root,"Facing",facing==1?"Right":"Left");Select(root,"Action","Bow");long previous=-1;
   for(int cycle=0;cycle<64;cycle++){
    var before=Sample(root);long generation=before.GetProperty("generation").GetInt64();
    Check(before.GetProperty("intrinsicAmmunition").GetBoolean()&&before.GetProperty("nocked").GetBoolean()&&!before.GetProperty("released").GetBoolean()&&before.GetProperty("intervalSeconds").GetDouble()==1.2&&generation>previous,"guard-sustained-ready");
    Check(StringComparer.Ordinal.Equals(before.GetProperty("leftItem").GetString(),"IT-07")&&StringComparer.Ordinal.Equals(before.GetProperty("rightItem").GetString(),"Empty")&&before.GetProperty("leftArrows").GetInt32()==0&&before.GetProperty("rightArrows").GetInt32()==0&&Gear(root,"left").Length==0&&Gear(root,"right").Length==0,"guard-sustained-no-inventory");
    Check(!Release(preview,previous)&&!Release(preview,generation),"guard-sustained-early-late-rejected");Invoke(preview,"Tick",.601);var released=Sample(root);
    Check(released.GetProperty("released").GetBoolean()&&!released.GetProperty("nocked").GetBoolean()&&released.GetProperty("spentVisualArrows").GetInt32()==cycle+1&&!Release(preview,generation),"guard-sustained-one-shot");
    var arrow=root.GetNode<Sprite2D>("Art/SpentArrow");Check(Pixels(arrow,Read("content/packs/items-01-10.json"),"assets/equipment/items-01-10.png","IT_02_master")&&!arrow.GetMeta("recoverable").AsBool()&&!arrow.GetMeta("gameplay").AsBool()&&!released.GetProperty("pickupCreated").GetBoolean()&&released.GetProperty("gameplayEvents").GetInt32()==0&&StringComparer.Ordinal.Equals(released.GetProperty("releaseSound").GetString(),"AU-06")&&StringComparer.Ordinal.Equals(released.GetProperty("impactSound").GetString(),"AU-07"),"guard-sustained-real-arrow-events");
    Invoke(preview,"Tick",.599);var next=Sample(root);Check(next.GetProperty("nocked").GetBoolean()&&next.GetProperty("generation").GetInt64()>generation&&next.GetProperty("intervalSeconds").GetDouble()==1.2&&root.HasNode("Art/GuardArrow")&&!root.HasNode("Art/SpentArrow")&&!Release(preview,generation),"guard-sustained-next-cycle");
    Check(before.GetProperty("nocked").GetBoolean()&&!before.GetProperty("released").GetBoolean(),"guard-sustained-detached-sample");_guardSustained.Add(new{facing,cycle,before,released,next,pass=true});previous=generation;
   }
  }
  long old=Sample(root).GetProperty("generation").GetInt64();Select(root,"BowSubject","Ordinary");var ordinary=Sample(root);Check(!ordinary.GetProperty("intrinsicAmmunition").GetBoolean()&&!ordinary.GetProperty("nocked").GetBoolean()&&ordinary.GetProperty("leftArrows").GetInt32()==0&&ordinary.GetProperty("rightArrows").GetInt32()==0&&ordinary.GetProperty("intervalSeconds").GetDouble()==.7&&!root.HasNode("Art/GuardArrow")&&!root.HasNode("Art/SpentArrow")&&!Release(preview,old),"guard-sustained-return-ordinary-zero");_guardAuthority.Add(new{id="return-ordinary-zero",sample=ordinary,pass=true});
  Select(root,"BowSubject","Structural guard");old=Sample(root).GetProperty("generation").GetInt64();Select(root,"Action","None");var inactive=BowSnapshot(preview);Check(!inactive.GetProperty("intrinsicAmmunition").GetBoolean()&&!inactive.GetProperty("nocked").GetBoolean()&&!Release(preview,old),"guard-sustained-non-bow-revoked");_guardAuthority.Add(new{id="non-bow",sample=inactive,pass=true});
  Select(root,"BowSubject","Ordinary");Select(root,"Condition","Usable");GuardDetach();
 }
 private void GuardDetach(){
  var root=new Node2D();AddChild(root);object preview=Create(root);Invoke(preview,"Attach");Select(root,"Movement","Walk");Select(root,"BowSubject","Structural guard");Select(root,"Action","Bow");Invoke(preview,"Tick",.2);long old=Sample(root).GetProperty("generation").GetInt64();Invoke(preview,"Detach");var detached=BowSnapshot(preview);Check(!detached.GetProperty("intrinsicAmmunition").GetBoolean()&&!detached.GetProperty("nocked").GetBoolean()&&!Release(preview,old)&&root.GetNode("Art").GetChildCount()==0,"guard-sustained-detach-revoked");_guardAuthority.Add(new{id="detach",sample=detached,pass=true});root.QueueFree();
 }
 private void BowBindings(){
  var defects=new[]{
   ("wrong-prefix","System.FormatException","path requires exact src/godot-game/ prefix: content/config/items.json"),
   ("traversal","System.FormatException","canonical relative path required: src/godot-game/../escape.json"),
   ("missing-definition","System.IO.InvalidDataException","BOW_MISSING content/animation/bow.json"),
   ("missing-resource","System.IO.InvalidDataException","BOW_BINDING assets/common/donor-kit.png"),
   ("empty-resource","System.IO.InvalidDataException","BOW_BINDING_HASH assets/common/donor-kit.png"),
   ("oversized-resource","System.IO.InvalidDataException","BOW_BINDING_HASH assets/common/donor-kit.png"),
   ("bad-hash","System.IO.InvalidDataException","BOW_BINDING_HASH content/config/items.json"),
   ("missing-binding","System.IO.InvalidDataException","BOW_BINDING_SET"),
   ("duplicate-binding","System.IO.InvalidDataException","BOW_BINDING_SET"),
   ("wrong-order","System.IO.InvalidDataException","BOW_BINDING_SET"),
   ("unexpected-canonical","System.IO.InvalidDataException","BOW_BINDING_SET"),
   ("duplicate-key","System.IO.InvalidDataException","CHARACTER_DUPLICATE_KEY")};
  foreach(var row in defects){
   var root=new Node2D();AddChild(root);var gateway=Activator.CreateInstance(_assembly.GetType("KingdomZombies.Proofs.MainThreadGateway")!,true)!;
   var bow=JsonNode.Parse(FileAccess.GetFileAsString("res://content/animation/bow.json"))!;var bindings=bow["bindings"]!.AsArray();
   switch(row.Item1){
    case "wrong-prefix":bindings[0]!["path"]="content/config/items.json";break;
    case "traversal":bindings[0]!["path"]="src/godot-game/../escape.json";break;
    case "bad-hash":bindings[0]!["sha256"]=new string('0',64);break;
    case "missing-binding":bindings.RemoveAt(0);break;
    case "duplicate-binding":bindings.Add(bindings[0]!.DeepClone());break;
    case "wrong-order":var first=bindings[0]!.DeepClone();bindings.RemoveAt(0);bindings.Add(first);break;
    case "unexpected-canonical":bindings[0]!["path"]="src/godot-game/content/config/run.json";break;
   }
   bool bowRead=false;var resourceReads=new List<string>();
   Func<string,byte[]?> read=file=>{
    if(StringComparer.Ordinal.Equals(file,"content/animation/bow.json")){bowRead=true;return row.Item1 switch{
     "missing-definition"=>null,"duplicate-key"=>System.Text.Encoding.UTF8.GetBytes("{\"id\":\"bow\",\"id\":\"bow\"}"),_=>JsonSerializer.SerializeToUtf8Bytes(bow)};}
    if(bowRead)resourceReads.Add(file);
    if(StringComparer.Ordinal.Equals(file,"assets/common/donor-kit.png"))return row.Item1 switch{
     "missing-resource"=>null,"empty-resource"=>Array.Empty<byte>(),"oversized-resource"=>new byte[16777217],_=>FileAccess.GetFileAsBytes("res://"+file)};
    return FileAccess.GetFileAsBytes("res://"+file);
   };
   string exceptionType=string.Empty,message=string.Empty;
   try{_type.GetMethod("Open",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{root,gateway,read,"CH-01"});}
   catch(TargetInvocationException error){exceptionType=error.InnerException?.GetType().FullName??string.Empty;message=error.InnerException?.Message??string.Empty;}
   bool rejected=StringComparer.Ordinal.Equals(exceptionType,row.Item2)&&StringComparer.Ordinal.Equals(message,row.Item3);
   if(row.Item1 is "wrong-prefix" or "traversal" or "missing-binding" or "duplicate-binding" or "wrong-order" or "unexpected-canonical")Check(resourceReads.Count==0,"bow-invalid-set-no-read-"+row.Item1);
   _bowBindingControls.Add(new{defect=row.Item1,rejected,exceptionType,message,resourceReads});Check(rejected,"bow-binding-"+row.Item1);root.QueueFree();
  }
  var restoredRoot=new Node2D();AddChild(restoredRoot);object restored=Create(restoredRoot);Invoke(restored,"Attach");
  Check(restoredRoot.HasNode("Controls/Slots/Action/Select")&&restoredRoot.HasNode("Art/Body_head"),"bow-binding-restored-actual-attach");
  Invoke(restored,"Detach");restoredRoot.QueueFree();
  using var report=FileAccess.Open("res://bow-binding-results.json",FileAccess.ModeFlags.Write);
  report.StoreString(JsonSerializer.Serialize(new{controls=_bowBindingControls,restoredPositive=true}));
 }
 private void Boundary(bool pass,string id){Check(pass,"BOW-"+id);_bowBoundaries.Add(new{id,pass});}
 private void BowMatrix(Node2D root,object preview){
  foreach(string body in Enumerable.Range(1,8).Select(i=>"CH-"+i.ToString("00",System.Globalization.CultureInfo.InvariantCulture)))foreach(int facing in new[]{1,-1})foreach(string hand in new[]{"left","right"})foreach(double aim in new[]{-90.0,-61.3,-30,0,13.7,60,90}){
   Select(root,"Action","None");Select(root,"Movement","Idle");Select(root,"Body",body);Select(root,"Facing",facing==1?"Right":"Left");Select(root,"Condition","Usable");Select(root,"Ammunition","12");Select(root,"left",StringComparer.Ordinal.Equals(hand,"left")?"IT-07":"IT-02");Select(root,"right",StringComparer.Ordinal.Equals(hand,"right")?"IT-07":"IT-02");Select(root,"torso","IT-13");Select(root,"gloves","IT-16");Select(root,"Movement","Walk");Select(root,"Action","Bow");root.GetNode<HSlider>("Controls/Slots/ContinuousAim").Value=aim;
   string before=Part(root,"lower");Invoke(preview,"Tick",.2);var s=Sample(root);double radians=aim*Math.PI/180;Check(!StringComparer.Ordinal.Equals(before,Part(root,"lower")),"bow-stride");Check(s.GetProperty("nocked").GetBoolean()&&s.GetProperty("intervalSeconds").GetDouble()==1.2&&Math.Abs(s.GetProperty("aimRadians").GetDouble()-radians)<.00001&&StringComparer.Ordinal.Equals(s.GetProperty("bowStage").GetString(),"aim"),"bow-nock-timing-aim");OrdinaryBowPixels(root,body,hand,facing,radians);
   foreach(string logical in new[]{"left","right"}){var arm=root.GetNode<Sprite2D>("Art/BowArm_"+logical);var held=Gear(root,logical).Single();Check(Math.Abs(arm.Rotation-facing*radians)<.00001&&Math.Abs(held.Rotation-facing*radians)<.00001&&StringComparer.Ordinal.Equals(held.GetMeta("logical_hand").AsString(),logical),"bow-arm-actual-grip");using var image=arm.Texture.GetImage();Check(!image.IsInvisible(),"bow-source-arm-visible");}
   var head=root.GetNode<Sprite2D>("Art/Body_head");Check(head.Rotation==0&&StringComparer.Ordinal.Equals(head.GetMeta("part").AsString(),body+".idle.head")||StringComparer.Ordinal.Equals(body,"CH-02")&&StringComparer.Ordinal.Equals(head.GetMeta("part").AsString(),"CH-02.local-head"),"normal-bow-head");
   _bowSamples.Add(new{body,facing,hand,aim,stage="aim",pixels=true,grip=true,retiredPixelsRemoved=true,sample=s});Invoke(preview,"Tick",.401);s=Sample(root);Check(!s.GetProperty("nocked").GetBoolean()&&s.GetProperty("released").GetBoolean()&&root.HasNode("Art/SpentArrow")&&!root.GetNode<Sprite2D>("Art/SpentArrow").GetMeta("recoverable").AsBool(),"bow-actual-release");SpentArrow(root,body,hand,facing,radians);_bowSamples.Add(new{body,facing,hand,aim,stage="release",sample=s});
  }
  Select(root,"Action","None");Select(root,"Body","CH-01");Select(root,"left","IT-07");Select(root,"right","IT-02");Select(root,"Ammunition","1");Select(root,"Action","Bow");Invoke(preview,"Tick",.601);Boundary(!Sample(root).GetProperty("nocked").GetBoolean()&&Gear(root,"right").Length==0,"H12-last-arrow");Select(root,"ArrowStack","stack-b");Boundary(Sample(root).GetProperty("nocked").GetBoolean()&&Sample(root).GetProperty("actionSeconds").GetDouble()==0,"H12-replacement-no-reload");Select(root,"Ammunition","0");Boundary(!Sample(root).GetProperty("nocked").GetBoolean()&&Gear(root,"right").Length==0,"H12-zero-immediate");Select(root,"Ammunition","12");Select(root,"Condition","Broken");Boundary(!Sample(root).GetProperty("nocked").GetBoolean()&&!root.HasNode("Art/SpentArrow")&&Gear(root,"left").Single().GetMeta("part").AsString().Contains("broken",StringComparison.Ordinal),"H12-broken-bow");Select(root,"Condition","Usable");Boundary(Sample(root).GetProperty("nocked").GetBoolean(),"H12-usable-restored");
  foreach(var row in new[]{("Empty","Empty"),("IT-07","Empty"),("Empty","IT-07"),("Empty","IT-02"),("IT-02","Empty"),("IT-03","Empty"),("Empty","IT-06")}){Select(root,"Action","None");Select(root,"left",row.Item1);Select(root,"right",row.Item2);Select(root,"Action","Bow");Boundary(!Sample(root).GetProperty("nocked").GetBoolean()&&!root.HasNode("Art/SpentArrow"),"H14-empty-"+row.Item1+"-"+row.Item2);}
  Select(root,"left","IT-07");Select(root,"right","IT-02");Select(root,"BowSubject","Structural guard");foreach(int facing in new[]{1,-1}){Select(root,"Facing",facing==1?"Right":"Left");Select(root,"Action","None");Select(root,"Action","Bow");Invoke(preview,"Tick",.2);var guard=root.GetNode<Sprite2D>("Art/StructuralGuard");Boundary(guard.Scale.X==facing&&!guard.GetMeta("loot").AsBool()&&StringComparer.Ordinal.Equals(guard.GetMeta("source").AsString(),"common.s0.8351"),"K15-actual-guard-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));}Select(root,"BowSubject","Ordinary");Select(root,"Action","None");
 }
 private void Bow(Node2D root,object preview){
  Select(root,"Action","None");Select(root,"left","IT-07");Select(root,"right","IT-02");Select(root,"Condition","Usable");
  var options=root.GetNode<OptionButton>("Controls/Slots/Action/Select");var values=Enumerable.Range(0,options.ItemCount).Select(i=>options.GetItemText(i)).ToArray();
  _bow=new{offered=values.Contains("Bow",StringComparer.Ordinal),options=values,leftItem=Gear(root,"left").Single().GetMeta("item").AsString(),rightItem=Gear(root,"right").Single().GetMeta("item").AsString(),condition=root.GetNode<OptionButton>("Controls/Slots/Condition/Select").GetItemText(0)};
  if(values.Contains("Bow",StringComparer.Ordinal)){BowMatrix(root,preview);GuardMatrix(root,preview);GuardSustained(root,preview);StaticSample(root,preview);}
 }
 private void StaticSample(Node2D root,object preview){
  Select(root,"Action","None");Select(root,"Movement","Static pose");Select(root,"BowSubject","Ordinary");
  Select(root,"Body","CH-01");Select(root,"Condition","Usable");Select(root,"Ammunition","1");
  Select(root,"left","IT-07");Select(root,"right","IT-02");Select(root,"Action","Bow");Invoke(preview,"Tick",.601);
  var last=Sample(root);
  Boundary(last.GetProperty("released").GetBoolean()&&!last.GetProperty("nocked").GetBoolean()
   &&root.HasNode("Art/SpentArrow"),"last-arrow-before-static");
  Select(root,"Action","None");
  Boundary(!root.HasMeta("sample")&&!root.HasNode("Art/SpentArrow")&&!root.HasNode("Art/BowArm_left")
   &&root.HasNode("Art/Body_head"),"static-retires-native-sample");
  Invoke(preview,"Tick",1d);
  Boundary(!root.HasMeta("sample")&&!root.HasNode("Art/SpentArrow"),"static-sample-stays-retired");
 }
`;
function harness(){return animation.HARNESS.replace(' public override async void _Ready()',BOW_METHOD+' public override async void _Ready()').replace('await Matrix(root,preview);','BowBindings();Bow(root,preview);await Matrix(root,preview);').replace('restoredBindingAccepted=_restoredBindingAccepted};','restoredBindingAccepted=_restoredBindingAccepted,bow=_bow,bowSamples=_bowSamples,bowBoundaries=_bowBoundaries,bowBindingControls=_bowBindingControls,guardSamples=_guardSamples,bowExtra=_bowExtra,guardSustained=_guardSustained,guardAuthority=_guardAuthority};');}
function bindingHarness(){return animation.HARNESS.replace(' public override async void _Ready()',BOW_METHOD+' public override async void _Ready()').replace('await Matrix(root,preview);','BowBindings();await Matrix(root,preview);').replace('restoredBindingAccepted=_restoredBindingAccepted};','restoredBindingAccepted=_restoredBindingAccepted,bowBindingControls=_bowBindingControls};');}
// Source-inspected masks retain the entire ordinary core outside these retired arm spans.
const BODY_CROPS=[[[19,17,3,9],[27,17,4,9],[27,17,6,3]],[[19,19,4,8],[28,19,4,7],[28,18,5,3]],[[19,17,3,9],[27,17,4,9],[28,18,5,3]],[[27,17,6,15],[25,22,2,10],[30,16,6,3]],[[27,19,5,13],[25,27,2,5],[28,17,5,3]],[[28,19,5,13],[25,28,3,4],[29,17,5,3]],[[27,19,6,13],[24,28,3,4],[28,17,5,3]],[[27,19,6,13],[24,28,3,4],[28,17,6,3]]];
function validateSource(bow,common){
 need(hash(bytes(ROOT,'src/godot-game/content/packs/common.json'))===bow.guard.sourceSha256,'BOW_GUARD_SOURCE');
 need(bow.guard.sourceClip==='common.clip.783'&&bow.guard.builtInBow===true&&bow.guard.loot===false,'BOW_GUARD_IDENTITY');
 need(bow.structuralAmmunition==='explicit-intrinsic-zero-inventory','BOW_STRUCTURAL_AMMUNITION');
 const clips=[{id:bow.guard.sourceClip,frames:bow.guard.frames,duration:bow.guard.sourceDuration,times:bow.guard.sourceSeconds},...bow.guard.locomotion];
 const tracks=document(ROOT,'src/godot-game/content/animation/locomotion-melee.json').clips;
 need(equal(clips.map(c=>c.id),[783,777,780,804].map(n=>'common.clip.'+n))&&equal(bow.guard.locomotion.map(c=>[c.movement,c.stridePeriod]),['idle','faster','walk'].map(m=>[m,tracks[m].reduce((t,f)=>t+f.duration,0)])),'BOW_GUARD_CLIPS');
 let frames=0;for(const selected of clips){const clip=common.clips.find(c=>c.id===selected.id);need(equal(clip.mapping,selected.frames.map(f=>f.id))&&equal(clip.layers[0].keys.map(k=>k.time),selected.times??selected.frames.map(f=>f.seconds))&&clip.stop===selected.duration,'BOW_GUARD_TIMING');for(const f of selected.frames){const r=common.resources.find(r=>r.id===f.id);need(equal(r.atlasRect,f.atlasRect),'BOW_GUARD_RECT');need(equal(r.registration.offsetTopLeftExact,f.offsetTopLeft)&&r.registration.pivotNormalizedBottomLeft.x===.5&&r.registration.pivotNormalizedBottomLeft.y===0&&r.registration.filter==='nearest'&&!r.registration.resampled&&r.families.includes('K15'),'BOW_GUARD_REGISTRATION');frames++;}}
 const c=bow.guard.composition;need(equal([c.sourceFrame,c.shoulders,c.armRect,c.bowRect,c.bowGrip,c.clearBowRows,c.upperCutouts,c.lowerLogicalY],['common.s0.8351',{left:[8,10],right:[10,11]},[11,11,4,2],[14,5,4,13],[2,6],[6],[[11,10,9,4],[14,5,4,13],[5,9,3,2]],27]),'BOW_GUARD_COMPOSITION');
 need(equal(bow.bodyComposition.map(b=>[b.id,...b.retiredArms,b.armRect]),BODY_CROPS.map((c,i)=>['CH-'+String(i+1).padStart(2,'0'),...c])),'BOW_BODY_COMPOSITION');return{clips:clips.map(c=>c.id),frames};
}
function source(){
 const bow=document(ROOT,'src/godot-game/content/animation/bow.json'),common=document(ROOT,'src/godot-game/content/packs/common.json'),result=validateSource(bow,common),controls=[];
 for(const [id,code,alter]of [
  ['clip','BOW_GUARD_CLIPS',b=>b.guard.locomotion[0].id='common.clip.786'],['time','BOW_GUARD_TIMING',b=>b.guard.locomotion[0].frames[1].seconds=.2],['duration','BOW_GUARD_TIMING',b=>b.guard.locomotion[1].duration=1],['mapping','BOW_GUARD_TIMING',b=>b.guard.locomotion[2].frames.reverse()],['rectangle','BOW_GUARD_RECT',b=>b.guard.frames[0].atlasRect[0]++],['registration','BOW_GUARD_REGISTRATION',b=>b.guard.locomotion[0].frames[0].offsetTopLeft[0]++],['guard-mask','BOW_GUARD_COMPOSITION',b=>b.guard.composition.upperCutouts[0][2]--],['guard-crop','BOW_GUARD_COMPOSITION',b=>b.guard.composition.armRect[0]--],['body-mask','BOW_BODY_COMPOSITION',b=>b.bodyComposition[3].retiredArms[0][0]--],['body-crop','BOW_BODY_COMPOSITION',b=>b.bodyComposition[0].armRect[0]--],['loot','BOW_GUARD_IDENTITY',b=>b.guard.loot=true]]){
  const bad=structuredClone(bow);alter(bad);let actual='';try{validateSource(bad,common);}catch(e){actual=e.message.trim();}need(actual===code,'BOW_SOURCE_CONTROL',id+' '+actual);controls.push({id,code,rejected:true});
 }
 return{...result,controls,restored:validateSource(bow,common)};
}
const SOURCE_PIXELS=String.raw`import pathlib,sys,json,hashlib,importlib.util
sys.dont_write_bytecode=True
root=pathlib.Path(sys.argv[1]);spec=importlib.util.spec_from_file_location('media',root/'src/godot-game/tools/asset-pipeline/extract-media.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);Image=m.image_module()
bow=json.loads((root/'src/godot-game/game/content/animation/bow.json').read_bytes());common=json.loads((root/'src/godot-game/game/content/packs/common.json').read_bytes());atlas=Image.open(root/'src/godot-game/game/assets/common/donor-kit.png').convert('RGBA')
assert hashlib.sha256(atlas.tobytes()).hexdigest()==common['atlas']['rgbaSha256'],'BOW_FULL_COMMON_RGBA'
rows=[]
for frame in bow['guard']['frames']+[f for c in bow['guard']['locomotion'] for f in c['frames']]:
 r=next(r for r in common['resources'] if r['id']==frame['id']);x,y,w,h=r['atlasRect'];im=atlas.crop((x,y,x+w,y+h));assert hashlib.sha256(im.tobytes()).hexdigest()==r['image']['rgbaSha256'],'BOW_SOURCE_RGBA '+r['id'];rows.append({'id':r['id'],'rgbaSha256':r['image']['rgbaSha256'],'registration':r['registration']})
print(json.dumps({'frames':rows,'fullCommonRgba':True}))`;
async function run(context){
 const before=fingerprint();write(context.directory,'bow-inputs.json',before);
 write(context.directory,'bow-source.json',source());
 const pixels=await runner.command(context,'bow-source-pixels',require('../python.cjs').PYTHON,['-c',SOURCE_PIXELS,ROOT]);write(context.directory,'bow-source-pixels.json',JSON.parse(pixels.stdout));
 const build=await runner.command(context,'bow-strict-build','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),'--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env:bodies.isolated()});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'BOW_CLEAN_BUILD');
 const observation=await animation.native(context,harness());
 const compiled=inside(context.directory,'compiled');fs.mkdirSync(compiled);
 await runner.command(context,'bow-compiled','dotnet',[inside(ROOT,'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll'),'--filter-class','*CharacterBowTests','--report-xunit-junit','--report-xunit-junit-filename','tests.xml','--report-xunit-ctrf','--report-xunit-ctrf-filename','tests.json','--results-directory',compiled,'--no-ansi','--progress','off','--parallel','none','--timeout','45s'],{env:{...bodies.isolated(),BOW_NATIVE_REPORT:inside(context.directory,'animation-observation.json')}});
 need(equal(before,fingerprint()),'BOW_INPUT_CHANGED');return observation;
}
runner.registerCase('animation.bow',{group:'characters',title:'Actual walking bow aim, ammunition and fallback',importance:'Critical',rationale:'Invented ammunition or wrong logical hands breaks required combat presentation',needsGameWindow:false,runGroup:'G0',order:52,requirements:['ASSET-02','ASSET-03'],acceptance:['AC-04','AC-06','AC-24'],setup:'Actual production preview and exact current bodies, equipment and configuration in authenticated owned headless engine',actions:['Equip actual usable bow and opposite arrow hand','Observe real live action selectors and composed output','Run 64 consecutive structural cycles in both facings with empty inventory, zero arrows and Broken ordinary condition','Reject duplicate and stale releases, then revoke structural authority through ordinary zero-ammo, non-bow and detach','Execute compiled finite-stack, legacy six-argument and explicit intrinsic behavior assertions'],expected:'Finite ordinary ammunition and explicit unlimited structural ammunition preserve configured 1.2-second timing, real source arrows, logical hands and generation-bound releases without loot or gameplay events',reset:'Detach owned preview and close owned headless process; no actual game window',evidence:['bow-inputs.json','animation-assemblies.json','animation-observation.json','compiled/tests.xml','result.json']},run);
module.exports={files,fingerprint,harness,bindingHarness,run};

const WORK_METHOD=String.raw`
 private readonly List<object> _workSamples=new();
 private readonly List<object> _workControls=new();
 private readonly List<object> _workResetControls=new();
 private readonly List<object> _workResets=new();
 private static JsonElement WorkState(Node2D root){using var d=JsonDocument.Parse(root.GetMeta("work").AsString());return d.RootElement.Clone();}
 private void WorkCheck(bool pass,string id){Check(pass,"WORK-"+id);_workControls.Add(new{id,pass});}
 private static bool WorkPixels(Sprite2D sprite,string key){var data=Read("content/animation/work-special.json");var part=data.GetProperty("components").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("key").GetString(),key));var rect=part.GetProperty("atlasRect");using var all=new Image();Check(all.LoadPngFromBuffer(FileAccess.GetFileAsBytes("res://assets/characters/work-special.png"))==Error.Ok,"work-source-image");using var expected=all.GetRegion(new Rect2I(rect[0].GetInt32(),rect[1].GetInt32(),rect[2].GetInt32(),rect[3].GetInt32()));using var actual=sprite.Texture.GetImage();if(actual.GetSize()!=expected.GetSize())return false;for(int y=0;y<actual.GetHeight();y++)for(int x=0;x<actual.GetWidth();x++){var a=actual.GetPixel(x,y);var b=expected.GetPixel(x,y);if(a.A!=b.A||(a.A!=0&&(a.R!=b.R||a.G!=b.G||a.B!=b.B)))return false;}return !actual.IsInvisible();}
 private void StartWork(Node2D root,string id,string body,string mode="Silent restore",string restore="Start"){
  Select(root,"WorkAction","Empty");Select(root,"Action","None");Select(root,"Body",body);Select(root,"Movement","Idle");Select(root,"Movement","Walk");Select(root,"WorkEvents",mode);Select(root,"WorkRestore",restore);Select(root,"WorkAction",id);
 }
 private void WorkMatrix(Node2D root,object preview){
  Select(root,"left","Empty");Select(root,"right","Empty");Select(root,"backpack","IT-23");Select(root,"torso","IT-11");Select(root,"face","IT-15");Select(root,"WorkTransfer","Carried");
  (string Id,string Body,double[] Times,string[] Poses,string Tool)[] rows={
   ("Sit","CH-01",new[]{.06,.2,.8},new[]{"idle","sit","sit"},""),("Stand","CH-01",new[]{.05,.2,.35},new[]{"sit","recover","idle"},""),
   ("Gather","CH-01",new[]{.1,.3,.5},new[]{"gather","gather","carry"},""),("Put away","CH-01",new[]{.06,.18,.3},new[]{"carry","gather","idle"},""),
   ("Build","CH-01",new[]{.1,.35,.6},new[]{"windup","strike","recover"},"hammer"),("Hammer","CH-01",new[]{.1,.35,.6},new[]{"windup","strike","recover"},"hammer"),("Repair","CH-01",new[]{.1,.35,.6},new[]{"windup","strike","recover"},"hammer"),("Chop","CH-01",new[]{.1,.35,.6},new[]{"windup","strike","recover"},"axe.0"),
   ("Pickup","CH-01",new[]{.05,.1,.2},new[]{"gather","gather","carry"},""),("Carry","CH-01",new[]{.05,.2,.35},new[]{"carry","carry","carry"},""),
   ("Deliver","CH-01",new[]{.06,.18,.3},new[]{"carry","gather","idle"},""),("Stash","CH-01",new[]{.06,.18,.3},new[]{"carry","gather","idle"},""),("Equip","CH-01",new[]{.06,.18,.3},new[]{"gather","carry","idle"},""),
   ("Eat","CH-01",new[]{.05,.15,.25},new[]{"eat","eat","recover"},""),("Spit","CH-06",new[]{.15,.45,.7},new[]{"windup","aim","strike"},""),("Burst","CH-08",new[]{.05,.2,.4},new[]{"hit","collapse-a","collapse-b"},"")};
  foreach(var row in rows)foreach(int facing in new[]{1,-1})foreach(string mode in new[]{"Silent restore","Trigger events"})foreach(string hand in row.Tool.Length>0?new[]{"Left","Right"}:new[]{"Right"}){
   Select(root,"Facing",facing==1?"Right":"Left");Select(root,"WorkHand",hand);StartWork(root,row.Id,row.Body,mode);double elapsed=0;
   for(int i=0;i<row.Times.Length;i++){
    Invoke(preview,"Tick",row.Times[i]-elapsed);elapsed=row.Times[i];var state=WorkState(root);string lower=row.Id is "Sit" or "Stand" or "Burst"?row.Poses[i]:elapsed%.24<.12?"walk-near":"walk-far";
    Check(state.GetProperty("available").GetBoolean()&&StringComparer.Ordinal.Equals(state.GetProperty("pose").GetString(),row.Poses[i]),"work-authored-pose-"+row.Id);Body(root,row.Body,lower,row.Poses[i],facing);
    Check(Gear(root,"backpack").Length>0&&Gear(root,"torso").Length>0&&Gear(root,"face").Length>0,"work-attached-real-gear");Check(!state.GetProperty("inventoryMutation").GetBoolean()&&!state.GetProperty("freeCapacity").GetBoolean()&&!state.GetProperty("toolInventoryItem").GetBoolean()&&state.GetProperty("gameplayEvents").GetInt32()==0,"work-no-invented-mechanics");
    if(StringComparer.Ordinal.Equals(mode,"Silent restore"))Check(state.GetProperty("eventCount").GetInt64()==0,"work-silent-no-events");
    if(row.Tool.Length>0){var sprite=root.GetNode<Sprite2D>("Art/WorkTool");Check(WorkPixels(sprite,row.Tool)&&!sprite.GetMeta("inventory_item").AsBool()&&StringComparer.Ordinal.Equals(sprite.GetMeta("logical_hand").AsString(),StringComparer.Ordinal.Equals(hand,"Left")?"left":"right"),"work-real-noninventory-tool");WorkGrip(root,sprite,row.Poses[i],facing,hand,i);}
    _workSamples.Add(new{id=row.Id,body=row.Body,facing,mode,hand,time=elapsed,pose=row.Poses[i],lower,pixels=true,gear=true,sample=state});
   }
   long events=WorkState(root).GetProperty("eventCount").GetInt64();Invoke(preview,"Tick",0.0);Check(WorkState(root).GetProperty("eventCount").GetInt64()==events,"work-sampling-no-event-replay");Select(root,"WorkAction","Empty");string before=Part(root,"lower");Invoke(preview,"Tick",.12);Check(!WorkState(root).GetProperty("available").GetBoolean()&&!StringComparer.Ordinal.Equals(before,Part(root,"lower"))&&!root.HasNode("Art/WorkTool"),"work-interrupt-returns-live-locomotion");
  }
 }
 private void WorkGrip(Node2D root,Sprite2D sprite,string pose,int facing,string hand,int index){
  string logical=StringComparer.Ordinal.Equals(hand,"Left")?"left":"right";var fit=Read("content/animation/fits-a.json");var anchors=fit.GetProperty("bodies")[0].GetProperty("poses").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("id").GetString(),pose)).GetProperty("anchors");var p=anchors.GetProperty(logical+"Hand");var s=Sample(root);var lo=s.GetProperty("lowerOffset");var up=s.GetProperty("upperOffset");float x=p[0].GetSingle()+lo[0].GetSingle()+up[0].GetSingle()+s.GetProperty("flinchOffset").GetSingle(),y=p[1].GetSingle()+lo[1].GetSingle()+up[1].GetSingle()+s.GetProperty("transitionOffset").GetSingle();double angle=index==0?-1.1:index==1?.7:.4;Check(sprite.Position.DistanceTo(new Vector2(facing==1?x:48-x,y))<.001&&Math.Abs(sprite.Rotation-facing*angle)<.001,"work-independent-registered-tool-grip");
 }
 private void WorkBoundaries(Node2D root,object preview){
  Select(root,"WorkTransfer","Carried");StartWork(root,"Eat","CH-01","Trigger events");WorkCheck(root.HasNode("Art/FoodFeedback")&&WorkState(root).GetProperty("eventCount").GetInt64()==1,"AN14-immediate-food-feedback");Invoke(preview,"Tick",0.0);WorkCheck(WorkState(root).GetProperty("eventCount").GetInt64()==1,"AN14-once");StartWork(root,"Eat","CH-01","Silent restore","Middle");WorkCheck(!root.HasNode("Art/FoodFeedback")&&WorkState(root).GetProperty("eventCount").GetInt64()==0,"AN14-silent-state-restore");Select(root,"WorkTransfer","Empty");StartWork(root,"Eat","CH-01","Trigger events");WorkCheck(!root.HasNode("Art/FoodFeedback")&&WorkState(root).GetProperty("eventCount").GetInt64()==0,"H14-no-food-no-feedback");
  StartWork(root,"Carry","CH-01");foreach(string transfer in new[]{"Empty","Plant","Carried","Delivered","Equipped"}){Select(root,"WorkTransfer",transfer);bool visible=transfer is "Plant" or "Carried";WorkCheck(root.HasNode("Art/WorkPayload")==visible,"AN11-13-transfer-"+transfer);if(visible)WorkCheck(Pixels(root.GetNode<Sprite2D>("Art/WorkPayload"),Read("content/packs/items-01-10.json"),"assets/equipment/items-01-10.png","IT_08_master"),"AN11-13-real-food-"+transfer);}
  foreach(int facing in new[]{1,-1}){Select(root,"Facing",facing==1?"Right":"Left");Select(root,"SpitContact","First contact");StartWork(root,"Spit","CH-06","Trigger events");Invoke(preview,"Tick",.601);var projectile=root.GetNode<Sprite2D>("Art/SpitProjectile");var fit=Read("content/animation/fits-c.json").GetProperty("bodies")[0].GetProperty("poses").EnumerateArray().Single(p=>StringComparer.Ordinal.Equals(p.GetProperty("id").GetString(),"strike")).GetProperty("anchors").GetProperty("face");var mouth=new Vector2(fit[0].GetSingle()+1,fit[1].GetSingle()+1);WorkCheck(Gear(root,"face").Length>0&&projectile.GetMeta("mouth").AsVector2().DistanceTo(mouth)<.001&&projectile.Position.DistanceTo(new Vector2(facing==1?mouth.X+.016f:48-mouth.X-.016f,mouth.Y))<.001&&WorkPixels(projectile,"spit.0"),"AN15-covered-mouth-origin-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));Invoke(preview,"Tick",.501);WorkCheck(!root.HasNode("Art/SpitProjectile")&&root.HasNode("Art/SpitImpact")&&WorkState(root).GetProperty("firstContact").GetBoolean()&&WorkState(root).GetProperty("eventCount").GetInt64()==2,"AN15-first-contact-stops-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));Invoke(preview,"Tick",.1);WorkCheck(WorkState(root).GetProperty("eventCount").GetInt64()==2,"AN15-no-second-hit-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));}
  Select(root,"SpitContact","Clear");StartWork(root,"Spit","CH-06","Silent restore");Invoke(preview,"Tick",3.2);WorkCheck(root.HasNode("Art/SpitProjectile")&&!root.HasNode("Art/SpitImpact")&&WorkState(root).GetProperty("eventCount").GetInt64()==0,"AN15-configured-projectile-lifetime-tail");Invoke(preview,"Tick",.401);WorkCheck(!root.HasNode("Art/SpitProjectile"),"AN15-lifetime-expired");
  foreach(int facing in new[]{1,-1}){Select(root,"Facing",facing==1?"Right":"Left");StartWork(root,"Burst","CH-08","Trigger events");Invoke(preview,"Tick",.2);WorkCheck(root.HasNode("Art/BloaterBurst")&&root.HasNode("Art/CosmeticStain")&&WorkPixels(root.GetNode<Sprite2D>("Art/BloaterBurst"),"splash.1"),"AN16-real-cosmetic-burst-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));Invoke(preview,"Tick",.4);Body(root,"CH-08","corpse","corpse",facing);WorkCheck(Gear(root,"backpack").Length>0&&WorkState(root).GetProperty("acidDamage").GetInt32()==0,"AN16-equipped-corpse-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));Invoke(preview,"Tick",2.0);Body(root,"CH-08","corpse","corpse",facing);WorkCheck(!root.HasNode("Art/CosmeticStain")&&Gear(root,"backpack").Length>0&&WorkState(root).GetProperty("corpseIndependent").GetBoolean(),"AN16-stain-expires-corpse-retained-"+facing.ToString(System.Globalization.CultureInfo.InvariantCulture));}
  Select(root,"WorkAction","Empty");foreach(string slot in new[]{"left","right","backpack","torso","face"})Select(root,slot,"Empty");Select(root,"WorkRestore","Start");
 }
 private void WorkNegatives(){
  foreach(var row in new[]{("missing","WORK_MISSING"),("hash","WORK_ATLAS_HASH"),("atlas-missing","WORK_ATLAS_MISSING"),("clock","WORK_CONTRACT"),("hazard","WORK_CONTRACT"),("actions","WORK_ACTIONS"),("body","WORK_TIMING"),("duration","WORK_TIMING"),("pose","WORK_TIMING"),("event","WORK_EVENT"),("component","WORK_COMPONENT"),("component-name","WORK_SPIT"),("speed","WORK_SPIT"),("first-hit","WORK_SPIT")}){
   var root=new Node2D();AddChild(root);var data=JsonNode.Parse(FileAccess.GetFileAsString("res://content/animation/work-special.json"))!;
   switch(row.Item1){case "hash":data["atlas"]!["sha256"]=new string('0',64);break;case "clock":data["clock"]="wall";break;case "hazard":data["burst"]!["damage"]=1;break;case "actions":data["actions"]!.AsArray().RemoveAt(0);break;case "body":data["actions"]![0]!["body"]="CH-06";break;case "duration":data["actions"]![0]!["samples"]![0]!["duration"]=0;break;case "pose":data["actions"]![0]!["samples"]![0]!["pose"]="fake";break;case "event":data["actions"]![2]!["event"]!["sound"]="AU-01";break;case "component":data["components"]![0]!["atlasRect"]![0]=-1;break;case "component-name":data["components"]![0]!["key"]="fake";break;case "speed":data["spit"]!["speedUnitsPerSecond"]=9;break;case "first-hit":data["spit"]!["stopAtFirstEligibleHit"]=false;break;}
   Func<string,byte[]?> read=file=>StringComparer.Ordinal.Equals(file,"content/animation/work-special.json")?(StringComparer.Ordinal.Equals(row.Item1,"missing")?null:JsonSerializer.SerializeToUtf8Bytes(data)):StringComparer.Ordinal.Equals(file,"assets/characters/work-special.png")&&StringComparer.Ordinal.Equals(row.Item1,"atlas-missing")?null:FileAccess.GetFileAsBytes("res://"+file);var gateway=Activator.CreateInstance(_assembly.GetType("KingdomZombies.Proofs.MainThreadGateway")!,true)!;string message=string.Empty,type=string.Empty;try{_type.GetMethod("Open",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{root,gateway,read,"CH-01"});}catch(TargetInvocationException e){message=e.InnerException?.Message??string.Empty;type=e.InnerException?.GetType().FullName??string.Empty;}WorkCheck(StringComparer.Ordinal.Equals(type,"System.IO.InvalidDataException")&&StringComparer.Ordinal.Equals(message,row.Item2),"definition-"+row.Item1);root.QueueFree();
  }
  var restoredRoot=new Node2D();AddChild(restoredRoot);object restored=Create(restoredRoot);Invoke(restored,"Attach");WorkCheck(restoredRoot.HasNode("Controls/Slots/WorkAction/Select"),"restored-positive");Invoke(restored,"Detach");restoredRoot.QueueFree();
 }
 private static T WorkField<T>(object preview,string name){var work=preview.GetType().GetField("_work",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(preview)!;return (T)work.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(work)!;}
 private static bool WorkCleared(object preview){return WorkField<JsonElement>(preview,"_workClip").ValueKind==JsonValueKind.Undefined&&WorkField<string>(preview,"_workSelection").Length==0&&WorkField<double>(preview,"_workElapsed")==0&&WorkField<long>(preview,"_workEventCount")==0&&WorkField<long>(preview,"_workEventCycle")==-1&&!WorkField<bool>(preview,"_workImpact")&&!WorkField<bool>(preview,"_workOriginReady")&&WorkField<float>(preview,"_workOriginX")==0&&WorkField<float>(preview,"_workOriginY")==0&&WorkField<List<string>>(preview,"_workEvents").Count==0;}
 private static string WorkChoice(Node2D root,string id){var control=root.GetNode<OptionButton>("Controls/Slots/"+id+"/Select");return control.GetItemText(control.Selected);}
 private static bool NoWorkNodes(Node2D root){return new[]{"WorkTool","WorkPayload","FoodFeedback","SpitProjectile","SpitImpact","BloaterBurst","CosmeticStain"}.All(id=>!root.HasNode("Art/"+id));}
 private void WorkResetCheck(bool pass,string id){Check(pass,"WORK-RESET-"+id);_workResetControls.Add(new{id,pass});}
 private void WorkReset(Node2D root,object preview){
  var neighbour=new Node2D();AddChild(neighbour);object other=Create(neighbour);Invoke(other,"Attach");Select(neighbour,"WorkTransfer","Carried");StartWork(neighbour,"Hammer","CH-01","Trigger events");Invoke(other,"Tick",.35);
  string neighbourWork=neighbour.GetMeta("work").AsString(),neighbourSample=neighbour.GetMeta("sample").AsString();var neighbourNodes=neighbour.GetNode("Art").GetChildren().Select(n=>n.GetInstanceId()).ToArray();var neighbourTexture=neighbour.GetNode<Sprite2D>("Art/WorkTool").Texture;using var neighbourImage=neighbourTexture.GetImage();byte[] neighbourPixels=neighbourImage.GetData();
  (string Id,string Action,string Body,double Time,string Contact,string Node,bool Origin,bool Impact)[] rows={
   ("eat","Eat","CH-01",.1,"Clear","FoodFeedback",false,false),("carry","Carry","CH-01",.1,"Clear","WorkPayload",false,false),("tool","Hammer","CH-01",.35,"Clear","WorkTool",false,false),
   ("spit-flight","Spit","CH-06",.601,"Clear","SpitProjectile",true,false),("spit-impact","Spit","CH-06",1.102,"First contact","SpitImpact",true,true),
   ("burst","Burst","CH-08",.2,"Clear","BloaterBurst",false,false),("stain","Burst","CH-08",.7,"Clear","CosmeticStain",false,false)};
  foreach(var row in rows){
   Select(root,"left","Empty");Select(root,"right","Empty");Select(root,"WorkTransfer","Carried");Select(root,"WorkHand","Left");Select(root,"PlaybackSpeed","0.5×");Select(root,"SpitContact",row.Contact);StartWork(root,row.Action,row.Body,"Trigger events");Invoke(preview,"Tick",row.Time);
   var before=WorkState(root);long generation=before.GetProperty("generation").GetInt64();var retired=root.GetNode("Art").GetChildren().ToArray();
   WorkResetCheck(StringComparer.Ordinal.Equals(WorkChoice(root,"left"),"Empty")&&StringComparer.Ordinal.Equals(WorkChoice(root,"right"),"Empty")&&root.HasNode("Art/"+row.Node)&&WorkField<bool>(preview,"_workOriginReady")==row.Origin&&WorkField<bool>(preview,"_workImpact")==row.Impact,row.Id+"-live-empty-hands");
   root.GetNode<Button>("Controls/Slots/Reset").EmitSignal(Godot.Button.SignalName.Pressed);var after=WorkState(root);long resetGeneration=after.GetProperty("generation").GetInt64();
   WorkResetCheck(!after.GetProperty("available").GetBoolean()&&StringComparer.Ordinal.Equals(after.GetProperty("action").GetString(),"Empty")&&StringComparer.Ordinal.Equals(WorkChoice(root,"WorkAction"),"Empty"),row.Id+"-inactive-empty");
   WorkResetCheck(WorkCleared(preview),row.Id+"-all-private-state-cleared");
   WorkResetCheck(resetGeneration>generation&&after.GetProperty("elapsed").GetDouble()==0&&after.GetProperty("eventCount").GetInt64()==0&&after.GetProperty("events").GetArrayLength()==0&&!after.GetProperty("firstContact").GetBoolean(),row.Id+"-current-silent-metadata");
   WorkResetCheck(retired.All(n=>n.GetParent() is null)&&NoWorkNodes(root),row.Id+"-owned-visuals-retired");
   var ordinary=Sample(root);WorkResetCheck(StringComparer.Ordinal.Equals(ordinary.GetProperty("movement").GetString(),"idle")&&StringComparer.Ordinal.Equals(ordinary.GetProperty("action").GetString(),"none")&&StringComparer.Ordinal.Equals(ordinary.GetProperty("leftItem").GetString(),"Empty")&&StringComparer.Ordinal.Equals(ordinary.GetProperty("rightItem").GetString(),"Empty")&&!root.GetNode<Button>("Controls/Slots/Step").Disabled&&StringComparer.Ordinal.Equals(root.GetNode<Button>("Controls/Slots/Play").Text,"Play preview"),row.Id+"-ordinary-idle-controls");
   WorkResetCheck(StringComparer.Ordinal.Equals(WorkChoice(root,"WorkEvents"),"Trigger events")&&StringComparer.Ordinal.Equals(WorkChoice(root,"WorkTransfer"),"Carried")&&StringComparer.Ordinal.Equals(WorkChoice(root,"WorkHand"),"Left")&&StringComparer.Ordinal.Equals(WorkChoice(root,"PlaybackSpeed"),"0.5×")&&StringComparer.Ordinal.Equals(WorkChoice(root,"SpitContact"),row.Contact),row.Id+"-preferences-preserved");
   foreach(double delta in new[]{.15,.6,3.0})Invoke(preview,"Tick",delta);var later=WorkState(root);WorkResetCheck(!later.GetProperty("available").GetBoolean()&&later.GetProperty("generation").GetInt64()==resetGeneration&&later.GetProperty("eventCount").GetInt64()==0&&later.GetProperty("events").GetArrayLength()==0&&later.GetProperty("elapsed").GetDouble()==0&&WorkCleared(preview)&&NoWorkNodes(root),row.Id+"-later-ticks-no-old-event");
   using var currentNeighbourImage=neighbourTexture.GetImage();WorkResetCheck(StringComparer.Ordinal.Equals(neighbour.GetMeta("work").AsString(),neighbourWork)&&StringComparer.Ordinal.Equals(neighbour.GetMeta("sample").AsString(),neighbourSample)&&neighbour.GetNode("Art").GetChildren().Select(n=>n.GetInstanceId()).SequenceEqual(neighbourNodes)&&neighbourPixels.SequenceEqual(currentNeighbourImage.GetData()),row.Id+"-neighbour-unchanged");
   StartWork(root,"Eat","CH-01","Trigger events");var fresh=WorkState(root);WorkResetCheck(fresh.GetProperty("generation").GetInt64()>resetGeneration&&fresh.GetProperty("elapsed").GetDouble()==0&&fresh.GetProperty("eventCount").GetInt64()==1&&fresh.GetProperty("events").GetArrayLength()==1&&StringComparer.Ordinal.Equals(fresh.GetProperty("events")[0].GetString(),"AU-19")&&root.HasNode("Art/FoodFeedback")&&!WorkField<bool>(preview,"_workOriginReady")&&WorkField<float>(preview,"_workOriginX")==0&&WorkField<float>(preview,"_workOriginY")==0&&!WorkField<bool>(preview,"_workImpact"),row.Id+"-fresh-action-clean");
   _workResets.Add(new{id=row.Id,before,after,later,fresh,resetGeneration});
  }
  root.GetNode<Button>("Controls/Slots/Reset").EmitSignal(Godot.Button.SignalName.Pressed);Select(root,"Movement","Walk");root.GetNode<Button>("Controls/Slots/Step").EmitSignal(Godot.Button.SignalName.Pressed);WorkResetCheck(Sample(root).GetProperty("strideSeconds").GetDouble()>0,"post-reset-step-usable");Select(root,"Movement","Idle");Invoke(other,"Detach");neighbour.QueueFree();
 }
 private void Work(Node2D root,object preview){WorkNegatives();WorkMatrix(root,preview);WorkBoundaries(root,preview);WorkReset(root,preview);}
`;
function workFiles(){return [...files(),'src/godot-game/content/animation/work-special.json','src/godot-game/assets/characters/work-special.png','production/phase4/work-special.zip'].filter((f,i,a)=>a.indexOf(f)===i);}
function workHarness(){return animation.HARNESS.replace(' public override async void _Ready()',WORK_METHOD+' public override async void _Ready()').replace('await Matrix(root,preview);','Work(root,preview);await Matrix(root,preview);').replace('restoredBindingAccepted=_restoredBindingAccepted};','restoredBindingAccepted=_restoredBindingAccepted,workSamples=_workSamples,workControls=_workControls,workResetControls=_workResetControls,workResets=_workResets};');}
const WORK_SOURCE=String.raw`import pathlib,sys,io,json,hashlib,importlib.util
sys.dont_write_bytecode=True
root=pathlib.Path(sys.argv[1]);spec=importlib.util.spec_from_file_location('media',root/'src/godot-game/tools/asset-pipeline/extract-media.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);Image=m.image_module()
sha=lambda b:hashlib.sha256(b).hexdigest()
data=m.read_archive(root/'src/godot-game/production/assets/work-special.zip');pack=m.loads(data['work-special.json']);atlas=Image.open(io.BytesIO(data['work-special.png'])).convert('RGBA')
assert data['work-special.json']==(root/'src/godot-game/game/content/animation/work-special.json').read_bytes() and data['work-special.png']==(root/'src/godot-game/game/assets/characters/work-special.png').read_bytes()
members=m.loads(data['members.json']);assert len(members)+1==len(data)
for r in members:assert len(data[r['path']])==r['bytes'] and sha(data[r['path']])==r['sha256']
assert sha(data['generated/work-effects-master.png'])==pack['provenance']['masterSha256'] and sha(data['prompts/work-effects.txt'])==pack['provenance']['promptSha256']
master=Image.open(io.BytesIO(data['generated/work-effects-master.png'])).convert('RGBA');assert master.getchannel('A').getextrema()==(0,255)
for r in pack['components']:
 if r['key']=='hammer':expected=Image.open(io.BytesIO(data[r['source']])).convert('RGBA')
 else:
  kind,index=r['key'].split('.');row=['spit','splash','stain','axe'].index(kind);col=int(index);w,h=master.size;cell=master.crop((col*w//4,row*h//4,(col+1)*w//4,(row+1)*h//4));cell.putalpha(cell.getchannel('A').point(lambda a:255 if a>=128 else 0));crop=cell.crop(cell.getbbox());size={'spit':(8,5),'splash':(16,16),'stain':(16,5),'axe':(10,16)}[kind];ratio=min(size[0]/crop.width,size[1]/crop.height);expected=crop.resize((max(1,round(crop.width*ratio)),max(1,round(crop.height*ratio))),Image.Resampling.NEAREST)
 x,y,w,h=r['atlasRect'];actual=atlas.crop((x,y,x+w,y+h));assert actual.size==expected.size and actual.tobytes()==expected.tobytes() and sha(expected.tobytes())==r['rgbaSha256'] and r['rgbRetained']
for family,body in [('a','CH-01'),('b','CH-08'),('c','CH-06')]:
 for path in [f'src/godot-game/content/packs/bodies-{family}.json',f'src/godot-game/assets/characters/bodies-{family}.png',f'src/godot-game/content/animation/fits-{family}.json']:
  live=path.replace('src/godot-game/','src/godot-game/game/',1)
  assert data['retained/'+path]==(root/live).read_bytes()
 assert data[f'retained/bodies-{family}/masters/{body}.png'] and data[f'retained/bodies-{family}/prompts/{body}.txt']
assert [c['id'] for c in pack['actions']]==['Sit','Stand','Gather','Put away','Build','Hammer','Repair','Chop','Pickup','Carry','Deliver','Stash','Equip','Eat','Spit','Burst']
assert pack['obligations']==[f'AN-{i:02}' for i in range(10,17)]
combat=json.loads((root/'src/godot-game/game/content/config/combat.json').read_bytes());spit=next(p for p in combat['projectiles'] if p['projectileId']=='spit')
for k,v in spit.items():assert pack['spit'][k]==v
assert pack['spit']['intervalSeconds']==next(a['intervalSeconds'] for a in combat['attacks'] if a['attackId']=='spitter.spit')
print(json.dumps({'members':len(data),'components':len(pack['components']),'actions':len(pack['actions']),'sourceBodyMasters':3,'sourceClips':['common.clip.1245','common.clip.915','common.clip.823'],'atlasRgba':sha(atlas.tobytes()),'generatedMasterAlpha':[0,255],'rgbRetained':True}))
`;
async function workRun(context){
 const before=workFiles().map(file=>({file,sha256:hash(bytes(ROOT,file,67108864))}));write(context.directory,'work-inputs.json',before);
 const source=await runner.command(context,'work-source',require('../python.cjs').PYTHON,['-c',WORK_SOURCE,ROOT]);write(context.directory,'work-source.json',JSON.parse(source.stdout));
 const build=await runner.command(context,'work-strict-build','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),'--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env:bodies.isolated()});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'WORK_CLEAN_BUILD');
 const result=await animation.native(context,workHarness());need(result.workSamples.length===240,'WORK_MATRIX_COUNT');need(result.workControls.length===40&&result.workControls.every(c=>c.pass),'WORK_CONTROLS');need(result.workResets.length===7&&result.workResetControls.length===71&&result.workResetControls.every(c=>c.pass),'WORK_RESET_CONTROLS');need(equal(before,workFiles().map(file=>({file,sha256:hash(bytes(ROOT,file,67108864))}))),'WORK_INPUT_CHANGED');return result;
}
runner.registerCase('animation.work-special',{group:'characters',title:'Actual restrained work, food, mouth spit and cosmetic bloater actions',importance:'High',rationale:'Missing role/specialist actions or invented inventory/hazards misrepresent required game mechanics',needsGameWindow:false,runGroup:'G0',order:53,requirements:['ASSET-02','ASSET-03'],acceptance:['AC-04','AC-06','AC-24'],setup:'Actual production preview with current fitted sources, retained generated effects, exact DT05 projectile configuration and authenticated owning Core/game assemblies',actions:['Select16 applicable work/special actions with live facing, logical tool hand and real fitted bags/clothing','Sample authored boundaries with silent restoration and explicit transient events','Change actual transfer fixture and verify real food artwork without free capacity','Release mouth spit through covering, stop at first contact and expire lifetime','Expire cosmetic stain while keeping equipped corpse','Interrupt to live locomotion and reject malformed actual work definitions'],expected:'240 independent native pose/source/grip outcomes plus distinct boundary/negative controls; original704 melee/five controls remain intact; clean authenticated exit',reset:'Clear work and ordinary gear through live selectors; detach owned preview; no actual game window',evidence:['work-inputs.json','work-source.json','animation-assemblies.json','animation-observation.json','result.json']},workRun);
Object.assign(module.exports,{workFiles,workHarness,workRun});
