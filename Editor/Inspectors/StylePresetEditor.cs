using System.IO;
using Genix.Editor.Drawers;
using Genix.Editor.State;
using Genix.Editor.Utilities;
using Genix.Styles;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    [CustomEditor(typeof(StylePreset))]
    public sealed class StylePresetEditor : UnityEditor.Editor
    {
        private StylePreset _preset;

        private readonly StyleEditState _state = new();
        private readonly StyleEditor _settingsDrawer = new();

        private readonly TimedMessage _feedbackMessage = new();
        private readonly TimedMessage _validationMessage = new();

        private void DrawFooterStatus()
        {
            UpdateTimedMessages();

            if (_state.HasPendingChanges)
                EditorGui.DrawHelpBox("Unsaved changes. Fields marked with * differ from the saved preset.", MessageType.Warning);

            if (_feedbackMessage.IsVisible)
                EditorGui.DrawHelpBox(_feedbackMessage.Text, _feedbackMessage.Type);

            if (_validationMessage.IsVisible)
                EditorGui.DrawHelpBox(_validationMessage.Text, _validationMessage.Type);
        }

        private void UpdateTimedMessages()
        {
            bool shouldKeepRepainting = false;

            shouldKeepRepainting |= _feedbackMessage.Update();
            shouldKeepRepainting |= _validationMessage.Update();

            if (shouldKeepRepainting)
                Repaint();
        }

        private void ShowFeedback(string message, MessageType type = MessageType.Info, double durationSeconds = 4.0)
        {
            _feedbackMessage.Show(message, type, durationSeconds);
            Repaint();
        }

        private void ShowValidationError(string fieldName, string rule, string restoredValue)
        {
            _validationMessage.Show($"{fieldName} {rule}. Restored saved value: {restoredValue}.", MessageType.Error, 5.0);
            Repaint();
        }
    }
}
