; Assembly listing for method Arch.Behaviors.BehaviorRuntime:ForEach[System.__Canon](System.Action`1[System.__Canon]):Arch.Behaviors.BehaviorIterationReport:this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 7
; 7 inlinees with PGO data; 121 single block inlinees; 32 inlinees without PGO data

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
       mov      rax, rsi
       mov      rcx, rdx
 
G_M000_IG02:                ;; offset=0x0050
       cmp      byte  ptr [rdi+0x69], 0
       jne      G_M000_IG86
       cmp      byte  ptr [rdi+0x68], 0
       jne      G_M000_IG87
       test     rcx, rcx
       je       G_M000_IG88
       xor      esi, esi
       mov      dword ptr [rbp-0x3C], esi
 
G_M000_IG03:                ;; offset=0x0072
       mov      gword ptr [rbp-0xB0], rsi
       mov      rsi, gword ptr [rdi+0x18]
       mov      rsi, gword ptr [rsi+0x30]
       mov      rsi, gword ptr [rsi+0x08]
       mov      esi, dword ptr [rsi+0x10]
       mov      dword ptr [rbp-0x40], esi
       test     esi, esi
       je       G_M000_IG83
 
G_M000_IG04:                ;; offset=0x0093
       mov      rdx, qword ptr [rax+0x18]
       mov      rdx, qword ptr [rdx+0x10]
       test     rdx, rdx
       je       G_M000_IG85
 
G_M000_IG05:                ;; offset=0x00A4
       mov      rdi, rdx
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      ecx, dword ptr [rax]
       mov      dword ptr [rbp-0x44], ecx
       mov      rdi, 0x7F6DBC401EF8
       mov      rbx, gword ptr [rdi]
       mov      r15, rbx
       mov      esi, dword ptr [rbp-0x40]
       mov      r14d, esi
       mov      rdi, 0x7F6DBC400380
       mov      r13, gword ptr [rdi]
       lea      edi, [r14-0x01]
       or       edi, 15
       xor      r12d, r12d
       lzcnt    r12d, edi
       xor      r12d, 31
       add      r12d, -3
       mov      rdi, 0x7F8D4A8D64E8
       mov      rax, 0x7F8D4B2DCCA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      G_M000_IG89
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       je       G_M000_IG89
 
G_M000_IG06:                ;; offset=0x011B
       mov      rdi, gword ptr [rax+0x10]
       test     rdi, rdi
       je       G_M000_IG91
       mov      eax, dword ptr [rdi+0x08]
       cmp      eax, r12d
       jbe      G_M000_IG91
       mov      eax, r12d
       shl      rax, 4
       mov      rcx, gword ptr [rdi+rax+0x10]
       test     rcx, rcx
       je       G_M000_IG91
       xor      rdx, rdx
       mov      gword ptr [rdi+rax+0x10], rdx
       cmp      byte  ptr [r13+0x9D], 0
       jne      G_M000_IG90
 
G_M000_IG07:                ;; offset=0x015E
       mov      gword ptr [rbp-0xB8], rcx
 
G_M000_IG08:                ;; offset=0x0165
       mov      rdi, gword ptr [rbp-0xA0]
       mov      rax, gword ptr [rdi+0x18]
       mov      rax, gword ptr [rax+0x30]
       mov      rax, gword ptr [rax+0x08]
       mov      rsi, gword ptr [rax+0x08]
       mov      ebx, dword ptr [rax+0x10]
       test     rsi, rsi
       je       G_M000_IG71
       mov      rax, 0x7F8CCD3DFDA8
       cmp      qword ptr [rsi], rax
       jne      G_M000_IG73
       cmp      dword ptr [rsi+0x08], ebx
       jb       G_M000_IG72
       add      rsi, 16
 
G_M000_IG09:                ;; offset=0x01A8
       lea      rax, bword ptr [rcx+0x10]
       mov      edx, dword ptr [rcx+0x08]
       cmp      ebx, edx
       jg       G_M000_IG75
       mov      edx, ebx
       shl      rdx, 3
       cmp      rdx, 0x4000
       ja       SHORT G_M000_IG13
 
G_M000_IG10:                ;; offset=0x01C6
       mov      rdi, rax
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7f8d4a9034e0)], 0
       jne      G_M000_IG74
 
G_M000_IG11:                ;; offset=0x01DB
       xor      edi, edi
       mov      dword ptr [rbp-0x48], edi
       jmp      G_M000_IG50
 
G_M000_IG12:                ;; offset=0x01E5
       mov      rdi, r15
       mov      rsi, r14
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG49
 
G_M000_IG13:                ;; offset=0x01F6
       mov      rdi, rax
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      SHORT G_M000_IG11
       align    [0 bytes for IG28]
 
G_M000_IG14:                ;; offset=0x0201
       mov      rax, qword ptr [rbp-0x38]
       mov      rdi, qword ptr [rax+0x18]
       mov      rcx, qword ptr [rdi+0x18]
       test     rcx, rcx
       je       G_M000_IG30
 
G_M000_IG15:                ;; offset=0x0216
       mov      rdi, gword ptr [rbp-0x50]
       mov      rsi, qword ptr [rcx+0x18]
       mov      rsi, qword ptr [rsi]
       mov      rcx, gword ptr [rdi+0x08]
       mov      rdi, gword ptr [rdi+0x58]
       mov      rdi, gword ptr [rdi+0x38]
       mov      edx, dword ptr [rbp-0x44]
       cmp      edx, dword ptr [rdi+0x08]
       jae      G_M000_IG47
       mov      r8d, edx
       mov      edi, dword ptr [rdi+4*r8+0x10]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG47
       mov      rcx, gword ptr [rcx+8*rdi+0x10]
       mov      r15, rcx
       test     r15, r15
       je       SHORT G_M000_IG18
 
G_M000_IG16:                ;; offset=0x0257
       cmp      qword ptr [r15], rsi
       je       SHORT G_M000_IG18
 
G_M000_IG17:                ;; offset=0x025C
       mov      rdi, rsi
       mov      rsi, rcx
       call     CORINFO_HELP_CHKCASTANY
       mov      r15, rax
       mov      rax, qword ptr [rbp-0x38]
 
G_M000_IG18:                ;; offset=0x026E
       xor      r14d, r14d
       test     r15, r15
       je       G_M000_IG40
 
G_M000_IG19:                ;; offset=0x027A
       mov      rdi, 0x7F8CCD7307C8
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG40
 
G_M000_IG20:                ;; offset=0x0295
       mov      rdi, 0x7F8CCD71EC10
       cmp      qword ptr [r15], rdi
       jne      G_M000_IG40
 
G_M000_IG21:                ;; offset=0x02A8
       mov      rdi, gword ptr [rbx+0x18]
       cmp      r14d, dword ptr [rdi+0x08]
       jge      G_M000_IG48
 
G_M000_IG22:                ;; offset=0x02B6
       mov      r13, gword ptr [rbp-0x50]
       cmp      byte  ptr [r13+0x6D], 0
       jne      G_M000_IG45
       cmp      byte  ptr [r13+0x6C], 0
       je       G_M000_IG46
       mov      rdi, gword ptr [r13+0x60]
       mov      byte  ptr [rdi+0x30], 0
       mov      dword ptr [rdi+0x28], r14d
       xor      esi, esi
       mov      dword ptr [rdi+0x2C], esi
       mov      r12, gword ptr [rdi+0x20]
       mov      r8, gword ptr [r12+0x18]
       mov      r9, gword ptr [r8+0x10]
       cmp      byte  ptr [r9], r9b
       mov      edi, r14d
       shl      rdi, 5
       lea      r12, bword ptr [r9+rdi+0x10]
       mov      r10, gword ptr [r13+0x30]
 
G_M000_IG23:                ;; offset=0x0301
       xor      r8d, r8d
       cmp      dword ptr [r10+0x08], 0
       jle      G_M000_IG26
 
G_M000_IG24:                ;; offset=0x030F
       mov      dword ptr [rbp-0x78], r8d
       mov      edi, r8d
       mov      gword ptr [rbp-0xE0], r10
       mov      r11, gword ptr [r10+8*rdi+0x10]
       mov      rdi, 0x7F8CCD71EC10
       cmp      qword ptr [r11], rdi
       jne      G_M000_IG41
       mov      rdi, gword ptr [r12+0x10]
       cmp      byte  ptr [rdi], dil
       mov      esi, dword ptr [rdi+0x14]
       mov      r9, gword ptr [r12+0x08]
       cmp      byte  ptr [r9], r9b
       mov      edi, esi
       mov      rsi, gword ptr [r9+8*rdi+0x10]
       mov      rdi, gword ptr [r11+0x08]
       mov      gword ptr [rbp-0xF0], rdi
       mov      gword ptr [rbp-0xE8], r11
       lea      rdi, bword ptr [r11+0x18]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0xE8]
       lea      rdi, bword ptr [rax+0x20]
       mov      rsi, gword ptr [rbp-0xF0]
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG25:                ;; offset=0x0381
       mov      r8d, dword ptr [rbp-0x78]
       inc      r8d
       mov      rax, gword ptr [rbp-0xE0]
       cmp      dword ptr [rax+0x08], r8d
       mov      r10, rax
       mov      rax, qword ptr [rbp-0x38]
       jg       G_M000_IG24
 
G_M000_IG26:                ;; offset=0x03A0
       mov      r8, gword ptr [r13+0x60]
       mov      byte  ptr [r8+0x30], 1
       mov      r8, gword ptr [rbx+0x18]
       mov      r9, gword ptr [r8+0x10]
       cmp      byte  ptr [r9], r9b
       mov      edi, r14d
       shl      rdi, 5
       lea      r12, bword ptr [r9+rdi+0x10]
       xor      r13d, r13d
       cmp      dword ptr [r12+0x18], 0
       jle      SHORT G_M000_IG29
 
G_M000_IG27:                ;; offset=0x03CB
       mov      rdi, 0x7F8CCD7307C8
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      SHORT G_M000_IG31
 
G_M000_IG28:                ;; offset=0x03E2
       mov      r10, gword ptr [rbp-0x50]
       mov      r10, gword ptr [r10+0x60]
       mov      dword ptr [r10+0x2C], r13d
       lea      r10, bword ptr [r15+0x18]
       mov      r11, gword ptr [r10]
       mov      r10, gword ptr [r10+0x08]
       mov      r10d, dword ptr [r10+0x2C]
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG47
       lea      r10, bword ptr [r11+4*r10+0x10]
       inc      dword ptr [r10]
       mov      r11d, dword ptr [rbp-0x3C]
       inc      r11d
       mov      dword ptr [rbp-0x3C], r11d
       inc      r13d
       cmp      r13d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG28
 
G_M000_IG29:                ;; offset=0x0424
       inc      r14d
       jmp      G_M000_IG21
 
G_M000_IG30:                ;; offset=0x042C
       mov      rdi, rax
       mov      rsi, 0x7F8CCD6565F0
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rcx, rax
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG15
       align    [0 bytes for IG31]
 
G_M000_IG31:                ;; offset=0x044B
       mov      r10, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [r10+0x60]
       mov      dword ptr [rdi+0x2C], r13d
       lea      r10, bword ptr [r15+0x18]
       mov      r11, gword ptr [r10]
       mov      rdi, gword ptr [r10+0x08]
       mov      r10d, dword ptr [rdi+0x2C]
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG47
       mov      edi, r10d
       lea      r10, bword ptr [r11+4*rdi+0x10]
       inc      dword ptr [r10]
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r13d
       cmp      r13d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG31
       jmp      SHORT G_M000_IG29
 
G_M000_IG32:                ;; offset=0x048F
       mov      r13, gword ptr [rbp-0x50]
       cmp      byte  ptr [r13+0x6D], 0
       jne      G_M000_IG45
       cmp      byte  ptr [r13+0x6C], 0
       je       G_M000_IG46
       mov      rdi, gword ptr [r13+0x60]
       mov      byte  ptr [rdi+0x30], 0
       mov      dword ptr [rdi+0x28], r14d
       xor      esi, esi
       mov      dword ptr [rdi+0x2C], esi
       mov      r12, gword ptr [rdi+0x20]
       mov      r8, gword ptr [r12+0x18]
       mov      r9, gword ptr [r8+0x10]
       cmp      byte  ptr [r9], r9b
       mov      edi, r14d
       shl      rdi, 5
       lea      r12, bword ptr [r9+rdi+0x10]
       mov      rdi, gword ptr [r13+0x30]
       mov      r8, rdi
 
G_M000_IG33:                ;; offset=0x04DD
       xor      r9d, r9d
       cmp      dword ptr [r8+0x08], 0
       jle      G_M000_IG36
 
G_M000_IG34:                ;; offset=0x04EB
       mov      dword ptr [rbp-0x78], r9d
       mov      edi, r9d
       mov      gword ptr [rbp-0xE0], r8
       mov      r11, gword ptr [r8+8*rdi+0x10]
       mov      r10, r11
       mov      rdi, 0x7F8CCD71EC10
       cmp      qword ptr [r10], rdi
       jne      G_M000_IG42
       mov      rdi, gword ptr [r12+0x10]
       cmp      byte  ptr [rdi], dil
       mov      esi, dword ptr [rdi+0x14]
       mov      rdi, gword ptr [r12+0x08]
       cmp      byte  ptr [rdi], dil
       mov      rsi, gword ptr [rdi+8*rsi+0x10]
       mov      rdi, gword ptr [r10+0x08]
       mov      gword ptr [rbp-0xF0], rdi
       mov      gword ptr [rbp-0xE8], r10
       lea      rdi, bword ptr [r10+0x18]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0xE8]
       lea      rdi, bword ptr [rax+0x20]
       mov      rsi, gword ptr [rbp-0xF0]
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG35:                ;; offset=0x055E
       mov      edi, dword ptr [rbp-0x78]
       inc      edi
       mov      r11, gword ptr [rbp-0xE0]
       cmp      dword ptr [r11+0x08], edi
       mov      r8, r11
       mov      r9d, edi
       mov      rax, qword ptr [rbp-0x38]
       jg       G_M000_IG34
 
G_M000_IG36:                ;; offset=0x057E
       mov      rdi, gword ptr [r13+0x60]
       mov      byte  ptr [rdi+0x30], 1
       mov      r8, gword ptr [rbx+0x18]
       mov      r9, gword ptr [r8+0x10]
       cmp      byte  ptr [r9], r9b
       mov      edi, r14d
       shl      rdi, 5
       lea      r12, bword ptr [r9+rdi+0x10]
       xor      r13d, r13d
       cmp      dword ptr [r12+0x18], 0
       jle      SHORT G_M000_IG39
 
G_M000_IG37:                ;; offset=0x05A8
       mov      r10, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [r10+0x60]
       mov      dword ptr [rdi+0x2C], r13d
       mov      rdi, 0x7F8CCD7307C8
       mov      rcx, gword ptr [rbp-0xA8]
       cmp      qword ptr [rcx+0x18], rdi
       jne      G_M000_IG43
       mov      rdi, 0x7F8CCD71EC10
       cmp      qword ptr [r15], rdi
       jne      G_M000_IG44
       lea      r10, bword ptr [r15+0x18]
       mov      r11, gword ptr [r10]
       mov      rdi, gword ptr [r10+0x08]
       mov      r10d, dword ptr [rdi+0x2C]
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG47
       mov      edi, r10d
       lea      r10, bword ptr [r11+4*rdi+0x10]
       inc      dword ptr [r10]
 
G_M000_IG38:                ;; offset=0x0606
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       inc      r13d
       cmp      r13d, dword ptr [r12+0x18]
       jl       SHORT G_M000_IG37
 
G_M000_IG39:                ;; offset=0x0618
       inc      r14d
 
G_M000_IG40:                ;; offset=0x061B
       mov      rdi, gword ptr [rbx+0x18]
       cmp      r14d, dword ptr [rdi+0x08]
       jl       G_M000_IG32
       jmp      G_M000_IG48
 
G_M000_IG41:                ;; offset=0x062E
       mov      rdi, r11
       mov      rsi, r12
       mov      r9, qword ptr [r11]
       mov      r9, qword ptr [r9+0x40]
       call     [r9+0x28]Arch.Behaviors.BehaviorBase:BindComponents(byref):this
       jmp      G_M000_IG25
 
G_M000_IG42:                ;; offset=0x0644
       mov      rdi, r10
       mov      rsi, r12
       mov      r10, qword ptr [r10]
       mov      r10, qword ptr [r10+0x40]
       call     [r10+0x28]Arch.Behaviors.BehaviorBase:BindComponents(byref):this
       jmp      G_M000_IG35
 
G_M000_IG43:                ;; offset=0x065A
       mov      rsi, r15
       mov      rcx, gword ptr [rbp-0xA8]
       mov      rdi, gword ptr [rcx+0x08]
       call     [rcx+0x18]System.Action`1[System.__Canon]:Invoke(System.__Canon):this
       mov      rax, qword ptr [rbp-0x38]
       jmp      SHORT G_M000_IG38
 
G_M000_IG44:                ;; offset=0x0671
       mov      rdi, r15
       mov      r11, 0x7F8CCB251058
       call     [r11]Arch.Behaviors.Benchmarks.IProbe:Touch():this
       mov      rax, qword ptr [rbp-0x38]
       jmp      G_M000_IG38
 
G_M000_IG45:                ;; offset=0x068A
       mov      rdi, 0x7F8CCC82D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x112B
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG46:                ;; offset=0x06C6
       mov      rdi, 0x7F8CCC82C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1147
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG47:                ;; offset=0x0702
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG48:                ;; offset=0x0708
       call     G_M000_IG108
       nop      
 
G_M000_IG49:                ;; offset=0x070E
       mov      edi, dword ptr [rbp-0x48]
       inc      edi
       mov      dword ptr [rbp-0x48], edi
 
G_M000_IG50:                ;; offset=0x0716
       mov      esi, dword ptr [rbp-0x40]
       cmp      dword ptr [rbp-0x48], esi
       jge      G_M000_IG59
 
G_M000_IG51:                ;; offset=0x0722
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       cmp      dword ptr [rbp-0x48], eax
       jae      G_M000_IG78
       mov      eax, dword ptr [rbp-0x48]
       mov      rbx, gword ptr [rdi+8*rax+0x10]
       cmp      dword ptr [rbx+0x40], 0
       je       SHORT G_M000_IG49
 
G_M000_IG52:                ;; offset=0x0743
       mov      rdi, gword ptr [rbp-0xA0]
       mov      rsi, rbx
       call     [Arch.Behaviors.BehaviorRuntime:GetResolutionPlanCore(Arch.Core.Archetype):Arch.Behaviors.BehaviorResolutionPlan:this]
       mov      rdx, rax
       lea      r9, [rbp-0x60]
       lea      r8, [rbp-0x58]
       mov      rsi, rbx
       mov      rdi, gword ptr [rbp-0xA0]
       mov      ecx, dword ptr [rbp-0x44]
       call     [Arch.Behaviors.BehaviorRuntime:TryBorrow(Arch.Core.Archetype,Arch.Behaviors.BehaviorResolutionPlan,int,byref,byref):bool:this]
       test     eax, eax
       je       SHORT G_M000_IG54
 
G_M000_IG53:                ;; offset=0x0775
       mov      rdi, gword ptr [rbp-0x58]
       mov      gword ptr [rbp-0x108], rdi
       mov      rdi, gword ptr [rbp-0x50]
       mov      gword ptr [rbp-0x110], rdi
       jmp      G_M000_IG14
 
G_M000_IG54:                ;; offset=0x0790
       mov      r15, gword ptr [rbp-0xB0]
       cmp      gword ptr [rbp-0xB0], 0
       jne      SHORT G_M000_IG57
 
G_M000_IG55:                ;; offset=0x07A1
       mov      rdi, 0x7F8CCD649DB8
       call     CORINFO_HELP_NEWSFAST
       mov      r15, rax
       test     byte  ptr [(reloc 0x7f8ccd64a040)], 1
       je       G_M000_IG76
 
G_M000_IG56:                ;; offset=0x07C0
       mov      rdi, 0x7F6DBC401F68
       mov      rsi, gword ptr [rdi]
       lea      rdi, bword ptr [r15+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xB0], r15
 
G_M000_IG57:                ;; offset=0x07DD
       mov      rdi, 0x7F8CCD356658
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
       jbe      G_M000_IG12
 
G_M000_IG58:                ;; offset=0x0818
       lea      eax, [rsi+0x01]
       mov      dword ptr [r15+0x10], eax
       mov      esi, esi
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       jmp      G_M000_IG49
 
G_M000_IG59:                ;; offset=0x0833
       mov      rdi, 0x7F8CCD3540F8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      esi, dword ptr [rbp-0x3C]
       mov      dword ptr [rbx+0x10], esi
       cmp      gword ptr [rbp-0xB0], 0
       je       G_M000_IG70
 
G_M000_IG60:                ;; offset=0x0859
       mov      rsi, gword ptr [rbp-0xB0]
       mov      rdi, 0x7F8CCD750A18
       call     [CORINFO_HELP_ISINSTANCEOFCLASS]
       test     rax, rax
       jne      G_M000_IG67
 
G_M000_IG61:                ;; offset=0x0879
       mov      rdi, gword ptr [rbp-0xB0]
       mov      r11, 0x7F8CCB251060
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       test     eax, eax
       je       SHORT G_M000_IG66
 
G_M000_IG62:                ;; offset=0x0891
       movsxd   rsi, eax
       mov      rdi, 0x7F8CCD64B3D8
       call     CORINFO_HELP_NEWARR_1_PTR
       mov      r15, rax
       mov      rdi, gword ptr [rbp-0xB0]
       mov      rsi, r15
       mov      r11, 0x7F8CCB251068
       xor      edx, edx
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:CopyTo(System.__Canon[],int):this
 
G_M000_IG63:                ;; offset=0x08BF
       test     r15, r15
       je       G_M000_IG77
       cmp      dword ptr [r15+0x08], 0
       je       SHORT G_M000_IG68
 
G_M000_IG64:                ;; offset=0x08CF
       mov      rdi, 0x7F8CCD750840
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rdi, bword ptr [r14+0x08]
       mov      rsi, r15
       call     CORINFO_HELP_ASSIGN_REF
 
G_M000_IG65:                ;; offset=0x08ED
       lea      rdi, bword ptr [rbx+0x08]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      gword ptr [rbp-0xC0], rbx
       jmp      G_M000_IG80
 
G_M000_IG66:                ;; offset=0x0905
       mov      rdi, 0x7F6DBC401F00
       mov      r15, gword ptr [rdi]
       jmp      SHORT G_M000_IG63
 
G_M000_IG67:                ;; offset=0x0914
       mov      rdi, rax
       mov      rax, qword ptr [rax]
       mov      rax, qword ptr [rax+0x48]
       call     [rax+0x30]System.Linq.Enumerable+Iterator`1[System.__Canon]:ToArray():System.__Canon[]:this
       mov      r15, rax
       jmp      SHORT G_M000_IG63
 
G_M000_IG68:                ;; offset=0x0926
       test     byte  ptr [(reloc 0x7f8ccd7509e8)], 1
       je       SHORT G_M000_IG79
 
G_M000_IG69:                ;; offset=0x092F
       mov      rdi, 0x7F6DBC401F70
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG65
 
G_M000_IG70:                ;; offset=0x093E
       mov      rdi, 0x7F6DBC401F00
       mov      r14, gword ptr [rdi]
       jmp      SHORT G_M000_IG65
 
G_M000_IG71:                ;; offset=0x094D
       test     ebx, ebx
       jne      SHORT G_M000_IG72
       xor      rsi, rsi
       xor      ebx, ebx
       jmp      G_M000_IG09
 
G_M000_IG72:                ;; offset=0x095A
       call     [System.ThrowHelper:ThrowArgumentOutOfRangeException()]
       int3     
 
G_M000_IG73:                ;; offset=0x0961
       call     [System.ThrowHelper:ThrowArrayTypeMismatchException()]
       int3     
 
G_M000_IG74:                ;; offset=0x0968
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG11
 
G_M000_IG75:                ;; offset=0x0972
       call     [System.ThrowHelper:ThrowArgumentException_DestinationTooShort()]
       int3     
 
G_M000_IG76:                ;; offset=0x0979
       mov      rdi, 0x7F8CCD649DB8
       call     CORINFO_HELP_GET_GCSTATIC_BASE
       jmp      G_M000_IG56
 
G_M000_IG77:                ;; offset=0x098D
       mov      edi, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3     
 
G_M000_IG78:                ;; offset=0x0999
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG79:                ;; offset=0x099F
       mov      rdi, 0x7F8CCD750840
       call     CORINFO_HELP_GET_GCSTATIC_BASE
       jmp      G_M000_IG69
 
G_M000_IG80:                ;; offset=0x09B3
       call     G_M000_IG119
       nop      
 
G_M000_IG81:                ;; offset=0x09B9
       mov      rax, gword ptr [rbp-0xC0]
 
G_M000_IG82:                ;; offset=0x09C0
       add      rsp, 232
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG83:                ;; offset=0x09D2
       mov      rdi, 0x7F8CCD3540F8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rdi, rbx
       xor      esi, esi
       xor      rdx, rdx
       call     [Arch.Behaviors.BehaviorIterationReport:.ctor(int,System.Collections.Generic.IEnumerable`1[Arch.Behaviors.BehaviorIterationSkip]):this]
       mov      rax, rbx
 
G_M000_IG84:                ;; offset=0x09F4
       add      rsp, 232
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG85:                ;; offset=0x0A06
       mov      rdi, rax
       mov      rsi, 0x7F8CCD656528
       call     [CORINFO_HELP_RUNTIMEHANDLE_METHOD]
       mov      rdx, rax
       jmp      G_M000_IG05
 
G_M000_IG86:                ;; offset=0x0A21
       mov      rdi, 0x7F8CCC82D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG87:                ;; offset=0x0A5D
       mov      rdi, 0x7F8CCC82C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG88:                ;; offset=0x0A99
       mov      rdi, 0x7F8CCC6ACAE8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x181B
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ArgumentNullException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG89:                ;; offset=0x0AD5
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       jmp      G_M000_IG06
 
G_M000_IG90:                ;; offset=0x0AE5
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
       jmp      G_M000_IG07
 
G_M000_IG91:                ;; offset=0x0B2B
       mov      rdi, gword ptr [r15+0x10]
       cmp      dword ptr [rdi+0x08], r12d
       jbe      G_M000_IG104
       mov      eax, r12d
       mov      rdi, gword ptr [rdi+8*rax+0x10]
       test     rdi, rdi
       je       G_M000_IG103
       mov      r14, gword ptr [rdi+0x08]
       mov      rdi, 0x7F8CCD74F830
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       cmp      byte  ptr [(reloc 0x7f8ccb24b1ec)], 0
       je       SHORT G_M000_IG92
       call     Interop+Sys:SchedGetCpu():int
       mov      ebx, eax
       jmp      SHORT G_M000_IG94
 
G_M000_IG92:                ;; offset=0x0B6F
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
       mov      ebx, dword ptr [rax+0x10]
       lea      ecx, [rbx-0x01]
       mov      dword ptr [rax+0x10], ecx
       movzx    rax, bx
       test     eax, eax
       jne      SHORT G_M000_IG93
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      ebx, eax
       jmp      SHORT G_M000_IG94
 
G_M000_IG93:                ;; offset=0x0B94
       sar      ebx, 16
 
G_M000_IG94:                ;; offset=0x0B97
       mov      rdi, 0x7F8CCD74F6D0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      eax, ebx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f8ccb24b1e0)]
       mov      ebx, edx
       xor      eax, eax
       jmp      G_M000_IG98
 
G_M000_IG95:                ;; offset=0x0BB9
       cmp      ebx, dword ptr [r14+0x08]
       jae      G_M000_IG106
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
       jbe      SHORT G_M000_IG96
       mov      edx, eax
       mov      rdx, gword ptr [rdi+8*rdx+0x10]
       mov      gword ptr [rbp-0xD0], rdx
       mov      esi, eax
       xor      r8, r8
       mov      gword ptr [rdi+8*rsi+0x10], r8
       mov      dword ptr [rcx+0x10], eax
 
G_M000_IG96:                ;; offset=0x0C15
       mov      rdi, rcx
       call     [System.Threading.Monitor:Exit(System.Object)]
       mov      rdi, gword ptr [rbp-0xD0]
       test     rdi, rdi
       jne      SHORT G_M000_IG99
       inc      ebx
       cmp      dword ptr [r14+0x08], ebx
       jne      SHORT G_M000_IG97
       xor      ebx, ebx
 
G_M000_IG97:                ;; offset=0x0C34
       mov      eax, dword ptr [rbp-0x74]
       inc      eax
 
G_M000_IG98:                ;; offset=0x0C39
       mov      dword ptr [rbp-0x74], eax
       cmp      dword ptr [r14+0x08], eax
       jg       G_M000_IG95
       jmp      SHORT G_M000_IG100
 
G_M000_IG99:                ;; offset=0x0C48
       mov      r14, rdi
       jmp      SHORT G_M000_IG101
 
G_M000_IG100:                ;; offset=0x0C4D
       xor      r14, r14
 
G_M000_IG101:                ;; offset=0x0C50
       test     r14, r14
       je       SHORT G_M000_IG103
       cmp      byte  ptr [r13+0x9D], 0
       je       SHORT G_M000_IG102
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
       jmp      G_M000_IG07
 
G_M000_IG102:                ;; offset=0x0C95
       mov      rcx, r14
       jmp      G_M000_IG07
 
G_M000_IG103:                ;; offset=0x0C9D
       mov      edi, 16
       shlx     r14d, edi, r12d
       jmp      SHORT G_M000_IG105
 
G_M000_IG104:                ;; offset=0x0CA9
       mov      edi, r14d
       mov      rsi, 0x7F8CC8601ED0
       call     [System.ArgumentOutOfRangeException:ThrowIfNegative[int](int,System.String)]
 
G_M000_IG105:                ;; offset=0x0CBC
       movsxd   rsi, r14d
       mov      rdi, 0x7F8CCD3DFDA8
       call     CORINFO_HELP_NEWARR_1_PTR
       mov      r14, rax
       cmp      byte  ptr [r13+0x9D], 0
       je       G_M000_IG107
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
       jmp      G_M000_IG07
 
G_M000_IG106:                ;; offset=0x0D55
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG107:                ;; offset=0x0D5B
       mov      rcx, r14
       jmp      G_M000_IG07
 
G_M000_IG108:                ;; offset=0x0D63
       push     rax
       vzeroupper 
 
G_M000_IG109:                ;; offset=0x0D67
       cmp      gword ptr [rbp-0x110], 0
       je       G_M000_IG118
       mov      rsi, gword ptr [rbp-0x110]
       mov      rsi, gword ptr [rsi+0x58]
       mov      rsi, gword ptr [rsi+0x18]
       mov      rdi, rsi
       cmp      byte  ptr [rdi+0x69], 0
       je       SHORT G_M000_IG111
 
G_M000_IG110:                ;; offset=0x0D8D
       mov      rdi, 0x7F8CCC82D168
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1829
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.ObjectDisposedException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG111:                ;; offset=0x0DC9
       cmp      byte  ptr [rdi+0x68], 0
       je       SHORT G_M000_IG113
 
G_M000_IG112:                ;; offset=0x0DCF
       mov      rdi, 0x7F8CCC82C4B0
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      edi, 0x1849
       mov      rsi, 0x7F8CCC441A08
       call     [CORINFO_HELP_STRCNS]
       mov      rsi, rax
       mov      rdi, rbx
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG113:                ;; offset=0x0E0B
       mov      rdi, gword ptr [rbp-0x110]
       mov      rdi, gword ptr [rdi+0x60]
       mov      byte  ptr [rdi+0x30], 0
       dec      dword ptr [rsi+0x64]
       mov      rsi, gword ptr [rbp-0x108]
       mov      rbx, gword ptr [rsi+0x30]
       mov      esi, dword ptr [rbx+0x18]
       mov      rdi, gword ptr [rbx+0x08]
       cmp      esi, dword ptr [rdi+0x08]
       jne      SHORT G_M000_IG115
 
G_M000_IG114:                ;; offset=0x0E34
       mov      esi, dword ptr [rbx+0x18]
       inc      esi
       mov      rdi, rbx
       call     [System.Collections.Generic.Queue`1[System.__Canon]:Grow(int):this]
 
G_M000_IG115:                ;; offset=0x0E42
       movsxd   rsi, dword ptr [rbx+0x14]
       mov      rdi, gword ptr [rbx+0x08]
       mov      rdx, gword ptr [rbp-0x110]
       call     CORINFO_HELP_ARRADDR_ST
       lea      rdi, bword ptr [rbx+0x14]
       mov      eax, dword ptr [rdi]
       inc      eax
       mov      rcx, gword ptr [rbx+0x08]
       cmp      dword ptr [rcx+0x08], eax
       jne      SHORT G_M000_IG117
 
G_M000_IG116:                ;; offset=0x0E67
       xor      eax, eax
 
G_M000_IG117:                ;; offset=0x0E69
       mov      dword ptr [rdi], eax
       inc      dword ptr [rbx+0x18]
       inc      dword ptr [rbx+0x1C]
 
G_M000_IG118:                ;; offset=0x0E71
       add      rsp, 8
       ret      
 
G_M000_IG119:                ;; offset=0x0E76
       push     rax
       vzeroupper 
 
G_M000_IG120:                ;; offset=0x0E7A
       mov      rdi, 0x7F6DBC401EF8
       mov      rbx, gword ptr [rdi]
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       dec      eax
       or       eax, 15
       xor      r15d, r15d
       lzcnt    r15d, eax
       xor      r15d, 31
       add      r15d, -3
       mov      rdi, 0x7F8D4A8D64E8
       mov      rax, 0x7F8D4B2DCCA0
       call     rax
       cmp      dword ptr [rax], 13
       jle      SHORT G_M000_IG121
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x68]
       test     rax, rax
       jne      SHORT G_M000_IG122
 
G_M000_IG121:                ;; offset=0x0ECE
       mov      edi, 13
       call     [CORINFO_HELP_GETDYNAMIC_GCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG122:                ;; offset=0x0ED9
       mov      r14, gword ptr [rax+0x10]
       test     r14, r14
       jne      SHORT G_M000_IG124
 
G_M000_IG123:                ;; offset=0x0EE2
       mov      rdi, rbx
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:InitializeTlsBucketsAndTrimming():System.Buffers.SharedArrayPoolThreadLocalArray[]:this]
       mov      r14, rax
 
G_M000_IG124:                ;; offset=0x0EEE
       xor      r13d, r13d
       mov      r12d, 1
       cmp      dword ptr [r14+0x08], r15d
       jbe      G_M000_IG160
 
G_M000_IG125:                ;; offset=0x0F01
       mov      r13d, 1
       mov      rdi, gword ptr [rbp-0xB8]
       mov      rsi, qword ptr [rdi]
       movzx    rax, word  ptr [rsi]
       mov      ecx, dword ptr [rdi+0x08]
       imul     rcx, rax
       lea      rax, bword ptr [rdi+0x10]
       test     dword ptr [rsi], 0x1000000
       jne      SHORT G_M000_IG127
 
G_M000_IG126:                ;; offset=0x0F27
       mov      rdi, rax
       mov      rsi, rcx
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      SHORT G_M000_IG128
 
G_M000_IG127:                ;; offset=0x0F35
       mov      rsi, rcx
       shr      rsi, 3
       mov      rdi, rax
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]
 
G_M000_IG128:                ;; offset=0x0F45
       mov      edi, 16
       shlx     edi, edi, r15d
       mov      rax, gword ptr [rbp-0xB8]
       cmp      dword ptr [rax+0x08], edi
       je       SHORT G_M000_IG130
 
G_M000_IG129:                ;; offset=0x0F5B
       mov      rdi, 0x7F8CCC15CD48
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentException_BufferNotFromPool():System.String]
       mov      r13, rax
       mov      edi, 0x46D
       mov      rsi, 0x7F8CCB244000
       call     [CORINFO_HELP_STRCNS]
       mov      rdx, rax
       mov      rsi, r13
       mov      rdi, rbx
       call     [System.ArgumentException:.ctor(System.String,System.String):this]
       mov      rdi, rbx
       call     CORINFO_HELP_THROW
       int3     
 
G_M000_IG130:                ;; offset=0x0FA3
       cmp      r15d, dword ptr [r14+0x08]
       jae      G_M000_IG178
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
       je       G_M000_IG160
 
G_M000_IG131:                ;; offset=0x0FE4
       mov      rdi, gword ptr [rbx+0x10]
       cmp      r15d, dword ptr [rdi+0x08]
       jae      G_M000_IG178
       mov      esi, r15d
       mov      rax, gword ptr [rdi+8*rsi+0x10]
       test     rax, rax
       jne      SHORT G_M000_IG133
 
G_M000_IG132:                ;; offset=0x0FFF
       mov      rdi, rbx
       mov      esi, r15d
       call     [System.Buffers.SharedArrayPool`1[System.__Canon]:CreatePerCorePartitions(int):System.Buffers.SharedArrayPoolPartitions:this]
 
G_M000_IG133:                ;; offset=0x100B
       mov      r12, gword ptr [rax+0x08]
       test     byte  ptr [(reloc 0x7f8ccd74f8a8)], 1
       jne      SHORT G_M000_IG135
 
G_M000_IG134:                ;; offset=0x1018
       mov      rdi, 0x7F8CCD74F830
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
 
G_M000_IG135:                ;; offset=0x1027
       cmp      byte  ptr [(reloc 0x7f8ccb24b1ec)], 0
       je       SHORT G_M000_IG137
 
G_M000_IG136:                ;; offset=0x1030
       call     Interop+Sys:SchedGetCpu():int
       mov      dword ptr [rbp-0x8C], eax
       mov      edx, dword ptr [rbp-0x8C]
       jmp      SHORT G_M000_IG142
 
G_M000_IG137:                ;; offset=0x1043
       mov      rdi, 0x7F8D4A8D64E8
       mov      rax, 0x7F8D4B2DCCA0
       call     rax
       cmp      dword ptr [rax], 14
       jle      SHORT G_M000_IG138
       mov      rdi, gword ptr [rax+0x08]
       mov      rax, bword ptr [rdi+0x70]
       test     rax, rax
       jne      SHORT G_M000_IG139
 
G_M000_IG138:                ;; offset=0x106B
       mov      edi, 14
       call     [CORINFO_HELP_GETDYNAMIC_NONGCTHREADSTATIC_BASE_NOCTOR_OPTIMIZED]
 
G_M000_IG139:                ;; offset=0x1076
       mov      ecx, dword ptr [rax+0x10]
       lea      edx, [rcx-0x01]
       mov      dword ptr [rax+0x10], edx
       movzx    rax, cx
       test     eax, eax
       jne      SHORT G_M000_IG141
 
G_M000_IG140:                ;; offset=0x1086
       call     [System.Threading.ProcessorIdCache:RefreshCurrentProcessorId():int]
       mov      edx, eax
       jmp      SHORT G_M000_IG142
 
G_M000_IG141:                ;; offset=0x1090
       mov      edx, ecx
       sar      edx, 16
 
G_M000_IG142:                ;; offset=0x1095
       test     byte  ptr [(reloc 0x7f8ccd74f738)], 1
       jne      SHORT G_M000_IG144
 
G_M000_IG143:                ;; offset=0x109E
       mov      dword ptr [rbp-0x8C], edx
       mov      rdi, 0x7F8CCD74F6D0
       call     CORINFO_HELP_GET_NONGCSTATIC_BASE
       mov      edx, dword ptr [rbp-0x8C]
 
G_M000_IG144:                ;; offset=0x10B9
       mov      eax, edx
       xor      edx, edx
       div      edx:eax, dword ptr [(reloc 0x7f8ccb24b1e0)]
       mov      eax, edx
       xor      ecx, ecx
       mov      dword ptr [rbp-0x88], ecx
       cmp      dword ptr [r12+0x08], 0
       jle      G_M000_IG159
 
G_M000_IG145:                ;; offset=0x10D9
       cmp      eax, dword ptr [r12+0x08]
       jae      G_M000_IG178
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
       jne      SHORT G_M000_IG147
 
G_M000_IG146:                ;; offset=0x110E
       mov      rdi, gword ptr [rbp-0x100]
       call     [System.Threading.Monitor:Enter_Slowpath(System.Object)]
 
G_M000_IG147:                ;; offset=0x111B
       mov      rax, gword ptr [rbp-0x100]
       mov      rdi, gword ptr [rax+0x08]
       mov      ecx, dword ptr [rax+0x10]
       mov      dword ptr [rbp-0x94], ecx
       cmp      dword ptr [rdi+0x08], ecx
       jbe      SHORT G_M000_IG151
 
G_M000_IG148:                ;; offset=0x1134
       test     ecx, ecx
       jne      SHORT G_M000_IG154
 
G_M000_IG149:                ;; offset=0x1138
       xor      esi, esi
       mov      dword ptr [rax+0x14], esi
 
G_M000_IG150:                ;; offset=0x113D
       movsxd   rsi, ecx
       lea      rdi, bword ptr [rdi+8*rsi+0x10]
       mov      rsi, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      edi, dword ptr [rbp-0x94]
       inc      edi
       mov      rax, gword ptr [rbp-0x100]
       mov      dword ptr [rax+0x10], edi
       mov      dword ptr [rbp-0x90], 1
 
G_M000_IG151:                ;; offset=0x1169
       mov      rdi, rax
       call     System.Threading.Monitor:Exit_FastPath(System.Object):int
       test     eax, eax
       je       SHORT G_M000_IG153
 
G_M000_IG152:                ;; offset=0x1175
       mov      edi, eax
       mov      rsi, gword ptr [rbp-0x100]
       call     [System.Threading.Monitor:Exit_Slowpath(int,System.Object)]
 
G_M000_IG153:                ;; offset=0x1184
       cmp      dword ptr [rbp-0x90], 0
       je       SHORT G_M000_IG155
       jmp      SHORT G_M000_IG158
 
G_M000_IG154:                ;; offset=0x118F
       jmp      SHORT G_M000_IG150
 
G_M000_IG155:                ;; offset=0x1191
       mov      eax, dword ptr [rbp-0x84]
       inc      eax
       mov      edi, eax
       cmp      dword ptr [r12+0x08], edi
       jne      SHORT G_M000_IG157
 
G_M000_IG156:                ;; offset=0x11A2
       xor      edi, edi
 
G_M000_IG157:                ;; offset=0x11A4
       mov      ecx, dword ptr [rbp-0x88]
       inc      ecx
       cmp      dword ptr [r12+0x08], ecx
       mov      dword ptr [rbp-0x88], ecx
       mov      eax, edi
       jg       G_M000_IG145
       jmp      SHORT G_M000_IG159
 
G_M000_IG158:                ;; offset=0x11C1
       mov      r12d, 1
       jmp      SHORT G_M000_IG160
 
G_M000_IG159:                ;; offset=0x11C9
       xor      r12d, r12d
 
G_M000_IG160:                ;; offset=0x11CC
       mov      rdi, 0x7F6DBC400380
       mov      r14, gword ptr [rdi]
       cmp      byte  ptr [r14+0x9D], 0
       je       G_M000_IG179
 
G_M000_IG161:                ;; offset=0x11E7
       mov      rax, gword ptr [rbp-0xB8]
       cmp      dword ptr [rax+0x08], 0
       je       G_M000_IG179
 
G_M000_IG162:                ;; offset=0x11F8
       mov      rdi, rax
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       test     eax, eax
       jne      SHORT G_M000_IG164
 
G_M000_IG163:                ;; offset=0x1204
       mov      rdi, gword ptr [rbp-0xB8]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      dword ptr [rbp-0x98], eax
       jmp      SHORT G_M000_IG165
 
G_M000_IG164:                ;; offset=0x1219
       mov      dword ptr [rbp-0x98], eax
 
G_M000_IG165:                ;; offset=0x121F
       mov      rdi, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x7C], ecx
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r8d, eax
       test     r8d, r8d
       jne      SHORT G_M000_IG167
 
G_M000_IG166:                ;; offset=0x123C
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG168
 
G_M000_IG167:                ;; offset=0x1247
       mov      eax, r8d
 
G_M000_IG168:                ;; offset=0x124A
       mov      rdi, r14
       mov      r8d, eax
       mov      edx, dword ptr [rbp-0x98]
       mov      ecx, dword ptr [rbp-0x7C]
       mov      esi, 3
       call     [System.Diagnostics.Tracing.EventSource:WriteEvent(int,int,int,int):this]
       test     r13d, r12d
       jne      G_M000_IG179
 
G_M000_IG169:                ;; offset=0x126D
       mov      rdi, gword ptr [rbp-0xB8]
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      r12d, eax
       test     r12d, r12d
       jne      SHORT G_M000_IG171
 
G_M000_IG170:                ;; offset=0x1281
       mov      rdi, gword ptr [rbp-0xB8]
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       mov      r12d, eax
 
G_M000_IG171:                ;; offset=0x1291
       mov      rdi, gword ptr [rbp-0xB8]
       mov      eax, dword ptr [rdi+0x08]
       mov      dword ptr [rbp-0x80], eax
       mov      rdi, rbx
       call     System.Runtime.CompilerServices.RuntimeHelpers:TryGetHashCode(System.Object):int
       mov      ecx, eax
       test     ecx, ecx
       jne      SHORT G_M000_IG173
 
G_M000_IG172:                ;; offset=0x12AC
       mov      rdi, rbx
       call     [System.Runtime.CompilerServices.RuntimeHelpers:<GetHashCode>g__GetHashCodeWorker|15_0(System.Object):int]
       jmp      SHORT G_M000_IG174
 
G_M000_IG173:                ;; offset=0x12B7
       mov      eax, ecx
 
G_M000_IG174:                ;; offset=0x12B9
       test     r13d, r13d
       jne      SHORT G_M000_IG176
 
G_M000_IG175:                ;; offset=0x12BE
       mov      r8d, -1
       mov      r9d, 1
       jmp      SHORT G_M000_IG177
 
G_M000_IG176:                ;; offset=0x12CC
       mov      r8d, r15d
       xor      r9d, r9d
 
G_M000_IG177:                ;; offset=0x12D2
       mov      rdi, r14
       mov      esi, r12d
       mov      edx, dword ptr [rbp-0x80]
       mov      ecx, eax
       call     [System.Buffers.ArrayPoolEventSource:BufferDropped(int,int,int,int,int):this]
       jmp      SHORT G_M000_IG179
 
G_M000_IG178:                ;; offset=0x12E5
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
G_M000_IG179:                ;; offset=0x12EB
       add      rsp, 8
       ret      
 
; Total bytes of code 4848

