using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Wires the 3D keypad buttons (0-9, +/-, ., backspace, CLEAR) to the escape controller's command entry.</summary>
    public sealed class EomNumericKeypad : MonoBehaviour
    {
        public EomEscapeController escape;
        public EomPressButton[] digits = new EomPressButton[10];
        public EomPressButton signButton;
        public EomPressButton decimalButton;
        public EomPressButton backspaceButton;
        public EomPressButton clearButton;
        public EomPressButton submitButton;
        bool wired;

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired || escape == null) return;
            wired = true;
            for (int i = 0; i < digits.Length; i++)
            {
                int d = i;
                if (digits[i] != null) digits[i].Pressed += b => escape.Command(EomCommand.Digit, d);
            }
            if (signButton != null) signButton.Pressed += b => escape.Command(EomCommand.Minus, 0);
            if (decimalButton != null) decimalButton.Pressed += b => escape.Command(EomCommand.Decimal, 0);
            if (backspaceButton != null) backspaceButton.Pressed += b => escape.Command(EomCommand.Backspace, 0);
            if (clearButton != null) clearButton.Pressed += b => escape.Command(EomCommand.Clear, 0);
            if (submitButton != null) submitButton.Pressed += b => escape.Command(EomCommand.Submit, 0);
        }
    }
}