using UnityEngine.InputSystem;

namespace InputHints.UIToolkit
{
    /// <summary>Common binding contract for Unity 6.7+ UI Toolkit input hint elements.</summary>
    public interface IInputHintBindable
    {
        void BindPlayer(PlayerInput player);
        void Refresh();
    }
}
