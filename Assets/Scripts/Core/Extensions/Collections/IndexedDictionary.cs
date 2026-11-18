using System;
using System.Collections;
using System.Collections.Generic;

public class NameComparer : IEqualityComparer<string>
{
    public bool Equals(string x, string y) => x == y;
    public int GetHashCode(string type) => type.GetHashCode();
}

public sealed class IndexedDictionary<TK, TV> : IEnumerable, IDictionary<TK, TV>, ICollection<KeyValuePair<TK, TV>>, IEnumerable<KeyValuePair<TK, TV>>
{
    private readonly Dictionary<TK, TV> _dictionary;
    private readonly List<KeyValuePair<TK, TV>> _list;
    private readonly IEqualityComparer<TK> _keyComparer;

    public IndexedDictionary()
    {
        this._keyComparer = IndexedDictionary<TK, TV>.GetKeyComparer();
        this._list = new List<KeyValuePair<TK, TV>>();
        this._dictionary = new Dictionary<TK, TV>(this._keyComparer);
    }

    public IndexedDictionary(int capacity)
    {
        this._keyComparer = IndexedDictionary<TK, TV>.GetKeyComparer();
        this._list = new List<KeyValuePair<TK, TV>>(capacity);
        this._dictionary = new Dictionary<TK, TV>(capacity, this._keyComparer);
    }

    IEnumerator IEnumerable.GetEnumerator() => (IEnumerator)this.GetEnumerator();

    private static IEqualityComparer<TK> GetKeyComparer() => typeof(TK) == typeof(string) ? new NameComparer() as IEqualityComparer<TK> : (IEqualityComparer<TK>)EqualityComparer<TK>.Default;

    public IEnumerator<KeyValuePair<TK, TV>> GetEnumerator() => (IEnumerator<KeyValuePair<TK, TV>>)this._list.GetEnumerator();

    public void Add(KeyValuePair<TK, TV> item)
    {
        this.Add(item.Key, item.Value);
    }

    public void Clear()
    {
        this._dictionary.Clear();
        this._list.Clear();
    }

    public bool Contains(KeyValuePair<TK, TV> item)
    {
        TV v;
        return this._dictionary.TryGetValue(item.Key, out v) && object.Equals((object)v, (object)item);
    }

    public void CopyTo(KeyValuePair<TK, TV>[] array, int arrayIndex)
    {
        this._list.CopyTo(array, arrayIndex);
    }

    public bool Remove(KeyValuePair<TK, TV> item)
    {
        TV v;
        if (this._dictionary.TryGetValue(item.Key, out v) && object.Equals((object)v, (object)item))
        {
            this._dictionary.Remove(item.Key);
            this._list.RemoveAt(this._list.FindIndex((Predicate<KeyValuePair<TK, TV>>)(listItem => this._keyComparer.Equals(listItem.Key, item.Key))));
        }
        return false;
    }

    public int Count => this._list.Count;

    public bool IsReadOnly => false;

    public bool ContainsKey(TK key) => this._dictionary.ContainsKey(key);

    public void Add(TK key, TV value)
    {
        if (this._dictionary.ContainsKey(key))
            throw new ArgumentException("Trying to insert duplicate key in ordered dictionary: " + (object)key);
        this._dictionary.Add(key, value);
        this._list.Add(new KeyValuePair<TK, TV>(key, value));
    }

    public bool Remove(TK key)
    {
        if (!this._dictionary.ContainsKey(key))
            return false;
        int index = this.GetIndex(key);
        this._dictionary.Remove(key);
        this._list.RemoveAt(index);
        return true;
    }

    public bool TryGetValue(TK key, out TV value)
    {
        return this._dictionary.TryGetValue(key, out value);
    }

    public TV this[TK key]
    {
        get
        {
            try
            {
                return this._dictionary[key];
            }
            catch (KeyNotFoundException ex)
            {
                throw new KeyNotFoundException("Missing key: " + (object)key, (Exception)ex);
            }
        }
        set
        {
            int index = this.GetIndex(key);
            KeyValuePair<TK, TV> keyValuePair = new KeyValuePair<TK, TV>(key, value);
            if (index >= 0)
                this._list[index] = keyValuePair;
            else
                this._list.Add(keyValuePair);
            this._dictionary[key] = value;
        }
    }

    public ICollection<TK> Keys => (ICollection<TK>)new IndexedDictionary<TK, TV>.KeyCollection(this);

    public ICollection<TV> Values => (ICollection<TV>)new IndexedDictionary<TK, TV>.ValueCollection(this);

    public int GetIndex(TK key)
    {
        if (this._dictionary.ContainsKey(key))
        {
            for (int index = 0; index < this._list.Count; ++index)
            {
                if (this._keyComparer.Equals(key, this._list[index].Key))
                    return index;
            }
        }
        return -1;
    }

    public KeyValuePair<TK, TV> GetAt(int index) => this._list[index];

    public void InsertAt(int index, TK key, TV value)
    {
        if (this._dictionary.ContainsKey(key))
            throw new ArgumentException("Trying to insert duplicate key in ordered dictionary: " + (object)key);
        this._dictionary.Add(key, value);
        this._list.Insert(index, new KeyValuePair<TK, TV>(key, value));
    }

    public void RemoveAt(int index)
    {
        KeyValuePair<TK, TV> keyValuePair = this._list[index];
        this._list.RemoveAt(index);
        this._dictionary.Remove(keyValuePair.Key);
    }

    public void ChangeKey(TK oldKey, TK newKey)
    {
        TV v;
        if (!this._dictionary.TryGetValue(oldKey, out v))
            return;
        int index = this.GetIndex(oldKey);
        this.Remove(oldKey);
        this.InsertAt(index, newKey, v);
    }

    public void Sort(Comparison<TV> comparison)
    {
        this._list.Sort((Comparison<KeyValuePair<TK, TV>>)((entry1, entry2) => comparison(entry1.Value, entry2.Value)));
    }

    public sealed class KeyCollection : IDisposable, IEnumerator, IEnumerable, ICollection<TK>, IEnumerable<TK>, IEnumerator<TK>
    {
        private int _currentIndex = -1;
        private readonly IndexedDictionary<TK, TV> _data;

        public KeyCollection(IndexedDictionary<TK, TV> data)
        {
            this._data = data;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return (IEnumerator)this.GetEnumerator();
        }

        object IEnumerator.Current
        {
            get
            {
                return (object)this.Current;
            }
        }

        public IEnumerator<TK> GetEnumerator()
        {
            return (IEnumerator<TK>)this;
        }

        public void Add(TK item)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public bool Contains(TK item)
        {
            return this._data.ContainsKey(item);
        }

        public void CopyTo(TK[] array, int arrayIndex)
        {
            List<KeyValuePair<TK, TV>> list = this._data._list;
            for (int index = 0; index < list.Count; ++index)
                array[index + arrayIndex] = list[index].Key;
        }

        public bool Remove(TK item)
        {
            throw new NotImplementedException();
        }

        public int Count
        {
            get
            {
                return this._data.Count;
            }
        }

        public bool IsReadOnly
        {
            get
            {
                return true;
            }
        }

        public void Dispose()
        {
        }

        public bool MoveNext()
        {
            ++this._currentIndex;
            return this._currentIndex < this.Count;
        }

        public void Reset()
        {
            this._currentIndex = -1;
        }

        public TK Current
        {
            get
            {
                return this._data._list[this._currentIndex].Key;
            }
        }
    }

    public sealed class ValueCollection : IDisposable, IEnumerator, IEnumerable, ICollection<TV>, IEnumerable<TV>, IEnumerator<TV>
    {
        private int _currentIndex = -1;
        private readonly IndexedDictionary<TK, TV> _data;

        public ValueCollection(IndexedDictionary<TK, TV> data) => this._data = data;

        IEnumerator IEnumerable.GetEnumerator() => (IEnumerator)this.GetEnumerator();

        object IEnumerator.Current => (object)this.Current;

        public IEnumerator<TV> GetEnumerator() => (IEnumerator<TV>)this;

        public void Add(TV item) => throw new NotImplementedException();

        public void Clear() => throw new NotImplementedException();

        public bool Contains(TV item) => this._data._dictionary.ContainsValue(item);

        public void CopyTo(TV[] array, int arrayIndex)
        {
            List<KeyValuePair<TK, TV>> list = this._data._list;
            for (int index = 0; index < list.Count; ++index)
                array[index + arrayIndex] = list[index].Value;
        }

        public bool Remove(TV item) => throw new NotImplementedException();

        public int Count => this._data.Count;

        public bool IsReadOnly => true;

        public void Dispose()
        {
        }

        public bool MoveNext()
        {
            ++this._currentIndex;
            return this._currentIndex < this.Count;
        }

        public void Reset() => this._currentIndex = -1;
        public TV Current => this._data._list[this._currentIndex].Value;
    }
}