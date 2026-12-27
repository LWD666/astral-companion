function backdrop(){return `<div class="place"><img src="${img.beach}" alt="晴空下的海滩演唱会，白翼舞台和海浪"><div class="sun"></div></div>`}
function figure(q,n,ui=false){
 const pen=q===3
 return `<div class="${ui?'act':'cast'} ${pen?'writes':'halo'}"><img class="${ui?'actor':'portrait'}" src="${img[poseFiles[q]]}" alt="晴歌 · ${poses[q]}">${pen&&n>0?`<img class="autograph" src="${n===2?img.ink:img.heart}" alt="${n===2?'镜前签名 Robin':'粉色爱心'}">`:''}</div>`
}
function balloon(k,x,y,size,a,z=0,b=0){return `<div class="balloon" style="left:${x}px;top:${y}px;width:${size}px;transform:rotate(${a}deg);z-index:${z};filter:blur(${b}px)"><img alt="" src="${img.balls}" style="left:${k%2?-100:0}%;top:${k>1?-100:0}%"></div>`}
function ticket(type,x,y,w,angle,z,b=0){
 const body=type?`<svg viewBox="0 0 260 45" xmlns="http://www.w3.org/2000/svg" fill="none" stroke="white" stroke-width="2.4">${['M1 10Q-5 6 -6 0L-2 -8L2 -3L5 -8Q13 8 1 10ZM-1 9Q-3 4 1 0Q5 6 2 9Z','M0 -10L3 -3L10 0L3 3L0 10L-3 3L-10 0L-3 -3Z','M-4 7Q-12 2 0 -6L5 -10Q4 -4 9 -3Q14 3 3 8Q2 3 -4 7ZM0 9L4 5','M-14 3C-11 -9 -4 -11 0 -7C7 0 14 -2 15 -7C12 4 8 10 2 7C-9 -1 -9 -4 -14 3ZM-10 7Q-6 3 -2 7M3 -9Q7 -5 10 -8','M0 10L2 3L10 6L5 0L10 -6L2 -3L0 -10L-2 -3L-10 -6L-4 0L-10 6L-2 3Z','M0 -10V10 M-9 -5L9 5 M9 -5L-9 5 M-6 -8L6 8 M-6 8L6 -8','M0 -10L-8 0L0 10L8 0Z M-3 0L3 0'].map((d,i)=>`<path d="${d}" opacity="${i===3?1:.74}" transform="translate(${24+35*i} 23)"/>`).join('')}</svg><i></i>`:`<span class="starlet">✦</span><div><b>夏日新声</b><small>ROBIN  ·  SUMMER LIVE</small></div><i></i>`
 return `<div class="ticket ${type?'strip':'pass'}" style="left:${x}px;top:${y}px;width:${w}px;transform:rotate(${angle}deg);z-index:${z};filter:blur(${b}px)">${body}</div>`
}
function paper(mode){
 const list=[[240,202,15,1],[179,256,-35,3],[441,371,80,2],[31,335,64,4],[85,649,-47,0],[210,774,34,3],[349,811,-26,4],[477,742,12,2],[491,78,-41,1],[631,333,31,3],[715,60,103,4],[772,140,-32,2],[771,579,66,4],[891,654,85,3],[876,294,67,4],[904,56,80,1],[945,416,-23,0],[978,134,-19,0],[1019,276,-73,3],[1159,788,37,0],[1143,826,18,3],[1321,339,-74,2],[1357,246,35,1],[1533,307,-51,3],[1422,88,16,4],[1579,537,69,0],[1520,622,29,2],[1464,750,-38,4],[1541,837,13,3],[1538,472,-23,0],[1171,134,25,3],[1040,752,-45,2],[1016,562,24,4],[1191,226,71,2],[707,804,48,2],[550,549,79,2],[1315,823,24,2],[272,460,55,1],[365,226,-22,3],[1062,341,-55,1],[637,461,-12,4],[1338,588,34,2],[453,606,23,2]]
 const view=mode==='chat'?list.filter(o=>o[0]>1140):mode==='home'?list.filter(o=>(o[0]>918||o[1]>507)&&o[0]>265):list
 return `<svg class="paper" viewBox="0 0 1600 900">${view.map(([x,y,a,c],i)=>`<path d="M0 0Q5 4 17 0L13 7Q5 10 -4 6Z" fill="${['#ff8ac7','#ffdb73','#fff','#98fffa','#caafff'][c]}" transform="translate(${x} ${y}) rotate(${a}) scale(${[.54,1,1.44,.66,1.06][i%5]})"/>`).join('')}</svg>`
}
function party(mode,q=3){
 let decor=paper(mode)
 if(mode==='chat'||mode==='home'){
 const busy=mode==='chat'
 decor+=balloon(0,busy?1375:1324,busy?68:45,busy?233:295,13,-5,.5)+balloon(1,busy?1097:887,busy?163:343,busy?128:164,-19,-5,1)
 if(q===3)decor+=ticket(1,busy?1380:1321,busy?255:253,busy?162:200,14,-4,.15)+ticket(0,busy?1116:922,busy?345:465,busy?139:175,-24,-4,.18)
 if(!busy)decor+=balloon(2,1411,671,378,26,-1,3.5)+balloon(3,569,781,370,-24,-1,4.5)
 else decor+=balloon(3,1430,748,291,-16,-1,3)
 }else{
 decor+=balloon(0,6,-30,349,-15,1,1.2)+balloon(1,1302,-107,395,18,1,.8)
 if(mode!=='wide')decor+=ticket(1,1326,260,251,15,1,.28)+ticket(0,22,607,255,24,4,.6)
 else decor+=ticket(1,1283,356,248,24,1,.4)+ticket(0,287,212,219,-23,1,.68)
 decor+=balloon(2,-237,622,524,-13,4,4.8)+balloon(3,244,704,685,23,4,5.8)+balloon(0,1199,672,759,34,4,6.6)
 }
 if(q===3&&(mode==='chat'||mode==='home')){
 const y=mode==='home'?661:644
 decor+='<svg class="track" viewBox="0 0 1600 900" fill="none">'+['#fff','#ffb6ee','#fff5a4','#bdfdff'].map((c,i)=>`<path d="M${mode==='home'?535:965} ${819+17*i}C975 ${966-i*27} 1246 ${y-8+8*i} 1605 ${y-136+i*76}" stroke="${c}" stroke-width="${i===0?3:1.7}" opacity=".82"/>`).join('')+`<path transform="translate(1344 ${y-1}) scale(1.1)" fill="white" d="M0 -25Q1 -2 20 0Q2 0 0 27Q-1 1 -22 0Q-1 -1 0 -25Z"/></svg>`
 }
 return decor
}
function shot(k,mode=''){
 if(k===4)return `<div class="art"><img class="cover" src="${img.word}" alt="星轨伴行，晴歌持麦坐在光轨上"></div>`
 if(k===5)return client(host,0,3,0)
 const wide=k===0,plain=mode==='plain',solo=mode==='solo',bare=mode==='bare'
 return `<div class="art panorama ${wide?'wide':''} ${solo?'solo':''}">${solo?'':backdrop()}${bare||solo||plain?'':party(wide?'wide':'close')}${bare?'':figure(wide?2:3,plain||solo?0:k===2?1:k===3?2:0)}</div>`
}
function keyframe(k){if(k!==3)return shot([0,2,3,3,4,5][k])
 return shot(3).slice(0,-6)+'<img class="ribbon" src="'+img.ribbon+'" alt="粉色飘带与白色光轨"></div>'
}
