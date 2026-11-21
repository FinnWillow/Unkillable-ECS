using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Represents one component to be used by an entity and to be ran by an entity.
/// </summary>
[GlobalClass]
public partial class ECSComponent : Node {
    public int TypeId { get; }
    public ECSEntity Entity { get; internal set; }

    protected ECSComponent() {
        TypeId = ComponentTypes.IdOf(GetType());
    }

    protected void MarkChanged() {
        Entity?.World.Enqueue(ECSEventKind.ComponentChanged, Entity, this);
    }
}