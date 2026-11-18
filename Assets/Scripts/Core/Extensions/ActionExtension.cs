using System;

internal static class ActionExtension
{
    public static void Fire(this Action action)
    {
        if (action == null)
            return;
        action();
    }

    public static void Fire<T>(this Action<T> action, T p1)
    {
        if (action == null)
            return;
        action(p1);
    }
}
