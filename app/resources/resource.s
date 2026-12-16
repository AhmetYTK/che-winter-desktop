.section .rsrc,"dr"
.p2align 2
resbase:
.long 0,0
.short 0,0,0,2
.long 3, (icons-resbase)|0x80000000
.long 14, (groups-resbase)|0x80000000
icons:
.long 0,0
.short 0,0,0,7
.long 1, (lang1-resbase)|0x80000000
.long 2, (lang2-resbase)|0x80000000
.long 3, (lang3-resbase)|0x80000000
.long 4, (lang4-resbase)|0x80000000
.long 5, (lang5-resbase)|0x80000000
.long 6, (lang6-resbase)|0x80000000
.long 7, (lang7-resbase)|0x80000000
groups:
.long 0,0
.short 0,0,0,1
.long 1, (langgroup-resbase)|0x80000000
lang1:
.long 0,0
.short 0,0,0,1
.long 1033, entry1-resbase
lang2:
.long 0,0
.short 0,0,0,1
.long 1033, entry2-resbase
lang3:
.long 0,0
.short 0,0,0,1
.long 1033, entry3-resbase
lang4:
.long 0,0
.short 0,0,0,1
.long 1033, entry4-resbase
lang5:
.long 0,0
.short 0,0,0,1
.long 1033, entry5-resbase
lang6:
.long 0,0
.short 0,0,0,1
.long 1033, entry6-resbase
lang7:
.long 0,0
.short 0,0,0,1
.long 1033, entry7-resbase
langgroup:
.long 0,0
.short 0,0,0,1
.long 1033, entrygroup-resbase
entry1:
.rva data1
.long end1-data1,0,0
entry2:
.rva data2
.long end2-data2,0,0
entry3:
.rva data3
.long end3-data3,0,0
entry4:
.rva data4
.long end4-data4,0,0
entry5:
.rva data5
.long end5-data5,0,0
entry6:
.rva data6
.long end6-data6,0,0
entry7:
.rva data7
.long end7-data7,0,0
entrygroup:
.rva datagroup
.long endgroup-datagroup,0,0
.p2align 2
data1:
.incbin "icon1.bin"
end1:
.p2align 2
data2:
.incbin "icon2.bin"
end2:
.p2align 2
data3:
.incbin "icon3.bin"
end3:
.p2align 2
data4:
.incbin "icon4.bin"
end4:
.p2align 2
data5:
.incbin "icon5.bin"
end5:
.p2align 2
data6:
.incbin "icon6.bin"
end6:
.p2align 2
data7:
.incbin "icon7.bin"
end7:
.p2align 2
datagroup:
.incbin "group.bin"
endgroup:
