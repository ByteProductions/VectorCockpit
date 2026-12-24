'use strict';
// Display names only. Matching and saved settings keep the exact name the game sends.
// Item and maker names checked against Star Citizen Wiki on 23 December 2026.
const makerNames={AEGS:'Aegis Dynamics',AMRS:'Amon & Reese',ANVL:'Anvil Aerospace',APAR:'Apocalypse Arms',ARGO:'Argo Astronautics',ASAD:'Associated Sciences & Development',BANU:'Banu',BEHR:'Behring',CNOU:'Consolidated Outland',CRUS:'Crusader Industries',DRAK:'Drake Interplanetary',ESPR:'Esperia',FSKI:'FireStorm Kinetics',GATS:'Gallenson Tactical Systems',GLSN:'Grey\'s Market',GRIN:'Greycat Industrial',GRNP:'Groupe Nouveau Paradigme',HRST:'Hurston Dynamics',JOKR:'Joker Engineering',KBAR:'KnightBridge Arms',KLWE:'Klaus & Werner',KRIG:'Kruger Intergalactic',KRON:'Kroneg',MISC:'MISC',MXOX:'MaxOx',NOVP:'Nova Pyrotechnica',ORIG:'Origin Jumpworks',PRAR:'Preacher Armament',RSI:'RSI',SHIN:'Shubin Interstellar',TALN:'Talon',THCN:'Thermyte Concern',TMBL:'Tumbril Land Systems',VNCL:'Vanduul',VOLT:'VOLT',XNAA:'Aopoa',KSAR:'Kastak Arms',GMNI:'Gemini',HDGW:'Hedeby Gunworks',LBCO:'Lightning Bolt Co.',
  UTFL:'UltiFlex',CRLF:'CureLife',OCT:'Octagon',NVTC:'NV-TAC',CDS:'Clark Defense Systems',SASU:'Sakura Sun'};
const gunNames={
  amrs_aagun_cc_s3:'PyroBurst Scattergun',
  amrs_lasercannon_s1:'Omnisky III Cannon',
  amrs_lasercannon_s2:'Omnisky VI Cannon',
  amrs_lasercannon_s3:'Omnisky IX Cannon',
  amrs_lasercannon_s4:'Omnisky XII Cannon',
  amrs_lasercannon_s5:'Omnisky XV Cannon',
  amrs_lasercannon_s6:'Omnisky XVIII Cannon',
  amrs_scattergun_s3:'PyroBurst Scattergun',
  anvl_ballisticgatling_bespoke:'Revenant Gatling',
  apar_ballisticgatling_s4:'Revenant Gatling',
  apar_ballisticgatling_s6:'Draugar Gatling',
  apar_ballisticscattergun_s1:'Havoc Scattergun',
  apar_ballisticscattergun_s1_shark:'Havoc Scattergun Sharkmouth Edition',
  apar_ballisticscattergun_s2:'Hellion Scattergun',
  apar_ballisticscattergun_s2_shark:'Hellion Scattergun Sharkmouth Edition',
  apar_ballisticscattergun_s3:'Predator Scattergun',
  apar_ballisticscattergun_s3_shark:'Predator Scattergun Sharkmouth Edition',
  apar_massdriver_s2:'Strife Mass Driver Cannon',
  asad_distortionrepeater_s1:'DR Model-XJ1 Repeater',
  asad_distortionrepeater_s2:'DR Model-XJ2 Repeater',
  asad_distortionrepeater_s3:'DR Model-XJ3 Repeater',
  banu_tachyoncannon_s1:'Singe Cannon (S1)',
  banu_tachyoncannon_s2:'Singe Cannon (S2)',
  banu_tachyoncannon_s3:'Singe Cannon (S3)',
  behr_ballisticcannon_s4:'C-788 Cannon',
  behr_ballisticcannon_s7_idris:'Conqueror-7',
  behr_ballisticcannon_s7_tiburon:'C-07T Cannon',
  behr_ballisticcannon_vng_s2:'CVSA Cannon',
  behr_ballisticgatling_hornet_bespoke:'TMSB-5 Gatling',
  behr_ballisticgatling_pdc_s1:'MRX "Torrent"',
  behr_ballisticgatling_s4:'AD4B Ballistic Gatling',
  behr_ballisticgatling_s5:'AD5B Ballistic Gatling',
  behr_ballisticgatling_s6:'AD6B Ballistic Gatling',
  behr_ballisticgatling_s7:'SF7B Gatling',
  behr_ballisticgatling_s7_collector:'SF7B Gatling',
  behr_ballisticrepeater_s1:'SW16BR1 "Buzzsaw" Repeater',
  behr_ballisticrepeater_s2:'SW16BR2 "Sawbuck" Repeater',
  behr_ballisticrepeater_s3:'SW16BR3 "Shredder" Repeater',
  behr_ballisticrepeater_vng_s2:'BRVS Repeater',
  behr_distortioncannon_vng_s2:'EVSD Cannon',
  behr_distortionrepeater_vng_s2:'ATVS Repeater',
  behr_javelinballisticcannon_s7:'M9A Cannon',
  behr_lasercannon_s1:'M3A Cannon',
  behr_lasercannon_s1_cleanair:'M3A Cannon Defense Division',
  behr_lasercannon_s1_mr02:'M3A Cannon Raider Camo',
  behr_lasercannon_s2:'M4A Cannon',
  behr_lasercannon_s2_cleanair:'M4A Cannon Defense Division',
  behr_lasercannon_s2_mr02:'M4A Cannon Raider Camo',
  behr_lasercannon_s3:'M5A Cannon',
  behr_lasercannon_s3_cleanair:'M5A Cannon Defense Division',
  behr_lasercannon_s3_mr02:'M5A Cannon Raider Camo',
  behr_lasercannon_s4:'M6A Cannon',
  behr_lasercannon_s5:'M7A Cannon',
  behr_lasercannon_s6:'M8A Cannon',
  behr_lasercannon_s7:'M9A Cannon',
  behr_lasercannon_s7_idris_m:'M9A Cannon',
  behr_lasercannon_s8:'M9A Cannon',
  behr_lasercannon_s9:'M9A Cannon',
  behr_lasercannon_sf7e_s7:'SF7E Cannon',
  behr_lasercannon_sf7e_s7_collector:'SF7E Cannon',
  behr_lasercannon_vng_s2:'MVSA Cannon',
  behr_laserrepeater_pdc_s1:'M2C "Swarm"',
  behr_laserrepeater_s10:'GVSR Repeater',
  behr_laserrepeater_vng_s2:'GVSR Repeater',
  behr_massdriver_s12:'M9A Cannon',
  behr_nova_ballisticgatling_s5:'NV57 Ballistic Gatling',
  bengal_ballisticcannon_s7:'Tarantula GT-870 Mark 3 Cannon',
  bengal_ballisticcannon_s8:'Tarantula GT-870 Mark 3 Cannon',
  bengal_ballisticgatling_s6:'Revenant Gatling',
  bengal_turret_ballisticcannon_s8:'Slayer Cannon',
  espr_ballisticcannon_s1:'Deadbolt I Cannon',
  espr_ballisticcannon_s2:'Deadbolt II Cannon',
  espr_ballisticcannon_s3:'Deadbolt III Cannon',
  espr_ballisticcannon_s4:'Deadbolt IV Cannon',
  espr_ballisticcannon_s5:'Deadbolt V Cannon',
  espr_ballisticcannon_s6:'Deadbolt VI Cannon',
  espr_lasercannon_s1:'Lightstrike I Cannon',
  espr_lasercannon_s2:'Lightstrike II Cannon',
  espr_lasercannon_s3:'Lightstrike III Cannon',
  espr_lasercannon_s4:'Lightstrike IV Cannon',
  espr_lasercannon_s5:'Lightstrike V Cannon',
  espr_lasercannon_s6:'Lightstrike VI Cannon',
  gats_ballisticcannon_s1:'Tarantula GT-870 Mark 1 Cannon',
  gats_ballisticcannon_s2:'Tarantula GT-870 Mark 2 Cannon',
  gats_ballisticcannon_s3:'Tarantula GT-870 Mark 3 Cannon',
  gats_ballisticgatling_mounted_s1:'YellowJacket GT-210 Gatling',
  gats_ballisticgatling_mounted_s1_drak_cutlass_steel:'YellowJacket GT-210 Gatling',
  gats_ballisticgatling_s1:'YellowJacket GT-210 Gatling',
  gats_ballisticgatling_s2:'Scorpion GT-215 Gatling',
  gats_ballisticgatling_s3:'Mantis GT-220 Gatling',
  glsn_ballisticgatling_s2:'Deathroll S2 Gatling',
  glsn_ballisticgatling_s4:'Breakneck S4 Gatling',
  glsn_laserrepeater_s2:'Snapper S2 Repeater',
  glsn_laserrepeater_s3:'Tormenter S3 Repeater',
  hrst_laserbeam_bespoke:'Exodus-10 Laser Beam',
  hrst_laserbeam_tiburon:'Supremacy-10T Laser Beam',
  hrst_laserrepeater_s1:'Attrition-1 Repeater',
  hrst_laserrepeater_s2:'Attrition-2 Repeater',
  hrst_laserrepeater_s3:'Attrition-3 Repeater',
  hrst_laserrepeater_s4:'Attrition-4 Repeater',
  hrst_laserrepeater_s5:'Attrition-5 Repeater',
  hrst_laserrepeater_s6:'Attrition-6 Repeater',
  hrst_laserscattergun_s1:'Dominance-1 Scattergun',
  hrst_laserscattergun_s2:'Dominance-2 Scattergun',
  hrst_laserscattergun_s3:'Dominance-3 Scattergun',
  hrst_nova_ballisticcannon_s5:'Slayer Cannon',
  hrst_storm_laserrepeater_s3:'Reign-3 Repeater',
  jokr_distortioncannon_s1:'Suckerpunch Cannon',
  jokr_distortioncannon_s2:'Suckerpunch-L Cannon',
  jokr_distortioncannon_s3:'Suckerpunch-XL Cannon',
  kbar_ballisticcannon_s1:'9-Series Longsword Cannon',
  kbar_ballisticcannon_s2:'10-Series Greatsword Cannon',
  kbar_ballisticcannon_s3:'11-Series Broadsword Cannon',
  klwe_laserrepeater_pdc_s2:'CF-227 Badger Repeater',
  klwe_laserrepeater_s1:'CF-117 Bulldog Repeater',
  klwe_laserrepeater_s1_atls_ntls:'CF-999 "Akuma" Repeater',
  klwe_laserrepeater_s1_mr01:'CF-117 Bulldog "Hazard-Zone" Repeater',
  klwe_laserrepeater_s2:'CF-227 Badger Repeater',
  klwe_laserrepeater_s2_mr01:'CF-227 Badger "Hazard-Zone" Repeater',
  klwe_laserrepeater_s3:'CF-337 Panther Repeater',
  klwe_laserrepeater_s3_mr01:'CF-337 Panther "Hazard-Zone" Repeater',
  klwe_laserrepeater_s4:'CF-447 Rhino Repeater',
  klwe_laserrepeater_s5:'CF-557 Galdereen Repeater',
  klwe_laserrepeater_s5_idris_m:'CF-557 Galdereen Repeater',
  klwe_laserrepeater_s6:'CF-667 Mammoth Repeater',
  klwe_massdriver_s1:'Sledge I Mass Driver Cannon',
  klwe_massdriver_s10:'Destroyer Mass Driver Cannon',
  klwe_massdriver_s2:'Sledge II Mass Driver Cannon',
  klwe_massdriver_s3:'Sledge III Mass Driver Cannon',
  krig_ballisticgatling_bespoke_s4:'Relentless L-21 Gatling',
  krig_ballisticgatling_s2:'Tigerstrike T-19P',
  krig_lasercannon_s3:'Quarreler Cannon',
  krig_laserrepeater_bespoke_s2:'Whiptail STR-E2 Repeater',
  krig_laserrepeater_bespoke_s4:'Axiom L-22 Repeater',
  kron_lasercannon_s1:'FL-11 Cannon',
  kron_lasercannon_s2:'FL-22 Cannon',
  kron_lasercannon_s3:'FL-33 Cannon',
  mxox_neutroncannon_s1:'NN-13 Cannon',
  mxox_neutroncannon_s2:'NN-14 Cannon',
  mxox_neutroncannon_s3:'NN-15 Cannon',
  mxox_neutronrepeater_s1:'NDB-26 Repeater',
  mxox_neutronrepeater_s2:'NDB-28 Repeater',
  mxox_neutronrepeater_s3:'NDB-30 Repeater',
  none_laserrepeater_s1:'Ardor-1 Salvaged Repeater',
  none_laserrepeater_s2:'Ardor-2 Salvaged Repeater',
  none_laserrepeater_s3:'Ardor-3 Salvaged Repeater',
  prar_distortionscattergun_s4:'Salvation Distortion Scattergun',
  prar_distortionscattergun_s5:'Absolution Distortion Scattergun',
  prar_distortionscattergun_s6:'Condemnation Distortion Scattergun',
  rpod_s1_fski_3x_s3:'Yebira I',
  rpod_s1_hrst_6x_s1:'Jericho',
  rpod_s1_thcn_4x_s2:'Liberator',
  rpod_s2_fski_6x_s3:'Yebira II',
  rpod_s2_hrst_12x_s1:'Jericho X',
  rpod_s2_thcn_8x_s2:'Liberator Prime',
  rpod_s3_fski_9x_s3:'Jericho XL',
  rpod_s3_hrst_18x_s1:'Jericho XL',
  rpod_s3_thcn_12x_s2:'Liberator Ultra',
  rsi_ballisticcannon_s5_meteor_bespoke:'Leonids Cannon',
  rsi_bespoke_ballisticcannon_a:'Maris Cannon',
  rsi_constellation_taurus_tractor_beam:'SureGrip TH2 Tractor Beam',
  rsi_meteor_laserrepeater_s5:'Echion Repeater',
  rsi_perseus_ballisticcannon_b_s8:'RSI Medusa Cannon',
  toag_lasergatling_s2:'Thlilye Laser Gatling',
  toag_laserrepeater_s3:'Yeng\'tu Repeater',
  vncl_gen2_laserbeam_s9:'Vanduul Mauler \'IGNITER\' Beam',
  vncl_gen2_laserrepeater_s6:'Vanduul Mauler \'STRIKER\' Repeater',
  vncl_gen2_plasmacannon_s5:'\'WRATH\' Cannon',
  vncl_gen2_plasmacannon_s8:'Vanduul Mauler \'RAGE\' Cannon',
  vncl_gen2_tachyonbeam_s10:'Vanduul Mauler \'ANNIHILATOR\' Cannon',
  vncl_gen2_tachyoncannon_s7:'Vanduul Mauler \'ERADICATOR\' Cannon',
  vncl_lasercannon_s1:'\'WEAK\' Repeater',
  vncl_lasercannon_s2:'\'WASP\' Repeater',
  vncl_neutroncannon_s5:'\'WAR\' Cannon',
  vncl_plasmacannon_s2:'\'WHIP\' Cannon',
  vncl_plasmacannon_s3:'\'WARLORD\' Cannon',
  vncl_plasmacannon_s5:'\'WRATH\' Cannon'
};
const gearNames={
  apar_hmg_ballistic_01:'Vendetta HMG',
  apar_melee_01:'Demon Fang Combat Knife',
  apar_special_ballistic_01:'Scourge Railgun',
  apar_special_ballistic_02:'Animus Missile Launcher',
  banu_melee_01:'Njakte Knife',
  banu_melee_02:'Myondo Knife',
  banu_melee_03:'Sizi Knife',
  banu_melee_04:'Eyaja Knife',
  banu_melee_05:'Kamba Knife',
  behr_binoculars_01:'XDL Monocular Rangefinder',
  behr_glauncher_ballistic_01:'GP-33 MOD Grenade Launcher',
  behr_gren_frag_01:'MK-4 Frag Grenade',
  behr_lmg_ballistic_01:'FS-9 LMG',
  behr_pistol_ballistic_01:'S-38 Pistol',
  behr_rifle_ballistic_01:'P4-AR Rifle',
  behr_rifle_ballistic_03:'CQ7 Rifle',
  behr_shotgun_ballistic_01:'BR-2 Shotgun',
  behr_smg_ballistic_01:'P8-SC SMG',
  behr_sniper_ballistic_01:'P6-LR Sniper Rifle',
  crlf_medgun_01:'ParaMed Medical Device',
  gmni_lmg_ballistic_01:'F55 LMG',
  gmni_pistol_ballistic_01:'LH86 Pistol',
  gmni_rifle_ballistic_01:'S71 Rifle',
  gmni_shotgun_ballistic_01:'R97 Shotgun',
  gmni_smg_ballistic_01:'C54 SMG',
  gmni_sniper_ballistic_01:'A03 Sniper Rifle',
  grin_multitool_01:'Pyro RYT Multi-Tool',
  grin_salvage_repair_01:'Cambio SRT',
  grin_tractor_01:'MaxLift Tractor Beam',
  hdgw_pistol_ballistic_01:'Salvo Frag Pistol',
  hdgw_rifle_ballistic_01:'Arlington Rifle',
  kegr_fire_extinguisher_01:'APX Fire Extinguisher',
  klwe_lmg_energy_01:'Demeco LMG',
  klwe_pistol_energy_01:'Arclight Pistol',
  klwe_rifle_energy_01:'Gallant Rifle',
  klwe_smg_energy_01:'Lumin V SMG',
  klwe_sniper_energy_01:'Arrowhead Sniper Rifle',
  ksar_gren_frag_01:'Scorch Plasma Grenade',
  ksar_melee_01:'Sawtooth Combat Knife',
  ksar_pistol_ballistic_01:'Coda Pistol',
  ksar_rifle_energy_01:'Karna Rifle',
  ksar_shotgun_ballistic_01:'Ravager-212 Twin Shotgun',
  ksar_shotgun_energy_01:'Devastator Shotgun',
  ksar_smg_energy_01:'Custodian SMG',
  ksar_sniper_ballistic_01:'Scalpel Sniper Rifle',
  lbco_pistol_energy_01:'Yubarev Pistol',
  lbco_rifle_energy_01:'Skarnov Rifle',
  lbco_sniper_energy_01:'Atzkav Sniper Rifle',
  none_lmg_ballistic_01:'Pulverizer LMG',
  none_melee_01:'Shiv',
  none_pistol_ballistic_01:'Tripledown Pistol',
  none_rifle_multi_01:'Killshot Rifle',
  none_shotgun_ballistic_01:'Deadrig Shotgun',
  none_special_ballistic_01:'Boomtube Rocket Launcher',
  sasu_pistol_toy_01:'WowBlast Desperado Toy Pistol Red',
  utfl_crossbow_ballistic_01:'Novian Crossbow',
  utfl_melee_01:'FSK-8 Combat Knife',
  vncl_melee_01:'VCK-1 Blade',
  volt_lmg_energy_01:'Fresnel Energy LMG',
  volt_pistol_energy_01:'Pulse Laser Pistol',
  volt_rifle_energy_01:'Parallax Energy Assault Rifle',
  volt_shotgun_energy_01:'Prism Laser Shotgun',
  volt_smg_energy_01:'Quartz Energy SMG',
  volt_sniper_energy_01:'Zenith Laser Sniper Rifle'
};
const shortMakers={DRAK:'Drake',ANVL:'Anvil',AEGS:'Aegis',CRUS:'Crusader',CNOU:'Consolidated Outland',TMBL:'Tumbril',ORIG:'Origin',ARGO:'Argo',KRIG:'Kruger'};
const plainWords=s=>s.replaceAll('_',' ').replace(/([a-z])([A-Z])/g,'$1 $2').replace(/\s+/g,' ').trim();
const withoutId=s=>String(s??'').replace(/_\d{6,}$/,'').replace(/_SCItem$/i,'');
function weaponName(raw){
  const id=withoutId(raw);
  if(!id.includes('_'))return id;
  const known=id.toLowerCase();
  if(Object.hasOwn(gunNames,known))return gunNames[known];
  const head=identifyHead(raw);
  if(head)return head+' mining laser';
  // An item we do not know keeps every word the game sent, without the ID.
  const [first,...rest]=id.split('_'),maker=Object.hasOwn(makerNames,first.toUpperCase())?makerNames[first.toUpperCase()]:first;
  return maker+' '+plainWords(rest.filter(w=>!/^S\d{1,2}$/i.test(w)).join('_'));
}
function weaponSize(raw){
  const size=/_S0?(\d{1,2})(?=_|$)/i.exec(withoutId(raw));
  return size?'Size '+size[1]:'';
}
// Log entries arrive with spaces in place of underscores. A paint or variant shows the item it belongs to.
function logName(text){
  const words=String(text??'').trim().split(' ');
  for(let n=words.length;n>2;n--){
    const known=words.slice(0,n).join('_').toLowerCase();
    if(Object.hasOwn(gearNames,known))return gearNames[known];
  }
  const target=/^OOC [A-Za-z]+ \d[a-z]? (.+)$/i.exec(words.join(' '));
  if(target)return plainWords(target[1]);
  const code=words[0].toUpperCase(),maker=shortMakers[code]||(Object.hasOwn(makerNames,code)?makerNames[code]:'');
  const kept=(maker?words.slice(1):words).join(' ').replace(/(?: \d{2})+$/,'');
  return maker?(maker+' '+plainWords(kept)).trim():kept;
}
// Quantum points use map codes. Only codes with a clear meaning get a name; the rest stay unnamed.
const starNames={stan:'Stanton',stanton:'Stanton',pyro:'Pyro',nyx:'Nyx',castra:'Castra'};
function placeName(text){
  const t=String(text??'').trim().replace(/^LOC /i,'').replace(/ LOC$/i,'');
  let m=/^OOC [A-Za-z]+ \d[a-z]? (.+)$/i.exec(t);
  if(m)return plainWords(m[1]);
  if(m=/^RR S([1-4]) L([1-5])$/i.exec(t))return ['HUR','CRU','ARC','MIC'][m[1]-1]+'-L'+m[2];
  if(m=/^rs ext pyro(\d) (?:l(\d)|leo)$/i.exec(t))return 'Pyro '+m[1]+(m[2]?' L'+m[2]:' orbit');
  if((m=/^rs ext ([a-z]+)-([a-z]+) jp\d$/i.exec(t))&&[m[1],m[2]].every(s=>Object.hasOwn(starNames,s.toLowerCase())))
    return starNames[m[1].toLowerCase()]+' to '+starNames[m[2].toLowerCase()]+' gateway';
  if(/^levski\b/i.test(t))return 'Levski';
  if(/^New ?Babbage$/i.test(t))return 'New Babbage';
  if(/^PartyMemberMarker/i.test(t))return 'Party member';
  if(/^MISSION QT/i.test(t))return 'Mission marker';
  return '';
}
// A turret or crew seat needs only its position. The ship is already named beside it.
const seatPlaces=['top','upper','bottom','lower','front','nose','rear','left','right'];
function crewSeat(id){
  const words=plainWords(id).toLowerCase().split(' ').slice(1).filter(w=>!/^(scitem|seat|s\d{1,2}|\d{2,})$/.test(w)).map(w=>w==='back'?'rear':w);
  const at=words.findIndex(w=>/^(turret|copilot|pilot|gunner)$/.test(w));
  if(at<0)return '';
  const kind=words[at],places=seatPlaces.filter(w=>words.includes(w));
  // Words after the turret can tell two turrets apart, so an unknown one stays. Words before it are the ship.
  const extra=words.filter((w,i)=>w==='remote'||i>at&&w!=='manned'&&w!=='side'&&w!==kind&&!places.includes(w));
  const name=[...places,...(!places.length&&words.includes('side')?['side']:[]),...extra,kind].join(' ');
  return name[0].toUpperCase()+name.slice(1)+(kind==='turret'?'':' seat');
}
function seatName(raw){
  const id=withoutId(raw);
  if(!id.includes('_'))return id;
  const crew=crewSeat(id);
  if(crew)return crew;
  const after=/_Seat_(.+)$/i.exec(id)?.[1];
  const words=plainWords(after||id.split('_').slice(1).filter(w=>!/^(SCItem|Seat)$/i.test(w)).join('_'));
  return words?words+' seat':'';
}
