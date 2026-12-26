/* Selector autocontenido, sin estado global mutable ni llamadas al SDK.
   Se integra en los puntos de carga de texturas de botones del juego. */
typedef unsigned int u32;
typedef unsigned char u8;
typedef struct { unsigned short x; u8 y; signed char kind; } Glyph;
typedef struct { u32 packed,raw,check; unsigned short width,count; Glyph ops[2]; } Job;
static const Job jobs[]={
#include "rt_data.h"
};
static int abs_i(int i){return i<0?-i:i;}
static int max_i(int i,int j){return i>j?i:j;}
static int sat(int n){return n<0?0:n>8?8:n;}
static void paint(u8 *q, int r,int g,int b){
 q[0]=r;q[1]=g;q[2]=b;
}
/* Teclas monocromas del HUD. Conserva el alfa original y el bisel del botón. */
static void icon(u8 *pix, int width, int x0,int y0,int s){
 int r=s?abs_i(s):10;
 int width8=s?(r*3+1):31;
 for(int y=-r-1;y<=r;y++)for(int x=-r-1;x<=r;x++){
  int dx=abs_i(8*x+4),dy=abs_i(8*y+4);
  int pos=max_i(dx,dy);
  int dist=s>=0?abs_i(pos-(8*r-width8/2)):abs_i(dx-dy);
  int a=s>=0?sat(4+width8/2-dist):sat(4+width8*3/4-dist);
  if(s<0 && pos>=r*8)a=0;
  u8 *q=pix+4*(width*(y0+y)+x0+x);
  if(s){
   int shade=47-((x+y)*3)/2;
   int t=(shade*(8-a)+202*a+4)>>3;
   paint(q,t,t+1,t+4);
  }else{
   int t=((218+y/2)*(8-a)+74*a+4)>>3;
   paint(q,t,t,t);
  }
 }
}
/* Ajusta la indicación del mando y su línea de llamada en el manual. */
static void controller(u8 *pix,int which){
 int reload=which==21;
 int x0=which==20?204:212;
 int y0=which==22?144:136;
 int line=reload?205:(which==20?224:232);
 int sx=x0+(reload?9:0),sy=y0+(reload?9:0);
 for(int y=y0-10;y<=y0+19;y++)for(int x=x0-9;x<=x0+22;x++){
  u8 *q=pix+4*(640*y+x);
  if(q[0]>q[1]+18){
   int t=q[1]+(q[1]>>2);
   if(t<37)t=37;
   paint(q,t,t,t+3);
  }
  int dx=x-sx,dy=y-sy;
  int r2=dx*dx+dy*dy;
  int connector=(x==line&&y>=sy)
     || (y==sy&&(reload?(x>=line&&x<sx):(x>sx&&x<=line)));
  if(r2<42){
   int side=max_i(abs_i(dx),abs_i(dy));
   int bright=reload?(side<=3&&abs_i(abs_i(dx)-abs_i(dy))<=1):side==3;
   if(bright) paint(q,255,242,235);
   else paint(q,109-dy*3,27-dy,37-dy);
  }else if(r2<65||connector)paint(q,237,32,49);
  else if(r2<76)paint(q,(q[0]+217)>>1,(q[1]+28)>>1,(q[2]+37)>>1);
 }
}
void draw_controls(const u32 *record,u8 *pix,u32 n){
 if(!record||!pix||record[3]!=1||record[4]!=n||((u32)pix&3))return;
 u32 l=record[2];
 for(unsigned i=0;i<sizeof(jobs)/sizeof(jobs[0]);i++){
  const Job *j=jobs+i;
  if(j->packed>l)return;
  if(j->packed!=l || j->raw!=n)continue;
  const u32 *p=(const u32 *)pix;
  u32 hash=2166136261u;
  for(unsigned k=0;k<n/4;k++)hash=(hash^p[k])*16777619u;
  if(j->check!=hash)continue;
  for(unsigned k=0;k<j->count;k++){
   const Glyph *g=j->ops+k;
   int s=g->kind;
   if(s<20)icon(pix,j->width,g->x,g->y,s);
   else{
    if(s!=23)controller(pix,s);
    if(s==20)icon(pix,640,346,221,3);
    if(s==23)icon(pix,640,424,205,3);
   }
  }
  return;
 }
}
