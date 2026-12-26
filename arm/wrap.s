.syntax unified
.section .entry,"ax",%progbits
.thumb
.thumb_func
.global padLoad
padLoad:
 push {r4,r5,r6,lr}
 mov r4,r0
 mov r5,r1
 mov r6,r2
 @ bl 0x2906e0, en Thumb desde 0xb86008.
 .inst.w 0xf70adb6a
 cbz r0,1f
 mov r0,r4
 mov r1,r5
 mov r2,r6
 bl draw_controls
 movs r0,#1
1:
 pop {r4,r5,r6,pc}
