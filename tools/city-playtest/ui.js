// Expose the existing 1/3 camera switch while playing, without opening a menu.
const liveCameraButton=document.createElement('button');
liveCameraButton.type='button';liveCameraButton.id='liveCameraView';liveCameraButton.className='btn ghost';
liveCameraButton.style.cssText='position:fixed;left:max(108px,calc(env(safe-area-inset-left,0px) + 108px));top:max(70px,calc(env(safe-area-inset-top,0px) + 70px));z-index:5;padding:7px 10px;font-size:13px;';
liveCameraButton.title='1 = first person · 3 = third person';liveCameraButton.hidden=true;document.body.append(liveCameraButton);
function syncLiveCameraButton(){liveCameraButton.textContent=cam.fp?'1st person':'3rd person';liveCameraButton.setAttribute('aria-label',cam.fp?'Switch to third person':'Switch to first person');liveCameraButton.setAttribute('aria-pressed',String(cam.fp));}
const setViewModeBeforeLiveButton=setViewMode;setViewMode=function(fp){setViewModeBeforeLiveButton(fp);syncLiveCameraButton();};
liveCameraButton.onclick=()=>setViewMode(!cam.fp);syncLiveCameraButton();
const launchCityPlaytest=document.createElement('button');launchCityPlaytest.type='button';launchCityPlaytest.className='btn ghost';launchCityPlaytest.textContent=CITY_PLAYTEST_REQUESTED?'Exit city playtest':'City playtest';
launchCityPlaytest.title='Geographic gangs, police response and Skydeck activities';document.getElementById('optionsViewBtn').parentNode.append(launchCityPlaytest);
launchCityPlaytest.onclick=()=>{const url=new URL(location.href);if(CITY_PLAYTEST_REQUESTED)url.searchParams.delete('cityPlaytest');else{url.searchParams.set('layout','geographic');url.searchParams.set('cityPlaytest','on');}location.assign(url.href);};
