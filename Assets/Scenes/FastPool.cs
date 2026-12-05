using System;
using System.Collections.Generic;
using UnityEngine;

namespace IncreGame
{
    class FastPool<T> where T : struct
    {
        public T[] items;
        int count;
        Stack<int> freeIndex;
        public int Count => count;

        public FastPool(int capacity)
        {
            items = new T[capacity];
            count = 0;
            freeIndex = new Stack<int>();
        }

        public bool IsNewIndex(out int index)
        {
            if (freeIndex.TryPop(out index))
                return false;

            index = CreateNewIndex();
            return true;
        }

        public void ReturnIndex(int index)
        {
            if (index >= count)
                throw new ArgumentOutOfRangeException();

            freeIndex.Push(index);
        }

        int CreateNewIndex()
        {
            int index = count;

            count++;
            if (count > items.Length)
                Array.Resize(ref items, Mathf.NextPowerOfTwo(count));

            return index;
        }

    }
}
