using NaughtyAttributes;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

#if UNITY_EDITOR
#endif

namespace IncreGame
{
    public class CopyFields : MonoBehaviour
    {
        [SerializeField] MonoBehaviour from;
        [SerializeField] MonoBehaviour to;


        [Button]
        void Copy()
        {
            Undo.RecordObject(to, nameof(CopyFields));

            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
                FieldInfo[] fieldsFrom = from.GetType().GetFields(flags);
                CopyFiels(fieldsFrom, flags);
            }

            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                FieldInfo[] fieldsFrom = from.GetType().GetFields(flags)
                    .Where(x => x.GetCustomAttribute<SerializeField>() is not null).ToArray();

                CopyFiels(fieldsFrom, flags);
            }
        }

        void CopyFiels(FieldInfo[] fieldsFrom, BindingFlags flags)
        {
            foreach (var fieldForm in fieldsFrom)
            {
                FieldInfo fieldTo = to.GetType().GetField(fieldForm.Name, flags);
                if (fieldTo == null)
                    continue;

                fieldTo.SetValue(to, fieldForm.GetValue(from));
            }

        }
    }
}
