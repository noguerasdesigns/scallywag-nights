// Shared dielectric water with world-space, multi-scale wind ripples and existing scene reflections.
const CITY_WATER={time:{value:0},rain:{value:1},hasEnvironment:{value:0},materials:new Map(),environment:null};
function cityWaterMaterial(kind='bay'){if(CITY_WATER.materials.has(kind))return CITY_WATER.materials.get(kind);const river=kind==='river',WaterMaterial=THREE.MeshPhysicalMaterial||THREE.MeshStandardMaterial,material=new WaterMaterial({name:'Miami '+kind+' water',color:river?0x163f42:0x124a56,emissive:river?0x061c20:0x062831,emissiveIntensity:.4,metalness:0,roughness:river?.23:.18,clearcoat:.25,clearcoatRoughness:.2,reflectivity:.28,envMap:CYBER.probeEnv||null,envMapIntensity:1.1});material.userData.cityWater=true;material.userData.cyber=river?'RIVER':'BAY_WATER';material.extensions={...material.extensions,derivatives:true};
 material.onBeforeCompile=shader=>{Object.assign(shader.uniforms,{uCityWaterTime:CITY_WATER.time,uCityWaterRain:CITY_WATER.rain,uCityWaterHasEnvironment:CITY_WATER.hasEnvironment});shader.vertexShader='varying vec3 vCityWaterWorld;\n'+shader.vertexShader;shader.vertexShader=shader.vertexShader.replace('#include <worldpos_vertex>','#include <worldpos_vertex>\nvCityWaterWorld=(modelMatrix*vec4(transformed,1.0)).xyz;');shader.fragmentShader='uniform float uCityWaterTime;\nuniform float uCityWaterRain;\nuniform float uCityWaterHasEnvironment;\nvarying vec3 vCityWaterWorld;\n'+shader.fragmentShader;shader.fragmentShader=shader.fragmentShader.replace('#include <normal_fragment_maps>',`#include <normal_fragment_maps>
 vec2 waterXZ=vCityWaterWorld.xz;
 float warp=sin(waterXZ.x*.013+waterXZ.y*.021+uCityWaterTime*.05)*.7;
 vec2 d0=vec2(.16,.09),d1=vec2(-.31,.22),d2=vec2(.91,.41),d3=vec2(-1.8,2.1),d4=vec2(4.4,-1.3);
 float p0=dot(waterXZ,d0)+uCityWaterTime*.55;
 float p1=dot(waterXZ,d1)-uCityWaterTime*.8+warp;
 float p2=dot(waterXZ,d2)+uCityWaterTime*1.25+warp*.4;
 float p3=dot(waterXZ,d3)-uCityWaterTime*1.8;
 float p4=dot(waterXZ,d4)+uCityWaterTime*2.2;
 float pixelFootprint=max(length(dFdx(waterXZ)),length(dFdy(waterXZ)));
 float fine=1.0-smoothstep(.2,2.8,pixelFootprint);
 vec2 slope=.21*d0*cos(p0)+.075*d1*cos(p1)+fine*.025*d2*cos(p2)+fine*fine*(.006*d3*cos(p3)+.0025*d4*cos(p4));
 vec2 cell=floor(waterXZ/1.4),local=fract(waterXZ/1.4)-.5;
 float seed=fract(sin(dot(cell,vec2(127.1,311.7)))*43758.5453);
 float age=fract(uCityWaterTime*.45+seed),radius=.03+.34*age;
 float ring=exp(-pow((length(local)-radius)*50.0,2.0))*pow(1.0-age,2.0);
 slope+=normalize(local+vec2(.0001))*ring*.014*uCityWaterRain*fine;
 normal=normalize(mat3(viewMatrix)*vec3(-slope.x,1.0,-slope.y));`);shader.fragmentShader=shader.fragmentShader.replace('#include <clearcoat_normal_fragment_maps>',`#include <clearcoat_normal_fragment_maps>
 #ifdef CLEARCOAT
 clearcoatNormal=normal;
 #endif`);shader.fragmentShader=shader.fragmentShader.replace('#include <emissivemap_fragment>',`#include <emissivemap_fragment>
 vec3 waterView=normalize(cameraPosition-vCityWaterWorld);
 float waterFresnel=pow(1.0-clamp(dot(waterView,normalize(vec3(-slope.x,1.0,-slope.y))),0.0,1.0),5.0);
 totalEmissiveRadiance+=vec3(.012,.026,.035)*waterFresnel*(1.0-uCityWaterHasEnvironment);
 `);};material.customProgramCacheKey=()=> 'miami-water-natural-v2';CITY_WATER.materials.set(kind,material);return material;}
function updateCityWater(time){CITY_WATER.time.value=time;CITY_WATER.rain.value=CYBER.rain?1:0;const environment=CYBER.probeEnv||null;CITY_WATER.hasEnvironment.value=environment?1:0;if(environment!==CITY_WATER.environment){CITY_WATER.environment=environment;for(const material of CITY_WATER.materials.values()){const changed=!!material.envMap!==!!environment;material.envMap=environment;if(changed)material.needsUpdate=true;}}}
function installCityWaterHorizon(root,bounds){const [x0,z0,x1,z1]=bounds,mesh=new THREE.Mesh(new THREE.PlaneGeometry(x1-x0+16000,z1-z0+16000),cityWaterMaterial('bay'));mesh.name='Continuous bay water';mesh.rotation.x=-Math.PI/2;mesh.position.set((x0+x1)/2,-.5,(z0+z1)/2);mesh.receiveShadow=false;root.add(mesh);}
