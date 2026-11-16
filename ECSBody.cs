using System;
using Godot;

[GlobalClass]
public partial class ECSBody : RigidBody3D {
    [Export] public ECSEntity Entity = null;

    public override void _EnterTree() {
        base._EnterTree();
        if (Entity == null) {
            throw new ArgumentNullException($"\"{GetPath()}\" node's entity is not set. ");    
        }

        Entity.Body = this;
    }

    public override void _IntegrateForces(PhysicsDirectBodyState3D state) {
        base._IntegrateForces(state);
        Entity.World.Integrate(Entity, state); 
    }
}