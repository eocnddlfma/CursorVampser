using UnityEngine;

namespace Project.Items
{
    public interface IActiveItemBehaviour
    {
        void Initialize(Transform owner, ActiveItemDefinition def, ItemInstance instance);
        void Tick(float dt);
        void OnLevelChanged(int newLevel);
    }
}



