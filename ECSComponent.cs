using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Represents one component to be used by an entity and to be ran by an entity.
/// </summary>
[GlobalClass]
public partial class ECSComponent : Node {
    public int TypeId { get; }

    protected ECSComponent() {
        TypeId = ComponentTypes.IdOf(GetType());
    }
}