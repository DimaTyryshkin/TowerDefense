using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace IncreGame
{
    public static class BindingValue
    {
        public static bool Changed<T1>(ref BindingValue<T1> a)
        {
            if (a.IsChanged)
            {
                a.IsChanged = false;
                return true;
            }

            return false;
        }

        public static bool Changed<T1, T2>(
            ref BindingValue<T1> a,
            ref BindingValue<T2> b)
        {
            if (a.IsChanged || b.IsChanged)
            {
                a.IsChanged = false;
                b.IsChanged = false;
                return true;
            }

            return false;
        }

        public static bool Changed<T1, T2, T3>(
            ref BindingValue<T1> a,
            ref BindingValue<T2> b,
            ref BindingValue<T3> c)
        {
            if (a.IsChanged || b.IsChanged || c.IsChanged)
            {
                a.IsChanged = false;
                b.IsChanged = false;
                c.IsChanged = false;
                return true;
            }

            return false;
        }

        public static bool Changed<T1, T2, T3, T4>(
            ref BindingValue<T1> a,
            ref BindingValue<T2> b,
            ref BindingValue<T3> c,
            ref BindingValue<T4> d)
        {
            if (a.IsChanged || b.IsChanged || c.IsChanged || d.IsChanged)
            {
                a.IsChanged = false;
                b.IsChanged = false;
                c.IsChanged = false;
                d.IsChanged = false;

                return true;
            }

            return false;
        }
    }
    public struct BindingValue<T>
    {
        T value;
        bool notChanged;
        static readonly EqualityComparer<T> Comparer = EqualityComparer<T>.Default;

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if (Comparer.Equals(this.value, value))
                    return;

                this.value = value;
                notChanged = false;
            }
        }

        public bool IsChanged { get => !notChanged; set => notChanged = !value; }

        //public UnityAction<T> changed;

        //public void Update()
        //{
        //    if (notChanged)
        //        return;

        //    changed?.Invoke(value);
        //    notChanged = true;
        //}

        //public static implicit operator BindingValue<T>(T value) => new BindingValue(value);
        public static implicit operator T(BindingValue<T> m) => m.value;
    }
}
