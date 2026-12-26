/* Presentación exclusiva de la intro del estudio y de su selector.
   El hilo de presentación es dueño de los dos bloques de pantalla. */
#include <arm_neon.h>
#define CDRAM_RW 0x09408060u
#define PHY_NC_RW 0x0d808060u
#define MAIN_RW 0x0c20d060u
static int plane(volatile u32 **pixels,u32 *uid,u32 kind){
 if(*pixels)return 1;
 int id=mem_alloc("EC_opciones",kind,0x200000,0);
 if(id<0)return 0;
 void *p=0;
 if(mem_base(id,&p)<0 || !p){mem_free(id);return 0;}
 *pixels=p;*uid=(u32)id+1;return 1;
}
static void release_plane(volatile u32**p,u32*uid){
 if(*uid){int id=(int)(*uid-1);*p=0;*uid=0;mem_free(id);}
}
static void swap_planes(EC*s){
 volatile u32 *v=s->layer;s->layer=s->back;s->back=v;
 u32 n=s->video;s->video=s->other;s->other=n;
}
static int video_plane(volatile u32 **p,u32*uid){
 return plane(p,uid,CDRAM_RW)||plane(p,uid,PHY_NC_RW);
}
static int submit(const Frame*f){
 __asm__ volatile ("dsb st" ::: "memory");
 return set_fb(f,1);
}
static u32 menu_key(const EC*s){
 return 1u+(s->edit|(s->row<<5)|(s->err<<8));
}
static void blit(volatile u32 *target,u32 pitch,const volatile u32 *source){
 for(int y=0;y<544;y++){
  u32 *out=(u32*)(target+y*pitch);
  const u32*in=(const u32*)(source+y*960);
  for(unsigned i=0;i<960;i+=16){
   uint32x4_t a=vld1q_u32(in+i),b=vld1q_u32(in+i+4);
   uint32x4_t c=vld1q_u32(in+i+8),d=vld1q_u32(in+i+12);
   vst1q_u32(out+i,a);vst1q_u32(out+i+4,b);vst1q_u32(out+i+8,c);vst1q_u32(out+i+12,d);
  }
 }
}
static void fade(volatile u32*dst,const u32*src,unsigned light){
 if(light>=256){blit(dst,960,src);return;}
 uint8x8_t factor=vdup_n_u8((u8)light);
 uint8x16_t alpha=vreinterpretq_u8_u32(vdupq_n_u32(0xff000000u));
 for(unsigned i=0;i<960u*544u;i+=4){
  uint8x16_t c=vld1q_u8((const u8*)(src+i));
  uint16x8_t lo=vmull_u8(vget_low_u8(c),factor);
  uint16x8_t hi=vmull_u8(vget_high_u8(c),factor);
  uint8x16_t result=vcombine_u8(vshrn_n_u16(lo,8),vshrn_n_u16(hi,8));
  vst1q_u8((u8*)(dst+i),vorrq_u8(result,alpha));
 }
}
/* El arranque no usa la cola de presentación del juego. En este camino
   esperamos la primera sincronización posterior a cada entrega. */
static int show_boot(EC*s,int staged){
 Frame next={24,s->back,960,0,960,544};
 if(!staged && submit(&next)>=0){
  swap_planes(s);
  s->presented=1;
  return vblank()>=0;
 }
 /* Si sólo existe una superficie física, el segundo bloque es un
    lienzo temporal. Copiamos la imagen completa al inicio del barrido. */
 if(vblank()<0)return 0;
 blit(s->layer,960,s->back);
 Frame active={24,s->layer,960,0,960,544};
 if(submit(&active)<0)return 0;
 s->presented=1;return 1;
}
__attribute__((noinline)) int intro(EC*s,int staged,u32*show,u32 prev){
 if(!texture(s,STUDIO))return 0;
 fade(s->back,s->canvas,0);
 if(!show_boot(s,staged))return 0;
 for(unsigned i=0;i<136;i++){
  u32 b=input();
  if(b&1)*show=1;
  if((b&~prev)&(CROSS|CIRCLE|8|0x8000))break;
  prev=b;
  if(i>=16 && i<120){if(vblank()<0)break;continue;}
  unsigned light=(i<16?i+1:135-i)*16;
  fade(s->back,s->canvas,light);
  if(!show_boot(s,staged))break;
 }
 return 1;
}
static int show_selector(EC*s,int staged){
 Frame f={24,s->back,960,0,960,544};
 menu(&f,s,1);
 return show_boot(s,staged);
}
int ec_boot(void){
 EC*s=ec_state();
 int known=load(s);u32 held=input(),show=!known || (held&1);
 if(video_plane(&s->layer,&s->video)){
  int staged=!video_plane(&s->back,&s->other);
  if(!staged || plane(&s->back,&s->other,MAIN_RW)){
   intro(s,staged,&show,held);
   if(show){
    s->has_scene=texture(s,SCENE);
    begin(s,input());
    if(show_selector(s,staged)){
     for(unsigned i=0;i<3600;i++){
      if(vblank()<0)break;
      u32 h=input(),old=s->last,prior=menu_key(s);
      if(step(s,h))break;
      if(h!=old)i=0;
      if(menu_key(s)!=prior && !show_selector(s,staged))break;
     }
    }
   }
   for(int i=0;i<32 && (input()&(CIRCLE|CROSS|0x8000|8));i++)vblank();
  }
  release_plane(&s->back,&s->other);
  if(!s->presented)release_plane(&s->layer,&s->video);
  unload(s);
  s->ui=0;s->msg=0;s->last=0;s->active=mode(s->prefs);
 }
 s->pad_mode=s->prefs&PS;
 s->launch=1;return original_boot();
}
