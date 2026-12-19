// Native 16 x 16 sprite artwork; one character in the map is one pixel.
const palette={o:'#806650',b:'#bd9269',h:'#d6ad7b',c:'#fff1d4',s:'#e7d5b4',e:'#3e322c',p:'#e9aa93',m:'#7fab88',l:'#a2c49b',d:'#567b67',r:'#858480',q:'#b1b0a7'};
const art=[
'................',
'....oo....oo....',
'...obboooobbo...',
'..obhccccchbbo..',
'..obbccccccbo...',
'..occccccccco...',
'..occecceccco...',
'..ocpccccpcco...',
'..occccccccco...',
'..ommllllmmmo...',
'.mmdmmmmmmcco...',
'..occccccccco...',
'..osccccccsco...',
'...ossssssoo....',
'....oo..oo......',
'................'];
const originalDraw=draw;
const pixel=document.createElement('canvas');pixel.width=16;pixel.height=16;
const pc=pixel.getContext('2d');
function pixelFrame(f){pc.clearRect(0,0,16,16);let dy=current==='idle'?(f>=3?1:0):current==='run'?(f%2):current==='jump'?[1,0,-1,-2,-1,1][f]:0;let dx=current==='hurt'?[0,-1,0,1,0,0][f]:0;
 for(let y=0;y<16;y++)for(let x=0;x<16;x++){const c=palette[art[y][x]];if(c){pc.fillStyle=c;pc.fillRect(x+dx,y+dy,1,1)}}
 if(current==='run'){pc.clearRect(4,14+dy,6,2);pc.fillStyle=palette.o;pc.fillRect(4+(f%2),14+dy,2,1);pc.fillRect(8-(f%2),14+dy,2,1)}
 if(current==='hurt'&&f<3){pc.fillStyle=palette.c;pc.fillRect(5+dx,6+dy,1,1);pc.fillRect(8+dx,6+dy,1,1);pc.fillStyle=palette.e;pc.fillRect(5+dx,7+dy,1,1);pc.fillRect(8+dx,7+dy,1,1)}
 if(current==='attack'&&f<5){const pos=[[10,12],[10,10],[10,6],[9,1],[13,7]][f];pc.fillStyle=palette.o;pc.fillRect(pos[0]-1,pos[1]+1,4,2);pc.fillStyle=palette.c;pc.fillRect(pos[0]-1,pos[1]+1,1,1);pc.fillStyle=palette.r;pc.fillRect(pos[0],pos[1],2,2);pc.fillStyle=palette.q;pc.fillRect(pos[0],pos[1],1,1)}
}
function renderPixels(t){if(!previous)previous=t;if(!paused)elapsed+=Math.min(t-previous,100)*speed;previous=t;const f=Math.floor(elapsed*fps[current]/1000)%6;pixelFrame(f);ctx.clearRect(0,0,240,240);ctx.imageSmoothingEnabled=false;ctx.drawImage(pixel,0,0,16,16,24,24,192,192);requestAnimationFrame(renderPixels)}
requestAnimationFrame(renderPixels);
