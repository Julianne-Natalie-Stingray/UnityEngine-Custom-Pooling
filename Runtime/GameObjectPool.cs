using System;
using UnityEngine;

/// <summary>
/// GameObject 池: 以 prefab 为模板; 内部复用 ComponentPool&lt;Transform&gt;, 对外返回 GameObject.
/// 归属: GrignardReagent.Pooling.
/// 不负责: 活跃数上限与抢占(由调用方决定).
/// </summary>
public sealed class GameObjectPool : IDisposable
{
    private readonly ComponentPool<Transform> pool;

    public int MaxTotal => pool.MaxTotal;
    public int CountAll => pool.CountAll;
    public int CountActive => pool.CountActive;
    public int CountInactive => pool.CountInactive;

    /// <summary>prefab 必须非空; root 可为空.</summary>
    public GameObjectPool(
        GameObject prefab,
        Transform root,
        int maxTotal,
        int defaultCapacity = 10,
        bool collectionCheck = true,
        Action<GameObject> onGet = null,
        Action<GameObject> onReturn = null)
    {
        if (prefab == null)
            throw new ArgumentNullException(nameof(prefab));

        Action<Transform> getTransform = onGet == null
            ? null
            : transform => onGet(transform.gameObject);

        Action<Transform> returnTransform = onReturn == null
            ? null
            : transform => onReturn(transform.gameObject);

        pool = new(
            prefab.transform,
            root,
            maxTotal,
            defaultCapacity,
            collectionCheck,
            getTransform,
            returnTransform);
    }

    /// <summary>池空且已达 MaxTotal 时返回 null.</summary>
    public GameObject Get()
    {
        Transform item = pool.Get();
        return item != null ? item.gameObject : null;
    }

    /// <summary>幂等: 重复释放、外来对象或已销毁对象只记警告并忽略.</summary>
    public void Release(GameObject item)
    {
        if (item == null)
        {
            Debug.LogWarning("[Pooling] Release of a null or destroyed GameObject.");
            return;
        }

        pool.Release(item.transform);
    }

    public void ReleaseAll()
        => pool.ReleaseAll();

    public void Clear(bool destroyActive = false)
        => pool.Clear(destroyActive);

    public void Dispose()
        => pool.Dispose();

    public void Prewarm(int count)
        => pool.Prewarm(count);
}
