namespace Game.World
{
using UnityEngine;

public abstract class NpcInteractionBase : MonoBehaviour
{
    public abstract void BeginInteraction(NpcController controller);
}
}
