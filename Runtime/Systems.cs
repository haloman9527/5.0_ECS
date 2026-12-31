using System.Collections.Generic;

namespace Atom.ECS
{
    public sealed class Systems : ISystem
    {
        private readonly List<ISystem> m_Systems = new List<ISystem>();

        public Systems Add(ISystem system)
        {
            m_Systems.Add(system);
            return this;
        }

        public void Remove(ISystem system)
        {
            m_Systems.Remove(system);
        }

        public void Clear()
        {
            for (var i = 0; i < m_Systems.Count; i++)
            {
                var system = m_Systems[i];

                if (system is Systems nestedSystems)
                    nestedSystems.Clear();
            }
            m_Systems.Clear();
        }

        public void Execute()
        {
            // 回调可能清空当前组，每次推进前重新检查数量。
            for (int i = 0; i < m_Systems.Count; i++)
                m_Systems[i].Execute();
        }
    }
}
