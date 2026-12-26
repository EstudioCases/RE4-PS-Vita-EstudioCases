.syntax unified
.arch armv7-a
.thumb
.section .text.head,"ax",%progbits
.align 2
.global ec_state,ec_pointer,ec_caption,ec_room,ec_area
.thumb_func
ec_state:
 ldr r0, ec_pointer
 bx lr
.thumb_func
ec_caption:
 ldr.w ip, ec_pointer
 ldr.w ip, [ip]
 cmp.w ip,#0
 it ne
 movne.w r2,#0x400
 b.w message_event
.thumb_func
ec_room:
 ldr.w ip, ec_pointer
 ldr.w ip, [ip]
 cmp.w ip,#0
 it ne
 movne.w r3,#0x400
 b.w message_room
.thumb_func
ec_area:
 ldr.w ip, ec_pointer
 ldr.w ip, [ip]
 cmp.w ip,#0
 itt ne
 movne.w ip,#0x400
 strne.w ip,[sp]
 b.w message_area
.align 2
ec_pointer:
 .word 0x82a01e90

.thumb

.align 2
.global profile_cfg,profile_cfg_end
.thumb_func
profile_cfg:
 .space 4 @ Instrucción del VPK local. Véase Boot.cs.

 push {r0,r1}
 ldr.w r0,ec_pointer
 ldr r1,[r0,#0x4c]
 tst.w r1,#16
 bne 1f
 ubfx lr,r1,#3,#1
 eor.w lr,lr,#1
1:
 pop {r0,r1}
.thumb_func
profile_cfg_end:
 nop.w

.align 2
.global profile_early,profile_early_end
.thumb_func
profile_early:
 .space 4 @ Instrucción del VPK local. Véase Boot.cs.

 push {r0,r1}
 ldr.w r0,ec_pointer
 ldr r1,[r0,#0x4c]
 tst.w r1,#16
 bne 1f
 ubfx lr,r1,#3,#1
 eor.w lr,lr,#1
 str.w lr,[r3]
1:
 pop {r0,r1}
.thumb_func
profile_early_end:
 nop.w

.align 2
.global native_select,native_select_end
.thumb_func
native_select:

 push {r0,r2}
 ldr.w r0,ec_pointer
 ldr r2,[r0,#0x4c]
 tst.w r2,#16
 itt eq
 moveq r2,#150
 streq r2,[r0,#0x50]
 pop {r0,r2}
 .space 4 @ Instrucción del VPK local. Véase Boot.cs.
.thumb_func
native_select_end:
 nop.w

.align 2
.global native_scroll,native_scroll_end
.thumb_func
native_scroll:

 push {r0,r2}
 ldr.w r0,ec_pointer
 ldr r2,[r0,#0x4c]
 tst.w r2,#16
 itt eq
 moveq r2,#150
 streq r2,[r0,#0x50]
 pop {r0,r2}
 .space 4 @ Instrucción del VPK local. Véase Boot.cs.
.thumb_func
native_scroll_end:
 nop.w

.arm
.align 2
.global open_io
.type open_io, %function
open_io:
 b raw_open_io

.arm
.align 2
.global close_io
.type close_io, %function
close_io:
 b raw_close_io

.arm
.align 2
.global write_io
.type write_io, %function
write_io:
 b raw_write_io

.arm
.align 2
.global read_io
.type read_io, %function
read_io:
 b raw_read_io

.arm
.align 2
.global seek_io
.type seek_io, %function
seek_io:
 b raw_seek_io

.arm
.align 2
.global pad_peek
.type pad_peek, %function
pad_peek:
 b raw_pad_peek

.arm
.align 2
.global set_fb
.type set_fb, %function
set_fb:
 b raw_set_fb

.arm
.align 2
.global vblank
.type vblank, %function
vblank:
 b raw_vblank

.arm
.align 2
.global mem_alloc
.type mem_alloc, %function
mem_alloc:
 b raw_mem_alloc

.arm
.align 2
.global mem_free
.type mem_free, %function
mem_free:
 b raw_mem_free

.arm
.align 2
.global mem_base
.type mem_base, %function
mem_base:
 b raw_mem_base

.thumb
.align 2
.global original_boot
.thumb_func
original_boot:
 nop.w

.thumb
.align 2
.global original_options
.thumb_func
original_options:
 nop.w

.thumb
.align 2
.global original_scan
.thumb_func
original_scan:
 nop.w

.thumb
.align 2
.global message_event
.thumb_func
message_event:
 nop.w

.thumb
.align 2
.global message_room
.thumb_func
message_room:
 nop.w

.thumb
.align 2
.global message_area
.thumb_func
message_area:
 nop.w
