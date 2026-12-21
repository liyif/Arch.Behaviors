; Assembly listing for method Arch.Behaviors.Benchmarks.CompositeBehavior:Touch():this (Tier1)
; Emitting BLENDED_CODE for generic X64 + VEX + EVEX on Unix
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 139104
; 2 inlinees with PGO data; 9 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     rbx
       lea      rbp, [rsp+0x20]
       mov      rbx, rdi
 
G_M000_IG02:                ;; offset=0x0010
       mov      rdi, gword ptr [rbx+0x10]
       mov      r15d, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [rbx+0x18]
       add      r15d, dword ptr [rdi+0x08]
       mov      rdi, gword ptr [rbx+0x40]
       mov      r11, 0x7F0A9CDE1320
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG08
       mov      r14d, 1
 
G_M000_IG03:                ;; offset=0x003D
       add      r15d, r14d
       mov      rdi, gword ptr [rbx+0x48]
       test     rdi, rdi
       jne      G_M000_IG09
       xor      r14d, r14d
 
G_M000_IG04:                ;; offset=0x0050
       mov      rdi, gword ptr [rbx+0x50]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG11
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG10
       mov      r13d, dword ptr [rdi+0x08]
 
G_M000_IG05:                ;; offset=0x0082
       add      r15d, r14d
       add      r15d, r13d
       mov      rdi, gword ptr [rbx+0x58]
       mov      r11, 0x7F0A9D03F508
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG13
       mov      rdi, gword ptr [rdi+0x08]
       mov      r11, 0x7F0A9D03F448
       cmp      qword ptr [rdi], r11
       jne      G_M000_IG12
       mov      r13d, dword ptr [rdi+0x08]
 
G_M000_IG06:                ;; offset=0x00BA
       add      r15d, r13d
       lea      rax, bword ptr [rbx+0x20]
       mov      rcx, gword ptr [rax]
       mov      rax, gword ptr [rax+0x08]
       mov      eax, dword ptr [rax+0x2C]
       cmp      eax, dword ptr [rcx+0x08]
       jae      G_M000_IG14
       lea      rax, bword ptr [rcx+4*rax+0x10]
       add      dword ptr [rax], r15d
       add      rbx, 48
       mov      rax, gword ptr [rbx]
       mov      rcx, gword ptr [rbx+0x08]
       mov      ecx, dword ptr [rcx+0x2C]
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG14
       lea      rax, bword ptr [rax+4*rcx+0x10]
       inc      dword ptr [rax]
 
G_M000_IG07:                ;; offset=0x00FA
       pop      rbx
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret      
 
G_M000_IG08:                ;; offset=0x0103
       mov      r11, 0x7F0A9AC50F30
       call     [r11]Arch.Behaviors.Benchmarks.ILeaf:get_Step():int:this
       mov      r14d, eax
       jmp      G_M000_IG03
 
G_M000_IG09:                ;; offset=0x0118
       mov      r11, 0x7F0A9AC50F38
       call     [r11]Arch.Behaviors.Benchmarks.IAbsent:get_Step():int:this
       mov      r14d, eax
       jmp      G_M000_IG04
 
G_M000_IG10:                ;; offset=0x012D
       mov      r11, 0x7F0A9AC50F50
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      r13d, eax
       jmp      G_M000_IG05
 
G_M000_IG11:                ;; offset=0x0142
       mov      r11, 0x7F0A9AC50F40
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       add      r15d, r14d
       add      r15d, eax
       mov      rdi, gword ptr [rbx+0x58]
       jmp      SHORT G_M000_IG13
 
G_M000_IG12:                ;; offset=0x015B
       mov      r11, 0x7F0A9AC50F58
       call     [r11]System.Collections.Generic.ICollection`1[System.__Canon]:get_Count():int:this
       mov      r13d, eax
       jmp      G_M000_IG06
 
G_M000_IG13:                ;; offset=0x0170
       mov      r11, 0x7F0A9AC50F48
       call     [r11]System.Collections.Generic.IReadOnlyCollection`1[System.__Canon]:get_Count():int:this
       mov      r13d, eax
       jmp      G_M000_IG06
 
G_M000_IG14:                ;; offset=0x0185
       call     CORINFO_HELP_RNGCHKFAIL
       int3     
 
; Total bytes of code 395

