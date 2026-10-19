using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>GameObjectPool 的 EditMode 语义测试.</summary>
public sealed class GameObjectPoolTests
{
    private GameObject prefab;
    private GameObject root;

    [SetUp]
    public void SetUp()
    {
        prefab = new GameObject("PoolGoPrefab");
        root = new GameObject("PoolGoRoot");
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(root);
        UnityEngine.Object.DestroyImmediate(prefab);
    }

    private GameObjectPool CreatePool(int maxTotal, int capacity = 4)
        => new(prefab, root.transform, maxTotal, capacity);

    [Test]
    public void Get_CreatesUntilMaxTotal_ThenReturnsNull()
    {
        GameObjectPool pool = CreatePool(2);

        Assert.IsNotNull(pool.Get());
        Assert.IsNotNull(pool.Get());
        Assert.IsNull(pool.Get());

        Assert.AreEqual(2, pool.CountAll);
        Assert.AreEqual(2, pool.CountActive);
        Assert.AreEqual(0, pool.CountInactive);
    }

    [Test]
    public void Release_ReusesSameGameObject()
    {
        GameObjectPool pool = CreatePool(2);
        GameObject first = pool.Get();
        pool.Release(first);

        GameObject second = pool.Get();
        Assert.AreSame(first, second);
    }

    [Test]
    public void Release_Null_LogsAndIgnores()
    {
        GameObjectPool pool = CreatePool(2);

        LogAssert.Expect(LogType.Warning, new Regex("null or destroyed GameObject"));
        pool.Release(null);

        Assert.AreEqual(0, pool.CountAll);
    }

    [Test]
    public void Release_Foreign_LogsAndIgnores()
    {
        GameObjectPool pool = CreatePool(2);
        GameObject foreign = new GameObject("Foreign");

        try
        {
            LogAssert.Expect(LogType.Warning, new Regex("non-active"));
            pool.Release(foreign);
            Assert.AreEqual(0, pool.CountAll);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(foreign);
        }
    }

    [Test]
    public void Prewarm_CreatesInactive()
    {
        GameObjectPool pool = CreatePool(3);
        pool.Prewarm(2);

        Assert.AreEqual(2, pool.CountAll);
        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(2, pool.CountInactive);
    }

    [Test]
    public void Clear_True_DestroysAll()
    {
        GameObjectPool pool = CreatePool(2);
        pool.Get();
        pool.Get();

        pool.Clear(true);

        Assert.AreEqual(0, pool.CountAll);
        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(0, pool.CountInactive);
    }
}
