using System;
using System.Collections.Generic;
using Atom.LowLevel;

namespace Atom.ECS
{
    public static partial class TypeManager
    {
        #region Const

        private const int MaxAlignment = 16;

        /// <summary>
        /// 最大组件数量
        /// </summary>
        public const int MaxTypeCount = 1023;

        /// <summary>
        /// 组件Id位数
        /// </summary>
        private const int COMPONENT_LENGTH = 32;

        /// <summary>
        /// 下标位.
        /// </summary>
        public const uint ID_MASK = uint.MaxValue >> 2;

        /// <summary>
        /// 标志位.
        /// </summary>
        public const uint FLAG_MASK = ~ID_MASK;

        /// <summary>
        /// 32位表示是否size为0.
        /// </summary>
        public const uint ZERO_SIZE_FLAG = ((uint)1) << (COMPONENT_LENGTH - 1);

        /// <summary>
        /// 31位表示是否时托管类型组件.
        /// </summary>
        public const uint MANAGED_COMPONENT_FLAG = ((uint)1) << (COMPONENT_LENGTH - 2);

        #endregion

        private static bool s_Initialized;
        private static TypeInfo[] s_TypeInfos;
        private static Dictionary<Type, uint> s_ComponentTypeIdMap;
        private static Dictionary<Type, Type> s_ManagedTypeMap;
        private static int s_TypeCount;
        private static List<Type> s_Types;

        static TypeManager()
        {
            Init(true);
        }

        public static void Init(bool force)
        {
            // 泛型静态缓存和现有组件池共享同一份类型编号，不能重新编号。
            if (s_Initialized)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (force) Log.Warning("[Atom.ECS] 类型表已固定，忽略重复的强制初始化请求。");
#endif
                return;
            }

            s_TypeInfos = new TypeInfo[MaxTypeCount];
            s_ComponentTypeIdMap = new Dictionary<Type, uint>(MaxTypeCount);
            s_ManagedTypeMap = new Dictionary<Type, Type>();
            s_Types = new List<Type>(MaxTypeCount);

            AddComponentType(typeof(Entity));
            for (int i = 0; i < TypesCache.AllTypes.Count; i++)
            {
                var type = (Type)null;
                var fixedType = GetFixedTypeByIndex(s_TypeCount);
                if (fixedType == null)
                {
                    type = TypesCache.AllTypes[i];
                    var fixedIndex = GetFixedIndexByType(type);
                    if (fixedIndex >= 0)
                        continue;
                }
                else
                {
                    type = fixedType;
                    i--;
                }

                if (!type.IsValueType)
                    continue;

                if (type.ContainsGenericParameters)
                    continue;

                if (!typeof(IComponent).IsAssignableFrom(type))
                    continue;

                if (!UnsafeUtil.IsUnmanaged(type))
                {
                    Log.Error($"[Atom.ECS] 跳过含托管字段的组件 {type.FullName}，请使用 IManagedComponent<T>。");
                    continue;
                }

                if (s_ComponentTypeIdMap.ContainsKey(type))
                    continue;

                AddComponentType(type);
            }

            s_Initialized = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Log.Debug($"[Atom.ECS] 已注册 {s_TypeCount - 1} 种组件。");
#endif
        }

        private static void AddComponentType(Type type)
        {
            if (s_TypeCount >= MaxTypeCount)
                throw new InvalidOperationException($"[Atom.ECS] 类型表上限 {MaxTypeCount}（含 Entity），无法注册 {type.FullName}。");
            s_Types.Add(type);

            var typeIndex = s_TypeCount;
            var typeId = (uint)(s_TypeCount + 1);
            var componentSize = UnsafeUtil.SizeOf(type);
            var alignInBytes = CalculateAlignmentInChunk(componentSize);
            var isZeroSize = componentSize == 0;
            var isManagedComponentType = typeof(IManagedComponent).IsAssignableFrom(type);
            if (isManagedComponentType)
            {
                var interfaces = type.GetInterfaces();
                for (int j = 0; j < interfaces.Length; j++)
                {
                    var interfaceType = interfaces[j];

                    if (interfaceType == typeof(IManagedComponent))
                    {
                        continue;
                    }

                    if (!interfaceType.IsGenericType || interfaceType.GetGenericTypeDefinition() != typeof(IManagedComponent<>))
                    {
                        continue;
                    }

                    s_ManagedTypeMap[type] = interfaceType.GetGenericArguments()[0];

                    break;
                }
            }

            if (isZeroSize)
                typeId |= ZERO_SIZE_FLAG;

            if (isManagedComponentType)
                typeId |= MANAGED_COMPONENT_FLAG;

            var typeInfo = new TypeInfo()
            {
                index = typeIndex,
                id = typeId,
                componentSize = componentSize,
                alignInBytes = alignInBytes,
                isZeroSize = isZeroSize,
                isManagedComponentType = isManagedComponentType,
            };


            s_TypeInfos[s_TypeCount] = typeInfo;
            s_ComponentTypeIdMap[type] = typeId;
            s_TypeCount++;
        }

        private static int CalculateAlignmentInChunk(int sizeOfTypeInBytes)
        {
            var alignmentInBytes = MaxAlignment;
            if (sizeOfTypeInBytes < alignmentInBytes && IsPowerOfTwo(sizeOfTypeInBytes))
                alignmentInBytes = sizeOfTypeInBytes;

            return alignmentInBytes;
        }

        public static int GetTypeCount()
        {
            return s_TypeCount;
        }

        public static uint GetTypeId(Type type)
        {
            if (s_ComponentTypeIdMap.TryGetValue(type, out var id))
                return id;
            return 0;
        }

        public static uint GetTypeId<T>() where T : struct, IComponent
        {
            if (s_ComponentTypeIdMap.TryGetValue(TypeCache<T>.TYPE, out var id))
            {
                return id;
            }

            return 0;
        }

        public static Type GetType(uint typeId)
        {
            return s_Types[GetTypeIndex(typeId)];
        }

        public static Type GetManagedType(uint typeId)
        {
            var t = s_Types[GetTypeIndex(typeId)];
            if (s_ManagedTypeMap.TryGetValue(t, out var type))
            {
                return type;
            }

            return null;
        }

        public static TypeInfo GetTypeInfo(uint typeId)
        {
            return s_TypeInfos[GetTypeIndex(typeId)];
        }

        public static TypeInfo GetTypeInfo<T>() where T : struct, IComponent
        {
            return GetTypeInfo(typeof(T));
        }

        public static TypeInfo GetTypeInfo(Type type)
        {
            var typeId = GetTypeId(type);
            if (typeId == 0) throw new ArgumentException($"[Atom.ECS] 未注册的组件类型 {type.FullName}。", nameof(type));
            return s_TypeInfos[GetTypeIndex(typeId)];
        }

        public static int GetTypeIndex(uint typeId)
        {
            int index = (int)(typeId & ID_MASK) - 1;
            if (index < 0 || index >= s_TypeCount || s_TypeInfos[index].id != typeId)
                throw new ArgumentOutOfRangeException(nameof(typeId), typeId, "[Atom.ECS] 未注册的类型编号或标记不匹配。");
            return index;
        }

        private static bool IsPowerOfTwo(int value)
        {
            return (value & (value - 1)) == 0;
        }
    }

    public static partial class TypeManager
    {
        public static Type GetFixedTypeByIndex(int index)
        {
            return null;
        }

        public static int GetFixedIndexByType(Type type)
        {
            return -1;
        }
    }
}
