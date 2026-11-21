using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

[GlobalClass]
public partial class ECSWorld : Node3D {
    private bool _busy;
    private readonly List<ECSSystem> _systems = [];
    private readonly List<ECSEntity> _entities = [];
    private readonly List<ECSEvent> _queue = [];

    public override void _Process(double delta) {
        base._Process(delta);
        _busy = true;
        try {
            foreach (ECSSystem system in _systems) {
                system.OnProcess(delta);
                Flush();
            }
        } finally {
            _busy = false;
        }
    }

    public override void _PhysicsProcess(double delta) {
        base._PhysicsProcess(delta);
        _busy = true;
        try {
            foreach (ECSSystem system in _systems) {
                system.OnPhysics(delta);
                Flush();
            }
        } finally {
            _busy = false;
        }
    }

    public override void _EnterTree() {
        base._EnterTree();
        AddSystems();
    }

    public void Integrate(ECSEntity entity, PhysicsDirectBodyState3D state) {
        _busy = true;
        try {
            foreach (ECSSystem system in _systems) {
                if (!system.Matches(entity)) {
                    continue;
                }

                system.OnIntegrate(entity, state);
                Flush();
            }
        } finally {
            _busy = false;
        }
    }

    public void AddSystem(ECSSystem system) {
        ArgumentNullException.ThrowIfNull(system);
        system.Attach(this);
        _systems.Add(system);

        foreach (ECSEntity entity in _entities) {
            system.Handle(new(ECSEventKind.EntityAdded, entity, null));
        }
    }

    public T GetSystem<T>() where T : ECSSystem {
        return _systems.OfType<T>().FirstOrDefault();
    }

    internal void Register(ECSEntity entity) {
        _entities.Add(entity);
        Enqueue(ECSEventKind.EntityAdded, entity);
    }

    internal void Unregister(ECSEntity entity) {
        _entities.Remove(entity);
        Enqueue(ECSEventKind.EntityRemoved, entity);
    }

    internal void Enqueue(ECSEventKind kind, ECSEntity entity, ECSComponent component = null) {
        _queue.Add(new(kind, entity, component));
        if (_busy) {
            return;
        }

        _busy = true;
        try {
            Flush();
        } finally {
            _busy = false;
        }
    }

    private void Flush() {
        try {
            for (int i = 0; i < _queue.Count; i++) {
                foreach (ECSSystem system in _systems) {
                    system.Handle(_queue[i]);
                }
            }
        } finally {
            _queue.Clear();
        }
    }

    protected virtual void AddSystems() { }
}