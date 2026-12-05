using System;
using System.Collections.Generic;

/// <summary>
/// Gives every component type a small number, starting at 0
/// That represents its bit in the bitmask of the entity.
/// </summary>
public static class ComponentTypes {
    /// <summary>
    /// The maximum number of componet types there can be.
    /// The entity mask is a UInt128 (128 bits) with one bit
    /// per type.
    /// </summary>
    public const int Max = 128;

    /// <summary>
    /// A lookup table of all the component type ids.
    /// </summary>
    private static readonly Dictionary<Type, int> _ids = [];

    /// <summary>
    /// Gets the id of the component type, or a new one if it doesnt exist yet.
    /// </summary>
    /// <param name="type"></param>
    /// <exception cref="ArgumentNullException">If type is null</exception>
    /// <exception cref="ArgumentException">If type is not a subclass of ECSComponent</exception>
    /// <exception cref="InvalidOperationException">If the maximum number of component types has been reached
    /// </exception>
    /// <returns>The id of the already existing component type, or of the new type.</returns>
    public static int IdOf(Type type) {
        ArgumentNullException.ThrowIfNull(type);

        if (!type.IsSubclassOf(typeof(ECSComponent))) {
            throw new ArgumentException(
                $"\"{type}\" is not a subclass of ECSComponent."
            );
        }

        if (_ids.TryGetValue(type, out int id)) {
            return id;
        }

        if (_ids.Count >= Max) {
            throw new InvalidOperationException(
                $"Can't give \"{type}\" an id; max component types reached at {Max}"
            );
        }

        id = _ids.Count;
        _ids[type] = id;
        return id;
    }
}

/// <summary>
/// The id of the component type T, looked up once per type.
/// Use this when you know the type at compile time, like
/// get<Health>().
/// </summary>
/// <typeparam name="T">The type of the component.</typeparam>
public static class ComponentType<T> where T : ECSComponent {
    public static readonly int Id = ComponentTypes.IdOf(typeof(T)); 
}