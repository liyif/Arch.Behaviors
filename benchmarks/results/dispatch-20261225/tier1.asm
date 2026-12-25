; same = dynamic PGO, off = DOTNET_TieredPGO=0. Launch 1. Addresses and namespace prefixes elided.
; same Classes-1 Arch.Behaviors.DamageBenchmarks.DamageBehavior:TakeDamage():this (Tier1)
G_M000_IG06:                ;; offset=0x0070
       mov      edi, r12d
       mov      rdi, gword ptr [r13+8*rdi+0x10]
       mov      rsi, <address>
       cmp      qword ptr [rdi], rsi
       jne      G_M000_IG20

G_M000_IG07:                ;; offset=0x008B
       add      rdi, 16
       mov      rsi, gword ptr [rdi]
       mov      rdi, gword ptr [rdi+0x08]
       mov      edi, dword ptr [rdi+0x2C]
       cmp      edi, dword ptr [rsi+0x08]
       jae      G_M000_IG25
       sub      r14d, dword ptr [rsi+4*rdi+0x10]
       test     r14d, r14d
       jle      G_M000_IG19


; same ManyOnly-1 Arch.Behaviors.DamageBenchmarks.DamageBehavior:TakeDamage():this (Tier1)
G_M000_IG06:                ;; offset=0x0070
       mov      edi, r12d
       mov      rdi, gword ptr [r13+8*rdi+0x10]
       mov      rsi, <address>
       cmp      qword ptr [rdi], rsi
       jne      G_M000_IG20

G_M000_IG07:                ;; offset=0x008B
       add      rdi, 8
       add      rdi, 8
       mov      rsi, gword ptr [rdi]
       mov      rdi, gword ptr [rdi+0x08]
       mov      edi, dword ptr [rdi+0x2C]
       cmp      edi, dword ptr [rsi+0x08]
       jae      G_M000_IG25
       sub      r14d, dword ptr [rsi+4*rdi+0x10]
       test     r14d, r14d
       jle      G_M000_IG19

; same Hybrid-1 Arch.Behaviors.BehaviorRuntime:ForEach[System.__Canon](System.Action`1[System.__Canon]):Arch.Behaviors.BehaviorIterationReport:this (Tier1)

G_M000_IG34:                ;; offset=0x043F
       mov      rdi, r15
       call     [DirectEmbedded`2[ValueBossCalculator,ValueShieldBehavior]:TakeDamage():this]

G_M000_IG35:                ;; offset=0x0448
       mov      edi, dword ptr [rbp-0x3C]
       inc      edi
       mov      dword ptr [rbp-0x3C], edi
       mov      esi, dword ptr [rbp-0x64]
       inc      esi
       cmp      esi, dword ptr [r12+0x18]
       jge      G_M000_IG25

G_M000_IG36:                ;; offset=0x0460
       mov      rax, qword ptr [rbp-0x38]
       mov      r8, gword ptr [rbp-0x50]
       mov      rdi, gword ptr [r8+0x60]
       mov      dword ptr [rbp-0x64], esi
       mov      dword ptr [rdi+0x2C], esi
       mov      rdi, <address>
       cmp      qword ptr [r15], rdi
       je       SHORT G_M000_IG34

G_M000_IG37:                ;; offset=0x0481
       mov      rdi, r15
       mov      r11, <address>
       call     [r11]IDamageable:TakeDamage():this
       jmp      SHORT G_M000_IG35


; same Hybrid-1 Arch.Behaviors.DamageBenchmarks.DirectEmbedded`2[Arch.Behaviors.DamageBenchmarks.ValueBossCalculator,Arch.Behaviors.DamageBenchmarks.ValueShieldBehavior]:TakeDamage():this (Tier1)
       call     [r11]IModifier:Modify(int):int:this
       call     [r11]IListener:OnDamage(int):this
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 535

; same Embedded-1 Arch.Behaviors.DamageBenchmarks.EmbeddedDamage`2[Arch.Behaviors.DamageBenchmarks.ValueStandardCalculator,Arch.Behaviors.DamageBenchmarks.ValueShieldBehavior]:TakeDamage():this (Tier1)
       call     [r11]IModifier:Modify(int):int:this
       call     [r11]IListener:OnDamage(int):this
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 501

; same Classes-1 Arch.Behaviors.DamageBenchmarks.DamageBehavior:TakeDamage():this (Tier1)
       call     [r11]ICalculator:Calculate(byref):int:this
       call     [r11]IModifier:Modify(int):int:this
       call     [r11]IListener:OnDamage(int):this
       call     [r11]IShield:Absorb(int):int:this
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 589

; off Hybrid-1 Arch.Behaviors.DamageBenchmarks.DirectEmbedded`2[Arch.Behaviors.DamageBenchmarks.ValueBossCalculator,Arch.Behaviors.DamageBenchmarks.ValueShieldBehavior]:TakeDamage():this (Tier1)
       call     [Rules:Calculate(byref):int]
       call     [r11]IModifier:Modify(int):int:this
       call     [r11]IListener:OnDamage(int):this
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 323

; off Embedded-1 Arch.Behaviors.DamageBenchmarks.EmbeddedDamage`2[Arch.Behaviors.DamageBenchmarks.ValueStandardCalculator,Arch.Behaviors.DamageBenchmarks.ValueShieldBehavior]:TakeDamage():this (Tier1)
       tail.jmp [ValueDamage:Run[ValueStandardCalculator,ValueShieldBehavior](byref,byref,byref,IModifier[],byref,IListener[])]
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 90

; off Classes-1 Arch.Behaviors.DamageBenchmarks.DamageBehavior:TakeDamage():this (Tier1)
       call     [r11]ICalculator:Calculate(byref):int:this
       call     [r11]IModifier:Modify(int):int:this
       call     [r11]IShield:Absorb(int):int:this
       call     [r11]IListener:OnDamage(int):this
       call     CORINFO_HELP_RNGCHKFAIL
; Total bytes of code 253

; same Hybrid-1 Arch.Behaviors.DamageBenchmarks.DirectEmbedded`2[Arch.Behaviors.DamageBenchmarks.ValueBossCalculator,Arch.Behaviors.DamageBenchmarks.ValueShieldBehavior]:BindComponents(byref):this (Tier1)
       call     [rax+0x18]Arch.Behaviors.BehaviorValue+Binder`1[ValueBossCalculator]:Invoke(byref,byref):this
       tail.jmp [rax+0x18]Arch.Behaviors.BehaviorValue+Binder`1[ValueShieldBehavior]:Invoke(byref,byref):this
; Total bytes of code 173
