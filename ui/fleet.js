'use strict';
// Original instrument sketches. Dimensions are drawing units, not specifications.
// Each line groups names sharing one schematic. A name is matched in full after
// removing a known manufacturer, separators and edition suffixes.
const fleet=(()=>{
const catalogue=`
Spirit|C1 Spirit,Spirit C1,C1 Spirit Wikelo|spirit
Spirit A1|A1 Spirit,Spirit A1|spirit
Spirit E1|E1 Spirit,Spirit E1|spirit
Hercules|C2 Hercules,M2 Hercules,A2 Hercules,C2 Hercules Starlifter,M2 Hercules Starlifter,A2 Hercules Starlifter,Hercules C2,Hercules M2,Hercules A2|transport 88 100 29 53 29 44
Mercury|Mercury Star Runner,MSR,Mercury|mercury
Ares|Ares Ion,Ares Inferno,Ares Star Fighter Ion,Ares Star Fighter Inferno|ares
Intrepid|Intrepid|offset 66 94 20 39 24 31
Genesis|Genesis Starliner|transport 72 100 23 45 33 44
Hornet|F7C,F7A,F7CM,F7CS,F7CR,F7C Hornet,F7A Hornet,F7C M Super Hornet,F7C R Hornet Tracker,F7C S Hornet Ghost,F7C Hornet Wildfire,F7C M Super Hornet Heartseeker,F7C Hornet Mk I,F7A Hornet Mk I,F7C M Super Hornet Mk I,F7C R Hornet Tracker Mk I,F7C S Hornet Ghost Mk I,F7C Hornet Mk II,F7A Hornet Mk II,F7C M Super Hornet Mk II,F7C R Hornet Tracker Mk II,F7C S Hornet Ghost Mk II,Hornet F7C,Hornet F7A,F7C Hornet Wildfire Mk I,F7C-M Super Hornet Heartseeker Mk I|hornet
Arrow|Arrow|fighter 72 99 13 30 18 24
Gladiator|Gladiator,T8C Gladiator|fighter 85 91 19 44 35 49
Hurricane|Hurricane|fighter 72 94 16 34 35 37
Hawk|Hawk|talon 94 86 13 52 35 28
Lightning|F8C Lightning,F8A Lightning,F8 Lightning,F8C Lightning Executive Edition|fighter 80 94 17 29 65 30
Valkyrie|Valkyrie,Valkyrie Liberator,Valkyrie Liberator Edition|quad 71 95 32 52 50 28
Asgard|Asgard|quad 73 96 35 54 55 30
Carrack|Carrack,Carrack Expedition,Carrack w/C8X,Carrack Expedition w/C8X|transport 66 103 27 42 22 54
Pisces|C8 Pisces,C8X Pisces Expedition,C8X Pisces,C8R Pisces,Pisces C8,Pisces C8X,Pisces C8R|shuttle 74 90 24 43 37 36
Terrapin|Terrapin,Terrapin Medic,Medical Terrapin|quad 79 90 37 50 54 22
Legionnaire|Legionnaire|quad 68 98 28 48 56 24
Liberator|Liberator|carrier 63 105 35 48 67 30
Avenger|Avenger Titan,Avenger Titan Renegade,Avenger Stalker,Avenger Warlock|shuttle 81 100 22 32 28 29
Gladius|Gladius,Gladius Valiant,Gladius Pirate,Pirate Gladius,Gladius Pirate Edition|fighter 82 100 14 31 21 38
Sabre|Sabre,Sabre Comet,Sabre Firebird,Sabre Raven,Sabre Peregrine,Sabre Raven EX|delta 98 85 17 31 53 37
Vanguard|Vanguard Warden,Vanguard Harbinger,Vanguard Sentinel,Vanguard Hoplite|fighter 78 99 19 38 28 48
Eclipse|Eclipse|delta 109 54 19 33 46 36
Retaliator|Retaliator,Retaliator Bomber,Retaliator Base|fighter 78 103 15 34 11 55
Redeemer|Redeemer|quad 68 98 24 44 56 28
Reclaimer|Reclaimer|claw
Hammerhead|Hammerhead|hammer
Idris|Idris P,Idris M,Idris K,Idris T|carrier 48 107 22 37 46 29
Javelin|Javelin|carrier 42 109 18 31 35 41
Nautilus|Nautilus,Nautilus Solstice|delta 88 92 27 40 57 40
Vulcan|Vulcan|quad 64 99 28 43 49 34
Cutlass|Cutlass Black,Cutlass Blue,Cutlass Red,Cutlass Steel|cutlass
Cutter|Cutter,Cutter Scout,Cutter Rambler|box 68 95 35 53 29 22
Buccaneer|Buccaneer|fighter 94 79 13 53 25 29
Herald|Herald|box 54 102 22 32 55 43
Corsair|Corsair|corsair
Caterpillar|Caterpillar,Caterpillar Pirate,Pirate Caterpillar|freighter
Vulture|Vulture|fork 68 98 25 46 72 19
Salvation|Salvation|fork 60 90 20 38 61 23
Golem|Golem,Golem OX|box 75 88 29 47 24 32
Clipper|Clipper|box 50 100 28 39 34 22
Ironclad|Ironclad,Ironclad Assault|carrier 65 104 39 51 56 32
Kraken|Kraken,Kraken Privateer|carrier 68 101 32 52 42 46
Dragonfly|Dragonfly,Dragonfly Black,Dragonfly Yellowjacket,Dragonfly Star Kitten|quad 57 98 12 39 58 18
Aurora|Aurora MR,Aurora CL,Aurora ES,Aurora LN,Aurora LX,Aurora Mk I MR,Aurora Mk I CL,Aurora Mk I ES,Aurora Mk I LN,Aurora Mk I LX,Aurora Mk II,Aurora,Aurora Mk I SE|aurora
Constellation|Constellation Andromeda,Constellation Aquila,Constellation Taurus,Constellation Phoenix,Constellation Phoenix Emerald,Constellation Mk IV Aquila,Constellation Mk IV Andromeda,Constellation Mk IV Taurus,Constellation Mk IV Phoenix|constellation
Scorpius|Scorpius,Scorpius Antares|cross
Mantis|Mantis|fighter 69 96 17 44 21 56
Zeus|Zeus Mk II CL,Zeus Mk II ES,Zeus Mk II MR,Zeus CL,Zeus ES,Zeus MR|delta 86 98 28 47 52 58
Polaris|Polaris|delta 66 103 21 42 39 63
Perseus|Perseus|delta 72 104 22 40 32 57
Galaxy|Galaxy|delta 76 103 29 52 46 61
Apollo|Apollo Triage,Apollo Medivac|transport 72 99 26 50 41 35
Arrastra|Arrastra|quad 79 99 26 55 57 32
Orion|Orion|fork 54 104 20 40 74 24
Bengal|Bengal|carrier 41 108 23 33 68 38
Meteor|Meteor|fighter 77 91 14 46 40 36
Freelancer|Freelancer,Freelancer MIS,Freelancer MAX,Freelancer DUR|tube 66 101 22 43 12 49
Prospector|Prospector|tube 70 99 26 47 40 24
Fortune|Fortune|tube 68 97 27 45 33 29
Starfarer|Starfarer,Starfarer Gemini|quad 76 102 31 55 66 38
Reliant|Reliant Kore,Reliant Sen,Reliant Mako,Reliant Tana|delta 106 58 17 78 33 26
Hull A|Hull A|cargo 31 99 17 26 1 26
Hull B|Hull B|cargo 42 100 15 28 2 25
Hull C|Hull C|cargo 51 103 14 32 3 28
Hull D|Hull D|cargo 55 104 13 31 4 24
Hull E|Hull E|cargo 56 106 11 32 5 22
Endeavor|Endeavor|cargo 52 107 13 33 3 35
Odyssey|Odyssey|transport 75 102 26 51 30 43
Starlancer|Starlancer MAX,Starlancer TAC,Starlancer BLD|tube 74 101 29 52 28 54
RAZOR|Razor,Razor EX,Razor LX|fighter 64 102 11 38 16 39
Mustang|Mustang Alpha,Mustang Beta,Mustang Gamma,Mustang Delta,Mustang Omega,Mustang Alpha Vindicator|fighter 86 94 17 47 43 38
Nomad|Nomad|delta 89 89 28 47 43 51
Pioneer|Pioneer|carrier 59 106 30 45 59 41
HoverQuad|HoverQuad|quad 62 98 13 39 56 21
100 series|100i,125a,135c|shuttle 79 96 18 39 28 39
300 series|300i,315p,325a,350r|fighter 71 98 20 35 37 46
400i|400i|yacht 57 106 19 37 6 53
600i|600i,600i Explorer,600i Touring|yacht 73 98 33 46 33 53
890 Jump|890 Jump|yacht 66 103 30 46 54 54
85X|85X|shuttle 76 94 20 41 25 34
M50|M50,M50 Interceptor|fighter 92 77 12 42 29 30
X1|X1,X1 Force,X1 Velocity|tube 39 106 16 27 26 24
MPUV|MPUV Cargo,MPUV Personnel,MPUV Tractor,MPUV 1C,MPUV 1P,MPUV 1T,MPUV|box 75 90 30 55 40 30
MOLE|MOLE,MOLE Carbon Edition,MOLE Talus Edition|quad 77 100 32 49 42 36
RAFT|RAFT|quad 81 92 36 56 46 25
SRV|SRV|box 72 95 32 50 57 31
Fury|Fury,Fury MX,Fury LX|cross
Guardian|Guardian,Guardian QI,Guardian MX|quad 77 96 19 47 47 45
Pulse|Pulse,Pulse LX|tube 29 106 12 20 8 42
P-52|P52 Merlin,Merlin|fighter 76 89 15 37 51 32
P-72|P72 Archimedes,P72 Archimedes Emerald,Archimedes|fighter 72 94 12 34 49 39
Wolf|L21 Wolf,Wolf,L-22 Alpha Wolf|fighter 71 99 12 28 38 54
Defender|Defender|fork 96 79 18 64 55 33
Merchantman|Merchantman|delta 91 94 28 53 69 29
Khartu-al|Khartu Al,Khartu|cross
San'tok.yāi|Santokyai|talon 89 82 17 50 59 32
Nox|Nox,Nox Kue|tube 34 101 15 21 43 31
Syulen|Syulen|triad
Railen|Railen|triad
Talon|Talon,Talon Shrike|talon 96 83 16 30 67 27
Prowler|Prowler,Prowler Utility|talon 75 101 23 43 39 38
Blade|Blade|talon 76 98 10 34 66 29
Glaive|Glaive|talon 96 81 13 43 62 27
Scythe|Scythe|scythe
Stinger|Stinger|talon 99 84 12 39 51 39
Paladin|Paladin|quad 73 94 26 47 49 30
Crucible|Crucible|fork 77 98 28 52 56 43
Shiv|Shiv|shiv
Basher|Basher|basher
Tiburon|Tiburon|tiburon
MOTH|MOTH|moth
Pitbull|Pitbull|pitbull
Marauder|Marauder|marauder
Tyilui|Tyilui|tyilui
Hyūn|Hyūn|hyun
S-65 Stingray|S-65 Stingray,Stingray,S-65 Stingray Ballistic|stingray
Starlite|Starlite|starlite
M80|M80|m80
Hermes|Hermes|hermes
Skylark|Skylark|skylark
Centaurus|Constellation Mk V Centaurus,Constellation Mk 5 Centaurus,Constellation Centaurus,Centaurus|centaurus
`.trim();

// Some telemetry builds supply the internal name in place of the display name.
const maker=/^(?:crusaderindustries|crusader|crus|anvilaerospace|anvil|anvl|aegisdynamics|aegis|aegs|drakeinterplanetary|drake|drak|robertsspaceindustries|rsi|musashiindustrialandstarflightconcern|misc|consolidatedoutland|cnou|originjumpworks|origin|orig|argoastronautics|argo|mirai|mrai|krugerintergalactic|kruger|krig|banu|aopoa|gatacmanufacture|gatac|gama|greysmarket|grey|glsn|esperia|espr|vanduul)/;
const clean=s=>String(s||'').normalize('NFKD').toLowerCase().replace(/[^a-z0-9]/g,'');
const byName=new Map(),rows=[];
const teachModels=new Set(['Fortune','Golem','MOLE','Nomad','Reclaimer','Starfarer','Vulture']);
for(const line of catalogue.split('\n')){
 const [label,names,recipe]=line.split('|');
 const row={label,names:names.split(','),recipe};
 if(teachModels.has(label))row.names.push(label+' Teach',label+" Teach's Special");
 rows.push(row);
 for(const name of row.names){
  const key=clean(name);
  if(byName.has(key))throw Error('Duplicate ship alias '+key);
  byName.set(key,row);
 }
}
function identify(name){
 const key=clean(name).replace(/(?:bestinshow(?:20\d\d|29\d\d)?(?:edition)?|bis29\d\d|wikeloedition)$/,'');
 const stripped=key.replace(maker,'');
 return byName.get(key)||byName.get(stripped);
}
function sketch(row){
 const [kind,...dimensions]=row.recipe.split(' ');
 // half span, half length, spine width, nacelle offset, wing root, sweep
 const [w,l,r,d,n,s]=dimensions.map(Number);
 const polygons=[];
 const face=(tone,...vertices)=>polygons.push({tone,vertices});
 function tube(x,z1,z2,width,h,y=0,point=.5){
  const at=t=>z1+(z2-z1)*t;
  loft(x,[[z1,width*point,y,h*.42],[at(.19),width*.86,y,h*.9],[at(.41),width,y,h],[at(.79),width,y,h],[z2,width*.78,y,h*.75]]);
 }
 function loft(x,rings){
  let prev;
  for(const [z,b,y,a] of rings){
   const rim=[[-1,0],[-.64,.86],[.64,.86],[1,0],[.72,-.75],[-.72,-.75]].map(([u,v])=>[x+b*u,y+a*v,z]);
   if(prev)for(let i=0;i<6;i++){
    const j=(i+1)%6;
    face([2,3,2,1,0,1][i],prev[i],rim[i],rim[j],prev[j]);
   }
   else face(1,...rim);
   prev=rim;
  }
  face(1,...prev);
 }
 function jet(x,z,b,y=0){
  face(4,[x-b,y-3,z],[x+b,y-3,z],[x+b,y+3,z],[x-b,y+3,z]);
  face(5,[x-b,y,z],[x+b,y,z],[x,y,z-7]);
 }
 function sides(fn){for(const k of [-1,1])fn(k,(x,z,y=0)=>[k*x,y,z])}
 function wing(k,x,z,tip,end,chord,depth,rise=0){
  const root=[k*x,0,z],outer=[k*tip,rise,end],back=[k*tip,rise-1,end-depth];
  const inner=[k*x,0,z-chord],spar=[k*(x+(tip-x)*.34),6+rise*.34,z+(end-z)*.34-chord*.29];
  face(3,root,outer,spar);face(2,outer,back,spar);face(1,back,inner,spar);face(2,inner,root,spar);
  face(0,root,inner,back,outer);
  face(2,inner,back,[back[0],rise-2,back[2]-4],[inner[0],-1,inner[2]-7]);
 }
 function canopy(x,z,b,h){tube(x,z,z-b*2.4,b,5,h,.21)}
 function drive(x,front,back,b,h=0){tube(x,front,back,b,b*.75,h);jet(x,back-1,b*.66,h)}
 if(kind==='spirit'){
  // Broad integrated shoulders, offset drive slots, a centre ramp and paired cockpit glazing.
  loft(0,[[108,5,-2,3],[96,13,-1,6],[75,17,1,10],[48,21,2,12],[16,23,2,14],[-39,23,2,15],[-76,21,0,13],[-93,17,-3,9]]);
  sides((k,v)=>{
   face(0,v(0,94,5),v(11,85,9),v(13,66,12),v(0,57,14));
   face(2,v(1,90,6),v(8,84,10),v(11,69,12),v(1,63,15));
   face(3,v(12,86,6),v(19,59,8),v(38,21,6),v(21,11,12));
   face(1,v(15,61,5),v(33,40,1),v(48,6,1),v(23,-52,0));
   drive(k*34,37,-86,11,1);
   face(2,v(24,38,8),v(37,25,9),v(45,-24,8),v(24,-58,10));
   face(0,v(30,21,10),v(38,12,10),v(39,-25,10),v(32,-16,10));
   wing(k,39,18,100,-64,76,14,-3);
   face(3,v(41,6,3),v(95,-60,-2),v(70,-43,3),v(48,-11,6));
   face(1,v(45,-32,6),v(84,-68,0),v(68,-69,2),v(45,-55,5));
   face(2,v(45,-55,5),v(64,-67,2),v(53,-82,4),v(40,-71,6));
   face(3,v(22,-42,10),v(26,-82,8),v(32,-96,21),v(33,-77,22));
   face(2,v(29,-51,8),v(32,-96,21),v(33,-77,22));
   for(let i=0;i<4;i++){
    const z=-35-i*8;
    face(0,v(29,z,10),v(41,z-3,9),v(41,z-6,9),v(29,z-3,10));
   }
   face(3,v(1,57,14),v(14,45,14),v(14,-60,15),v(1,-76,14));
   face(1,v(2,-78,12),v(14,-67,13),v(17,-92,6),v(2,-92,6));
  });
  if(row.label==='Spirit')tube(0,-49,-72,5,5,17);
  if(row.label==='Spirit E1')canopy(0,34,16,16);
  if(row.label==='Spirit A1')sides(k=>tube(k*13,19,-44,5,4,16));
 }else if(kind==='cutlass'||kind==='shiv'){
  const shiv=kind==='shiv';
  tube(0,101,-72,28,19);canopy(0,98,13,12);
  if(shiv){
   loft(0,[[23,10,23,5],[8,17,24,10],[-11,15,23,8]]);
   for(const x of [-13,-5,5,13])loft(x,[[60,2,31,2],[12,2.4,31,3]]);
  }else canopy(0,16,12,19);
  sides((k,v)=>{
   wing(k,20,63,49,89,29,35);
   wing(k,21,-6,71,-33,62,43);
   if(!shiv)drive(k*62,6,-79,16,4);
   tube(k*45,94,55,5,4);
   if(shiv){
    loft(k*62,[[21,13,6,12],[4,21,6,20],[-38,23,6,21],[-57,18,6,17]]);
    drive(k*62,-39,-92,16,6);
    loft(k*45,[[111,2,0,2],[89,3,0,3]]);
   }
   face(3,v(51,-28,15),v(68,-51,25),v(71,-67,24),v(61,-62,13));
  });
 }else if(kind==='basher'){
  tube(0,94,-63,17,15,0,.28);canopy(0,67,12,13);drive(0,-32,-86,12);
  sides((k,v)=>{
   wing(k,10,33,86,-7,77,23,-7);
   drive(k*76,18,-49,13,-4);
   face(3,v(13,-12,6),v(32,-43,27),v(36,-64,24),v(17,-51,4));
  });
  // The crane runs above the canopy from a single offset pylon.
  tube(22,17,-37,10,12,9);
  loft(18,[[16,5,23,14],[-8,7,20,14]]);
  loft(15,[[79,3,33,4],[48,5,35,5],[1,6,33,6]]);
  loft(15,[[83,5,27,10],[74,5,27,11]]);
  tube(-32,49,-13,6,6,3);
 }else if(kind==='moth'){
  loft(0,[[37,21,4,13],[22,34,4,21],[-48,34,4,21],[-81,27,4,16]]);
  loft(0,[[36,13,20,7],[13,19,21,11],[-5,16,21,9]]);
  for(const x of [-22,0,22])loft(x,[[16,10,-24,12],[-64,10,-24,12]]);
  sides(k=>{
   loft(k*45,[[32,20,0,13],[-40,20,0,15]]);
   drive(k*49,-23,-73,14);
   loft(k*53,[[89,9,0,8],[36,11,0,10],[21,15,0,14]]);
   loft(k*53,[[97,19,1,9],[83,19,1,9]]);
   for(const x of [38,68])loft(k*x,[[113,3,0,6],[93,5,0,8]]);
   tube(k*53,48,22,9,9,14);
  });
  tube(0,-17,-41,11,10,24);
 }else if(kind==='pitbull'){
  loft(0,[[61,14,-3,12],[36,27,0,23],[-25,30,0,22],[-53,20,0,12]]);
  canopy(0,61,18,16);
  sides(k=>{
   wing(k,18,32,93,12,73,36,4);
   drive(k*40,39,-64,21,4);
   loft(k*70,[[35,11,0,11],[-21,11,0,11]]);
   for(const x of [64,76])loft(k*x,[[63,3,0,3],[32,4,0,4]]);
   loft(k*23,[[77,4,-9,4],[20,6,-9,6]]);
  });
 }else if(kind==='marauder'){
  loft(0,[[104,6,-7,5],[56,13,-3,13],[7,21,0,18],[-49,17,0,13],[-74,10,0,9]]);
  canopy(0,78,12,11);
  loft(0,[[116,2,-12,2],[70,4,-12,4]]);
  sides((k,v)=>{
   wing(k,11,54,114,-37,112,24,-6);
   drive(k*42,37,-87,18,3);
   tube(k*42,42,14,16,15,3,.86);
   face(3,v(45,-29,15),v(67,-68,35),v(67,-86,34),v(47,-70,12));
   for(const x of [20,69,101]){
    const z=74-x*.82;
    loft(k*x,[[z,2,-4,2],[z-35,4,-4,4]]);
   }
  });
 }else if(kind==='centaurus'){
  // Mk V bridge, narrow neck and deeper aft freight bay with a ventral snub dock.
  loft(0,[[109,8,0,5],[92,15,2,11],[63,12,2,10],[39,13,2,11],
   [11,25,0,18],[-51,25,0,18],[-82,14,2,12]]);
  loft(0,[[106,7,5,3],[92,12,10,5],[74,9,11,5]]);
  loft(0,[[17,16,-10,8],[-43,19,-10,10],[-60,13,-9,7]]);
  tube(0,-43,-92,10,6,-13);
  for(const sign of [-1,1])tube(0,57,36,8,6,sign*11);
  sides((k,v)=>{
   wing(k,12,46,48,-3,100,49);
   face(3,v(12,31,9),v(45,-4,18),v(42,-38,19),v(21,-26,15));
   face(2,v(21,-26,15),v(42,-38,19),v(37,-65,13),v(14,-74,10));
   for(const sign of [-1,1]){
    const x=k*(sign>0?42:49),y=sign*17,z=sign>0?5:-9;
    loft(x,[[z+15,6,y,6],[z-3,10,y,10],[z-42,11,y,11],[z-76,8,y,8]]);
    loft(x,[[z+40,2,y,2],[z+9,3,y,3]]);
    jet(x,z-77,7,y);
    face(2,v(17,5,sign*9),v(43,-6,y),v(44,-56,y),v(16,-46,sign*12));
   }
   loft(k*18,[[12,4,15,4],[-30,6,16,5],[-58,4,14,4]]);
  });
 }else if(kind==='constellation'||kind==='aurora'){
  const con=kind==='constellation';
  tube(0,108,-87,con?15:22,14);canopy(0,104,con?10:15,10);
  for(let i=0;i<3;i++)tube(0,43-i*29,17-i*29,con?18:25,12,4);
  sides((k,v)=>{
   if(con){
    wing(k,10,57,47,14,72,55);
    drive(k*39,24,-70,9,15);drive(k*39,-4,-87,9,-14);
    face(2,v(10,-55,8),v(46,-11,18),v(43,-59,18),v(11,-81,0));
   }else{
    for(const y of [-12,12]){wing(k,18,54,39,21,125,90,y);drive(k*29,-24,-88,6,y)}
   }
  });
 }else if(kind==='corsair'||kind==='freighter'||kind==='claw'||kind==='hammer'||kind==='tiburon'){
  if(kind==='corsair'){
   tube(0,105,-78,19,14);canopy(0,103,11,9);
   wing(1,15,25,104,-15,80,25);wing(-1,14,45,79,12,41,21);wing(-1,14,-12,93,-50,54,22);
   sides(k=>drive(k*28,-1,-78,9));
  }else if(kind==='freighter'){
   tube(0,106,-96,12,10);tube(-24,-18,-68,9,8);canopy(-24,-15,6,6);
   for(let i=0;i<5;i++)tube(0,100-i*29,73-i*29,18,16,2,.95);
   sides(k=>drive(k*18,-48,-95,9));
  }else if(kind==='claw'){
   tube(0,82,-97,30,24);canopy(0,79,15,18);
   sides(k=>{wing(k,18,38,70,17,94,65);drive(k*60,49,-71,15);tube(k*38,83,-35,11,13)});
   tube(0,108,23,9,7,-26);
  }else{
   tube(0,52,-101,22,15);
   const beam=kind==='tiburon';
   if(beam){
    loft(0,[[89,11,0,9],[61,29,0,14],[4,36,0,18],[-44,19,0,14]]);
    loft(0,[[113,7,2,6],[81,8,2,8],[50,10,4,10]]);
    tube(0,4,-54,13,7,16);
   }
   sides(k=>{tube(k*25,102,-41,11,11);drive(k*28,-28,-83,9);for(const z of [80,25,-35])tube(k*34,z,z-19,8,8,7)});
   if(beam)sides(k=>{
    wing(k,19,79,46,31,126,58);
    for(const x of [31,38])loft(k*x,[[103,2,9,2],[73,3,9,3]]);
    tube(k*46,36,4,8,9,5);
    loft(k*46,[[63,3,8,3],[26,4,8,4]]);
   });
  }
 }else if(kind==='tyilui'){
  // Four angled landing pads around the open stern of the carrier.
  loft(0,[[73,10,2,8],[54,28,1,25],[11,34,0,32],[-35,31,0,28]]);
  canopy(0,69,14,16);
  sides((k,v)=>{
   for(const sign of [-1,1]){
    const blade=(x,z,y)=>v(x,z,y*sign);
    const a=blade(13,46,18),b=blade(62,34,74),c=blade(76,-9,84),
     d=blade(47,-69,55),e=blade(18,-44,20),ridge=blade(55,-1,41);
    face(3,a,b,ridge);face(2,b,c,ridge);face(1,c,d,ridge);
    face(2,d,e,ridge);face(3,e,a,ridge);
    const back=blade(35,-4,54);
    face(2,a,back,b);face(3,b,back,c);face(1,c,back,d);face(2,d,back,e);face(1,e,back,a);
    face(1,blade(24,-38,19),blade(44,-32,40),blade(46,-70,41),blade(26,-70,21));
    tube(k*38,51,8,13,14,sign*34,.7);
    jet(k*43,-61,6,sign*48);
   }
   loft(k*32,[[16,10,0,26],[-45,11,0,25],[-62,7,0,15]]);
  });
 }else if(kind==='hyun'){
  loft(0,[[43,9,0,8],[6,20,0,23],[-48,16,0,35],[-62,11,0,26]]);
  // Offset the upper and lower jaws in length, keeping all three tools visible.
  for(const sign of [-1,1]){
   const z=sign>0?54:77;
   loft(0,[[z,5,sign*61,7],[z-28,25,sign*66,19],[-11,30,sign*57,25],
    [-41,19,sign*39,20],[-55,12,sign*22,16]]);
   sides((k,v)=>{
    const tip=v(36,z-19,sign*48),root=v(15,-37,sign*46);
    face(2,root,v(26,4,sign*69),tip,v(35,-11,sign*41));
    face(3,v(26,4,sign*69),v(6,z,sign*64),tip);
    face(1,root,v(35,-11,sign*41),v(14,-36,sign*17));
   });
   jet(0,-48,9,sign*42);
  }
  loft(0,[[93,5,0,6],[65,9,0,9],[38,7,0,8]]);
  sides(k=>{
   wing(k,10,21,57,36,60,41);
   loft(k*55,[[80,5,0,6],[53,10,0,10],[7,6,0,7]]);
  });
 }else if(kind==='stingray'){
  // Broad flight pose. Master mode alone does not specify the wing position.
  loft(0,[[83,3,0,3],[50,13,0,10],[6,25,0,14],[-41,21,0,13],[-64,12,0,9]]);
  canopy(0,60,13,11);jet(0,-65,10);
  sides((k,v)=>{
   const root=v(9,57,5),bend=v(46,22,2),tip=v(102,-39,5),tail=v(95,-55,6),
    inner=v(19,-48,1),ridge=v(32,-10,11);
   face(3,root,bend,ridge);face(3,bend,tip,ridge);face(2,tip,tail,ridge);
   face(1,tail,inner,ridge);face(2,inner,root,ridge);
   face(3,tip,v(110,-58,29),v(107,-68,28),tail);
   face(2,v(32,-7,11),v(81,-46,7),v(47,-39,10));
   loft(k*23,[[45,2,-7,3],[3,5,-7,6],[-29,5,-5,6]]);
  });
 }else if(kind==='starlite'){
  loft(0,[[90,13,0,8],[79,23,0,17],[50,28,0,21],[11,25,0,21],[-49,16,0,15]]);
  loft(0,[[87,12,7,4],[76,19,11,6],[59,18,15,7]]);
  sides(k=>{
   wing(k,16,45,55,17,72,39);
   tube(k*40,22,-61,15,17,7,.8);
   for(const z of [8,-38])loft(k*40,[[z,16,7,18],[z-6,16,7,18]]);
   drive(k*21,-21,-61,7,-6);
  });
  loft(0,[[-37,7,1,6],[-66,4,2,5],[-99,3,11,3],[-107,9,12,5]]);
 }else if(kind==='m80'){
  loft(0,[[110,2,-2,2],[68,12,0,6],[32,22,1,10],[-9,33,0,13],
   [-47,29,0,11],[-62,13,0,6]]);
  canopy(0,58,11,9);
  sides((k,v)=>{
   const nose=v(8,81,2),shoulder=v(41,14,4),tip=v(79,-86,6),
    inset=v(43,-49,3),tail=v(14,-61,5),ridge=v(23,-6,13);
   face(3,nose,shoulder,ridge);face(2,shoulder,tip,ridge);
   face(1,ridge,tip,inset);face(2,inset,tail,ridge);
   face(3,v(29,24,7),v(53,-12,7),tip,v(48,-29,10));
   face(1,v(24,2,11),v(38,-28,9),v(23,-46,9));
   jet(k*24,-59,11);
  });
 }else if(kind==='hermes'){
  loft(0,[[94,13,-4,6],[66,32,0,14],[18,42,0,20],[-57,42,0,19],[-80,26,0,14]]);
  loft(0,[[86,14,4,4],[62,26,11,7],[38,19,15,6]]);
  for(const z of [28,-5,-38])loft(0,[[z,30,12,9],[z-6,33,12,13],[z-30,31,12,10]]);
  sides((k,v)=>{
   wing(k,34,30,76,3,74,37,5);
   loft(k*70,[[34,6,4,6],[7,14,4,14],[-59,13,4,13],[-80,8,4,9]]);
   face(3,v(61,9,12),v(79,-30,16),v(75,-57,15),v(61,-35,14));
   jet(k*70,-81,7,4);
   jet(k*17,-81,9);
  });
 }else if(kind==='skylark'){
  loft(0,[[37,14,-3,10],[15,25,0,21],[-37,29,0,19],[-55,15,0,13]]);
  loft(0,[[35,11,7,6],[10,19,16,12],[-16,15,18,10],[-29,9,12,6]]);
  sides((k,v)=>{
   loft(k*32,[[83,5,-4,4],[55,11,-3,9],[4,15,0,14],[-34,12,0,13]]);
   wing(k,23,24,67,-4,67,28,7);
   face(2,v(37,17,11),v(60,-17,23),v(57,-42,22),v(36,-31,10));
   drive(k*24,-24,-63,10);
  });
 }else if(kind==='cross'||kind==='triad'){
  const x=kind==='cross',len=row.label==='Fury'?47:row.label==='Khartu-al'?64:row.label==='Syulen'?59:95;
  const hub=len<70?29:17;
  tube(0,len,-len*.75,hub,hub*.82);canopy(0,len,hub*.72,hub*.75);
  const count=x?4:3;
  for(let i=0;i<count;i++){
   const a=(i+(x?.5:.25))*2*Math.PI/count;
   const v=(u,t,z)=>[u*Math.cos(a)-t*Math.sin(a),u*Math.sin(a)+t*Math.cos(a),z];
   const sweep=len===47?48:len===64?20:-37;
   face(2,v(9,2,30),v(94,1,sweep),v(99,-1,sweep-19),v(11,0,-39));
   face(3,v(9,2,30),v(94,1,sweep),v(58,8,sweep-4),v(11,7,0));
   face(1,v(12,-5,22),v(94,0,sweep-4),v(11,-2,-38));
   face(0,v(38,-7,sweep+12),v(60,-7,sweep+3),v(60,7,sweep-18),v(38,7,sweep-7));
   face(3,v(45,8,sweep+16),v(66,8,sweep+7),v(60,7,sweep-20),v(38,7,sweep-10));
   face(2,v(45,8,sweep+16),v(38,-7,sweep+12),v(60,-7,sweep+3),v(66,8,sweep+7));
   face(3,v(88,2,sweep),v(99,0,sweep+22),v(99,1,sweep-27),v(87,4,sweep-24));
   face(5,v(77,0,sweep-14),v(93,0,sweep-18),v(84,3,sweep-24));
  }
 }else if(['mercury','ares','scythe','hornet'].includes(kind)){
  if(kind==='mercury'){
   tube(0,88,-82,35,17);canopy(0,88,14,13);
   sides(k=>{wing(k,16,57,91,-40,130,23);drive(k*46,-19,-76,14)});
   tube(-38,55,-21,13,9);tube(31,9,-19,15,8,14);
  }else if(kind==='ares'||kind==='scythe'){
   const a=kind==='ares';
   tube(0,76,-76,17,13);canopy(0,76,11,11);
   wing(1,11,30,94,a?-47:54,96,22);wing(-1,11,48,90,a?-47:-37,104,22);
   tube(a?-28:37,101,-37,a?10:5,7);
   sides(k=>drive(k*33,-11,-76,9));
  }else{
   tube(0,103,-83,16,13);canopy(0,76,11,12);tube(0,20,-20,20,9,14);
   sides((k,v)=>{
    wing(k,12,38,87,-42,87,18);drive(k*27,-7,-72,10);
    tube(k*80,-15,-55,5,4);face(3,v(24,-17,6),v(45,-60,28),v(45,-73,23),v(24,-67,6));
   });
  }
 }else{
  const box=['quad','box','carrier','cargo','tube','fork'].includes(kind);
  const height=box?r*.68:r*.53;
  const vulture=row.label==='Vulture';
  const nose=kind==='fork'?(vulture?12:l*.57):l;
  tube(0,nose,-l*.86,r,height,0,box?.64:.12);
  if(vulture){
   tube(-23,38,-35,12,10,11);canopy(-23,38,10,19);
  }else canopy(kind==='offset'?-r*.5:0,kind==='fork'?l*.61:l*.87,r*.6,height*.82);
  sides((k,v)=>{
   if(kind==='cargo'){
    for(let i=0;i<n;i++){
     const z=57-i*114/n;
     tube(k*d,z,z-101/n,w-d,14,0,.96);
    }
    drive(k*r,-57,-92,r*.6);
   }else if(kind==='fork'){
    wing(k,r*.5,vulture?0:21,d+5,vulture?6:42,61,68);
    tube(k*d,n,-48,vulture?12:w-d,12);tube(k*d,n+18,n-8,6,6,6);
    if(vulture)tube(k*d,n+16,n-3,16,10,0,.89);
    drive(k*r,-38,-l*.87,11);
   }else if(kind==='quad'||kind==='box'){
    wing(k,r*.55,n,d,n-5,n+s+30,n+s+12);
    if(kind==='quad'){
     drive(k*d,n+20,n-22,w-d-3,5);drive(k*d,-s+5,-s-40,w-d-3,5);
    }else drive(k*d,n+8,-s-43,w-d);
   }else if(kind==='transport'){
    wing(k,r*.43,n+31,w,-s,n+98,21,-5);
    drive(k*d,n-4,-l*.81,Math.min(w-d,14));
    face(2,v(r*.47,61,height*.7),v(d,13,8),v(d+3,-34,9),v(r*.64,-54,height*.82));
    face(0,v(r*.75,44,height*.62),v(d-3,4,10),v(r*.89,-37,height*.8));
    if(row.label==='Hercules'){
     wing(k,17,70,41,42,17,14,3);
     face(3,v(d,-31,10),v(d+12,-68,29),v(d+12,-89,24),v(d,-76,9));
     tube(k*32,30,-57,8,12,7);
    }else if(row.label==='Carrack'){
     tube(k*23,87,39,3,4);tube(k*29,33,-36,9,12);
     tube(k*17,-14,-57,6,6,18);
    }
   }else if(kind==='carrier'||kind==='tube'){
    wing(k,r*.64,n,w,kind==='transport'?-s:n-14,n+62,kind==='tube'?20:35);
    drive(k*d,n-2,-l*.81,Math.min(w-d,14));
    if(kind==='carrier')for(const z of [49,8,-33])tube(k*r*.86,z,z-26,7,5,height*.84);
   }else if(kind==='yacht'){
    wing(k,r*.53,n,w,-s,n+60,21);
    drive(k*d,n+9,-s-18,9);tube(k*r*.6,49,-49,7,5,height*.8);
   }else{
    const delta=kind==='delta',talon=kind==='talon';
    wing(k,r*.57,n,w,talon?s:-s,n+l*.72,delta?18:talon?32:13,talon?12:-4);
    drive(k*d,delta?5:20,-l*.77,Math.min(11,r*.61));
    if(talon)tube(k*w*.83,s+12,-28,5,4,6);
    if(kind==='fighter')face(2,v(d,-28,6),v(d+12,-52,26),v(d+11,-65,25),v(d,-66,4));
    if(delta){
     face(2,v(7,n+9,7),v(w*.84,-s+5,1),v(w*.43,-s-5,7),v(11,-34,8));
     if(row.label==='Eclipse')wing(k,10,-16,64,-31,30,19);
     if(row.label==='Polaris'||row.label==='Perseus')tube(k*23,21,-34,11,7,9);
    }
    if(kind==='offset'&&k<0)tube(-35,52,-68,11,9);
   }
  });
 }
 // Secondary structures distinguish craft that share a basic construction.
 switch(row.label){
 case 'Carrack':
  tube(0,66,25,22,11,13);tube(0,12,-27,16,5,17);tube(0,-37,-78,9,9,21);break;
 case 'Starfarer':
  for(const x of [-42,-25,-8,8,25,42])tube(x,8,-79,8,11,21,.9);break;
 case 'Hurricane':case 'Redeemer':case 'Gladiator':case 'Paladin':case 'Perseus':
  tube(0,21,-10,14,9,heightForTurret());sides(k=>tube(k*6,46,0,2,3,heightForTurret()+5));break;
 case 'Mantis':tube(0,21,-31,25,7,13);tube(0,12,-21,16,5,20);break;
 case 'Constellation':tube(0,7,-31,9,6,15);tube(0,-48,-102,8,6,-8);break;
 case 'Reclaimer':sides(k=>tube(k*32,12,-61,14,13,15));tube(0,-17,-77,19,16,22);break;
 case 'Prospector':case 'Fortune':case 'MOLE':
  sides(k=>{for(const z of [29,-7])tube(k*r,z,z-31,10,12,7,.95)});
  tube(13,108,66,4,4);break;
 case 'Genesis':case 'Starlancer':case 'Freelancer':
  sides(k=>wing(k,12,-32,d+6,-53,36,18,13));break;
 case 'Scorpius':case 'Guardian':case 'Vanguard':
  sides(k=>tube(k*13,65,-11,6,6,7));break;
 case 'RAFT':
  for(const x of [-22,0,22])tube(x,12,-75,10,12,20,1);break;
 case 'Gladius':case 'Arrow':case 'Lightning':case 'Sabre':
  sides(k=>{tube(k*(w-5),-s+16,-s-14,3,3);wing(k,9,55,d,39,19,9,2)});break;
 case 'Pisces':case 'Avenger':case '300 series':
  drive(0,-23,-88,12,5);break;
 }
 function heightForTurret(){return r*.64+4}
 // Fit every view, including banked poses, inside the directional shield arcs.
 const radius=Math.max(...polygons.flatMap(f=>f.vertices.map(p=>Math.hypot(...p))));
 const scale=101/radius;
 return polygons.map(({vertices,tone})=>({tone,vertices:vertices.map(pt=>pt.map(c=>c*scale))}));
}
function lookup(name){
 // The stream overlay knows a hull only by our own label.
 const row=rows.find(r=>r.label===name)||identify(name);
 if(!row)return null;
 if(!row.faces)row.faces=sketch(row);
 return row;
}
function teach(name){
 const model=identify(name)?.label;
 return teachModels.has(model)&&/teach(?:sspecial)?$/.test(clean(name))?model:null;
}
return {lookup,rows,teach};
})();
