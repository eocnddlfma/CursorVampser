using System.Collections.Generic;
using UnityEngine;

namespace Project.Core
{
    public interface ITickable { void Tick(float deltaTime); }

    public sealed class TickBus : MonoBehaviour
    {
        private readonly List<ITickable> _tickables = new List<ITickable>(128);

        public void Register(ITickable tickable)
        {
            if (tickable == null) return;
            if (_tickables.Contains(tickable)) return;
            _tickables.Add(tickable);
        }

        public void Unregister(ITickable tickable)
        {
            if (tickable == null) return;
            _tickables.Remove(tickable);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _tickables.Count; i++)
            {
                _tickables[i]?.Tick(dt);
            }
        }
    }
}



