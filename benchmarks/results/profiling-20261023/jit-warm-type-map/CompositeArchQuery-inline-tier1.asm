; Assembly listing for method Arch.Core.World:InlineQuery[Arch.Behaviors.Benchmarks.CompositeArchQuery,Arch.Behaviors.Benchmarks.Value,Arch.Behaviors.Benchmarks.Auxiliary](byref,byref):this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 7
; 6 inlinees with PGO data; 48 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rbx
       sub      rsp, 40
       lea      rbp, [rsp+0x50]
       mov      rbx, rdx
 
G_M000_IG02:                ;; offset=0x0016
       call     [Arch.Core.World:Query(byref):Arch.Core.Query:this]
       mov      r15, rax
       cmp      byte  ptr [r15], r15b
       mov      rdi, r15
       call     [Arch.Core.Query:Match():this]
       mov      rax, gword ptr [r15+0x10]
       mov      r15, gword ptr [rax+0x08]
       mov      r14d, dword ptr [rax+0x10]
       test     r15, r15
       je       G_M000_IG13
       mov      rax, 0x7F0DCF5DFDA8
       cmp      qword ptr [r15], rax
       jne      G_M000_IG14
       cmp      dword ptr [r15+0x08], r14d
       jb       G_M000_IG15
       add      r15, 16
 
G_M000_IG03:                ;; offset=0x0061
       xor      r13d, r13d
       dec      r14d
       mov      edi, r14d
       test     edi, edi
       jl       SHORT G_M000_IG05
 
G_M000_IG04:                ;; offset=0x006E
       movsxd   r11, r14d
       mov      r11, gword ptr [r15+8*r11]
       cmp      dword ptr [r11+0x40], 0
       jle      G_M000_IG16
       mov      r13d, dword ptr [r11+0x3C]
       inc      r13d
 
G_M000_IG05:                ;; offset=0x0087
       dec      r13d
       jns      SHORT G_M000_IG08
 
G_M000_IG06:                ;; offset=0x008C
       dec      r14d
       mov      r12d, r14d
       test     r12d, r12d
       jl       G_M000_IG12
       align    [0 bytes for IG07]
 
G_M000_IG07:                ;; offset=0x009B
       movsxd   rdi, r14d
       mov      rdi, gword ptr [r15+8*rdi]
       cmp      dword ptr [rdi+0x40], 0
       jle      G_M000_IG18
       mov      r13d, dword ptr [rdi+0x3C]
       mov      r14d, r12d
 
G_M000_IG08:                ;; offset=0x00B3
       movsxd   rdi, r14d
       mov      rdi, gword ptr [r15+8*rdi]
       mov      rdi, gword ptr [rdi+0x18]
       mov      rdi, gword ptr [rdi+0x10]
       cmp      byte  ptr [rdi], dil
       mov      r11d, r13d
       shl      r11, 5
       lea      rdi, bword ptr [rdi+r11+0x10]
       mov      r11, gword ptr [rdi+0x10]
       mov      rax, r11
       cmp      byte  ptr [rax], al
       mov      eax, dword ptr [rax+0x14]
       mov      rcx, gword ptr [rdi+0x08]
       mov      rdx, rcx
       cmp      byte  ptr [rdx], dl
       mov      r12, gword ptr [rdx+8*rax+0x10]
       cmp      byte  ptr [r12], r12b
       add      r12, 16
       cmp      byte  ptr [r11], r11b
       mov      r11d, dword ptr [r11+0x18]
       cmp      byte  ptr [rcx], cl
       mov      rax, gword ptr [rcx+8*r11+0x10]
       cmp      byte  ptr [rax], al
       add      rax, 16
       mov      edi, dword ptr [rdi+0x18]
 
G_M000_IG09:                ;; offset=0x010A
       dec      edi
       mov      rcx, rdi
       test     ecx, ecx
       jl       G_M000_IG05
 
G_M000_IG10:                ;; offset=0x0117
       mov      qword ptr [rbp-0x38], rcx
       lea      rdx, [4*rcx]
       lea      rsi, bword ptr [r12+rdx]
       mov      bword ptr [rbp-0x48], rsi
       mov      bword ptr [rbp-0x40], rax
       add      rdx, rax
       mov      bword ptr [rbp-0x50], rdx
       mov      r8d, dword ptr [rsi]
       mov      dword ptr [rbp-0x2C], r8d
       mov      rdi, gword ptr [rbx]
       mov      r9d, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [rbx+0x08]
       add      r9d, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [rbx+0x10]
       cmp      byte  ptr [rdi], dil
       inc      r9d
       mov      dword ptr [rbp-0x30], r9d
       mov      rdi, gword ptr [rbx+0x18]
       test     rdi, rdi
       jne      SHORT G_M000_IG17
       xor      r10d, r10d
 
G_M000_IG11:                ;; offset=0x0166
       mov      r8d, dword ptr [rbp-0x2C]
       add      r8d, dword ptr [rbp-0x30]
       add      r8d, r10d
       mov      rdi, gword ptr [rbx+0x20]
       add      r8d, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [rbx+0x28]
       add      r8d, dword ptr [rdi+0x08]
       mov      rsi, bword ptr [rbp-0x48]
       mov      dword ptr [rsi], r8d
       mov      rdx, bword ptr [rbp-0x50]
       inc      dword ptr [rdx]
       mov      rax, bword ptr [rbp-0x40]
       mov      rdi, qword ptr [rbp-0x38]
       jmp      G_M000_IG09
 
G_M000_IG12:                ;; offset=0x019B
       add      rsp, 40
       pop      rbx
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG13:                ;; offset=0x01AA
       test     r14d, r14d
       jne      SHORT G_M000_IG15
       xor      r15, r15
       xor      r14d, r14d
       jmp      G_M000_IG03
 
G_M000_IG14:                ;; offset=0x01BA
       call     [System.ThrowHelper:ThrowArrayTypeMismatchException()]
       int3     
 
G_M000_IG15:                ;; offset=0x01C1
       call     [System.ThrowHelper:ThrowArgumentOutOfRangeException()]
       int3     
 
G_M000_IG16:                ;; offset=0x01C8
       lea      r14d, [rdi-0x01]
       mov      edi, r14d
       test     edi, edi
       jge      G_M000_IG04
       jmp      G_M000_IG05
 
G_M000_IG17:                ;; offset=0x01DC
       mov      r11, 0x7F0DCD453B98
       call     [r11]Arch.Behaviors.Benchmarks.IAbsent:get_Step():int:this
       mov      r10d, eax
       jmp      G_M000_IG11
 
G_M000_IG18:                ;; offset=0x01F1
       lea      r14d, [r12-0x01]
       mov      r12d, r14d
       test     r12d, r12d
       jge      G_M000_IG07
       jmp      SHORT G_M000_IG12
 
; Total bytes of code 516

