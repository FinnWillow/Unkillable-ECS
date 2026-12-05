# Unkillable ECS

A small Entity Component System for **Godot 4 in C#**, built for my game *Unkillable* and published on its own.

Most ECS libraries replace Godot's scene tree with their own world. This one works *with* it: entities are nodes, components are child nodes, and you build and edit entities in the Godot editor like any other scene. Systems are plain C# classes that react to which components an entity has.

The whole thing is 7 files and about 500 lines.

## How it fits together

```
GameWorld        (your subclass of ECSWorld: owns the systems)
└── Player       (any Node3D: the entity's Root)
    └── Entity   (ECSEntity)
        ├── Health        (an ECSComponent)
        ├── Weapon        (an ECSComponent)
        └── Stats         (a plain Node: just a folder for more components)
            └── Armor
```

| Class | What it is |
| --- | --- |
| `ECSWorld` | A `Node3D` that owns the systems and runs them every frame and physics tick. Entities find the nearest world above them. |
| `ECSEntity` | A `Node3D` that collects every component under it, including those inside plain `Node` folders. |
| `ECSComponent` | A `Node` holding data. Add it as a child of an entity, in the editor or from code. |
| `ECSSystem` | A plain C# class. It declares which components it needs and gets callbacks for matching entities. |
| `ECSBody` | A `RigidBody3D` that forwards `_IntegrateForces` to the systems, for physics-driven entities. |

## Example

```csharp
using Godot;

// A component: data on a node, editable in the inspector.
[GlobalClass]
public partial class Health : ECSComponent {
    [Export] public int Value = 100;

    public void Damage(int amount) {
        Value -= amount;
        MarkChanged(); // tells the systems watching Health
    }
}

// A system: runs for every entity that has a Health component.
public class DeathSystem : ECSSystem {
    public DeathSystem() {
        Require<Health>();
    }

    public override void OnComponentChanged(ECSEntity entity, ECSComponent component) {
        if (((Health)component).Value <= 0) {
            entity.Root.QueueFree();
        }
    }
}

// The world: the node you put at the top of your level.
[GlobalClass]
public partial class GameWorld : ECSWorld {
    protected override void AddSystems() {
        AddSystem(new DeathSystem());
    }
}
```

From code, entities work as you'd expect:

```csharp
entity.Add<Health>();
if (entity.TryGet(out Health health)) { health.Damage(10); }
bool armored = entity.Has<Armor>();
var all = entity.GetAll<Weapon>(); // an entity can hold several of one type
```

## Systems

A system picks its entities with three filters, all set in its constructor:

- `Require<T>()`: the entity must have every one of these.
- `Any<T>()`: the entity must have at least one of these.
- `Exclude<T>()`: the entity must have none of these.

Then it overrides the callbacks it needs:

| Callback | When |
| --- | --- |
| `OnEntityAdded` / `OnEntityRemoved` | An entity starts or stops matching the filters. |
| `OnComponentAdded` / `OnComponentChanged` / `OnComponentRemoved` | A watched component on a matching entity is added, marked changed, or removed. |
| `OnProcess(delta)` / `OnPhysics(delta)` | Every frame / physics tick. Matching entities are in `FamilyEntities`. |
| `OnIntegrate(entity, state)` | From `ECSBody._IntegrateForces`, for matching entities with a body. |

## Design notes

- **Bitmask matching.** Every component type gets an id the first time it is used, and each entity keeps a 128-bit mask of the types it has. Checking a system's filters is three bitwise operations. Ids are cached per type through a static generic class (`ComponentType<T>.Id`), so `Has<T>()` does no dictionary lookup.
- **Events are queued.** Adding or removing components while systems are running doesn't change anything under their feet. The changes are queued and handed to every system after the current one finishes.
- **Late systems catch up.** A system added after entities already exist still receives them, as if they had just been added.

## Limits

- At most 128 component types per project, because the mask is a `UInt128`.
- It organises game logic; it is not a cache-friendly archetype ECS. Components are nodes, so it trades raw speed for working naturally with the editor.
- The classes live in the global namespace.
- It's developed alongside *Unkillable*, so the API can still change.

## Requirements and setup

- Godot 4 with .NET support, and .NET 8 (it uses `UInt128` and C# 12 collection expressions).
- Copy the `.cs` files into your project, in any folder, and build.

## License

MIT. See [LICENSE](LICENSE).
