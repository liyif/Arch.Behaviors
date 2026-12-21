; Assembly listing for method Arch.Behaviors.BehaviorRuntime:ForEach[System.__Canon](System.Action`1[System.__Canon]):Arch.Behaviors.BehaviorIterationReport:this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 4
; 12 inlinees with PGO data; 129 single block inlinees; 33 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rbx
       sub      rsp, 248
       vzeroupper 
       lea      rbp, [rsp+0x120]
       xor      eax, eax
       mov      qword ptr [rbp-0xD8], rax
       vxorps   xmm8, xmm8, xmm8
       vmovdqu32 zmmword ptr [rbp-0xD0], zmm8
       vmovdqu32 zmmword ptr [rbp-0x90], zmm8
       vmovdqa  xmmword ptr [rbp-0x50], xmm8
       mov      dword ptr [rbp-0x40], eax
       mov      qword ptr [rbp-0x30], rsi
       mov      gword ptr [rbp-0xB8], rdi
       mov      qword ptr [rbp-0x38], rsi
       mov      gword ptr [rbp-0xC0], rdx
       mov      rcx, rdx
 
G_M000_IG02:                ;; offset=0x005F
       cmp      byte  ptr [rdi+0x69], 0
       jne      G_M000_IG100
       cmp      byte  ptr [rdi+0x68], 0
       jne      G_M000_IG101
       test     rcx, rcx
       je       G_M000_IG102
       xor      eax, eax
       mov      dword ptr [rbp-0x3C], eax
 
G_M000_IG03:                ;; offset=0x0081
       mov      gword ptr [rbp-0xC8], rax
       mov      rax, gword ptr [rdi+0x18]
       mov      rax, gword ptr [rax+0x30]
       mov      rax, gword ptr [rax+0x08]
       mov      esi, dword ptr [rax+0x10]
       mov      dword ptr [rbp-0x40], esi
       test     esi, esi
       je       G_M000_IG98
 
G_M000_IG04:                ;; offset=0x00A2
       mov      rax, 0x7EEB8C401EC8
       mov      rbx, gword ptr [rax]
       mov      r15, rbx
       mov      r14d, esi
       mov      rax, 0x7EEB8C4002F0
       mov      r13, gword ptr [rax]
       lea      eax, [r14-0x01]
       or       eax, 15
       xor      r12d, r12d
       lzcnt    r12d, eax
       xor      r12d, 31
       add      r12d, -3
       mov      rdi, 0x7F0B1A2D64E8
       mov      rax, 0x7F0B1ABE3CA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      G_M000_IG103
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       je       G_M000_IG103
 
G_M000_IG05:                ;; offset=0x0109
       mov      rdi, gword ptr [rax+0x10]
       test     rdi, rdi
       je       G_M000_IG105
       mov      eax, dword ptr [rdi+0x08]
       cmp      eax, r12d
       jbe      G_M000_IG105
       mov      eax, r12d
       shl      rax, 4
       mov      rcx, gword ptr [rdi+rax+0x10]
       test     rcx, rcx
       je       G_M000_IG105
       xor      rdx, rdx
       mov      gword ptr [rdi+rax+0x10], rdx
       cmp      byte  ptr [r13+0x9D], 0
       jne      G_M000_IG104
 
G_M000_IG06:                ;; offset=0x014C
       mov      gword ptr [rbp-0xD0], rcx
 
G_M000_IG07:                ;; offset=0x0153
       mov      rdi, gword ptr [rbp-0xB8]
       mov      rax, gword ptr [rdi+0x18]
       mov      rax, gword ptr [rax+0x30]
       mov      rax, gword ptr [rax+0x08]
       mov      rsi, gword ptr [rax+0x08]
       mov      ebx, dword ptr [rax+0x10]
       test     rsi, rsi
       je       G_M000_IG86
       mov      rax, 0x7F0A9CD6B410
       cmp      qword ptr [rsi], rax
       jne      G_M000_IG88
       cmp      dword ptr [rsi+0x08], ebx
       jb       G_M000_IG87
       add      rsi, 16
 
G_M000_IG08:                ;; offset=0x0196
       lea      rax, bword ptr [rcx+0x10]
       mov      edx, dword ptr [rcx+0x08]
       cmp      ebx, edx
       jg       G_M000_IG90
       mov      edx, ebx
       shl      rdx, 3
       cmp      rdx, 0x4000
       ja       G_M000_IG80
 
G_M000_IG09:                ;; offset=0x01B8
       mov      rdi, rax
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7f0b1a3034e0)], 0
       jne      G_M000_IG89
 
G_M000_IG10:                ;; offset=0x01CD
       xor      edi, edi
       mov      dword ptr [rbp-0x44], edi
       jmp      SHORT G_M000_IG14
 
G_M000_IG11:                ;; offset=0x01D4
       mov      rdi, r15
       mov      rsi, r14
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      SHORT G_M000_IG13
 
G_M000_IG12:                ;; offset=0x01E2
       call     G_M000_IG122
       nop      
 
G_M000_IG13:                ;; offset=0x01E8
       mov      edi, dword ptr [rbp-0x44]
       inc      edi
       mov      dword ptr [rbp-0x44], edi
 
G_M000_IG14:                ;; offset=0x01F0
       mov      esi, dword ptr [rbp-0x40]
       cmp      dword ptr [rbp-0x44], esi
       jge      G_M000_IG74
 
G_M000_IG15:                ;; offset=0x01FC
       mov      rdi, gword ptr [rbp-0xD0]
       mov      eax, dword ptr [rdi+0x08]
       cmp      dword ptr [rbp-0x44], eax
       jae      G_M000_IG93
       mov      eax, dword ptr [rbp-0x44]
       mov      rbx, gword ptr [rdi+8*rax+0x10]
       cmp      dword ptr [rbx+0x40], 0
       je       SHORT G_M000_IG13
 
G_M000_IG16:                ;; offset=0x021D
       mov      rax, qword ptr [rbp-0x38]
       mov      rcx, qword ptr [rax+0x18]
       mov      rcx, qword ptr [rcx+0x10]
       test     rcx, rcx
       je       G_M000_IG81
 
G_M000_IG17:                ;; offset=0x0232
       mov      rsi, rcx
       lea      rcx, [rbp-0x58]
       lea      r8, [rbp-0x60]
       mov      rdi, gword ptr [rbp-0xB8]
       mov      rdx, rbx
       call     [Arch.Behaviors.BehaviorRuntime:TryBorrow[System.__Canon](Arch.Core.Archetype,byref,byref):bool:this]
       test     eax, eax
       je       G_M000_IG69
 
G_M000_IG18:                ;; offset=0x0255
       mov      rdi, gword ptr [rbp-0x58]
       mov      gword ptr [rbp-0x110], rdi
       mov      rdi, gword ptr [rbp-0x50]
       mov      gword ptr [rbp-0x118], rdi
 
G_M000_IG19:                ;; offset=0x026B
       mov      rax, qword ptr [rbp-0x38]
       mov      rdi, qword ptr [rax+0x18]
       mov      rdi, qword ptr [rdi+0x18]
       test     rdi, rdi
       je       G_M000_IG38
 
G_M000_IG20:                ;; offset=0x0280
       mov      rsi, qword ptr [rdi+0x18]
       mov      r15, qword ptr [rsi+0x10]
       test     r15, r15
       je       G_M000_IG39
 
G_M000_IG21:                ;; offset=0x0291
       mov      r14, gword ptr [rbp-0x50]
       cmp      byte  ptr [r14], r14b
       mov      rdi, qword ptr [r15+0x18]
       mov      rdi, qword ptr [rdi+0x10]
       test     rdi, rdi
       je       G_M000_IG40
 
G_M000_IG22:                ;; offset=0x02A9
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      r13d, dword ptr [rax]
       cmp      byte  ptr [r14+0x6D], 0
       jne      G_M000_IG48
       cmp      byte  ptr [r14+0x6C], 0
       je       G_M000_IG49
       mov      rdi, gword ptr [r14+0x58]
       mov      rsi, gword ptr [rdi+0x38]
       cmp      dword ptr [rsi+0x08], r13d
       jbe      G_M000_IG50
       cmp      r13d, dword ptr [rsi+0x08]
       jae      G_M000_IG68
       mov      eax, r13d
       mov      esi, dword ptr [rsi+4*rax+0x10]
       test     esi, esi
       jl       G_M000_IG50
       mov      rdi, gword ptr [rdi+0x40]
       cmp      r13d, dword ptr [rdi+0x08]
       jae      G_M000_IG68
       mov      eax, r13d
       cmp      byte  ptr [rdi+rax+0x10], 0
       je       G_M000_IG50
       mov      rdi, gword ptr [r14+0x10]
       mov      eax, esi
       cmp      eax, dword ptr [rdi+0x08]
       jae      G_M000_IG68
       cmp      byte  ptr [rdi+rax+0x10], 0
       jne      G_M000_IG50
       mov      rdi, gword ptr [r14+0x08]
       cmp      esi, dword ptr [rdi+0x08]
       jae      G_M000_IG68
       mov      rsi, gword ptr [rdi+8*rsi+0x10]
 
G_M000_IG23:                ;; offset=0x033A
       test     rsi, rsi
       je       G_M000_IG51
       mov      rdi, qword ptr [r15+0x18]
       mov      rdi, qword ptr [rdi]
       mov      r14, rsi
       cmp      qword ptr [r14], rdi
       je       SHORT G_M000_IG25
 
G_M000_IG24:                ;; offset=0x0352
       call     CORINFO_HELP_CHKCASTANY
       mov      r14, rax
 
G_M000_IG25:                ;; offset=0x035A
       xor      r13d, r13d
       jmp      SHORT G_M000_IG27
 
G_M000_IG26:                ;; offset=0x035F
       inc      r13d
 
G_M000_IG27:                ;; offset=0x0362
       mov      rdi, gword ptr [rbx+0x18]
       cmp      r13d, dword ptr [rdi+0x08]
       jge      G_M000_IG12
 
G_M000_IG28:                ;; offset=0x0370
       mov      r15, gword ptr [rbp-0x50]
       cmp      byte  ptr [r15+0x6D], 0
       jne      G_M000_IG66
       cmp      byte  ptr [r15+0x6C], 0
       je       G_M000_IG67
       mov      rdi, gword ptr [r15+0x60]
       mov      byte  ptr [rdi+0x30], 0
       mov      dword ptr [rdi+0x28], r13d
       xor      esi, esi
       mov      dword ptr [rdi+0x2C], esi
       mov      rdi, gword ptr [rdi+0x20]
       mov      rdi, gword ptr [rdi+0x18]
       mov      rdi, gword ptr [rdi+0x10]
       cmp      byte  ptr [rdi], dil
       mov      esi, r13d
       shl      rsi, 5
       lea      r12, bword ptr [rdi+rsi+0x10]
       mov      rax, gword ptr [r15+0x30]
       mov      gword ptr [rbp-0xF8], rax
       xor      ecx, ecx
       cmp      dword ptr [rax+0x08], 0
       jle      SHORT G_M000_IG30
 
G_M000_IG29:                ;; offset=0x03C9
       mov      qword ptr [rbp-0xB0], rcx
       mov      rdi, gword ptr [rax+8*rcx+0x10]
       mov      rsi, r12
       mov      rdx, qword ptr [rdi]
       mov      rdx, qword ptr [rdx+0x40]
       call     [rdx+0x28]Arch.Behaviors.BehaviorBase:BindComponents(byref):this
       mov      rdi, qword ptr [rbp-0xB0]
       inc      edi
       mov      r11, gword ptr [rbp-0xF8]
       cmp      dword ptr [r11+0x08], edi
       mov      rax, r11
       mov      rcx, rdi
       jg       SHORT G_M000_IG29
 
G_M000_IG30:                ;; offset=0x03FE
       mov      rdi, gword ptr [r15+0x60]
       mov      byte  ptr [rdi+0x30], 1
       mov      rdi, gword ptr [rbx+0x18]
       mov      rdi, gword ptr [rdi+0x10]
       cmp      byte  ptr [rdi], dil
       mov      r11d, r13d
       shl      r11, 5
       lea      r15, bword ptr [rdi+r11+0x10]
       xor      r12d, r12d
       mov      rdi, 0x7F0A9D060A08
       mov      rcx, gword ptr [rbp-0xC0]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG42
 
G_M000_IG31:                ;; offset=0x043B
       mov      rdi, 0x7F0A9CD6D4F8
       cmp      qword ptr [r14], rdi
       jne      G_M000_IG42
 
G_M000_IG32:                ;; offset=0x044E
       cmp      r12d, dword ptr [r15+0x18]
       jge      G_M000_IG26
 
G_M000_IG33:                ;; offset=0x0458
       mov      rax, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [rax+0x60]
       mov      dword ptr [rdi+0x2C], r12d
       mov      rdi, gword ptr [r14+0x10]
       mov      edx, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [r14+0x18]
       add      edx, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x78], edx
       mov      rdi, gword ptr [r14+0x40]
       mov      r11, 0x7F0A9CDE1320
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG52
       mov      esi, 1
 
G_M000_IG34:                ;; offset=0x0491
       mov      edx, dword ptr [rbp-0x78]
       lea      eax, [rdx+rsi]
       mov      dword ptr [rbp-0x7C], eax
       mov      rdi, gword ptr [r14+0x48]
       test     rdi, rdi
       jne      G_M000_IG53
       xor      r8d, r8d
 
G_M000_IG35:                ;; offset=0x04AA
       mov      rdi, gword ptr [r14+0x50]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG55
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG54
       mov      edx, dword ptr [rdi+0x08]
 
G_M000_IG36:                ;; offset=0x04DB
       mov      eax, dword ptr [rbp-0x7C]
       add      eax, r8d
       add      eax, edx
       mov      dword ptr [rbp-0x84], eax
       mov      rdi, gword ptr [r14+0x58]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG57
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG56
       mov      esi, dword ptr [rdi+0x08]
 
G_M000_IG37:                ;; offset=0x051A
       mov      eax, dword ptr [rbp-0x84]
       add      eax, esi
       lea      rdx, bword ptr [r14+0x20]
       mov      r8, gword ptr [rdx]
       mov      rdi, gword ptr [rdx+0x08]
       mov      r9d, dword ptr [rdi+0x2C]
       cmp      r9d, dword ptr [r8+0x08]
       jae      G_M000_IG68
       mov      edi, r9d
       lea      r10, bword ptr [r8+4*rdi+0x10]
       add      dword ptr [r10], eax
       lea      r11, bword ptr [r14+0x30]
       mov      rdi, gword ptr [r11]
       mov      r11, gword ptr [r11+0x08]
       mov      r11d, dword ptr [r11+0x2C]
       cmp      r11d, dword ptr [rdi+0x08]
       jae      G_M000_IG68
       lea      r11, bword ptr [rdi+4*r11+0x10]
       inc      dword ptr [r11]
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r12d
       jmp      G_M000_IG32
 
G_M000_IG38:                ;; offset=0x0577
       mov      rdi, rax
       mov      rsi, 0x7F0A9D047478
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rdi, rax
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG20
 
G_M000_IG39:                ;; offset=0x0596
       mov      rsi, 0x7F0A9D049E40
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      r15, rax
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG21
 
G_M000_IG40:                ;; offset=0x05B2
       mov      rdi, r15
       mov      rsi, 0x7F0A9D041FA8
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rdi, rax
       jmp      G_M000_IG22
 
G_M000_IG41:                ;; offset=0x05CD
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r12d
 
G_M000_IG42:                ;; offset=0x05D8
       cmp      r12d, dword ptr [r15+0x18]
       jge      G_M000_IG26
 
G_M000_IG43:                ;; offset=0x05E2
       mov      rax, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [rax+0x60]
       mov      dword ptr [rdi+0x2C], r12d
       mov      rdi, 0x7F0A9D060A08
       mov      rcx, gword ptr [rbp-0xC0]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG58
       mov      rdi, 0x7F0A9CD6D4F8
       cmp      qword ptr [r14], rdi
       jne      G_M000_IG59
       mov      rdi, gword ptr [r14+0x10]
       mov      edx, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [r14+0x18]
       add      edx, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x78], edx
       mov      rdi, gword ptr [r14+0x40]
       mov      r11, 0x7F0A9CDE1320
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG60
       mov      esi, 1
 
G_M000_IG44:                ;; offset=0x0649
       mov      eax, dword ptr [rbp-0x78]
       lea      edi, [rax+rsi]
       mov      dword ptr [rbp-0x7C], edi
       mov      rdi, gword ptr [r14+0x48]
       test     rdi, rdi
       jne      G_M000_IG61
       xor      r8d, r8d
       xor      edx, edx
 
G_M000_IG45:                ;; offset=0x0664
       mov      rdi, gword ptr [r14+0x50]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG62
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG63
       mov      edi, dword ptr [rdi+0x08]
       mov      esi, edi
 
G_M000_IG46:                ;; offset=0x0697
       mov      eax, dword ptr [rbp-0x7C]
       add      eax, edx
       add      eax, esi
       mov      dword ptr [rbp-0x84], eax
       mov      rdi, gword ptr [r14+0x58]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG64
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG65
       mov      esi, dword ptr [rdi+0x08]
 
G_M000_IG47:                ;; offset=0x06D5
       mov      eax, dword ptr [rbp-0x84]
       add      eax, esi
       lea      rdx, bword ptr [r14+0x20]
       mov      r8, gword ptr [rdx]
       mov      rdi, gword ptr [rdx+0x08]
       mov      r9d, dword ptr [rdi+0x2C]
       cmp      r9d, dword ptr [r8+0x08]
       jae      G_M000_IG68
       mov      edi, r9d
       lea      r10, bword ptr [r8+4*rdi+0x10]
       add      dword ptr [r10], eax
       lea      r11, bword ptr [r14+0x30]
       mov      rdi, gword ptr [r11]
       mov      r11, gword ptr [r11+0x08]
       mov      r11d, dword ptr [r11+0x2C]
       cmp      r11d, dword ptr [rdi+0x08]
       jae      G_M000_IG68
       lea      r11, bword ptr [rdi+4*r11+0x10]
       inc      dword ptr [r11]
       jmp      G_M000_IG41
 
G_M000_IG48:                ;; offset=0x0727
       mov      rdi, 0x7F0A9BE8ED48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x112B
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG49:                ;; offset=0x0763
       mov      rdi, 0x7F0A9BE8D280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1147
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG50:                ;; offset=0x079F
       xor      rsi, rsi
       jmp      G_M000_IG23
 
G_M000_IG51:                ;; offset=0x07A6
       mov      rdi, r14
       mov      esi, r13d
       call     [Arch.Behaviors.BehaviorGraph:GetStatus(int):int:this]
       mov      ebx, eax
       mov      r15, gword ptr [r14+0x58]
       mov      rdi, 0x7F0A9D03FF20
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
 
G_M000_IG52:                ;; offset=0x07E9
       mov      r11, 0x7F0A9AC51018
       call     [r11]Arch.Behaviors.Benchmarks.ILeaf:get_Step():int:this
       mov      esi, eax
       jmp      G_M000_IG34
 
G_M000_IG53:                ;; offset=0x07FD
       mov      r11, 0x7F0A9AC51020
       call     [r11]Arch.Behaviors.Benchmarks.IAbsent:get_Step():int:this
       mov      dword ptr [rbp-0x80], eax
       mov      r8d, dword ptr [rbp-0x80]
       jmp      G_M000_IG35
 
G_M000_IG54:                ;; offset=0x0816
       mov      dword ptr [rbp-0x80], r8d
       mov      r11, 0x7F0A9AC51038
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      edx, eax
       mov      r8d, dword ptr [rbp-0x80]
       jmp      G_M000_IG36
 
G_M000_IG55:                ;; offset=0x0832
       mov      dword ptr [rbp-0x80], r8d
       mov      r11, 0x7F0A9AC51028
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       mov      ecx, dword ptr [rbp-0x7C]
       mov      edi, ecx
       add      edi, dword ptr [rbp-0x80]
       add      eax, edi
       mov      dword ptr [rbp-0x84], eax
       mov      rdi, gword ptr [r14+0x58]
       jmp      SHORT G_M000_IG57
 
G_M000_IG56:                ;; offset=0x0859
       mov      r11, 0x7F0A9AC51040
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      esi, eax
       jmp      G_M000_IG37
 
G_M000_IG57:                ;; offset=0x086D
       mov      r11, 0x7F0A9AC51030
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       mov      esi, eax
       jmp      G_M000_IG37
 
G_M000_IG58:                ;; offset=0x0881
       mov      rsi, r14
       mov      rcx, gword ptr [rbp-0xC0]
       mov      rdi, gword ptr [rcx+0x08]
       call     [rcx+0x18]System.Action`1[System.__Canon]:Invoke(System.__Canon):this
       jmp      G_M000_IG41
 
G_M000_IG59:                ;; offset=0x0897
       mov      rdi, r14
       mov      r11, 0x7F0A9AC51010
       call     [r11]Arch.Behaviors.Benchmarks.IProbe:Touch():this
       jmp      G_M000_IG41
 
G_M000_IG60:                ;; offset=0x08AC
       mov      r11, 0x7F0A9AC51018
       call     [r11]Arch.Behaviors.Benchmarks.ILeaf:get_Step():int:this
       mov      esi, eax
       jmp      G_M000_IG44
 
G_M000_IG61:                ;; offset=0x08C0
       mov      r11, 0x7F0A9AC51020
       call     [r11]Arch.Behaviors.Benchmarks.IAbsent:get_Step():int:this
       mov      dword ptr [rbp-0x80], eax
       mov      edx, dword ptr [rbp-0x80]
       jmp      G_M000_IG45
 
G_M000_IG62:                ;; offset=0x08D8
       mov      dword ptr [rbp-0x80], edx
       mov      r11, 0x7F0A9AC51028
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       mov      edi, dword ptr [rbp-0x7C]
       add      edi, dword ptr [rbp-0x80]
       add      eax, edi
       mov      dword ptr [rbp-0x84], eax
       mov      rdi, gword ptr [r14+0x58]
       jmp      SHORT G_M000_IG64
 
G_M000_IG63:                ;; offset=0x08FC
       mov      dword ptr [rbp-0x80], edx
       mov      r11, 0x7F0A9AC51038
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      esi, eax
       mov      edx, dword ptr [rbp-0x80]
       jmp      G_M000_IG46
 
G_M000_IG64:                ;; offset=0x0916
       mov      r11, 0x7F0A9AC51030
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       mov      esi, eax
       jmp      G_M000_IG47
 
G_M000_IG65:                ;; offset=0x092A
       mov      r11, 0x7F0A9AC51040
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      esi, eax
       jmp      G_M000_IG47
 
G_M000_IG66:                ;; offset=0x093E
       mov      rdi, 0x7F0A9BE8ED48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x112B
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG67:                ;; offset=0x097A
       mov      rdi, 0x7F0A9BE8D280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1147
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG68:                ;; offset=0x09B6
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG69:                ;; offset=0x09BC
       mov      r15, gword ptr [rbp-0xC8]
       cmp      gword ptr [rbp-0xC8], 0
       jne      SHORT G_M000_IG72
 
G_M000_IG70:                ;; offset=0x09CD
       mov      rdi, 0x7F0A9D0593E8
       call     CORINFO_HELP_NEWSFAST
       mov      r15, rax
       test     byte  ptr [(reloc 0x7f0a9d059670)], 1
       je       G_M000_IG91
 
G_M000_IG71:                ;; offset=0x09EC
       mov      rdi, 0x7EEB8C401EE8
       mov      rsi, gword ptr [rdi]
       lea      rdi, bword ptr [r15+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xC8], r15
 
G_M000_IG72:                ;; offset=0x0A09
       mov      rdi, 0x7F0A9CD6EE40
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
 
G_M000_IG73:                ;; offset=0x0A44
       lea      eax, [rsi+0x01]
       mov      dword ptr [r15+0x10], eax
       mov      esi, esi
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       jmp      G_M000_IG13
 
G_M000_IG74:                ;; offset=0x0A5F
       mov      rdi, 0x7F0A9CD6C750
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      esi, dword ptr [rbp-0x3C]
       mov      dword ptr [rbx+0x10], esi
       cmp      gword ptr [rbp-0xC8], 0
       je       G_M000_IG85
 
G_M000_IG75:                ;; offset=0x0A85
       mov      rsi, gword ptr [rbp-0xC8]
       mov      rdi, 0x7F0A9D05CBE0
       call     [CORINFO_HELP_ISINSTANCEOFCLASS]
       test     rax, rax
       jne      G_M000_IG82
 
G_M000_IG76:                ;; offset=0x0AA5
       mov      rsi, gword ptr [rbp-0xC8]
       mov      rdi, 0x7F0A9D05CDD0
       call     [System.Linq.Enumerable:ICollectionToArray[System.__Canon](System.Collections.Generic.ICollection`1[System.__Canon]):System.__Canon[]]
       mov      r15, rax
 
G_M000_IG77:                ;; offset=0x0ABF
       test     r15, r15
       je       G_M000_IG92
       cmp      dword ptr [r15+0x08], 0
       je       SHORT G_M000_IG83
 
G_M000_IG78:                ;; offset=0x0ACF
       mov      rdi, 0x7F0A9D05CA08
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rdi, bword ptr [r14+0x08]
       mov      rsi, r15
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG79:                ;; offset=0x0AED
       lea      rdi, bword ptr [rbx+0x08]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xD8], rbx
       jmp      G_M000_IG95
 
G_M000_IG80:                ;; offset=0x0B05
       mov      rdi, rax
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      G_M000_IG10
 
G_M000_IG81:                ;; offset=0x0B13
       mov      rdi, rax
       mov      rsi, 0x7F0A9D047428
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rsi, rax
       mov      rcx, rsi
       jmp      G_M000_IG17
 
G_M000_IG82:                ;; offset=0x0B31
       mov      rdi, rax
       mov      rax, qword ptr [rax]
       mov      rax, qword ptr [rax+0x48]
       call     [rax+0x30]System.Linq.Enumerable+Iterator`1[System.__Canon]:ToArray():System.__Canon[]:this
       mov      r15, rax
       jmp      G_M000_IG77
 
G_M000_IG83:                ;; offset=0x0B46
       test     byte  ptr [(reloc 0x7f0a9d05cbb0)], 1
       je       SHORT G_M000_IG94
 
G_M000_IG84:                ;; offset=0x0B4F
       mov      rdi, 0x7EEB8C401EF0
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG79
 
G_M000_IG85:                ;; offset=0x0B5E
       mov      rdi, 0x7EEB8C401ED0
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG79
 
G_M000_IG86:                ;; offset=0x0B6D
       test     ebx, ebx
       jne      SHORT G_M000_IG87
       xor      rsi, rsi
       xor      ebx, ebx
       jmp      G_M000_IG08
 
G_M000_IG87:                ;; offset=0x0B7A
       call     [System.ThrowHelper:ThrowArgumentOutOfRangeException()]
       int3     
 
G_M000_IG88:                ;; offset=0x0B81
       call     [System.ThrowHelper:ThrowArrayTypeMismatchException()]
       int3     
 
G_M000_IG89:                ;; offset=0x0B88
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG10
 
G_M000_IG90:                ;; offset=0x0B92
       call     [System.ThrowHelper:ThrowArgumentException_DestinationTooShort()]
       int3     
 
G_M000_IG91:                ;; offset=0x0B99
       mov      rdi, 0x7F0A9D0593E8
       call     CORINFO_HELP_GET_GCSTATIC_BASE
       jmp      G_M000_IG71
 
G_M000_IG92:                ;; offset=0x0BAD
       mov      edi, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3     
 
G_M000_IG93:                ;; offset=0x0BB9
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG94:                ;; offset=0x0BBF
       mov      rdi, 0x7F0A9D05CA08
       call     CORINFO_HELP_GET_GCSTATIC_BASE
       jmp      G_M000_IG84
 
G_M000_IG95:                ;; offset=0x0BD3
       call     G_M000_IG133
       nop      
 
G_M000_IG96:                ;; offset=0x0BD9
       mov      rax, gword ptr [rbp-0xD8]
 
G_M000_IG97:                ;; offset=0x0BE0
       add      rsp, 248
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG98:                ;; offset=0x0BF2
       mov      rdi, 0x7F0A9CD6C750
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rdi, rbx
       xor      esi, esi
       xor      rdx, rdx
       call     [Arch.Behaviors.BehaviorIterationReport:.ctor(int,System.Collections.Generic.IEnumerable`1[Arch.Behaviors.BehaviorIterationSkip]):this]
       mov      rax, rbx
 
G_M000_IG99:                ;; offset=0x0C14
       add      rsp, 248
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG100:                ;; offset=0x0C26
       mov      rdi, 0x7F0A9BE8ED48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG101:                ;; offset=0x0C62
       mov      rdi, 0x7F0A9BE8D280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG102:                ;; offset=0x0C9E
       mov      rdi, 0x7F0A9BDD8680
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x181B
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ArgumentNullException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG103:                ;; offset=0x0CDA
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       jmp      G_M000_IG05
 
G_M000_IG104:                ;; offset=0x0CEA
       mov      gword ptr [rbp-0xE0], rcx
       mov      rdi, rcx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:GetHashCode(System.Object):int]
       mov      r15d, eax
       mov      r14, gword ptr [rbp-0xE0]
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
 
G_M000_IG105:                ;; offset=0x0D30
       mov      rdi, gword ptr [r15+0x10]
       cmp      dword ptr [rdi+0x08], r12d
       jbe      G_M000_IG118
       mov      eax, r12d
       mov      rdi, gword ptr [rdi+8*rax+0x10]
       test     rdi, rdi
       je       G_M000_IG117
       mov      r14, gword ptr [rdi+0x08]
       mov      rdi, 0x7F0A9D05BB00
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       cmp      byte  ptr [(reloc 0x7f0a9ac4b1fc)], 0
       je       SHORT G_M000_IG106
       call     Interop+Sys:SchedGetCpu():int
       mov      ebx, eax
       jmp      SHORT G_M000_IG108
 
G_M000_IG106:                ;; offset=0x0D74
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       mov      ebx, dword ptr [rax+0x10]
       lea      ecx, [rbx-0x01]
       mov      dword ptr [rax+0x10], ecx
       movzx    rax, bx
       test     eax, eax
       jne      SHORT G_M000_IG107
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      ebx, eax
       jmp      SHORT G_M000_IG108
 
G_M000_IG107:                ;; offset=0x0D99
       sar      ebx, 16
 
G_M000_IG108:                ;; offset=0x0D9C
       mov      rdi, 0x7F0A9D05B9A0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      eax, ebx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f0a9ac4b1f0)]
       mov      ebx, edx
       xor      eax, eax
       jmp      G_M000_IG112
 
G_M000_IG109:                ;; offset=0x0DBE
       cmp      ebx, dword ptr [r14+0x08]
       jae      G_M000_IG120
       mov      edi, ebx
       mov      rcx, gword ptr [r14+8*rdi+0x10]
       mov      gword ptr [rbp-0xF0], rcx
       cmp      byte  ptr [rcx], cl
       xor      rdx, rdx
       mov      gword ptr [rbp-0xE8], rdx
       mov      rdi, rcx
       call     [System.Threading.Monitor:Enter(System.Object)]
       mov      rcx, gword ptr [rbp-0xF0]
       mov      rdi, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       dec      eax
       cmp      dword ptr [rdi+0x08], eax
       jbe      SHORT G_M000_IG110
       mov      edx, eax
       mov      rdx, gword ptr [rdi+8*rdx+0x10]
       mov      gword ptr [rbp-0xE8], rdx
       mov      esi, eax
       xor      r8, r8
       mov      gword ptr [rdi+8*rsi+0x10], r8
       mov      dword ptr [rcx+0x10], eax
 
G_M000_IG110:                ;; offset=0x0E1A
       mov      rdi, rcx
       call     [System.Threading.Monitor:Exit(System.Object)]
       mov      rdi, gword ptr [rbp-0xE8]
       test     rdi, rdi
       jne      SHORT G_M000_IG113
       inc      ebx
       cmp      dword ptr [r14+0x08], ebx
       jne      SHORT G_M000_IG111
       xor      ebx, ebx
 
G_M000_IG111:                ;; offset=0x0E39
       mov      eax, dword ptr [rbp-0x74]
       inc      eax
 
G_M000_IG112:                ;; offset=0x0E3E
       mov      dword ptr [rbp-0x74], eax
       cmp      dword ptr [r14+0x08], eax
       jg       G_M000_IG109
       jmp      SHORT G_M000_IG114
 
G_M000_IG113:                ;; offset=0x0E4D
       mov      r14, rdi
       jmp      SHORT G_M000_IG115
 
G_M000_IG114:                ;; offset=0x0E52
       xor      r14, r14
 
G_M000_IG115:                ;; offset=0x0E55
       test     r14, r14
       je       SHORT G_M000_IG117
       cmp      byte  ptr [r13+0x9D], 0
       je       SHORT G_M000_IG116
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
 
G_M000_IG116:                ;; offset=0x0E9A
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG117:                ;; offset=0x0EA2
       mov      edi, 16
       shlx     r14d, edi, r12d
       jmp      SHORT G_M000_IG119
 
G_M000_IG118:                ;; offset=0x0EAE
       mov      edi, r14d
       mov      rsi, 0x7EEB43201858
       call     [System.ArgumentOutOfRangeException:ThrowIfNegative[int](int,System.String)]
 
G_M000_IG119:                ;; offset=0x0EC1
       movsxd   rsi, r14d
       mov      rdi, 0x7F0A9CD6B410
       call     CORINFO_HELP_NEWARR_1_PTR
       mov      r14, rax
       cmp      byte  ptr [r13+0x9D], 0
       je       G_M000_IG121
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
 
G_M000_IG120:                ;; offset=0x0F5A
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG121:                ;; offset=0x0F60
       mov      rcx, r14
       jmp      G_M000_IG06
 
G_M000_IG122:                ;; offset=0x0F68
       push     rax
       vzeroupper 
 
G_M000_IG123:                ;; offset=0x0F6C
       cmp      gword ptr [rbp-0x118], 0
       je       G_M000_IG132
       mov      rsi, gword ptr [rbp-0x118]
       mov      rsi, gword ptr [rsi+0x58]
       mov      rsi, gword ptr [rsi+0x18]
       mov      rdi, rsi
       cmp      byte  ptr [rdi+0x69], 0
       je       SHORT G_M000_IG125
 
G_M000_IG124:                ;; offset=0x0F92
       mov      rdi, 0x7F0A9BE8ED48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG125:                ;; offset=0x0FCE
       cmp      byte  ptr [rdi+0x68], 0
       je       SHORT G_M000_IG127
 
G_M000_IG126:                ;; offset=0x0FD4
       mov      rdi, 0x7F0A9BE8D280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F0A9CCF8780
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG127:                ;; offset=0x1010
       mov      rdi, gword ptr [rbp-0x118]
       mov      rdi, gword ptr [rdi+0x60]
       mov      byte  ptr [rdi+0x30], 0
       dec      dword ptr [rsi+0x64]
       mov      rsi, gword ptr [rbp-0x110]
       mov      rbx, gword ptr [rsi+0x30]
       mov      esi, dword ptr [rbx+0x18]
       mov      rdi, gword ptr [rbx+0x08]
       cmp      esi, dword ptr [rdi+0x08]
       jne      SHORT G_M000_IG129
 
G_M000_IG128:                ;; offset=0x1039
       mov      esi, dword ptr [rbx+0x18]
       inc      esi
       mov      rdi, rbx
       call     [System.Collections.Generic.Queue`1[System.__Canon]:Grow(int):this]
 
G_M000_IG129:                ;; offset=0x1047
       movsxd   rsi, dword ptr [rbx+0x14]
       mov      rdi, gword ptr [rbx+0x08]
       mov      rdx, gword ptr [rbp-0x118]
       call     CORINFO_HELP_ARRADDR_ST
       lea      rdi, bword ptr [rbx+0x14]
       mov      eax, dword ptr [rdi]
       inc      eax
       mov      rcx, gword ptr [rbx+0x08]
       cmp      dword ptr [rcx+0x08], eax
       jne      SHORT G_M000_IG131
 
G_M000_IG130:                ;; offset=0x106C
       xor      eax, eax
 
G_M000_IG131:                ;; offset=0x106E
       mov      dword ptr [rdi], eax
       inc      dword ptr [rbx+0x18]
       inc      dword ptr [rbx+0x1C]
 
G_M000_IG132:                ;; offset=0x1076
       add      rsp, 8
       ret      
 
G_M000_IG133:                ;; offset=0x107B
       push     rax
       vzeroupper 
 
G_M000_IG134:                ;; offset=0x107F
       mov      rdi, 0x7EEB8C401EC8
       mov      rbx, gword ptr [rdi]
       mov      rdi, gword ptr [rbp-0xD0]
       mov      eax, dword ptr [rdi+0x08]
       dec      eax
       or       eax, 15
       xor      r15d, r15d
       lzcnt    r15d, eax
       xor      r15d, 31
       add      r15d, -3
       mov      rdi, 0x7F0B1A2D64E8
       mov      rax, 0x7F0B1ABE3CA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      SHORT G_M000_IG135
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       jne      SHORT G_M000_IG136
 
G_M000_IG135:                ;; offset=0x10D3
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG136:                ;; offset=0x10DE
       mov      r14, gword ptr [rax+0x10]
       test     r14, r14
       jne      SHORT G_M000_IG138
 
G_M000_IG137:                ;; offset=0x10E7
       mov      rdi, rbx
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:InitializeTlsBucketsAndTrimming():System.Buffers.SharedArrayPoolThreadLocalArray[]:this]
       mov      r14, rax
 
G_M000_IG138:                ;; offset=0x10F3
       xor      r13d, r13d
       mov      r12d, 1
       cmp      dword ptr [r14+0x08], r15d
       jbe      G_M000_IG174
 
G_M000_IG139:                ;; offset=0x1106
       mov      r13d, 1
       mov      rdi, gword ptr [rbp-0xD0]
       mov      rsi, qword ptr [rdi]
       movzx    rax, word  ptr [rsi]
       mov      ecx, dword ptr [rdi+0x08]
       imul     rcx, rax
       lea      rax, bword ptr [rdi+0x10]
       test     dword ptr [rsi], 0x1000000
       jne      SHORT G_M000_IG141
 
G_M000_IG140:                ;; offset=0x112C
       mov      rdi, rax
       mov      rsi, rcx
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      SHORT G_M000_IG142
 
G_M000_IG141:                ;; offset=0x113A
       mov      rsi, rcx
       shr      rsi, 3
       mov      rdi, rax
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]
 
G_M000_IG142:                ;; offset=0x114A
       mov      edi, 16
       shlx     edi, edi, r15d
       mov      rax, gword ptr [rbp-0xD0]
       cmp      dword ptr [rax+0x08], edi
       je       SHORT G_M000_IG144
 
G_M000_IG143:                ;; offset=0x1160
       mov      rdi, 0x7F0A9BB5CD48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentException_BufferNotFromPool():System.String]
       mov      r13, rax
       mov      edi, 0x46D
       mov      rsi, 0x7F0A9AC44000
       call     [CORINFO_HELP_STRCNS]
       mov      rdx, rax
       mov      rsi, r13
       mov      rdi, rbx
       call     [System.ArgumentException:.ctor(System.String,System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG144:                ;; offset=0x11A8
       cmp      r15d, dword ptr [r14+0x08]
       jae      G_M000_IG192
       mov      edi, r15d
       shl      rdi, 4
       lea      r14, bword ptr [r14+rdi+0x10]
       mov      rcx, gword ptr [r14]
       mov      gword ptr [rbp-0x100], rcx
       mov      rdi, r14
       mov      rsi, rax
       call     CORINFO_HELP_ASSIGN_REF
       xor      edi, edi
       mov      dword ptr [r14+0x08], edi
       mov      r14, gword ptr [rbp-0x100]
       test     r14, r14
       je       G_M000_IG174
 
G_M000_IG145:                ;; offset=0x11E9
       mov      rdi, gword ptr [rbx+0x10]
       cmp      r15d, dword ptr [rdi+0x08]
       jae      G_M000_IG192
       mov      esi, r15d
       mov      rax, gword ptr [rdi+8*rsi+0x10]
       test     rax, rax
       jne      SHORT G_M000_IG147
 
G_M000_IG146:                ;; offset=0x1204
       mov      rdi, rbx
       mov      esi, r15d
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:CreatePerCorePartitions(int):System.Buffers.SharedArrayPoolPartitions:this]
 
G_M000_IG147:                ;; offset=0x1210
       mov      r12, gword ptr [rax+0x08]
       test     byte  ptr [(reloc 0x7f0a9d05bb78)], 1
       jne      SHORT G_M000_IG149
 
G_M000_IG148:                ;; offset=0x121D
       mov      rdi, 0x7F0A9D05BB00
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
 
G_M000_IG149:                ;; offset=0x122C
       cmp      byte  ptr [(reloc 0x7f0a9ac4b1fc)], 0
       je       SHORT G_M000_IG151
 
G_M000_IG150:                ;; offset=0x1235
       call     Interop+Sys:SchedGetCpu():int
       mov      dword ptr [rbp-0x98], eax
       mov      edx, dword ptr [rbp-0x98]
       jmp      SHORT G_M000_IG156
 
G_M000_IG151:                ;; offset=0x1248
       mov      rdi, 0x7F0B1A2D64E8
       mov      rax, 0x7F0B1ABE3CA0
       call     rax
       cmp      dword ptr [rax], 14
       jle      SHORT G_M000_IG152
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x70]
       test     rax, rax
       jne      SHORT G_M000_IG153
 
G_M000_IG152:                ;; offset=0x1270
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG153:                ;; offset=0x127B
       mov      ecx, dword ptr [rax+0x10]
       lea      edx, [rcx-0x01]
       mov      dword ptr [rax+0x10], edx
       movzx    rax, cx
       test     eax, eax
       jne      SHORT G_M000_IG155
 
G_M000_IG154:                ;; offset=0x128B
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      edx, eax
       jmp      SHORT G_M000_IG156
 
G_M000_IG155:                ;; offset=0x1295
       mov      edx, ecx
       sar      edx, 16
 
G_M000_IG156:                ;; offset=0x129A
       test     byte  ptr [(reloc 0x7f0a9d05ba08)], 1
       jne      SHORT G_M000_IG158
 
G_M000_IG157:                ;; offset=0x12A3
       mov      dword ptr [rbp-0x98], edx
       mov      rdi, 0x7F0A9D05B9A0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      edx, dword ptr [rbp-0x98]
 
G_M000_IG158:                ;; offset=0x12BE
       mov      eax, edx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f0a9ac4b1f0)]
       mov      eax, edx
       xor      ecx, ecx
       mov      dword ptr [rbp-0x94], ecx
       cmp      dword ptr [r12+0x08], 0
       jle      G_M000_IG173
 
G_M000_IG159:                ;; offset=0x12DE
       cmp      eax, dword ptr [r12+0x08]
       jae      G_M000_IG192
       mov      dword ptr [rbp-0x90], eax
       mov      edi, eax
       mov      rdx, gword ptr [r12+8*rdi+0x10]
       mov      gword ptr [rbp-0x108], rdx
       cmp      byte  ptr [rdx], dl
       xor      esi, esi
       mov      dword ptr [rbp-0x9C], esi
       mov      rdi, rdx
       call     System.Threading.Monitor:TryEnter_FastPath(System.Object):bool
       test     eax, eax
       jne      SHORT G_M000_IG161
 
G_M000_IG160:                ;; offset=0x1313
       mov      rdi, gword ptr [rbp-0x108]
       call     [System.Threading.Monitor:Enter_Slowpath(System.Object)]
 
G_M000_IG161:                ;; offset=0x1320
       mov      rax, gword ptr [rbp-0x108]
       mov      rdi, gword ptr [rax+0x08]
       mov      ecx, dword ptr [rax+0x10]
       mov      dword ptr [rbp-0xA0], ecx
       cmp      dword ptr [rdi+0x08], ecx
       jbe      SHORT G_M000_IG165
 
G_M000_IG162:                ;; offset=0x1339
       test     ecx, ecx
       jne      SHORT G_M000_IG168
 
G_M000_IG163:                ;; offset=0x133D
       xor      esi, esi
       mov      dword ptr [rax+0x14], esi
 
G_M000_IG164:                ;; offset=0x1342
       movsxd   rsi, ecx
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      edi, dword ptr [rbp-0xA0]
       inc      edi
       mov      rax, gword ptr [rbp-0x108]
       mov      dword ptr [rax+0x10], edi
       mov      dword ptr [rbp-0x9C], 1
 
G_M000_IG165:                ;; offset=0x136E
       mov      rdi, rax
       call     System.Threading.Monitor:Exit_FastPath(System.Object):int
       test     eax, eax
       je       SHORT G_M000_IG167
 
G_M000_IG166:                ;; offset=0x137A
       mov      edi, eax
       mov      rsi, gword ptr [rbp-0x108]
       call     [System.Threading.Monitor:Exit_Slowpath(int,System.Object)]
 
G_M000_IG167:                ;; offset=0x1389
       cmp      dword ptr [rbp-0x9C], 0
       je       SHORT G_M000_IG169
       jmp      SHORT G_M000_IG172
 
G_M000_IG168:                ;; offset=0x1394
       jmp      SHORT G_M000_IG164
 
G_M000_IG169:                ;; offset=0x1396
       mov      eax, dword ptr [rbp-0x90]
       inc      eax
       mov      edi, eax
       cmp      dword ptr [r12+0x08], edi
       jne      SHORT G_M000_IG171
 
G_M000_IG170:                ;; offset=0x13A7
       xor      edi, edi
 
G_M000_IG171:                ;; offset=0x13A9
       mov      ecx, dword ptr [rbp-0x94]
       inc      ecx
       cmp      dword ptr [r12+0x08], ecx
       mov      dword ptr [rbp-0x94], ecx
       mov      eax, edi
       jg       G_M000_IG159
       jmp      SHORT G_M000_IG173
 
G_M000_IG172:                ;; offset=0x13C6
       mov      r12d, 1
       jmp      SHORT G_M000_IG174
 
G_M000_IG173:                ;; offset=0x13CE
       xor      r12d, r12d
 
G_M000_IG174:                ;; offset=0x13D1
       mov      rdi, 0x7EEB8C4002F0
       mov      r14, gword ptr [rdi]
       cmp      byte  ptr [r14+0x9D], 0
       je       G_M000_IG193
 
G_M000_IG175:                ;; offset=0x13EC
       mov      rax, gword ptr [rbp-0xD0]
       cmp      dword ptr [rax+0x08], 0
       je       G_M000_IG193
 
G_M000_IG176:                ;; offset=0x13FD
       mov      rdi, rax
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       test     eax, eax
       jne      SHORT G_M000_IG178
 
G_M000_IG177:                ;; offset=0x1409
       mov      rdi, gword ptr [rbp-0xD0]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      dword ptr [rbp-0xA4], eax
       jmp      SHORT G_M000_IG179
 
G_M000_IG178:                ;; offset=0x141E
       mov      dword ptr [rbp-0xA4], eax
 
G_M000_IG179:                ;; offset=0x1424
       mov      rdi, gword ptr [rbp-0xD0]
       mov      ecx, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x88], ecx
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r8d, eax
       test     r8d, r8d
       jne      SHORT G_M000_IG181
 
G_M000_IG180:                ;; offset=0x1444
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG182
 
G_M000_IG181:                ;; offset=0x144F
       mov      eax, r8d
 
G_M000_IG182:                ;; offset=0x1452
       mov      rdi, r14
       mov      r8d, eax
       mov      edx, dword ptr [rbp-0xA4]
       mov      ecx, dword ptr [rbp-0x88]
       mov      esi, 3
       call     [System.Diagnostics.Tracing.EventSource:WriteEvent(int,int,int,int):this]
       test     r13d, r12d
       jne      G_M000_IG193
 
G_M000_IG183:                ;; offset=0x1478
       mov      rdi, gword ptr [rbp-0xD0]
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r12d, eax
       test     r12d, r12d
       jne      SHORT G_M000_IG185
 
G_M000_IG184:                ;; offset=0x148C
       mov      rdi, gword ptr [rbp-0xD0]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      r12d, eax
 
G_M000_IG185:                ;; offset=0x149C
       mov      rdi, gword ptr [rbp-0xD0]
       mov      eax, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x8C], eax
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      ecx, eax
       test     ecx, ecx
       jne      SHORT G_M000_IG187
 
G_M000_IG186:                ;; offset=0x14BA
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG188
 
G_M000_IG187:                ;; offset=0x14C5
       mov      eax, ecx
 
G_M000_IG188:                ;; offset=0x14C7
       test     r13d, r13d
       jne      SHORT G_M000_IG190
 
G_M000_IG189:                ;; offset=0x14CC
       mov      r8d, -1
       mov      r9d, 1
       jmp      SHORT G_M000_IG191
 
G_M000_IG190:                ;; offset=0x14DA
       mov      r8d, r15d
       xor      r9d, r9d
 
G_M000_IG191:                ;; offset=0x14E0
       mov      rdi, r14
       mov      esi, r12d
       mov      edx, dword ptr [rbp-0x8C]
       mov      ecx, eax
       call     [System.Buffers.ArrayPoolEventSource:BufferDropped(int,int,int,int,int):this]
       jmp      SHORT G_M000_IG193
 
G_M000_IG192:                ;; offset=0x14F6
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG193:                ;; offset=0x14FC
       add      rsp, 8
       ret      
 
; Total bytes of code 5377

