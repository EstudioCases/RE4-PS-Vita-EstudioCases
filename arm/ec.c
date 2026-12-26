/* Extensión local de opciones para RE4GC0001 7c3ad2fe. Interfaz nativa sin libc. */
typedef unsigned int u32;
typedef unsigned char u8;
typedef unsigned short u16;
typedef unsigned long long u64;
typedef struct { u32 size; volatile u32 *base; u32 pitch,fmt,width,height; } Frame;
typedef struct {u64 ts;u32 btn;u8 pad[20];} Pad;
typedef struct {
 u32 off, ready, active, prefs, ui, last, edit, row, ttl, cooldown, msg, count, launch, video, seen, err;
 volatile u32 *layer;
 u32 shown, tried, pad_mode, pad_notice;
 u32 *canvas;
 u32 handle, has_scene;
 volatile u32 *back;
 u32 other, presented;
} EC;
_Static_assert(sizeof(EC)<=112,"EC layout");
_Static_assert(__builtin_offsetof(EC,pad_mode)==76,"pad_mode");
extern EC *ec_state(void);
extern int open_io(const char *,int,int);
extern int close_io(int);
extern int write_io(int,const void *,unsigned);
extern int read_io(int,void *,unsigned);
extern long long seek_io(int,long long,int);
extern int io_sync(int,int);
extern int pad_peek(int,Pad*,int);
extern int set_fb(const Frame*,int);
extern int vblank(void);
extern int mem_alloc(const char*,u32,u32,void*);
extern int mem_base(int,void**);
extern int mem_free(int);
extern int original_boot(void);
extern int original_options(u32,u32,u32,u32);
#include "datos.h"
#define PREF_FILE "ux0:data/re4gc/estudiocases.cfg"
#define EC_FILE "ux0:data/re4gc/eces.pak"
#define BASE "ux0:data/re4gc/data.pak"
#define A 1
#define Z 2
#define SUB 4
#define LR 0x300u
#define CIRCLE 0x2000u
#define CROSS 0x4000u
static u32 mode(u32 v){return v&A?((v&Z)?1:2):0;}
static int eq(const char *a,const char*b){while(*a&&*b&&*a==*b){a++;b++;}return *a==*b;}
static u32 hash(const u8 *d,u32 n){u32 x=2166136261U;for(;n;n--)x=(x^*d++)*16777619u;return x;}
static int available(void){
 u32 h[4];int fd=open_io(EC_FILE,1,0);if(fd<0)return 0;
 int ok=read_io(fd,h,16)==16 && h[0]==0x50344552u && h[1]==2 && h[2]==1889 && h[3]==31113 && (u64)seek_io(fd,0,2)==EC_SIZE;
 close_io(fd);return ok;
}
static int load(EC*s){
 u32 buf[3]; int fd=open_io(PREF_FILE,1,0), ok=0;
 s->ready=available();s->prefs=s->ready?7:4;
 if(fd>=0){
  int valid=read_io(fd,buf,12)==12 && buf[2]==~buf[1];close_io(fd);
  if(valid && buf[0]==0x31434552 && buf[1]<8)s->prefs=buf[1];
  ok=valid && buf[0]==0x32434552 && buf[1]<24;
 }
 if(ok)s->prefs=buf[1];
 if(!s->ready)s->prefs&=~A;
 s->edit=s->prefs;s->active=mode(s->prefs);s->off=!(s->prefs&SUB);return ok;
}
static int save(EC*s){
 u32 b[3]={0x32434552,s->edit,~s->edit};
 int fd=open_io(PREF_FILE,0x602,0777);
 if(fd<0)return 0;
 int ok=write_io(fd,b,12)==12;
 if(close_io(fd)<0)ok=0;
 if(ok){s->prefs=s->edit;s->off=!(s->prefs&SUB);}
 return ok;
}
static u32 input(void){
 Pad p;
 return pad_peek(0,&p,1)>0 ? p.btn & 0x0000ffff : 0;
}
#include "interfaz.h"
static void begin(EC*s,u32 held){
 s->edit=s->prefs;s->last=held;s->row=s->ready?0:2;s->ui=1;s->err=0;
}
static int step(EC*s,u32 raw){
 u32 key=raw&~s->last;s->last=raw;
 if(key&CIRCLE){s->edit=s->prefs;return 1;}
 if(key&CROSS){
  if(save(s)){s->msg=135;return 1;}
  s->err=1;return 0;
 }
 if(key&(0x10|0x40)){
  do{
   if(key&0x10)s->row=s->row?s->row-1:3;
   else s->row=s->row==3?0:s->row+1;
  }while((s->row==1&&!(s->edit&A))||(s->row==0&&!s->ready));
 }
 if(key&(0x80|0x20)){
  if((s->row==0&&s->ready)|| (s->row==1&&(s->edit&A)) || s->row==2)s->edit^=1u<<s->row;
  else if(s->row==3){
   u32 q=s->edit&PS;
   if(key&0x20)q=q==CORE?0:q+8;
   else q=q==0?CORE:q-8;
   s->edit=(s->edit&7)|q;
  }
 }
 return 0;
}
#include "boot_scene.h"
int ec_options(u32 a,u32 b,u32 c,u32 d){
 EC*s=ec_state();
 u32 raw=input();
 s->ttl=5;
 if(s->cooldown){
  if(!(raw&(LR|CROSS|CIRCLE|0xf0)))s->cooldown--;
  return 0;
 }
 if(s->ui){
  if(step(s,raw)){s->ui=0;s->cooldown=3;}
  return 0;
 }
 if((raw&LR)==LR){
  s->pad_notice=0;
  begin(s,raw);return 0;
 }
 return original_options(a,b,c,d);
}
#include "frame.h"
/* El port construye la ruta en el búfer re4_dvd. Se conserva data.pak para inglés. */
int ec_open(char*name,int flags,int perm){
 EC*s=ec_state();
 if(s->active&&s->ready&&name&&eq(name,BASE)){
  int fd=open_io(EC_FILE,flags,perm);
  if(fd>=0){
   name[15]='e';name[16]='c';name[17]='e';name[18]='s';
   return fd;
  }
  s->active=0;s->ready=0;
 }
 return open_io(name,flags,perm);
}
int ec_lang(char*name,int flags,int perm){
 EC*s=ec_state();
 if(s->active&&s->ready && (eq(name,"ux0:data/re4gc/langs/chs/lang.pak")||
     eq(name,"ux0:data/re4gc/langs/cht/lang.pak")||eq(name,"ux0:data/re4gc/langs/jpn/lang.pak"))){
   char *p=name+sizeof("ux0:data/re4gc/langs/chs/")-1;
   p[0]='e';p[1]='c';p[2]='e';p[3]='s';
   int fd=open_io(name,flags,perm);
   if(fd>=0)return fd;
   p[0]='l';p[1]='a';p[2]='n';p[3]='g';
 }
 return open_io(name,flags,perm);
}
extern int original_scan(const char*,u32,u32,u32);
int ec_scan(const char*name,u32 b,u32 c,u32 d){
 if(ec_state()->active && eq(name,"ux0:data/re4gc/langs/rus/audio")) return 0;
 return original_scan(name,b,c,d);
}
int ec_index(int fd,u8 *table,u32 size){
 int n=read_io(fd,table,size);
 if(n==(int)size && size==76449 && ec_state()->active==2 && hash(table,size)==EC_FNV){
  for(u32 j=0;j<EC_N;j++){
   u32 *q=(u32*)(table+alternate[j][0]*24u);
   q[2]=alternate[j][2];q[4]=alternate[j][1];q[5]=0;
  }
 }
 return n;
}
