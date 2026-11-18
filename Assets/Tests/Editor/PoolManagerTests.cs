using DieDiceDie;
using NUnit.Framework;
using UnityEngine;

public class PoolManagerTests
{
    GameObject root;
    GameObject source;
    Transform storage;
    PoolManager pool;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("PoolTest");
        source = new GameObject("Source");
        source.transform.SetParent(root.transform);
        storage = new GameObject("Storage").transform;
        storage.SetParent(root.transform);
        storage.gameObject.SetActive(false);
        pool = new PoolManager(storage);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(root);

    [Test]
    public void PrewarmAndReuseDoNotCreateMoreObjects()
    {
        pool.Prewarm(source, 2);
        pool.Prewarm(source, 2);
        Assert.That(storage.childCount, Is.EqualTo(2));
        GameObject first = pool.Rent(source, root.transform);
        Assert.That(first.activeSelf, Is.False);
        first.SetActive(true);
        Assert.That(pool.Return(first), Is.True);
        Assert.That(first.activeSelf, Is.False);
        Assert.That(pool.Return(first), Is.False);
        Assert.That(pool.Rent(source, root.transform), Is.SameAs(first));
        Assert.That(pool.Rent(source, root.transform), Is.Not.SameAs(first));
    }

    [Test]
    public void DifferentSourcesStayInTheirOwnPools()
    {
        var other = new GameObject("Other");
        other.transform.SetParent(root.transform);
        var first = pool.Rent(source, root.transform);
        var second = pool.Rent(other, root.transform);
        pool.Return(first);
        pool.Return(second);
        Assert.That(pool.Rent(source, root.transform), Is.SameAs(first));
        Assert.That(pool.Rent(other, root.transform), Is.SameAs(second));
        Assert.That(pool.Return(other), Is.False);
    }
}
