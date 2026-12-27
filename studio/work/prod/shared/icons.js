const paths={
  close:'M6 6l12 12M18 6L6 18',
  eye:'M2 12C8 2 16 2 22 12C16 22 8 22 2 12ZM15.3 12a3.3 3.3 0 1 1-6.6 0a3.3 3.3 0 1 1 6.6 0',
  play:'M8 5L20 12L8 19Z', replay:'M4 9a8.5 8.5 0 1 1 .6 7M4 3v6h6',
  heart:'M12 21S2 14.2 2 8.2C2 2.6 9.4 1.2 12 6.6C14.6 1.2 22 2.6 22 8.2C22 14.2 12 21 12 21Z',
  desk:'M3 4h18v13H3zM9 21h6M12 17v4',
  focus:'M3 9V5q0-2 2-2h4m6 0h4q2 0 2 2v4m0 6v4q0 2-2 2h-4m-6 0H5q-2 0-2-2v-4M16 12a4 4 0 1 1-8 0a4 4 0 1 1 8 0',
  orbit:'M17.5 12a5.5 5.5 0 1 1-11 0a5.5 5.5 0 1 1 11 0M6 11C-7 24 13 19 20 9C24 3 21 4 18 5',
  exit:'M12 2v10M6.7 5.2a9 9 0 1 0 10.6 0',
  check:'M4.5 12.5l5 5L20 6.5',
  tune:'M3 7h4m5 0h9M3 17h9m5 0h4M12 7a2.5 2.5 0 1 1-5 0a2.5 2.5 0 1 1 5 0M17 17a2.5 2.5 0 1 1-5 0a2.5 2.5 0 1 1 5 0',
  arrow:'M9 5l7 7-7 7',down:'M6 9l6 6 6-6',sun:'M16 12a4 4 0 1 1-8 0a4 4 0 1 1 8 0M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5',
  star:'M12 2Q13 11 22 12Q13 13 12 22Q11 13 2 12Q11 11 12 2Z',full:'M4 9V4h5m6 0h5v5m0 6v5h-5m-6 0H4v-5',return:'M8 3v5H3m18 0h-5V3M3 16h5v5m8 0v-5h5',
  move:'M12 3v18M3 12h18M9 6l3-3 3 3M9 18l3 3 3-3M6 9l-3 3 3 3m12-6 3 3-3 3',
  wand:'M4 20l-1-1L15 7l2 2L5 21ZM6 4v4m-2-2h4m11 7v5m-2.5-2.5h5M19 2v4m-2-2h4',
  moon:'M20 15A9 9 0 0 1 9 4a9 9 0 1 0 11 11Z'
}
const icon=(k,size=18)=>`<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true"><path d="${paths[k]}"/></svg>`
const byId=k=>document.getElementById(k),bridge=window.chrome?.webview
function post(value){if(bridge)bridge.postMessage(value)}
function icons(){for(const el of document.querySelectorAll('[data-icon]'))el.innerHTML=icon(el.dataset.icon,el.dataset.s||17)}
const names={firefly:'流萤 · 末光',robin:'知更鸟 · 晴歌'}
const optionsFor=(robin)=>robin?[['signing','镜前签名'],['idle','扶镜回望'],['listen','侧耳听海'],['song2','举麦邀唱']]:[['dark','星夜'],['light','黎明'],['auto','跟随系统']]
const optList=rb=>optionsFor(rb).map(([k,v])=>`<option value="${k}">${v}</option>`).join('')
const pressed=(el,on)=>el.setAttribute('aria-pressed',String(!!on))
