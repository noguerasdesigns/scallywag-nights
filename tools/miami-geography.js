// Stylized Miami geography in game-map coordinates, north at negative Z.
const MIAMI_MAP={center:{x:190,z:-140},width:1350,height:1120,
 land:[[-380,-650],[55,-650],[100,-570],[110,-470],[125,-350],[145,-240],[160,-185],[115,-165],[80,-150],[115,-135],[158,-120],[170,-55],[155,10],[130,65],[90,110],[25,145],[-30,185],[-100,240],[-170,300],[-380,300]],
 river:[[-380,-270],[-230,-240],[-130,-200],[-30,-175],[65,-162],[115,-165],[160,-185],[195,-180]],
 port:[[250,-345],[350,-335],[510,-275],[690,-205],[825,-145],[820,-100],[730,-110],[580,-165],[430,-220],[285,-270],[250,-300]],
 key:[[195,-110],[235,-115],[252,-80],[240,-45],[205,-40],[190,-70]],
 watson:[[220,-470],[300,-490],[355,-460],[330,-400],[250,-405]],
 places:[{name:'Brickell',x:-20,z:90,color:'#a5b8da'},{name:'Downtown Miami',x:0,z:-350,color:'#a5b8da'},{name:'PortMiami · Dodge Island',x:510,z:-230,color:'#f3d890'},{name:'Brickell Key',x:220,z:-75,color:'#9de8bf'},{name:'Bayfront Park',x:130,z:-280,color:'#7cdda6'},{name:'Bayside Marketplace',x:125,z:-370,color:'#7cdda6'},{name:'Watson Island',x:275,z:-440,color:'#9de8bf'},{name:'Miami Beach',x:945,z:-440,color:'#9de8bf'},{name:'Little Havana',x:-280,z:30,color:'#a5b8da'},{name:'Miami River',x:-160,z:-205,color:'#7ebcda'},{name:'Biscayne Bay',x:450,z:80,color:'#7ebcda'}],
 links:[{name:'Brickell Avenue / Biscayne Boulevard',points:[[70,240],[100,110],[115,-70],[110,-145],[105,-195],[95,-320],[75,-560]],color:'#a2b4c7'},
 {name:'South Miami Avenue bridge',points:[[-35,150],[-25,-145],[-20,-205],[-30,-420]],color:'#a2b4c7'},
 {name:'I-95',points:[[-180,280],[-160,50],[-165,-230],[-190,-570]],color:'#d6bd82'},
 {name:'Port Boulevard bridge',points:[[85,-350],[180,-350],[225,-330],[285,-285]],color:'#e4c587'},
 {name:'I-395 / MacArthur Causeway',points:[[-300,-500],[80,-500],[220,-475],[330,-460],[520,-390],[730,-365],[950,-345]],color:'#d6bd82'},
 {name:'PortMiami Tunnel',points:[[315,-455],[320,-405],[300,-360],[295,-310]],color:'#67c9eb',tunnel:true},
 {name:'Port access road',points:[[265,-305],[430,-255],[600,-190],[785,-125]],color:'#a2b4c7'},
 {name:'Brickell Key bridge',points:[[155,-80],[200,-80]],color:'#a2b4c7'}]};
function drawMiamiGeography(c,point,scale,details=true){
 const polygon=(pts,fill)=>{c.beginPath();pts.forEach(([x,z],i)=>{const p=point(x,z);i?c.lineTo(...p):c.moveTo(...p);});c.closePath();c.fillStyle=fill;c.fill();c.strokeStyle='#466476';c.lineWidth=1;c.stroke();};
 polygon([[925,-650],[1040,-650],[1030,-445],[1020,-300],[970,-225],[920,-235],[905,-340]],'#23413e');polygon(MIAMI_MAP.land,'#172a32');polygon(MIAMI_MAP.port,'#29353b');polygon(MIAMI_MAP.key,'#23413e');polygon(MIAMI_MAP.watson,'#23413e');
 c.beginPath();MIAMI_MAP.river.forEach(([x,z],i)=>{const p=point(x,z);i?c.lineTo(...p):c.moveTo(...p);});c.lineWidth=22*scale;c.strokeStyle='#112f48';c.stroke();
 // Downtown blocks, port terminals and cargo yards.
 for(let x=-125;x<100;x+=42)for(let z=-455;z<-215;z+=42){const [a,b]=point(x,z);c.fillStyle='#304551';c.fillRect(a,b,29*scale,28*scale);}
 const park=point(108,-310);c.fillStyle='#264f42';c.fillRect(park[0],park[1],30*scale,65*scale);
 for(let i=0;i<7;i++){const [a,b]=point(290+i*70,-325+i*27);c.fillStyle='#677681';c.fillRect(a,b,32*scale,19*scale);}
 for(let i=0;i<42;i++){const [a,b]=point(320+(i%14)*30,-275+(i%14)*12+Math.floor(i/14)*10);c.fillStyle=['#776151','#526b76','#765851'][i%3];c.fillRect(a,b,18*scale,6*scale);}
 for(const link of MIAMI_MAP.links){c.beginPath();link.points.forEach(([x,z],i)=>{const p=point(x,z);i?c.lineTo(...p):c.moveTo(...p);});c.strokeStyle=link.color;c.lineWidth=Math.max(1,4*scale);c.setLineDash(link.tunnel?[7,5]:[]);c.stroke();c.setLineDash([]);if(details&&scale>.65){const p=point(...link.points[Math.floor(link.points.length/2)]);c.font='11px sans-serif';c.fillStyle=link.color;c.fillText(link.name,p[0]+5,p[1]-8);}}
 if(details)for(const place of MIAMI_MAP.places){const [x,y]=point(place.x,place.z);c.fillStyle=place.color;c.font='600 13px sans-serif';c.fillText(place.name,x,y);}
}
