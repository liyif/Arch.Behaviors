; Assembly listing for method Arch.Behaviors.BehaviorRuntime:ForEach[System.__Canon](System.Action`1[System.__Canon]):Arch.Behaviors.BehaviorIterationReport:this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 7
; 9 inlinees with PGO data; 132 single block inlinees; 33 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rbx
       sub      rsp, 232
       vzeroupper 
       lea      rbp, [rsp+0x110]
       vxorps   xmm8, xmm8, xmm8
       vmovdqu32 zmmword ptr [rbp-0xC0], zmm8
       vmovdqu32 zmmword ptr [rbp-0x80], zmm8
       xor      eax, eax
       mov      dword ptr [rbp-0x40], eax
       mov      qword ptr [rbp-0x30], rsi
       mov      gword ptr [rbp-0xA0], rdi
       mov      qword ptr [rbp-0x38], rsi
       mov      gword ptr [rbp-0xA8], rdx
       mov      rcx, rdx
 
G_M000_IG02:                ;; offset=0x004D
       cmp      byte  ptr [rdi+0x69], 0
       jne      G_M000_IG91
       cmp      byte  ptr [rdi+0x68], 0
       jne      G_M000_IG92
       test     rcx, rcx
       je       G_M000_IG93
       xor      eax, eax
       mov      dword ptr [rbp-0x3C], eax
 
G_M000_IG03:                ;; offset=0x006F
       mov      gword ptr [rbp-0xB0], rax
       mov      rax, gword ptr [rdi+0x18]
       mov      rax, gword ptr [rax+0x30]
       mov      rax, gword ptr [rax+0x08]
       mov      esi, dword ptr [rax+0x10]
       mov      dword ptr [rbp-0x40], esi
       test     esi, esi
       je       G_M000_IG89
 
G_M000_IG04:                ;; offset=0x0090
       mov      rax, 0x7EEEBC401EF8
       mov      rbx, gword ptr [rax]
       mov      r15, rbx
       mov      r14d, esi
       mov      rax, 0x7EEEBC400380
       mov      r13, gword ptr [rax]
       lea      eax, [r14-0x01]
       or       eax, 15
       xor      r12d, r12d
       lzcnt    r12d, eax
       xor      r12d, 31
       add      r12d, -3
       mov      rdi, 0x7F0E4CAD64E8
       mov      rax, 0x7F0E4D4DCCA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      G_M000_IG94
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       je       G_M000_IG94
 
G_M000_IG05:                ;; offset=0x00F7
       mov      rdi, gword ptr [rax+0x10]
       test     rdi, rdi
       je       G_M000_IG96
       mov      eax, dword ptr [rdi+0x08]
       cmp      eax, r12d
       jbe      G_M000_IG96
       mov      eax, r12d
       shl      rax, 4
       mov      rcx, gword ptr [rdi+rax+0x10]
       test     rcx, rcx
       je       G_M000_IG96
       xor      rdx, rdx
       mov      gword ptr [rdi+rax+0x10], rdx
       cmp      byte  ptr [r13+0x9D], 0
       jne      G_M000_IG95
 
G_M000_IG06:                ;; offset=0x013A
       mov      gword ptr [rbp-0xB8], rcx
 
G_M000_IG07:                ;; offset=0x0141
       mov      rdi, gword ptr [rbp-0xA0]
       mov      rax, gword ptr [rdi+0x18]
       mov      rax, gword ptr [rax+0x30]
       mov      rax, gword ptr [rax+0x08]
       mov      rsi, gword ptr [rax+0x08]
       mov      ebx, dword ptr [rax+0x10]
       test     rsi, rsi
       je       G_M000_IG77
       mov      rax, 0x7F0DCF5DFDA8
       cmp      qword ptr [rsi], rax
       jne      G_M000_IG79
       cmp      dword ptr [rsi+0x08], ebx
       jb       G_M000_IG78
       add      rsi, 16
 
G_M000_IG08:                ;; offset=0x0184
       lea      rax, bword ptr [rcx+0x10]
       mov      edx, dword ptr [rcx+0x08]
       cmp      ebx, edx
       jg       G_M000_IG81
       mov      edx, ebx
       shl      rdx, 3
       cmp      rdx, 0x4000
       ja       G_M000_IG71
 
G_M000_IG09:                ;; offset=0x01A6
       mov      rdi, rax
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7f0e4cb034e0)], 0
       jne      G_M000_IG80
 
G_M000_IG10:                ;; offset=0x01BB
       xor      edi, edi
       mov      dword ptr [rbp-0x44], edi
       jmp      SHORT G_M000_IG14
       align    [0 bytes for IG34]
 
G_M000_IG11:                ;; offset=0x01C2
       mov      rdi, r15
       mov      rsi, r14
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG13
 
G_M000_IG12:                ;; offset=0x01D0
       call     G_M000_IG113
       nop      
 
G_M000_IG13:                ;; offset=0x01D6
       mov      edi, dword ptr [rbp-0x44]
       inc      edi
       mov      dword ptr [rbp-0x44], edi
 
G_M000_IG14:                ;; offset=0x01DE
       mov      esi, dword ptr [rbp-0x40]
       cmp      dword ptr [rbp-0x44], esi
       jge      G_M000_IG65
 
G_M000_IG15:                ;; offset=0x01EA
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       cmp      dword ptr [rbp-0x44], eax
       jae      G_M000_IG84
       mov      eax, dword ptr [rbp-0x44]
       mov      rbx, gword ptr [rdi+8*rax+0x10]
       cmp      dword ptr [rbx+0x40], 0
       je       SHORT G_M000_IG13
 
G_M000_IG16:                ;; offset=0x020B
       mov      rax, qword ptr [rbp-0x38]
       mov      rcx, qword ptr [rax+0x18]
       mov      rcx, qword ptr [rcx+0x10]
       test     rcx, rcx
       je       G_M000_IG72
 
G_M000_IG17:                ;; offset=0x0220
       mov      rsi, rcx
       lea      rcx, [rbp-0x58]
       lea      r8, [rbp-0x60]
       mov      rdi, gword ptr [rbp-0xA0]
       mov      rdx, rbx
       call     [Arch.Behaviors.BehaviorRuntime:TryBorrow[System.__Canon](Arch.Core.Archetype,byref,byref):bool:this]
       test     eax, eax
       je       G_M000_IG60
 
G_M000_IG18:                ;; offset=0x0243
       mov      rdi, gword ptr [rbp-0x58]
       mov      gword ptr [rbp-0x108], rdi
       mov      rdi, gword ptr [rbp-0x50]
       mov      gword ptr [rbp-0x110], rdi
 
G_M000_IG19:                ;; offset=0x0259
       mov      rax, qword ptr [rbp-0x38]
       mov      rdi, qword ptr [rax+0x18]
       mov      rdi, qword ptr [rdi+0x18]
       test     rdi, rdi
       je       G_M000_IG36
 
G_M000_IG20:                ;; offset=0x026E
       mov      rsi, qword ptr [rdi+0x18]
       mov      r15, qword ptr [rsi+0x10]
       test     r15, r15
       je       G_M000_IG37
 
G_M000_IG21:                ;; offset=0x027F
       mov      r14, gword ptr [rbp-0x50]
       cmp      byte  ptr [r14], r14b
       mov      rdi, qword ptr [r15+0x18]
       mov      rdi, qword ptr [rdi+0x10]
       test     rdi, rdi
       je       G_M000_IG38
 
G_M000_IG22:                ;; offset=0x0297
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      r13d, dword ptr [rax]
       cmp      byte  ptr [r14+0x6D], 0
       jne      G_M000_IG49
       cmp      byte  ptr [r14+0x6C], 0
       je       G_M000_IG50
       mov      rdi, gword ptr [r14+0x58]
       mov      rsi, gword ptr [rdi+0x38]
       cmp      dword ptr [rsi+0x08], r13d
       jbe      G_M000_IG51
       cmp      r13d, dword ptr [rsi+0x08]
       jae      G_M000_IG59
       mov      eax, r13d
       mov      esi, dword ptr [rsi+4*rax+0x10]
       test     esi, esi
       jl       G_M000_IG51
       mov      rdi, gword ptr [rdi+0x40]
       cmp      r13d, dword ptr [rdi+0x08]
       jae      G_M000_IG59
       mov      eax, r13d
       cmp      byte  ptr [rdi+rax+0x10], 0
       je       G_M000_IG51
       mov      rdi, gword ptr [r14+0x10]
       mov      eax, esi
       cmp      eax, dword ptr [rdi+0x08]
       jae      G_M000_IG59
       cmp      byte  ptr [rdi+rax+0x10], 0
       jne      G_M000_IG51
       mov      rdi, gword ptr [r14+0x08]
       cmp      esi, dword ptr [rdi+0x08]
       jae      G_M000_IG59
       mov      rsi, gword ptr [rdi+8*rsi+0x10]
 
G_M000_IG23:                ;; offset=0x0328
       test     rsi, rsi
       je       G_M000_IG52
       mov      rdi, qword ptr [r15+0x18]
       mov      rdi, qword ptr [rdi]
       mov      r14, rsi
       cmp      qword ptr [r14], rdi
       je       SHORT G_M000_IG25
 
G_M000_IG24:                ;; offset=0x0340
       call     CORINFO_HELP_CHKCASTANY
       mov      r14, rax
 
G_M000_IG25:                ;; offset=0x0348
       xor      r13d, r13d
       mov      rdi, 0x7F0DCF930750
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG48
 
G_M000_IG26:                ;; offset=0x0366
       mov      rdi, 0x7F0DCF91BA68
       cmp      qword ptr [r14], rdi
       jne      G_M000_IG48
 
G_M000_IG27:                ;; offset=0x0379
       mov      rdi, gword ptr [rbx+0x18]
       cmp      r13d, dword ptr [rdi+0x08]
       jge      G_M000_IG12
 
G_M000_IG28:                ;; offset=0x0387
       mov      r15, gword ptr [rbp-0x50]
       cmp      byte  ptr [r15+0x6D], 0
       jne      G_M000_IG57
       cmp      byte  ptr [r15+0x6C], 0
       je       G_M000_IG58
       mov      rdi, gword ptr [r15+0x60]
       mov      byte  ptr [rdi+0x30], 0
       mov      dword ptr [rdi+0x28], r13d
       xor      esi, esi
       mov      dword ptr [rdi+0x2C], esi
       mov      r12, gword ptr [rdi+0x20]
       mov      rax, gword ptr [r12+0x18]
       mov      rdx, gword ptr [rax+0x10]
       cmp      byte  ptr [rdx], dl
       mov      edi, r13d
       shl      rdi, 5
       lea      r12, bword ptr [rdx+rdi+0x10]
       mov      r8, gword ptr [r15+0x30]
 
G_M000_IG29:                ;; offset=0x03D1
       xor      eax, eax
       cmp      dword ptr [r8+0x08], 0
       jle      G_M000_IG32
 
G_M000_IG30:                ;; offset=0x03DE
       mov      dword ptr [rbp-0x78], eax
       mov      edi, eax
       mov      gword ptr [rbp-0xE0], r8
       mov      r9, gword ptr [r8+8*rdi+0x10]
       mov      rdi, 0x7F0DCF91BA68
       cmp      qword ptr [r9], rdi
       jne      G_M000_IG53
       mov      r10, gword ptr [r12+0x10]
       cmp      byte  ptr [r10], r10b
       mov      r11d, dword ptr [r10+0x14]
       mov      rdi, gword ptr [r12+0x08]
       cmp      byte  ptr [rdi], dil
       mov      esi, r11d
       mov      rsi, gword ptr [rdi+8*rsi+0x10]
       mov      rdx, gword ptr [r9+0x08]
       mov      gword ptr [rbp-0xF0], rdx
       mov      gword ptr [rbp-0xE8], r9
       lea      rdi, bword ptr [r9+0x18]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0xE8]
       lea      rdi, bword ptr [rax+0x20]
       mov      rsi, gword ptr [rbp-0xF0]
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG31:                ;; offset=0x0450
       mov      eax, dword ptr [rbp-0x78]
       inc      eax
       mov      rcx, gword ptr [rbp-0xE0]
       cmp      dword ptr [rcx+0x08], eax
       mov      r8, rcx
       jg       G_M000_IG30
 
G_M000_IG32:                ;; offset=0x0468
       mov      rax, gword ptr [r15+0x60]
       mov      byte  ptr [rax+0x30], 1
       mov      rax, gword ptr [rbx+0x18]
       mov      rdx, gword ptr [rax+0x10]
       cmp      byte  ptr [rdx], dl
       mov      edi, r13d
       shl      rdi, 5
       lea      r12, bword ptr [rdx+rdi+0x10]
       xor      r15d, r15d
       cmp      dword ptr [r12+0x18], 0
       jle      SHORT G_M000_IG35
 
G_M000_IG33:                ;; offset=0x0491
       mov      rdi, 0x7F0DCF930750
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG39
 
G_M000_IG34:                ;; offset=0x04AC
       mov      r8, gword ptr [rbp-0x50]
       mov      r8, gword ptr [r8+0x60]
       mov      dword ptr [r8+0x2C], r15d
       lea      r8, bword ptr [r14+0x18]
       mov      r9, gword ptr [r8]
       mov      r8, gword ptr [r8+0x08]
       mov      r8d, dword ptr [r8+0x2C]
       cmp      r8d, dword ptr [r9+0x08]
       jae      G_M000_IG59
       lea      r8, bword ptr [r9+4*r8+0x10]
       inc      dword ptr [r8]
       mov      r9d, dword ptr [rbp-0x3C]
       inc      r9d
       mov      dword ptr [rbp-0x3C], r9d
       inc      r15d
       cmp      r15d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG34
 
G_M000_IG35:                ;; offset=0x04EE
       inc      r13d
       jmp      G_M000_IG27
 
G_M000_IG36:                ;; offset=0x04F6
       mov      rdi, rax
       mov      rsi, 0x7F0DCF855DC8
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rdi, rax
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG20
       align    [0 bytes for IG39]
 
G_M000_IG37:                ;; offset=0x0515
       mov      rsi, 0x7F0DCF8568A8
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      r15, rax
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG21
 
G_M000_IG38:                ;; offset=0x0531
       mov      rdi, r15
       mov      rsi, 0x7F0DCF82F5F8
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rdi, rax
       jmp      G_M000_IG22
 
G_M000_IG39:                ;; offset=0x054C
       mov      r8, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [r8+0x60]
       mov      dword ptr [rdi+0x2C], r15d
       lea      r8, bword ptr [r14+0x18]
       mov      r9, gword ptr [r8]
       mov      rdi, gword ptr [r8+0x08]
       mov      r8d, dword ptr [rdi+0x2C]
       cmp      r8d, dword ptr [r9+0x08]
       jae      G_M000_IG59
       mov      edi, r8d
       lea      r8, bword ptr [r9+4*rdi+0x10]
       inc      dword ptr [r8]
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r15d
       cmp      r15d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG39
       jmp      G_M000_IG35
 
G_M000_IG40:                ;; offset=0x0593
       mov      r15, gword ptr [rbp-0x50]
       cmp      byte  ptr [r15+0x6D], 0
       jne      G_M000_IG57
       cmp      byte  ptr [r15+0x6C], 0
       je       G_M000_IG58
       mov      rdi, gword ptr [r15+0x60]
       mov      byte  ptr [rdi+0x30], 0
       mov      dword ptr [rdi+0x28], r13d
       xor      esi, esi
       mov      dword ptr [rdi+0x2C], esi
       mov      r12, gword ptr [rdi+0x20]
       mov      rax, gword ptr [r12+0x18]
       mov      rdx, gword ptr [rax+0x10]
       cmp      byte  ptr [rdx], dl
       mov      edi, r13d
       shl      rdi, 5
       lea      r12, bword ptr [rdx+rdi+0x10]
       mov      rdi, gword ptr [r15+0x30]
       mov      rax, rdi
 
G_M000_IG41:                ;; offset=0x05E0
       xor      edx, edx
       cmp      dword ptr [rax+0x08], 0
       jle      G_M000_IG44
 
G_M000_IG42:                ;; offset=0x05EC
       mov      dword ptr [rbp-0x78], edx
       mov      edi, edx
       mov      gword ptr [rbp-0xE0], rax
       mov      r9, gword ptr [rax+8*rdi+0x10]
       mov      r8, r9
       mov      rdi, 0x7F0DCF91BA68
       cmp      qword ptr [r8], rdi
       jne      G_M000_IG54
       mov      r10, gword ptr [r12+0x10]
       cmp      byte  ptr [r10], r10b
       mov      r11d, dword ptr [r10+0x14]
       mov      rdi, gword ptr [r12+0x08]
       cmp      byte  ptr [rdi], dil
       mov      esi, r11d
       mov      rsi, gword ptr [rdi+8*rsi+0x10]
       mov      rdi, gword ptr [r8+0x08]
       mov      gword ptr [rbp-0xF0], rdi
       mov      gword ptr [rbp-0xE8], r8
       lea      rdi, bword ptr [r8+0x18]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0xE8]
       lea      rdi, bword ptr [rax+0x20]
       mov      rsi, gword ptr [rbp-0xF0]
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG43:                ;; offset=0x0661
       mov      edi, dword ptr [rbp-0x78]
       inc      edi
       mov      r11, gword ptr [rbp-0xE0]
       cmp      dword ptr [r11+0x08], edi
       mov      rax, r11
       mov      edx, edi
       jg       G_M000_IG42
 
G_M000_IG44:                ;; offset=0x067C
       mov      rdi, gword ptr [r15+0x60]
       mov      byte  ptr [rdi+0x30], 1
       mov      rax, gword ptr [rbx+0x18]
       mov      rdx, gword ptr [rax+0x10]
       cmp      byte  ptr [rdx], dl
       mov      edi, r13d
       shl      rdi, 5
       lea      r12, bword ptr [rdx+rdi+0x10]
       xor      r15d, r15d
       cmp      dword ptr [r12+0x18], 0
       jle      SHORT G_M000_IG47
 
G_M000_IG45:                ;; offset=0x06A5
       mov      r8, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [r8+0x60]
       mov      dword ptr [rdi+0x2C], r15d
       mov      rdi, 0x7F0DCF930750
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG55
       mov      rdi, 0x7F0DCF91BA68
       cmp      qword ptr [r14], rdi
       jne      G_M000_IG56
       lea      r8, bword ptr [r14+0x18]
       mov      r9, gword ptr [r8]
       mov      rdi, gword ptr [r8+0x08]
       mov      r8d, dword ptr [rdi+0x2C]
       cmp      r8d, dword ptr [r9+0x08]
       jae      G_M000_IG59
       mov      edi, r8d
       lea      r8, bword ptr [r9+4*rdi+0x10]
       inc      dword ptr [r8]
 
G_M000_IG46:                ;; offset=0x0703
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r15d
       cmp      r15d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG45
 
G_M000_IG47:                ;; offset=0x0715
       inc      r13d
 
G_M000_IG48:                ;; offset=0x0718
       mov      rdi, gword ptr [rbx+0x18]
       cmp      r13d, dword ptr [rdi+0x08]
       jl       G_M000_IG40
       jmp      G_M000_IG12
 
G_M000_IG49:                ;; offset=0x072B
       mov      rdi, 0x7F0DCEA2D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x112B
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG50:                ;; offset=0x0767
       mov      rdi, 0x7F0DCEA2C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1147
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG51:                ;; offset=0x07A3
       xor      rsi, rsi
       jmp      G_M000_IG23
 
G_M000_IG52:                ;; offset=0x07AA
       mov      rdi, r14
       mov      esi, r13d
       call     [Arch.Behaviors.BehaviorGraph:GetStatus(int):int:this]
       mov      ebx, eax
       mov      r15, gword ptr [r14+0x58]
       mov      rdi, 0x7F0DCF83F4F0
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      r8, gword ptr [r14+0x40]
       mov      rcx, gword ptr [r15+0x10]
       mov      rdi, r12
       mov      esi, r13d
       mov      edx, ebx
       call     [Arch.Behaviors.BehaviorQueryException:.ctor(int,int,Arch.Behaviors.BehaviorResolutionReport,Arch.Behaviors.BehaviorAssemblyReport):this]
       mov      rdi, r12
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG53:                ;; offset=0x07ED
       mov      rdi, r9
       mov      rsi, r12
       mov      rdx, qword ptr [r9]
       mov      rdx, qword ptr [rdx+0x40]
       call     [rdx+0x28]Arch.Behaviors.BehaviorBase:BindComponents(byref):this
       jmp      G_M000_IG31
 
G_M000_IG54:                ;; offset=0x0802
       mov      rdi, r8
       mov      rsi, r12
       mov      r8, qword ptr [r8]
       mov      r8, qword ptr [r8+0x40]
       call     [r8+0x28]Arch.Behaviors.BehaviorBase:BindComponents(byref):this
       jmp      G_M000_IG43
 
G_M000_IG55:                ;; offset=0x0818
       mov      rsi, r14
       mov      rcx, gword ptr [rbp-0xA8]
       mov      rdi, gword ptr [rcx+0x08]
       call     [rcx+0x18]System.Action`1[System.__Canon]:Invoke(System.__Canon):this
       jmp      G_M000_IG46
 
G_M000_IG56:                ;; offset=0x082E
       mov      rdi, r14
       mov      r11, 0x7F0DCD451098
       call     [r11]Arch.Behaviors.Benchmarks.IProbe:Touch():this
       jmp      G_M000_IG46
 
G_M000_IG57:                ;; offset=0x0843
       mov      rdi, 0x7F0DCEA2D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x112B
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG58:                ;; offset=0x087F
       mov      rdi, 0x7F0DCEA2C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1147
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG59:                ;; offset=0x08BB
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG60:                ;; offset=0x08C1
       mov      r15, gword ptr [rbp-0xB0]
       cmp      gword ptr [rbp-0xB0], 0
       jne      SHORT G_M000_IG63
 
G_M000_IG61:                ;; offset=0x08D2
       mov      rdi, 0x7F0DCF847F28
       call     CORINFO_HELP_NEWSFAST
       mov      r15, rax
       test     byte  ptr [(reloc 0x7f0dcf8481b0)], 1
       je       G_M000_IG82
 
G_M000_IG62:                ;; offset=0x08F1
       mov      rdi, 0x7EEEBC401F68
       mov      rsi, gword ptr [rdi]
       lea      rdi, bword ptr [r15+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xB0], r15
 
G_M000_IG63:                ;; offset=0x090E
       mov      rdi, 0x7F0DCF556658
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       mov      r13d, dword ptr [rbp-0x60]
       lea      rdi, bword ptr [r14+0x08]
       mov      rsi, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      dword ptr [r14+0x10], r13d
       inc      dword ptr [r15+0x14]
       mov      rdi, gword ptr [r15+0x08]
       mov      esi, dword ptr [r15+0x10]
       cmp      dword ptr [rdi+0x08], esi
       jbe      G_M000_IG11
 
G_M000_IG64:                ;; offset=0x0949
       lea      eax, [rsi+0x01]
       mov      dword ptr [r15+0x10], eax
       mov      esi, esi
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       jmp      G_M000_IG13
 
G_M000_IG65:                ;; offset=0x0964
       mov      rdi, 0x7F0DCF5540F8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      esi, dword ptr [rbp-0x3C]
       mov      dword ptr [rbx+0x10], esi
       cmp      gword ptr [rbp-0xB0], 0
       je       G_M000_IG76
 
G_M000_IG66:                ;; offset=0x098A
       mov      rsi, gword ptr [rbp-0xB0]
       mov      rdi, 0x7F0DCF94D7B8
       call     [CORINFO_HELP_ISINSTANCEOFCLASS]
       test     rax, rax
       jne      G_M000_IG73
 
G_M000_IG67:                ;; offset=0x09AA
       mov      rsi, gword ptr [rbp-0xB0]
       mov      rdi, 0x7F0DCF94D9A8
       call     [System.Linq.Enumerable:ICollectionToArray[System.__Canon](System.Collections.Generic.ICollection`1[System.__Canon]):System.__Canon[]]
       mov      r15, rax
 
G_M000_IG68:                ;; offset=0x09C4
       test     r15, r15
       je       G_M000_IG83
       cmp      dword ptr [r15+0x08], 0
       je       SHORT G_M000_IG74
 
G_M000_IG69:                ;; offset=0x09D4
       mov      rdi, 0x7F0DCF94D5E0
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rdi, bword ptr [r14+0x08]
       mov      rsi, r15
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG70:                ;; offset=0x09F2
       lea      rdi, bword ptr [rbx+0x08]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xC0], rbx
       jmp      G_M000_IG86
 
G_M000_IG71:                ;; offset=0x0A0A
       mov      rdi, rax
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      G_M000_IG10
 
G_M000_IG72:                ;; offset=0x0A18
       mov      rdi, rax
       mov      rsi, 0x7F0DCF855D78
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rsi, rax
       mov      rcx, rsi
       jmp      G_M000_IG17
 
G_M000_IG73:                ;; offset=0x0A36
       mov      rdi, rax
       mov      rax, qword ptr [rax]
       mov      rax, qword ptr [rax+0x48]
       call     [rax+0x30]System.Linq.Enumerable+Iterator`1[System.__Canon]:ToArray():System.__Canon[]:this
       mov      r15, rax
       jmp      G_M000_IG68
 
G_M000_IG74:                ;; offset=0x0A4B
       test     byte  ptr [(reloc 0x7f0dcf94d788)], 1
       je       SHORT G_M000_IG85
 
G_M000_IG75:                ;; offset=0x0A54
       mov      rdi, 0x7EEEBC401F70
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG70
 
G_M000_IG76:                ;; offset=0x0A63
       mov      rdi, 0x7EEEBC401F00
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG70
 
G_M000_IG77:                ;; offset=0x0A72
       test     ebx, ebx
       jne      SHORT G_M000_IG78
       xor      rsi, rsi
       xor      ebx, ebx
       jmp      G_M000_IG08
 
G_M000_IG78:                ;; offset=0x0A7F
       call     [System.ThrowHelper:ThrowArgumentOutOfRangeException()]
       int3     
 
G_M000_IG79:                ;; offset=0x0A86
       call     [System.ThrowHelper:ThrowArrayTypeMismatchException()]
       int3     
 
G_M000_IG80:                ;; offset=0x0A8D
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG10
 
G_M000_IG81:                ;; offset=0x0A97
       call     [System.ThrowHelper:ThrowArgumentException_DestinationTooShort()]
       int3     
 
G_M000_IG82:                ;; offset=0x0A9E
       mov      rdi, 0x7F0DCF847F28
       call     [CORINFO_HELP_GET_GCSTATIC_BASE]
       jmp      G_M000_IG62
 
G_M000_IG83:                ;; offset=0x0AB3
       mov      edi, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3     
 
G_M000_IG84:                ;; offset=0x0ABF
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG85:                ;; offset=0x0AC5
       mov      rdi, 0x7F0DCF94D5E0
       call     [CORINFO_HELP_GET_GCSTATIC_BASE]
       jmp      G_M000_IG75
 
G_M000_IG86:                ;; offset=0x0ADA
       call     G_M000_IG124
       nop      
 
G_M000_IG87:                ;; offset=0x0AE0
       mov      rax, gword ptr [rbp-0xC0]
 
G_M000_IG88:                ;; offset=0x0AE7
       add      rsp, 232
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG89:                ;; offset=0x0AF9
       mov      rdi, 0x7F0DCF5540F8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rdi, rbx
       xor      esi, esi
       xor      rdx, rdx
       call     [Arch.Behaviors.BehaviorIterationReport:.ctor(int,System.Collections.Generic.IEnumerable`1[Arch.Behaviors.BehaviorIterationSkip]):this]
       mov      rax, rbx
 
G_M000_IG90:                ;; offset=0x0B1B
       add      rsp, 232
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG91:                ;; offset=0x0B2D
       mov      rdi, 0x7F0DCEA2D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG92:                ;; offset=0x0B69
       mov      rdi, 0x7F0DCEA2C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG93:                ;; offset=0x0BA5
       mov      rdi, 0x7F0DCE8ACAD8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x181B
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ArgumentNullException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG94:                ;; offset=0x0BE1
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       jmp      G_M000_IG05
 
G_M000_IG95:                ;; offset=0x0BF1
       mov      gword ptr [rbp-0xC8], rcx
       mov      rdi, rcx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      r15d, eax
       mov      r14, gword ptr [rbp-0xC8]
       mov      eax, dword ptr [r14+0x08]
       mov      dword ptr [rbp-0x70], eax
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ecx, eax
       mov      esi, r15d
       mov      edx, dword ptr [rbp-0x70]
       mov      rdi, r13
       mov      r8d, r12d
       call     [System.Buffers.ArrayPoolEventSource:BufferRented(int,int,int,int):this]
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG96:                ;; offset=0x0C37
       mov      rdi, gword ptr [r15+0x10]
       cmp      dword ptr [rdi+0x08], r12d
       jbe      G_M000_IG109
       mov      eax, r12d
       mov      rdi, gword ptr [rdi+8*rax+0x10]
       test     rdi, rdi
       je       G_M000_IG108
       mov      r14, gword ptr [rdi+0x08]
       mov      rdi, 0x7F0DCF94C650
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       cmp      byte  ptr [(reloc 0x7f0dcd44b1ec)], 0
       je       SHORT G_M000_IG97
       call     Interop+Sys:SchedGetCpu():int
       mov      ebx, eax
       jmp      SHORT G_M000_IG99
 
G_M000_IG97:                ;; offset=0x0C7B
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       mov      ebx, dword ptr [rax+0x10]
       lea      ecx, [rbx-0x01]
       mov      dword ptr [rax+0x10], ecx
       movzx    rax, bx
       test     eax, eax
       jne      SHORT G_M000_IG98
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      ebx, eax
       jmp      SHORT G_M000_IG99
 
G_M000_IG98:                ;; offset=0x0CA0
       sar      ebx, 16
 
G_M000_IG99:                ;; offset=0x0CA3
       mov      rdi, 0x7F0DCF94C4F0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      eax, ebx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f0dcd44b1e0)]
       mov      ebx, edx
       xor      eax, eax
       jmp      G_M000_IG103
 
G_M000_IG100:                ;; offset=0x0CC5
       cmp      ebx, dword ptr [r14+0x08]
       jae      G_M000_IG111
       mov      edi, ebx
       mov      rcx, gword ptr [r14+8*rdi+0x10]
       mov      gword ptr [rbp-0xD8], rcx
       cmp      byte  ptr [rcx], cl
       xor      rdx, rdx
       mov      gword ptr [rbp-0xD0], rdx
       mov      rdi, rcx
       call     [System.Threading.Monitor:Enter(System.Object)]
       mov      rcx, gword ptr [rbp-0xD8]
       mov      rdi, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       dec      eax
       cmp      dword ptr [rdi+0x08], eax
       jbe      SHORT G_M000_IG101
       mov      edx, eax
       mov      rdx, gword ptr [rdi+8*rdx+0x10]
       mov      gword ptr [rbp-0xD0], rdx
       mov      esi, eax
       xor      r8, r8
       mov      gword ptr [rdi+8*rsi+0x10], r8
       mov      dword ptr [rcx+0x10], eax
 
G_M000_IG101:                ;; offset=0x0D21
       mov      rdi, rcx
       call     [System.Threading.Monitor:Exit(System.Object)]
       mov      rdi, gword ptr [rbp-0xD0]
       test     rdi, rdi
       jne      SHORT G_M000_IG104
       inc      ebx
       cmp      dword ptr [r14+0x08], ebx
       jne      SHORT G_M000_IG102
       xor      ebx, ebx
 
G_M000_IG102:                ;; offset=0x0D40
       mov      eax, dword ptr [rbp-0x74]
       inc      eax
 
G_M000_IG103:                ;; offset=0x0D45
       mov      dword ptr [rbp-0x74], eax
       cmp      dword ptr [r14+0x08], eax
       jg       G_M000_IG100
       jmp      SHORT G_M000_IG105
 
G_M000_IG104:                ;; offset=0x0D54
       mov      r14, rdi
       jmp      SHORT G_M000_IG106
 
G_M000_IG105:                ;; offset=0x0D59
       xor      r14, r14
 
G_M000_IG106:                ;; offset=0x0D5C
       test     r14, r14
       je       SHORT G_M000_IG108
       cmp      byte  ptr [r13+0x9D], 0
       je       SHORT G_M000_IG107
       mov      rdi, r14
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ebx, eax
       mov      eax, dword ptr [r14+0x08]
       mov      dword ptr [rbp-0x6C], eax
       mov      rdi, r15
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ecx, eax
       mov      esi, ebx
       mov      edx, dword ptr [rbp-0x6C]
       mov      rdi, r13
       mov      r8d, r12d
       call     [System.Buffers.ArrayPoolEventSource:BufferRented(int,int,int,int):this]
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG107:                ;; offset=0x0DA1
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG108:                ;; offset=0x0DA9
       mov      edi, 16
       shlx     r14d, edi, r12d
       jmp      SHORT G_M000_IG110
 
G_M000_IG109:                ;; offset=0x0DB5
       mov      edi, r14d
       mov      rsi, 0x7F0DC5601EA0
       call     [System.ArgumentOutOfRangeException:ThrowIfNegative[int](int,System.String)]
 
G_M000_IG110:                ;; offset=0x0DC8
       movsxd   rsi, r14d
       mov      rdi, 0x7F0DCF5DFDA8
       call     CORINFO_HELP_NEWARR_1_PTR
       mov      r14, rax
       cmp      byte  ptr [r13+0x9D], 0
       je       G_M000_IG112
       mov      rdi, r14
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ebx, eax
       mov      eax, dword ptr [r14+0x08]
       mov      dword ptr [rbp-0x64], eax
       mov      rdi, r15
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ecx, eax
       mov      esi, ebx
       mov      edx, dword ptr [rbp-0x64]
       mov      rdi, r13
       mov      r8d, -1
       call     [System.Buffers.ArrayPoolEventSource:BufferRented(int,int,int,int):this]
       mov      eax, dword ptr [r14+0x08]
       mov      dword ptr [rbp-0x68], eax
       mov      rdi, r15
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      ecx, eax
       mov      rdi, gword ptr [r15+0x10]
       mov      r9d, 1
       mov      esi, 2
       cmp      dword ptr [rdi+0x08], r12d
       cmovg    r9d, esi
       mov      rdi, r13
       mov      esi, ebx
       mov      edx, dword ptr [rbp-0x68]
       mov      r8d, -1
       call     [System.Buffers.ArrayPoolEventSource:BufferAllocated(int,int,int,int,int):this]
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG111:                ;; offset=0x0E61
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG112:                ;; offset=0x0E67
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG113:                ;; offset=0x0E6F
       push     rax
       vzeroupper 
 
G_M000_IG114:                ;; offset=0x0E73
       cmp      gword ptr [rbp-0x110], 0
       je       G_M000_IG123
       mov      rsi, gword ptr [rbp-0x110]
       mov      rsi, gword ptr [rsi+0x58]
       mov      rsi, gword ptr [rsi+0x18]
       mov      rdi, rsi
       cmp      byte  ptr [rdi+0x69], 0
       je       SHORT G_M000_IG116
 
G_M000_IG115:                ;; offset=0x0E99
       mov      rdi, 0x7F0DCEA2D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG116:                ;; offset=0x0ED5
       cmp      byte  ptr [rdi+0x68], 0
       je       SHORT G_M000_IG118
 
G_M000_IG117:                ;; offset=0x0EDB
       mov      rdi, 0x7F0DCEA2C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F0DCE641A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG118:                ;; offset=0x0F17
       mov      rdi, gword ptr [rbp-0x110]
       mov      rdi, gword ptr [rdi+0x60]
       mov      byte  ptr [rdi+0x30], 0
       dec      dword ptr [rsi+0x64]
       mov      rsi, gword ptr [rbp-0x108]
       mov      rbx, gword ptr [rsi+0x30]
       mov      esi, dword ptr [rbx+0x18]
       mov      rdi, gword ptr [rbx+0x08]
       cmp      esi, dword ptr [rdi+0x08]
       jne      SHORT G_M000_IG120
 
G_M000_IG119:                ;; offset=0x0F40
       mov      esi, dword ptr [rbx+0x18]
       inc      esi
       mov      rdi, rbx
       call     [System.Collections.Generic.Queue`1[System.__Canon]:Grow(int):this]
 
G_M000_IG120:                ;; offset=0x0F4E
       movsxd   rsi, dword ptr [rbx+0x14]
       mov      rdi, gword ptr [rbx+0x08]
       mov      rdx, gword ptr [rbp-0x110]
       call     CORINFO_HELP_ARRADDR_ST
       lea      rdi, bword ptr [rbx+0x14]
       mov      eax, dword ptr [rdi]
       inc      eax
       mov      rcx, gword ptr [rbx+0x08]
       cmp      dword ptr [rcx+0x08], eax
       jne      SHORT G_M000_IG122
 
G_M000_IG121:                ;; offset=0x0F73
       xor      eax, eax
 
G_M000_IG122:                ;; offset=0x0F75
       mov      dword ptr [rdi], eax
       inc      dword ptr [rbx+0x18]
       inc      dword ptr [rbx+0x1C]
 
G_M000_IG123:                ;; offset=0x0F7D
       add      rsp, 8
       ret      
 
G_M000_IG124:                ;; offset=0x0F82
       push     rax
       vzeroupper 
 
G_M000_IG125:                ;; offset=0x0F86
       mov      rdi, 0x7EEEBC401EF8
       mov      rbx, gword ptr [rdi]
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       dec      eax
       or       eax, 15
       xor      r15d, r15d
       lzcnt    r15d, eax
       xor      r15d, 31
       add      r15d, -3
       mov      rdi, 0x7F0E4CAD64E8
       mov      rax, 0x7F0E4D4DCCA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      SHORT G_M000_IG126
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       jne      SHORT G_M000_IG127
 
G_M000_IG126:                ;; offset=0x0FDA
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG127:                ;; offset=0x0FE5
       mov      r14, gword ptr [rax+0x10]
       test     r14, r14
       jne      SHORT G_M000_IG129
 
G_M000_IG128:                ;; offset=0x0FEE
       mov      rdi, rbx
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:InitializeTlsBucketsAndTrimming():System.Buffers.SharedArrayPoolThreadLocalArray[]:this]
       mov      r14, rax
 
G_M000_IG129:                ;; offset=0x0FFA
       xor      r13d, r13d
       mov      r12d, 1
       cmp      dword ptr [r14+0x08], r15d
       jbe      G_M000_IG165
 
G_M000_IG130:                ;; offset=0x100D
       mov      r13d, 1
       mov      rdi, gword ptr [rbp-0xB8]
       mov      rsi, qword ptr [rdi]
       movzx    rax, word  ptr [rsi]
       mov      ecx, dword ptr [rdi+0x08]
       imul     rcx, rax
       lea      rax, bword ptr [rdi+0x10]
       test     dword ptr [rsi], 0x1000000
       jne      SHORT G_M000_IG132
 
G_M000_IG131:                ;; offset=0x1033
       mov      rdi, rax
       mov      rsi, rcx
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      SHORT G_M000_IG133
 
G_M000_IG132:                ;; offset=0x1041
       mov      rsi, rcx
       shr      rsi, 3
       mov      rdi, rax
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]
 
G_M000_IG133:                ;; offset=0x1051
       mov      edi, 16
       shlx     edi, edi, r15d
       mov      rax, gword ptr [rbp-0xB8]
       cmp      dword ptr [rax+0x08], edi
       je       SHORT G_M000_IG135
 
G_M000_IG134:                ;; offset=0x1067
       mov      rdi, 0x7F0DCE35CD48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentException_BufferNotFromPool():System.String]
       mov      r13, rax
       mov      edi, 0x46D
       mov      rsi, 0x7F0DCD444000
       call     [CORINFO_HELP_STRCNS]
       mov      rdx, rax
       mov      rsi, r13
       mov      rdi, rbx
       call     [System.ArgumentException:.ctor(System.String,System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG135:                ;; offset=0x10AF
       cmp      r15d, dword ptr [r14+0x08]
       jae      G_M000_IG183
       mov      edi, r15d
       shl      rdi, 4
       lea      r14, bword ptr [r14+rdi+0x10]
       mov      rcx, gword ptr [r14]
       mov      gword ptr [rbp-0xF8], rcx
       mov      rdi, r14
       mov      rsi, rax
       call     CORINFO_HELP_ASSIGN_REF
       xor      edi, edi
       mov      dword ptr [r14+0x08], edi
       mov      r14, gword ptr [rbp-0xF8]
       test     r14, r14
       je       G_M000_IG165
 
G_M000_IG136:                ;; offset=0x10F0
       mov      rdi, gword ptr [rbx+0x10]
       cmp      r15d, dword ptr [rdi+0x08]
       jae      G_M000_IG183
       mov      esi, r15d
       mov      rax, gword ptr [rdi+8*rsi+0x10]
       test     rax, rax
       jne      SHORT G_M000_IG138
 
G_M000_IG137:                ;; offset=0x110B
       mov      rdi, rbx
       mov      esi, r15d
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:CreatePerCorePartitions(int):System.Buffers.SharedArrayPoolPartitions:this]
 
G_M000_IG138:                ;; offset=0x1117
       mov      r12, gword ptr [rax+0x08]
       test     byte  ptr [(reloc 0x7f0dcf94c6c8)], 1
       jne      SHORT G_M000_IG140
 
G_M000_IG139:                ;; offset=0x1124
       mov      rdi, 0x7F0DCF94C650
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
 
G_M000_IG140:                ;; offset=0x1133
       cmp      byte  ptr [(reloc 0x7f0dcd44b1ec)], 0
       je       SHORT G_M000_IG142
 
G_M000_IG141:                ;; offset=0x113C
       call     Interop+Sys:SchedGetCpu():int
       mov      dword ptr [rbp-0x8C], eax
       mov      edx, dword ptr [rbp-0x8C]
       jmp      SHORT G_M000_IG147
 
G_M000_IG142:                ;; offset=0x114F
       mov      rdi, 0x7F0E4CAD64E8
       mov      rax, 0x7F0E4D4DCCA0
       call     rax
       cmp      dword ptr [rax], 14
       jle      SHORT G_M000_IG143
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x70]
       test     rax, rax
       jne      SHORT G_M000_IG144
 
G_M000_IG143:                ;; offset=0x1177
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG144:                ;; offset=0x1182
       mov      ecx, dword ptr [rax+0x10]
       lea      edx, [rcx-0x01]
       mov      dword ptr [rax+0x10], edx
       movzx    rax, cx
       test     eax, eax
       jne      SHORT G_M000_IG146
 
G_M000_IG145:                ;; offset=0x1192
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      edx, eax
       jmp      SHORT G_M000_IG147
 
G_M000_IG146:                ;; offset=0x119C
       mov      edx, ecx
       sar      edx, 16
 
G_M000_IG147:                ;; offset=0x11A1
       test     byte  ptr [(reloc 0x7f0dcf94c558)], 1
       jne      SHORT G_M000_IG149
 
G_M000_IG148:                ;; offset=0x11AA
       mov      dword ptr [rbp-0x8C], edx
       mov      rdi, 0x7F0DCF94C4F0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      edx, dword ptr [rbp-0x8C]
 
G_M000_IG149:                ;; offset=0x11C5
       mov      eax, edx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f0dcd44b1e0)]
       mov      eax, edx
       xor      ecx, ecx
       mov      dword ptr [rbp-0x88], ecx
       cmp      dword ptr [r12+0x08], 0
       jle      G_M000_IG164
 
G_M000_IG150:                ;; offset=0x11E5
       cmp      eax, dword ptr [r12+0x08]
       jae      G_M000_IG183
       mov      dword ptr [rbp-0x84], eax
       mov      edi, eax
       mov      rdx, gword ptr [r12+8*rdi+0x10]
       mov      gword ptr [rbp-0x100], rdx
       cmp      byte  ptr [rdx], dl
       xor      esi, esi
       mov      dword ptr [rbp-0x90], esi
       mov      rdi, rdx
       call     System.Threading.Monitor:TryEnter_FastPath(System.Object):bool
       test     eax, eax
       jne      SHORT G_M000_IG152
 
G_M000_IG151:                ;; offset=0x121A
       mov      rdi, gword ptr [rbp-0x100]
       call     [System.Threading.Monitor:Enter_Slowpath(System.Object)]
 
G_M000_IG152:                ;; offset=0x1227
       mov      rax, gword ptr [rbp-0x100]
       mov      rdi, gword ptr [rax+0x08]
       mov      ecx, dword ptr [rax+0x10]
       mov      dword ptr [rbp-0x94], ecx
       cmp      dword ptr [rdi+0x08], ecx
       jbe      SHORT G_M000_IG156
 
G_M000_IG153:                ;; offset=0x1240
       test     ecx, ecx
       jne      SHORT G_M000_IG159
 
G_M000_IG154:                ;; offset=0x1244
       xor      esi, esi
       mov      dword ptr [rax+0x14], esi
 
G_M000_IG155:                ;; offset=0x1249
       movsxd   rsi, ecx
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      edi, dword ptr [rbp-0x94]
       inc      edi
       mov      rax, gword ptr [rbp-0x100]
       mov      dword ptr [rax+0x10], edi
       mov      dword ptr [rbp-0x90], 1
 
G_M000_IG156:                ;; offset=0x1275
       mov      rdi, rax
       call     System.Threading.Monitor:Exit_FastPath(System.Object):int
       test     eax, eax
       je       SHORT G_M000_IG158
 
G_M000_IG157:                ;; offset=0x1281
       mov      edi, eax
       mov      rsi, gword ptr [rbp-0x100]
       call     [System.Threading.Monitor:Exit_Slowpath(int,System.Object)]
 
G_M000_IG158:                ;; offset=0x1290
       cmp      dword ptr [rbp-0x90], 0
       je       SHORT G_M000_IG160
       jmp      SHORT G_M000_IG163
 
G_M000_IG159:                ;; offset=0x129B
       jmp      SHORT G_M000_IG155
 
G_M000_IG160:                ;; offset=0x129D
       mov      eax, dword ptr [rbp-0x84]
       inc      eax
       mov      edi, eax
       cmp      dword ptr [r12+0x08], edi
       jne      SHORT G_M000_IG162
 
G_M000_IG161:                ;; offset=0x12AE
       xor      edi, edi
 
G_M000_IG162:                ;; offset=0x12B0
       mov      ecx, dword ptr [rbp-0x88]
       inc      ecx
       cmp      dword ptr [r12+0x08], ecx
       mov      dword ptr [rbp-0x88], ecx
       mov      eax, edi
       jg       G_M000_IG150
       jmp      SHORT G_M000_IG164
 
G_M000_IG163:                ;; offset=0x12CD
       mov      r12d, 1
       jmp      SHORT G_M000_IG165
 
G_M000_IG164:                ;; offset=0x12D5
       xor      r12d, r12d
 
G_M000_IG165:                ;; offset=0x12D8
       mov      rdi, 0x7EEEBC400380
       mov      r14, gword ptr [rdi]
       cmp      byte  ptr [r14+0x9D], 0
       je       G_M000_IG184
 
G_M000_IG166:                ;; offset=0x12F3
       mov      rax, gword ptr [rbp-0xB8]
       cmp      dword ptr [rax+0x08], 0
       je       G_M000_IG184
 
G_M000_IG167:                ;; offset=0x1304
       mov      rdi, rax
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       test     eax, eax
       jne      SHORT G_M000_IG169
 
G_M000_IG168:                ;; offset=0x1310
       mov      rdi, gword ptr [rbp-0xB8]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      dword ptr [rbp-0x98], eax
       jmp      SHORT G_M000_IG170
 
G_M000_IG169:                ;; offset=0x1325
       mov      dword ptr [rbp-0x98], eax
 
G_M000_IG170:                ;; offset=0x132B
       mov      rdi, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x7C], ecx
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r8d, eax
       test     r8d, r8d
       jne      SHORT G_M000_IG172
 
G_M000_IG171:                ;; offset=0x1348
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG173
 
G_M000_IG172:                ;; offset=0x1353
       mov      eax, r8d
 
G_M000_IG173:                ;; offset=0x1356
       mov      rdi, r14
       mov      r8d, eax
       mov      edx, dword ptr [rbp-0x98]
       mov      ecx, dword ptr [rbp-0x7C]
       mov      esi, 3
       call     [System.Diagnostics.Tracing.EventSource:WriteEvent(int,int,int,int):this]
       test     r13d, r12d
       jne      G_M000_IG184
 
G_M000_IG174:                ;; offset=0x1379
       mov      rdi, gword ptr [rbp-0xB8]
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r12d, eax
       test     r12d, r12d
       jne      SHORT G_M000_IG176
 
G_M000_IG175:                ;; offset=0x138D
       mov      rdi, gword ptr [rbp-0xB8]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      r12d, eax
 
G_M000_IG176:                ;; offset=0x139D
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x80], eax
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      ecx, eax
       test     ecx, ecx
       jne      SHORT G_M000_IG178
 
G_M000_IG177:                ;; offset=0x13B8
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG179
 
G_M000_IG178:                ;; offset=0x13C3
       mov      eax, ecx
 
G_M000_IG179:                ;; offset=0x13C5
       test     r13d, r13d
       jne      SHORT G_M000_IG181
 
G_M000_IG180:                ;; offset=0x13CA
       mov      r8d, -1
       mov      r9d, 1
       jmp      SHORT G_M000_IG182
 
G_M000_IG181:                ;; offset=0x13D8
       mov      r8d, r15d
       xor      r9d, r9d
 
G_M000_IG182:                ;; offset=0x13DE
       mov      rdi, r14
       mov      esi, r12d
       mov      edx, dword ptr [rbp-0x80]
       mov      ecx, eax
       call     [System.Buffers.ArrayPoolEventSource:BufferDropped(int,int,int,int,int):this]
       jmp      SHORT G_M000_IG184
 
G_M000_IG183:                ;; offset=0x13F1
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG184:                ;; offset=0x13F7
       add      rsp, 8
       ret      
 
; Total bytes of code 5116

