using System;
using System.Collections;
using System.Collections.Generic;
using Godot;

[GlobalClass]
public partial class ECSEntity : Node3D {
    public ECSWorld World { get; private set; }
    public ECSBody Body;
    public Node3D Root;
    public UInt128 Mask { get; private set; }
    internal bool InWorld { get; private set; }

    private readonly IList[] _components = new IList[ComponentTypes.Max];
    internal IList ComponentsOf(int typeId) => _components[typeId];

    public override void _EnterTree() {
        base._EnterTree();
        Root = GetParent<Node3D>();
        FindWorld();
        InWorld = true;
        World.Register(this);
        ChildEnteredTree += ChildEnterTree;
        ChildExitingTree += ChildExitTree;
    }

    public override void _ExitTree() {
        base._ExitTree();
        InWorld = false;
        World.Unregister(this);
        ChildEnteredTree -= ChildEnterTree;
        ChildExitingTree -= ChildExitTree;
    }

    private void ChildEnterTree(Node node) {
        if (IsContainer(node)) {
            node.ChildEnteredTree += ChildEnterTree;
            node.ChildExitingTree += ChildExitTree;
            return;
        }
        
        if (node is not ECSComponent comp) {
            throw new ArgumentException($"\"{node.GetPath()}\" node is not a component.");
        }

        _components[comp.TypeId] ??= (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(comp.GetType())
        );

        comp.Entity = this;
        _components[comp.TypeId].Add(comp);
        Mask |= UInt128.One << comp.TypeId;

        World.Enqueue(ECSEventKind.ComponentAdded, this, comp);
    }

    private void ChildExitTree(Node node) {
        if (IsContainer(node)) {
            node.ChildEnteredTree -= ChildEnterTree;
            node.ChildExitingTree -= ChildExitTree;
            return;
        }

        if (node is not ECSComponent comp) {
            return;
        }

        IList list = _components[comp.TypeId];
        list.Remove(comp);
        comp.Entity = null;
        if (list.Count == 0) {
            Mask &= ~(UInt128.One << comp.TypeId);
        }

        World.Enqueue(ECSEventKind.ComponentRemoved, this, comp);
    }

    private static bool IsContainer(Node node) {
        return node.GetType() == typeof(Node);
    }

    private void FindWorld() {
        for (Node node = GetParent(); node != null; node = node.GetParent()) {
            if (node is ECSWorld found) {
                World = found;
                return;
            }
        }

        throw new InvalidOperationException($"No ECSWorld above \"{GetPath()}\".");
    }

    public bool Has<T>() where T : ECSComponent {
        return (Mask & (UInt128.One << ComponentType<T>.Id)) != 0;
    }

    public bool TryGet<T>(out T component) where T : ECSComponent {
        IList list = _components[ComponentType<T>.Id];
        if (list == null || list.Count == 0) {
            component = null;
            return false;
        }

        component = (T)list[0];
        return true;
    }

    public T Get<T>() where T : ECSComponent {
        if (!TryGet(out T component)) {
            throw new InvalidOperationException($"Entity \"{GetPath()}\" has no {typeof(T).Name}.");
        }

        return component;
    }

    public T Add<T>() where T : ECSComponent, new() {
        return Add<T>(new());
    }

    public T Add<T>(T component) where T : ECSComponent {
        if (component.Name == "") {
            component.Name = typeof(T).Name;
        }
        
        AddChild(component);
        return component;
    }

    public IReadOnlyList<T> GetAll<T>() where T : ECSComponent {
        return (IReadOnlyList<T>)_components[ComponentType<T>.Id] ?? [];
    }
}