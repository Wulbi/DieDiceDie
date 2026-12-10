using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bus for game progress moments (<see cref="GameProgressEventType"/>): listeners need not know who raises them.
/// State changes of one object (credits, the dice list) stay on that object's own C# events.
/// </summary>
[DefaultExecutionOrder(-100)]
public class EventManager : MonoBehaviour
{
    static EventManager instance;

    public static EventManager Instance => instance;
    public static bool HasInstance => instance != null;

    readonly Dictionary<GameProgressEventType, Action> eventTable = new();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    void OnDestroy()
    {
        if (instance != this)
            return;

        eventTable.Clear();
        instance = null;
    }

    public void AddListener(GameProgressEventType eventType, Action listener)
    {
        eventTable.TryGetValue(eventType, out Action current);
        eventTable[eventType] = current + listener;
    }

    /// <summary>Removes a listener added with <see cref="AddListener"/> (the same method on the same object).</summary>
    public void RemoveListener(GameProgressEventType eventType, Action listener)
    {
        if (!eventTable.TryGetValue(eventType, out Action current))
            return;

        current -= listener;
        if (current == null)
            eventTable.Remove(eventType);
        else
            eventTable[eventType] = current;
    }

    public void TriggerEvent(GameProgressEventType eventType)
    {
        if (eventTable.TryGetValue(eventType, out Action current))
            current.Fire();
    }
}
