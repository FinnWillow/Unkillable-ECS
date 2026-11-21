using Godot;
using System;

internal readonly record struct ECSEvent(
    ECSEventKind Kind,
    ECSEntity Entity,
    ECSComponent Component
);

internal enum ECSEventKind { 
    EntityAdded, 
    EntityRemoved, 
    ComponentAdded,
    ComponentChanged,
    ComponentRemoved,
}