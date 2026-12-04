using UnityEngine.Events;

namespace IncreGame
{
    public interface IBindingValue
    {
        bool IsChanged { get; set; }
    }

    public static class BindingValue
    {
        public static bool Changed(IBindingValue a)
        {
            if (a.IsChanged)
            {
                a.IsChanged = false;
                return true;
            }

            return false;
        }

        public static bool Changed(IBindingValue a, IBindingValue b)
        {
            if (a.IsChanged || b.IsChanged)
            {
                a.IsChanged = false;
                b.IsChanged = false;
                return true;
            }

            return false;
        }

        public static bool Changed(
            IBindingValue a,
            IBindingValue b,
            IBindingValue c)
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

        public static bool Changed(
            IBindingValue a,
            IBindingValue b,
            IBindingValue c,
            IBindingValue d)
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
    public struct BindingValue<T> : IBindingValue
    {
        T value;
        bool notChanged;

        public T Value
        {
            get => value;
            set
            {
                this.value = value;
                notChanged = false;
            }
        }

        public bool IsChanged { get => !notChanged; set => notChanged = !value; }

        public UnityAction<T> changed;

        public void Update()
        {
            if (notChanged)
                return;

            changed?.Invoke(value);
            notChanged = true;
        }

        public bool Or<T2>(BindingValue<T2> binding)
        {
            if (IsChanged)
            {
                notChanged = true;
                return true;
            }


            return false;
        }

        //public static implicit operator BindingValue<T>(T value) => new BindingValue(value);
        public static implicit operator T(BindingValue<T> m) => m.Value;
    }
}
