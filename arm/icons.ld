ENTRY(padLoad)
game_fetch = 0x2906e1;
SECTIONS {
 . = 0xb86000;
 .text : { KEEP(*(.entry)) *(.text*) *(.rodata*) }
 /DISCARD/ : { *(.comment*) *(.ARM.exidx*) *(.ARM.extab*) *(.note*) }
}
