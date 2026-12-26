/* Las texturas de la versión de Vita se componen a 960×544. */
#include "face.h"
#define TEXSIZE (960u*544u*4u)
#define STUDIO "app0:ecases/estudio.tex"
#define SCENE "app0:ecases/escena.tex"
#define PS 24u
#define CORE 16u
#define JAP 8u
#define INK 0xff161111u
#define IVORY 0xffc7d9e8u
#define WHITE 0xffd7ecfbu
#define LIT 0xff49eaffu
#define PALE 0xff9eb8cdu
#define SAND 0xff789fcdu
#define DARKGRAY 0xff686568u
static int changed(EC*s,u32 ed){
 return mode(ed)!=s->active || (ed&PS)!=s->pad_mode;
}
static void box(const Frame*f,int x,int y,int w,int h,u32 c){
 for(int i=y;i<y+h;i++){
  volatile u32 *p=f->base+i*f->pitch+x;
  for(int j=0;j<w;j++)*p++=c;
 }
}
static u32 mul(u32 p,u32 a){
 return (((((p&0xff00ffu)*a)>>8)&0xff00ffu) | ((((p&0xff00u)*a)>>8)&0xff00u));
}
static u32 tint(u32 bg,u32 ink,u32 al){
 return 0xff000000u| (mul(bg,256u-al)+mul(ink,al));
}
/* Los pares son la luz de la tinta y la transparencia del fondo.
   Así se conserva la sombra del propio archivo common_p.fnt. */
static u32 texel(const Face*g,u32 x,u32 y){
 static const u32 table[16]={256,256,220,184,147,111,74,0,0,51u<<16,102u<<16,136u<<16,187u<<16,221u<<16,238u<<16,256u<<16};
 if(x>=g->w||y>=g->h)return 256;
 u32 n=x+g->w*y;
 return table[(texels[g->off+(n>>1)]>>((n&1)*4))&15];
}
static u32 symbol(const char**str){
 u32 k=(u8)*(*str)++;
 if(k==195){
  u32 a=(u8)**str;if(a)(*str)++;
  switch(a){
   case 161:return 128;case 169:return 129;case 173:return 130;case 179:return 131;case 186:return 132;
   case 129:return 133;case 137:return 134;case 141:return 135;case 147:return 136;case 154:return 137;
   case 177:return 138;case 145:return 139;case 188:return 140;case 156:return 141;
  }
 }
 if(k==1)return '*';
 return k<160?k:32;
}
static int advance(u32 k){return k==' '?9:face[k].adv-1;}
#define FMT(w,h) w,h,((65536+(w)/2)/(w)),((65536+(h)/2)/(h))
#define LINE FMT(234,275)
#define FONT FMT(269,314)
#define HELP FMT(224,263)
static int type(const Frame*f,const char*txt,int x,int y,u32 color,int center,int sx,int sy,int ix,int iy){
 int width=0;const char*t=txt;
 while(*t){u32 k=symbol(&t);width+=advance(k);}
 width=(width*sx+128)>>8;
 int base=x-(center?(width>>1):0),off=0;
 while(*txt){
  u32 k=symbol(&txt);
  const Face*g=face+k;
  int ox=base+(((off+g->dx)*sx+128)>>8);
  int oy=y+(((g->top-17)*sy+128)>>8);
  off+=advance(k);if(!g->w)continue;
  for(int r=-1,v=iy/2-128-iy;v<(g->h<<8);r++,v+=iy){
   if((u32)(oy+r)>=544)continue;
   int j=v>>8;u32 fy=(v&255)>>4;
   for(int c=-1,u=ix/2-128-ix;u<(g->w<<8);c++,u+=ix){
    if((u32)(ox+c)>=960)continue;
    int i=u>>8;u32 fx=(u&255)>>4;
    u32 t0=texel(g,i,j)*(16-fx)+texel(g,i+1,j)*fx;
    u32 t1=texel(g,i,j+1)*(16-fx)+texel(g,i+1,j+1)*fx;
    u32 col=(((t0>>4)&0x0fff0fffu)*(16-fy)+((t1>>4)&0x0fff0fffu)*fy);
    u32 light=col>>20,remain=(col&65535)>>4;
    if(remain>=256)continue;
    volatile u32*p=f->base+(oy+r)*f->pitch+ox+c;
    *p=0xff000000u|(mul(*p,remain)+mul(color,light));
   }
  }
 }
 return width;
}
static int texture(EC*s,const char*path){
 if(!s->canvas){
  int id=mem_alloc("EC_lienzo",0x0c20d060,0x200000,0);
  if(id<0)return 0;
  void*ptr=0;
  if(mem_base(id,&ptr)<0||!ptr){mem_free(id);return 0;}
  s->canvas=ptr;s->handle=(u32)id+1;
 }
 int fd=open_io(path,1,0);if(fd<0)return 0;
 int ok=read_io(fd,s->canvas,TEXSIZE)==TEXSIZE;
 close_io(fd);return ok;
}
static void unload(EC*s){
 if(s->handle){
  int id=(int)(s->handle-1);s->handle=0;s->canvas=0;s->has_scene=0;mem_free(id);
 }
}
static void paint(const Frame*f,EC*s){
 if(!s->has_scene||!s->canvas){
  box(f,0,0,960,544,0xff0e0a1au);
  type(f,"OPCIONES",610,67,0xff6457beu,1,FMT(420,478));
 }else{
  const u32*src=s->canvas;
  for(u32 j=0;j<544;j++){
   volatile u32*dst=f->base+j*f->pitch;
   for(u32 i=0;i<960;i+=4){dst[i]=src[i];dst[i+1]=src[i+1];dst[i+2]=src[i+2];dst[i+3]=src[i+3];}
   src+=960;
  }
 }
}
static void pointer(const Frame*f,int x,int y,int sign,u32 col){
 for(int i=0;i<10;i++){
  int w=12-(i*11>>3);
  for(int j=0;j<w;j++){
   volatile u32 *p=f->base+(y+i)*f->pitch+x+sign*j,*q=f->base+(y-i)*f->pitch+x+sign*j;
   *p=*q=col;
  }
 }
}
static void tip(const Frame*f,EC*s,int boot){
 u32 val=s->edit;
 int pad=s->row==3;
 const char*a=0,*b=0;
 if(s->err)a="No se ha podido guardar. Comprueba el espacio libre.";
 else if(!s->ready)a="Falta eces.pak o la versión no coincide.";
 else if(s->row==0){
  a=val&A?"Voces en castellano de Estudio Cases.":"Voces originales en inglés.";
  if(boot)b="Para volver a este menú, pulsa L + R en Opciones.";
  else b="El idioma de los textos se elige por separado.";
 }
 else if(s->row==1)a=val&Z?"Los ganados usan las voces de Estudio Cases.":"Los ganados conservan sus voces originales.";
 else if(s->row==2)a=val&SUB?"Muestra los subtítulos de diálogos y escenas.":"Oculta los subtítulos. La radio conserva el texto.";
 else if(val&CORE)a="Usa el esquema elegido en Configuración del mando.";
 else if(val&JAP){
  a="@ Acción y disparo     # Correr y recargar     % Ashley";
  b="$ Inventario     SELECT Mapa     START Opciones";
 }else{
  a="$ Acción y disparo     # Correr y recargar     @ Ashley";
  b="% Mapa     START Inventario     SELECT Opciones";
 }
 int wait=!boot && changed(s,val) && !s->err;
 if(wait)b="Guarda la partida y vuelve a abrir el juego para aplicar los cambios.";
 type(f,a,480,b?423:440,WHITE,1,LINE);
 if(b)type(f,b,480,455,wait?LIT:pad?IVORY:PALE,1,FMT(214,248));
}
static void menu(const Frame*f,EC*s,int boot){
 u32 ed=s->edit;int es=ed&A;
 paint(f,s);
 for(u32 j=0;j<4;j++){
  int y=155+64*j,sel=s->row==j;
  int disabled=(j==1&&!es)||(j==0&&!s->ready);
  const char*key=j==0?"AUDIO":j==1?"ZOMBIS":j==2?"SUBTÍTULOS":"MANDO";
  const char*val=j==0?(es?"CASTELLANO":"INGLÉS"):j==1?(!es?"--":(ed&Z)?"DOBLADOS":"ORIGINALES"):j==2?(ed&SUB?"ACTIVADOS":"DESACTIVADOS"):(ed&CORE?"DEL JUEGO":ed&JAP?"JAPONÉS":"PS3");
  if(sel){
   for(int k=-24;k<=24;k++){
    volatile u32*p=f->base+(y+k)*f->pitch;
    for(int col=285;col<938;col++){
     int ramp=col-285;if(ramp>938-col)ramp=938-col;if(ramp>96)ramp=96;
     p[col]=tint(p[col],0xff153973u,(ramp*(625-k*k))>>9);
    }
   }
   pointer(f,304,y,1,LIT);
   pointer(f,596,y,-1,LIT);pointer(f,874,y,1,LIT);
  }
  u32 color=disabled?DARKGRAY:sel?LIT:IVORY;
  type(f,key,335,y,color,0,FONT);
  int width=type(f,val,735,y,disabled||sel?color:WHITE,1,FONT);
  if(sel)box(f,735-width/2,y+17,width,2,0xff659ac7u);
 }
 tip(f,s,boot);
 type(f,boot?"# Guardar y jugar":"# Guardar",184,510,IVORY,1,HELP);
 type(f,"~ & Cambiar",488,510,IVORY,1,HELP);
 type(f,boot?"@ Continuar":"@ Volver",796,510,IVORY,1,HELP);
}
static void hint(const Frame*f,EC*s){
 const char*msg;
 box(f,50,497,860,38,INK);
 if(s->pad_notice){
  s->pad_notice--;
  msg="Para usar este mando, pulsa L + R y elige Del juego.";
 }else if(s->msg){
  s->msg--;
  msg=changed(s,s->prefs)?"Guardado. Vuelve a abrir el juego para aplicar los cambios.":"Opciones guardadas.";
 }else msg="L + R    Voces, subtítulos y mando";
 type(f,msg,480,516,LIT,1,HELP);
}
