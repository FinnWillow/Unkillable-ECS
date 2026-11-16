using System;
using System.Collections.Generic;
using Godot;

public abstract class ECSSystem {
    public ECSWorld World { get; private set; }

    private UInt128 _family;
    private UInt128 _excluded;
    private readonly List<ECSEntity> _entities = [];
    private readonly HashSet<ECSEntity> _members = [];
    
    protected IReadOnlyList<ECSEntity> FamilyEntities => _entities;

    protected void Require<T>() where T : ECSComponent {
        _family |= UInt128.One << ComponentType<T>.Id;
    }

    protected void Exclude<T>() where T : ECSComponent {
        _excluded |= UInt128.One << ComponentType<T>.Id;
    }

    public bool Matches(ECSEntity entity) {
        return (entity.Mask & _family) == _family
            && (entity.Mask & _excluded) == 0;
    }

    internal void Refresh(ECSEntity entity) {
        bool shouldHave = Matches(entity);
        bool has = _members.Contains(entity);

        if (shouldHave == has) {
            return;
        }

        if (shouldHave) {
            _entities.Add(entity);
            _members.Add(entity);
            OnEntityAdded(entity);
        }

        if (has) {
            Forget(entity);
        }
    }

    internal void Attach(ECSWorld world) {
        if (World != null) {
            throw new InvalidOperationException(
                $"The system \"{GetType().Name}\" is already in world \"{World.GetPath()}\"."
            );
        }

        World = world;
        OnAttach();
    }

    internal void Forget(ECSEntity entity) {
        if (!_members.Remove(entity)) {
            return;
        }
        OnEntityRemoved(entity);

        _entities[_entities.IndexOf(entity)] = _entities[_entities.Count - 1];
        _entities.RemoveAt(_entities.Count - 1);
    }

    protected virtual void OnAttach() { }
    public virtual void OnEntityAdded(ECSEntity entity) { }
    public virtual void OnEntityRemoved(ECSEntity entity) { }
    public virtual void OnProcess(double delta) { }
    public virtual void OnPhysics(double delta) { }
    public virtual void OnIntegrate(ECSEntity entity, PhysicsDirectBodyState3D state) { }
}