/* Ruta del menú dentro del juego. La cola de GXM ya espera al refresco.
   Nunca usamos como destino el último bloque presentado. */
static int options_frame(EC*s,const Frame *game,int sync){
 if(!s->tried){
  s->tried=1;
  s->has_scene=texture(s,SCENE);
  if(video_plane(&s->back,&s->other))video_plane(&s->layer,&s->video);
 }
 EC view;
 view.ready=s->ready;view.active=s->active;view.pad_mode=s->pad_mode;
 view.edit=s->edit;view.row=s->row;view.err=s->err;
 view.has_scene=s->has_scene;view.canvas=s->canvas;
 u32 key=menu_key(&view);
 s->seen=0;
 if(!s->back){
  menu(game,&view,0);
  return set_fb(game,sync);
 }
 Frame overlay={24,s->back,960,0,960,544};
 if(s->shown!=key)menu(&overlay,&view,0);
 if(!s->layer){
  /* Respaldo con una superficie: se conserva como caché sin enviarla a
     pantalla. El port aporta su propio búfer trasero en cada llamada. */
  s->shown=key;
  blit(game->base,game->pitch,s->back);
  return submit(game);
 }
 int dirty=s->shown!=key;
 if(!dirty)overlay.base=s->layer;
 int rc=submit(&overlay);
 if(rc>=0){
  if(dirty){swap_planes(s);s->shown=key;}
  return rc;
 }
 blit(game->base,game->pitch,overlay.base);
 return submit(game);
}
int ec_frame(Frame*f,int sync){
 EC*s=ec_state();
 if(f && f->base && f->width==960 && f->height==544 && f->pitch>=960 && f->fmt==0 && s->launch){
  if(s->ui)return options_frame(s,f,sync);
  s->tried=0;s->shown=0;
  unload(s);
  if(s->ttl){s->ttl--;hint(f,s);}
  int rc=set_fb(f,sync);
  if(rc>=0 && (s->video||s->other) && ++s->seen>=3){
   release_plane(&s->back,&s->other);
   release_plane(&s->layer,&s->video);
   s->seen=0;s->presented=0;
  }
  return rc;
 }
 return set_fb(f,sync);
}
