# Beans are archetype-level singletons, relocated per access

Conventional DI services are singleton-per-container. Arch.Bean inverts this: Bean instances are pooled per archetype (not per entity), and on each access a pooled Bean Graph is relocated to the current entity's chunk/slot. This delivers per-entity polymorphic behaviour without per-entity allocation, and keeps all type-resolution and Autowiring on the archetype-build path rather than the hot path.

The alternative — storing a Bean Graph per entity — was rejected because it scales memory with entity count and defeats the "hoist to archetype build" performance objective.