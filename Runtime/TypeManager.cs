using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

namespace Atom.ECS
{
    public static class TypeManager
    {
        public const int MaxTypeCount = 1023;
        public const uint ID_MASK = uint.MaxValue >> 2;
        public const uint FLAG_MASK = ~ID_MASK;
        public const uint MANAGED_COMPONENT_FLAG = 1u << 30;

        private static readonly Dictionary<Type, uint> ids = new Dictionary<Type, uint>();
        private static readonly TypeInfo[] infos = new TypeInfo[MaxTypeCount];
        private static readonly Type[] types = new Type[MaxTypeCount];
        private static readonly Type[] managedTypes = new Type[MaxTypeCount];
        private static int count;

        static TypeManager() => Register(typeof(Entity));

        // 按实际使用注册，支持启动后加载的程序集和封闭泛型组件。
        public static uint GetTypeId(Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            lock (ids)
            {
                if (ids.TryGetValue(type, out uint id)) return id;
                if (!typeof(IComponent).IsAssignableFrom(type) || type.ContainsGenericParameters ||
                    type.IsByRefLike || !IsUnmanaged(type)) return 0;
                return Register(type);
            }
        }

        private static bool IsUnmanaged(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type.IsPointer) return true;
            if (!type.IsValueType) return false;
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (!IsUnmanaged(field.FieldType)) return false;
            return true;
        }

        private static uint Register(Type type)
        {
            int index = count;
            if (index >= MaxTypeCount)
                throw new InvalidOperationException($"[Atom.ECS] 类型表上限 {MaxTypeCount}（含 Entity），无法注册 {type.FullName}。");
            bool managed = typeof(IManagedComponent).IsAssignableFrom(type);
            uint id = (uint)(index + 1);
            if (managed)
            {
                id |= MANAGED_COMPONENT_FLAG;
                foreach (var contract in type.GetInterfaces())
                {
                    if (!contract.IsGenericType || contract.GetGenericTypeDefinition() != typeof(IManagedComponent<>)) continue;
                    managedTypes[index] = contract.GetGenericArguments()[0];
                    break;
                }
            }
            types[index] = type;
            infos[index] = new TypeInfo { index = index, id = id, isManagedComponentType = managed };
            ids.Add(type, id);
            // 发布计数后，其他线程才可以通过编号访问此条目。
            Volatile.Write(ref count, index + 1);
            return id;
        }

        public static int GetTypeCount() => Volatile.Read(ref count);
        public static uint GetTypeId<T>() where T : struct, IComponent => GetTypeId(typeof(T));
        public static Type GetType(uint typeId) => types[GetTypeIndex(typeId)];
        public static Type GetManagedType(uint typeId) => managedTypes[GetTypeIndex(typeId)];
        public static TypeInfo GetTypeInfo(uint typeId) => infos[GetTypeIndex(typeId)];
        public static TypeInfo GetTypeInfo<T>() where T : struct, IComponent => GetTypeInfo(typeof(T));

        public static TypeInfo GetTypeInfo(Type type)
        {
            uint id = GetTypeId(type);
            if (id == 0) throw new ArgumentException($"[Atom.ECS] {type.FullName} 必须是无托管字段的封闭组件结构体。", nameof(type));
            return GetTypeInfo(id);
        }

        public static int GetTypeIndex(uint typeId)
        {
            int index = (int)(typeId & ID_MASK) - 1;
            if (index < 0 || index >= GetTypeCount() || infos[index].id != typeId)
                throw new ArgumentOutOfRangeException(nameof(typeId), typeId, "[Atom.ECS] 未注册的类型编号或标记不匹配。");
            return index;
        }
    }
}
