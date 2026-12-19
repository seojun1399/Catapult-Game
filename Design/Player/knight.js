// Original human knight artwork, 24 by 32 actual pixels.
const palette={o:'#242738',n:'#35465c',b:'#526e8a',h:'#819bb1',w:'#c6dae1',s:'#9ab1c1',f:'#eac3a1',p:'#c68d7e',e:'#302d3b',c:'#3680ac',l:'#61acc8',d:'#215579',a:'#a87d54',t:'#dfb673',r:'#777d87',q:'#b5bec3'};
const art=[
'........................',
'..........oooo..........',
'.........onhhno.........',
'........onhwwhno........',
'.......onhwwwhhno.......',
'......onbhwshbbhno......',
'......obbhwshbbhbo......',
'.....onbbhwshbbbhno.....',
'.....obhwwwwwwwhhbo.....',
'.....obhnnnnnnnbhbo.....',
'.....oonofffffoono......',
'.....onofeffefonno......',
'......ooffffffooo.......',
'.......ofppppfo.........',
'......oooooooonoo.......',
'....oonhwnoonhwhno......',
'...onhwwhbbbnhwwhno.....',
'...obhhhnwhhnbhhhbno....',
'...onbbnwhwwhnnbbbno....',
'...oononhwwwhnonoobo....',
'...ohnonhhshhnoonhno....',
'...obbonnnbnnnoobbno....',
'....ooonaatanno.oo......',
'......onaatanno.........',
'......onbnonbno.........',
'......obhnonhbo.........',
'......onbnoobno.........',
'.....oonnnoonnno........',
'.....oananoanano........',
'.....ooooo.ooooo........',
'........................',
'........................'];
const pixel=document.createElement('canvas');pixel.width=24;pixel.height=32;const pc=pixel.getContext('2d');
function rect(x,y,w,h,c){pc.fillStyle=palette[c];pc.fillRect(x,y,w,h)}
function pixelFrame(f){pc.clearRect(0,0,24,32);const dy=current==='idle'?(f>=3?1:0):current==='run'?f%2:current==='jump'?[1,0,-2,-3,-1,1][f]:0;const dx=current==='hurt'?[0,-1,0,1,0,0][f]:0;
for(let y=0;y<32;y++)for(let x=0;x<24;x++){const col=palette[art[y][x]];if(col){pc.fillStyle=col;pc.fillRect(x+dx,y+dy,1,1)}}
// Blue tabard tail stays behind the body, with short silhouettes at the hip.
rect(4,23+dy,2,3,'d');rect(3,25+dy,2,2,'c');
if(current==='run'){pc.clearRect(5,25+dy,12,6);const a=[0,1,2,1,0,-1][f];rect(6+a,25+dy,4,3,'n');rect(6+a,26+dy,2,1,'h');rect(5+a,28+dy,5,2,'o');rect(6+a,28+dy,3,1,'a');rect(12-a,25+dy,4,3,'n');rect(13-a,26+dy,2,1,'h');rect(12-a,28+dy,5,2,'o');rect(13-a,28+dy,3,1,'a')}
if(current==='jump'&&f>0&&f<5){pc.clearRect(5,27+dy,13,5);rect(6,27+dy,4,2,'o');rect(12,27+dy,5,2,'o');rect(7,27+dy,2,1,'a');rect(13,27+dy,3,1,'a')}
if(current==='attack'&&f<5){const pos=[[16,23],[15,18],[14,8],[12,2],[19,13]][f];rect(pos[0]-2,pos[1]+3,3,3,'o');rect(pos[0]-1,pos[1]+3,2,2,'h');rect(pos[0]+3,pos[1]+2,3,3,'o');rect(pos[0]+3,pos[1]+2,2,2,'h');rect(pos[0],pos[1],4,5,'o');rect(pos[0]-1,pos[1]+1,6,3,'o');rect(pos[0],pos[1]+1,4,3,'r');rect(pos[0],pos[1]+1,3,1,'q')}
}
function renderKnight(t){if(!previous)previous=t;if(!paused)elapsed+=Math.min(t-previous,100)*speed;previous=t;const f=Math.floor(elapsed*fps[current]/1000)%6;pixelFrame(f);ctx.clearRect(0,0,240,240);ctx.imageSmoothingEnabled=false;ctx.drawImage(pixel,0,0,24,32,36,0,168,224);requestAnimationFrame(renderKnight)}requestAnimationFrame(renderKnight);
