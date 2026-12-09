using System.Reflection;
using DieDiceDie.UI;
using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace DieDiceDie.Tests
{
    public sealed class UIManagerSceneReloadTests
    {
        static readonly FieldInfo InstanceField = typeof(UIManager).GetField("_instance",
            BindingFlags.NonPublic | BindingFlags.Static);
        static readonly MethodInfo SceneLoaded = typeof(UIManager).GetMethod("OnSceneReloaded",
            BindingFlags.NonPublic | BindingFlags.Static);
        UIManager previousInstance;

        [SetUp]
        public void SetUp()
        {
            previousInstance = (UIManager)InstanceField.GetValue(null);
            InstanceField.SetValue(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            NotifySceneLoaded();
            InstanceField.SetValue(null, previousInstance);
        }

        [Test]
        public void LookingForAnExistingManagerDoesNotConstructOne()
        {
            Assert.That(UIManager.TryGetInstance(out var manager), Is.False);
            Assert.That(manager, Is.Null);
            Assert.That(InstanceField.GetValue(null), Is.Null);
        }

        [Test]
        public void SceneReloadKeepsTheOldManagerForTeardownAndDropsItBeforeStart()
        {
            var before = UIManager.Instance;

            UIManager.ResetForSceneReload();

            Assert.That(UIManager.TryGetInstance(out var duringUnload), Is.True);
            Assert.That(duringUnload, Is.SameAs(before));

            NotifySceneLoaded();

            Assert.That(UIManager.TryGetInstance(out _), Is.False);
        }

        [Test]
        public void ShellTeardownCannotRecreateAMissingManager()
        {
            typeof(CasinoShell).GetMethod("CloseMenusForTeardown", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, null);

            Assert.That(UIManager.TryGetInstance(out _), Is.False);
        }

        static void NotifySceneLoaded() => SceneLoaded.Invoke(null, new object[] { default(Scene), LoadSceneMode.Single });
    }
}
