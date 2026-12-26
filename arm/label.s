.syntax unified
.cpu cortex-a9
.thumb
.section .text
.balign 4
helper:
    push {r0,r1,r2,r5,r6,r7}
    ldrh r0,[r4,#2]
    ldrh r1,[r4,#12]
    orr.w r0,r0,r1,lsl #16
    adr r2,lookup
next:
    ldmia r2!,{r3,r5,r6,r7}
    cbz r3,done
    cmp r3,r0
    bne next
    /* Compare original words with this release before redirecting the label. */
    add r6,r2,r6
    mov r1,r4
1:
    ldrh r0,[r1],#2
    ldrh r3,[r6],#2
    cmp r0,r3
    bne done
    subs r7,#1
    bne 1b
    add r4,r2,r5
done:
    pop {r0,r1,r2,r5,r6,r7}
    .space 6 @ Instrucciones del VPK local. Véase Boot.cs.
return_site:
    .word 0
.balign 4
lookup:
