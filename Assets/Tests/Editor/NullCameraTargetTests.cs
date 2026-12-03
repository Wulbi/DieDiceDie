using DieDiceDie.Characters;
using NUnit.Framework;
using UnityEngine;

public class NullCameraTargetTests
{
    GameObject _go;

    [TearDown]
    public void TearDown()
    {
        NullCameraTarget.Override = null;
        if (_go != null) Object.DestroyImmediate(_go);
    }

    [Test]
    public void EnabledOverride_IsCurrent()
    {
        _go = new GameObject("TestCam");
        var cam = _go.AddComponent<Camera>();
        NullCameraTarget.Override = cam;
        Assert.That(NullCameraTarget.Current, Is.EqualTo(cam));
    }

    [Test]
    public void InactiveOverride_FallsBackToMain()
    {
        _go = new GameObject("TestCam");
        var cam = _go.AddComponent<Camera>();
        _go.SetActive(false);
        NullCameraTarget.Override = cam;
        Assert.That(NullCameraTarget.Current == Camera.main, Is.True);
    }
}
