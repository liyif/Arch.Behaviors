; Assembly listing for method Arch.Core.World:InlineQuery[Arch.Behaviors.Benchmarks.SimpleArchQuery,Arch.Behaviors.Benchmarks.Value](byref,byref):this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 4
; 5 inlinees with PGO data; 40 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     rbx
       push     rax
       lea      rbp, [rsp+0x10]
 
G_M000_IG02:                ;; offset=0x0008
       call     [Arch.Core.World:Query(byref):Arch.Core.Query:this]
       mov      rbx, rax
       cmp      byte  ptr [rbx], bl
       mov      rdi, rbx
       call     [Arch.Core.Query:Match():this]
       mov      rax, gword ptr [rbx+0x10]
       mov      rcx, gword ptr [rax+0x08]
       mov      ebx, dword ptr [rax+0x10]
       test     rcx, rcx
       je       G_M000_IG12
       mov      rax, 0x7F0DCF5DFDA8
       cmp      qword ptr [rcx], rax
       jne      G_M000_IG13
       cmp      dword ptr [rcx+0x08], ebx
       jb       G_M000_IG14
       add      rcx, 16
 
G_M000_IG03:                ;; offset=0x0050
       xor      eax, eax
       dec      ebx
       mov      edx, ebx
       test     edx, edx
       jl       SHORT G_M000_IG05
 
G_M000_IG04:                ;; offset=0x005A
       movsxd   rdi, ebx
       mov      rdi, gword ptr [rcx+8*rdi]
       cmp      dword ptr [rdi+0x40], 0
       jle      G_M000_IG15
       mov      eax, dword ptr [rdi+0x3C]
       inc      eax
 
G_M000_IG05:                ;; offset=0x0070
       jmp      SHORT G_M000_IG09
       align    [0 bytes for IG06]
 
G_M000_IG06:                ;; offset=0x0075
       movsxd   rax, ebx
       mov      rax, gword ptr [rcx+8*rax]
       cmp      dword ptr [rax+0x40], 0
       jle      G_M000_IG16
       mov      eax, dword ptr [rax+0x3C]
       mov      ebx, edx
 
G_M000_IG07:                ;; offset=0x008B
       movsxd   rdx, ebx
       mov      rdx, gword ptr [rcx+8*rdx]
       mov      rdx, gword ptr [rdx+0x18]
       mov      rdx, gword ptr [rdx+0x10]
       cmp      byte  ptr [rdx], dl
       mov      edi, eax
       shl      rdi, 5
       lea      rdx, bword ptr [rdx+rdi+0x10]
       mov      rdi, gword ptr [rdx+0x10]
       cmp      byte  ptr [rdi], dil
       mov      edi, dword ptr [rdi+0x14]
       mov      rsi, gword ptr [rdx+0x08]
       cmp      byte  ptr [rsi], sil
       mov      rdi, gword ptr [rsi+8*rdi+0x10]
       cmp      byte  ptr [rdi], dil
       add      rdi, 16
       mov      edx, dword ptr [rdx+0x18]
       dec      edx
       mov      esi, edx
       test     esi, esi
       jl       SHORT G_M000_IG09
       align    [1 bytes for IG08]
 
G_M000_IG08:                ;; offset=0x00D0
       movsxd   rdx, edx
       lea      rdx, bword ptr [rdi+4*rdx]
       inc      dword ptr [rdx]
       lea      edx, [rsi-0x01]
       mov      esi, edx
       test     esi, esi
       jge      SHORT G_M000_IG08
 
G_M000_IG09:                ;; offset=0x00E2
       dec      eax
       jns      SHORT G_M000_IG07
 
G_M000_IG10:                ;; offset=0x00E6
       dec      ebx
       mov      edx, ebx
       test     edx, edx
       jge      SHORT G_M000_IG06
 
G_M000_IG11:                ;; offset=0x00EE
       add      rsp, 8
       pop      rbx
       pop      rbp
       ret      
 
G_M000_IG12:                ;; offset=0x00F5
       test     ebx, ebx
       jne      SHORT G_M000_IG14
       xor      rcx, rcx
       xor      ebx, ebx
       jmp      G_M000_IG03
 
G_M000_IG13:                ;; offset=0x0102
       call     [System.ThrowHelper:ThrowArrayTypeMismatchException()]
       int3     
 
G_M000_IG14:                ;; offset=0x0109
       call     [System.ThrowHelper:ThrowArgumentOutOfRangeException()]
       int3     
 
G_M000_IG15:                ;; offset=0x0110
       lea      ebx, [rdx-0x01]
       mov      edx, ebx
       test     edx, edx
       jge      G_M000_IG04
       jmp      G_M000_IG05
 
G_M000_IG16:                ;; offset=0x0122
       lea      ebx, [rdx-0x01]
       mov      edx, ebx
       test     edx, edx
       jge      G_M000_IG06
       jmp      SHORT G_M000_IG11
 
; Total bytes of code 305

