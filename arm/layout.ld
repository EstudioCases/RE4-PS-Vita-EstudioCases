ENTRY(ec_state)
raw_open_io = 0x9df0a0;
raw_close_io = 0x9df260;
raw_write_io = 0x9df290;
raw_read_io = 0x9df280;
raw_seek_io = 0x9df080;
raw_pad_peek = 0x9df320;
raw_set_fb = 0x9dee40;
raw_vblank = 0x9dee50;
raw_mem_alloc = 0x9df2c0;
raw_mem_free = 0x9df2e0;
raw_mem_base = 0x9df300;
raw_original_boot = 0x32bc40;
raw_original_options = 0x7ecb0;
raw_original_scan = 0x32867c;
raw_message_event = 0x47a6c;
raw_message_room = 0x4790c;
raw_message_area = 0x1fadb4;
SECTIONS {
 . = 0xb7a000;
 .text : { *(.text.head) *(.text*) *(.rodata*) }
 .unexpected : { *(.bss*) *(.data*) *(.got*) }
 ASSERT(SIZEOF(.unexpected) == 0, "data outside R-X")
 /DISCARD/ : { *(.ARM.exidx*) *(.ARM.extab*) *(.comment*) *(.note*) }
 }
