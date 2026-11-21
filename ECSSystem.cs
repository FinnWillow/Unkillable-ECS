using System;
using System.Collections.Generic;
using Godot;

public abstract class ECSSystem {
    public ECSWorld World { get; private set; }

    private UInt128 _require;
    private UInt128 _any;
    private UInt128 _excluded;
    private UInt128 Watched => _require | _any;
    private readonly List<ECSEntity> _entities = [];
    private readonly HashSet<ECSEntity> _members = [];
    
    protected IReadOnlyList<ECSEntity> FamilyEntities => _entities;

    protected void Require<T>() where T : ECSComponent {
        _require |= UInt128.One << ComponentType<T>.Id;
    }

    protected void Any<T>() where T : ECSComponent {
        _any |= UInt128.One << ComponentType<T>.Id;
    }

    protected void Exclude<T>() where T : ECSComponent {
        _excluded |= UInt128.One << ComponentType<T>.Id;
    }

    public bool Matches(ECSEntity entity) {
        return (entity.Mask & _require) == _require
            && (entity.Mask & _excluded) == 0
            && (_any == 0 || (entity.Mask & _any) != 0);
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

    internal bool Watches(int typeId) {
        return (Watched & (UInt128.One << typeId)) != 0;
    }

    internal void Handle(ECSEvent e) {
        ECSEntity entity = e.Entity;
        bool was = _members.Contains(entity);
        bool now = entity.InWorld && Matches(entity);

        if (!was && now) {
            Join(entity);
            return;
        }

        if (was && !now) {
            Leave(entity, e);
            return;
        }

        if (!now || e.Component == null || !Watches(e.Component.TypeId)) {
            return;
        }

        switch (e.Kind) {
            case ECSEventKind.ComponentAdded: {
                OnComponentAdded(entity, e.Component);
                break;
            }

            case ECSEventKind.ComponentChanged: {
                OnComponentChanged(entity, e.Component);
                break;
            }

            case ECSEventKind.ComponentRemoved: {
                OnComponentRemoved(entity, e.Component);
                break;
            }
        }
    }

    internal void Join(ECSEntity entity) {
        _entities.Add(entity);
        _members.Add(entity);

        OnEntityAdded(entity);
        UInt128 watched = entity.Mask & Watched;
        for (int id = 0; id < ComponentTypes.Max; id++) {
            if ((watched & (UInt128.One << id)) == 0) {
                continue;
            }

            foreach (ECSComponent component in entity.ComponentsOf(id)) {
                OnComponentAdded(entity, component);
            }
        }
    }

    internal void Leave(ECSEntity entity, ECSEvent e) {
        UInt128 watched = entity.Mask & Watched;
        for (int id = 0; id < ComponentTypes.Max; id++) {
            if ((watched & (UInt128.One << id)) == 0) {
                continue;
            }

            foreach (ECSComponent component in entity.ComponentsOf(id)) {
                OnComponentRemoved(entity, component);
            }
        }

        if (e.Kind == ECSEventKind.ComponentRemoved && Watches(e.Component.TypeId)) {
            OnComponentRemoved(entity, e.Component);
        }

        OnEntityRemoved(entity);
        _members.Remove(entity);
        _entities.Remove(entity);
    }

    protected virtual void OnAttach() { }
    public virtual void OnEntityAdded(ECSEntity entity) { }
    public virtual void OnComponentAdded(ECSEntity entity, ECSComponent component) { }
    public virtual void OnComponentChanged(ECSEntity entity, ECSComponent component) { }
    public virtual void OnComponentRemoved(ECSEntity entity, ECSComponent component) { }
    public virtual void OnEntityRemoved(ECSEntity entity) { }
    public virtual void OnProcess(double delta) { }
    public virtual void OnPhysics(double delta) { }
    public virtual void OnIntegrate(ECSEntity entity, PhysicsDirectBodyState3D state) { }
}