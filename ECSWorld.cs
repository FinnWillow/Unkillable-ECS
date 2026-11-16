using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

[GlobalClass]
public partial class ECSWorld : Node3D {
    private bool _ticking;
    private readonly List<ECSSystem> _systems = [];
    private readonly List<ECSEntity> _entities = [];
    private readonly HashSet<ECSEntity> _dirty = [];
    private readonly HashSet<ECSEntity> _removed = [];

    public void AddSystem(ECSSystem system) {
        ArgumentNullException.ThrowIfNull(system);
        system.Attach(this);
        _systems.Add(system);

        foreach (ECSEntity entity in _entities) {
            system.Refresh(entity);
        }
    }

    public T GetSystem<T>() where T : ECSSystem {
        return _systems.OfType<T>().FirstOrDefault();
    }

    internal void MarkDirty(ECSEntity entity) {
        if (_ticking) {
            _dirty.Add(entity);
            return;
        }

        RefreshEntity(entity);
    }

    internal void Register(ECSEntity entity) {
        _entities.Add(entity);
        MarkDirty(entity);
        _removed.Remove(entity);
    }

    internal void Unregister(ECSEntity entity) {
        if (_ticking) {
            _removed.Add(entity);
            return;
        }

        RemoveNow(entity);
    }

    private void RemoveNow(ECSEntity entity) {
        _entities.Remove(entity);
        _dirty.Remove(entity);

        foreach (ECSSystem system in _systems) {
            system.Forget(entity);
        }
    }

    private void Flush() {
        foreach (ECSEntity entity in _removed) {
            RemoveNow(entity);
        }
        _removed.Clear();

        foreach (ECSEntity entity in _dirty) {
            RefreshEntity(entity);
        }
        _dirty.Clear();
    }

    public override void _Process(double delta) {
        base._Process(delta);

        foreach (ECSSystem system in _systems) {
            Act(() => system.OnProcess(delta));
        }
    }

    public override void _PhysicsProcess(double delta) {
        base._PhysicsProcess(delta);
        foreach (ECSSystem system in _systems) {
            Act(() => system.OnPhysics(delta));
        }
    }

    public override void _EnterTree() {
        base._EnterTree();
        AddSystems();
    }

    protected virtual void AddSystems() { }

    public void Integrate(ECSEntity entity, PhysicsDirectBodyState3D state) {
        foreach (ECSSystem system in _systems) {
            if (!system.Matches(entity)) {
                continue;
            }

            Act(() => system.OnIntegrate(entity, state));
        }
    }

    private void Act(Action action) {
        _ticking = true;
        try {
            action();
        } finally {
            _ticking = false;            
        }

        Flush();
    }

    private void RefreshEntity(ECSEntity entity) {
        foreach (ECSSystem system in _systems) {
            system.Refresh(entity);
        }
    }
}