using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class EventManager : MonoBehaviour
{
    static EventManager instance;

    public static EventManager Instance => instance;
    public static bool HasInstance => instance != null;

    Dictionary<GameProgressEventType, Delegate> eventTable = new();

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

    public void AddListener<T>(GameProgressEventType eventType, Action<T> listener)
    {
        if (eventTable.TryGetValue(eventType, out Delegate del))
            eventTable[eventType] = Delegate.Combine(del, listener);
        else
            eventTable[eventType] = listener;
    }

    public void RemoveListener<T>(GameProgressEventType eventType, Action<T> listener)
    {
        if (!eventTable.TryGetValue(eventType, out Delegate del))
            return;

        del = Delegate.Remove(del, listener);
        if (del == null)
            eventTable.Remove(eventType);
        else
            eventTable[eventType] = del;
    }

    public void TriggerEvent<T>(GameProgressEventType eventType, T param)
    {
        if (!eventTable.TryGetValue(eventType, out Delegate del))
            return;

        if (del is Action<T> callback)
            callback.Fire(param);
        else
            Debug.LogWarning($"이벤트 {eventType} 타입이 일치하지 않음. 현재 등록된 타입: {del.GetType()}");
    }

    public void AddListener(GameProgressEventType eventType, Action listener)
    {
        AddListener<object>(eventType, _ => listener());
    }

    public void RemoveListener(GameProgressEventType eventType, Action listener)
    {
        RemoveListener<object>(eventType, _ => listener());
    }

    public void TriggerEvent(GameProgressEventType eventType)
    {
        TriggerEvent<object>(eventType, null);
    }
}
