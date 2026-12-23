using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Dynamic object pool increases performance by storing and reusing objects
/// in this way cost to add new objects to the scene is dramatically reduced.
/// Only use Node objects which can be instantiated independently and are
/// not dependent on other objects. Objects raise RemovedFromScene to return to the pool.
///
/// Some spare objects are always kept ready. When they run low, one more is made in every frame, because many at once
/// are a stutter in the middle of a battle.
///
/// Pooled objects are disabled (<see cref="Node.ProcessModeEnum.Disabled"/>): their scripts,
/// timers, animations and tweens stop, and their bodies and areas leave the physics world.
/// The process mode is changed deferred, because objects are often taken or returned from
/// a physics callback, where the physics world can't be changed. Deferred calls run in
/// order, so an object returned and taken again in the same frame ends up enabled.
///
/// Not thread-safe: Godot calls it from the main thread only.
/// </summary>
/// <typeparam name="T">Any Node2D with IPoolable interface</typeparam>
public class ObjectPool<T> where T : Node2D, IPoolable
{
    /// <summary>Of the starting size, one in this many is kept as a spare.</summary>
    private const int SpareDivider = 2;
    private readonly Stack<T> pool = new();
    private readonly HashSet<T> available = [];
    private readonly Node root;
    private readonly PackedScene nodeScene;
    private readonly int spare;
    private readonly Action<T>? prepare;
    /// <summary>All of them, also those in use.</summary>
    private int made;
    private bool isGrowing;

    // Not a primary constructor: the pool is filled here, and each item subscribes
    // to Release, which a primary constructor can't do without a body.
    /// <param name="prepare">Called once for each object after it is made.</param>
    public ObjectPool(Node parent, PackedScene packedScene, int startingSize, Action<T>? prepare = null)
    {
        this.prepare = prepare;
        root = parent;
        nodeScene = packedScene;
        spare = startingSize / SpareDivider;
        for (int i = 0; i < startingSize; i++)
        {
            Make();
        }
    }

    /// <summary>How many still have to be made before this many can be in use at once, with some to spare.</summary>
    public int MissingFor(int count) => Math.Max(count + spare - made, 0);

    public T Take()
    {
        if (pool.Count == 0)
        {
            Make();
        }
        T item = pool.Pop();
        available.Remove(item);
        item.SetDeferred(Node.PropertyName.ProcessMode, Variant.From(Node.ProcessModeEnum.Inherit));
        item.AddToScene();
        GrowIfLow();
        return item;
    }

    private void Release(IPoolable source)
    {
        T item = (T)source;
        // An object can be removed twice (for example hit by two things in one frame); pool it once.
        if (!available.Add(item))
        {
            return;
        }
        item.SetDeferred(Node.PropertyName.ProcessMode, Variant.From(Node.ProcessModeEnum.Disabled));
        pool.Push(item);
    }

    /// <summary>Makes one object in the next frame, and so on until there are enough spare ones.</summary>
    private void GrowIfLow()
    {
        if (isGrowing || pool.Count >= spare)
        {
            return;
        }
        isGrowing = true;
        root.GetTree().Connect(SceneTree.SignalName.ProcessFrame, Callable.From(Grow), (uint)GodotObject.ConnectFlags.OneShot);
    }

    private void Grow()
    {
        isGrowing = false;
        // The scene can be gone by now, or some came back.
        if (GodotObject.IsInstanceValid(root) && root.IsInsideTree() && pool.Count < spare)
        {
            Make();
            GrowIfLow();
        }
    }

    /// <summary>Makes one more.</summary>
    public void Make()
    {
        T item = nodeScene.Instantiate<T>();
        // Disabled before it enters the tree, so it never joins the physics world while pooled.
        item.ProcessMode = Node.ProcessModeEnum.Disabled;
        item.RemovedFromScene += Release;
        root.AddChild(item);
        prepare?.Invoke(item);
        item.RemoveFromScene();
        made++;
    }
}
