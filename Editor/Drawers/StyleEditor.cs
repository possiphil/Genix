using System;
using Genix.Editor.State;
using Genix.Editor.Utilities;
using Genix.Sampling;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Drawers
{
    public sealed class StyleEditor
    {
        private bool _showPlacementSettings = true;
        private bool _showCandidateSettings = true;
        private bool _showGridSettings = true;
        private bool _showClusterSettings = true;
        private bool _showPoissonSettings = true;

        private const string GreaterThanZero = "must be greater than 0";
        private const string BetweenZeroAndOne = "must be between 0 and 1";

        private bool DrawPlacementSettings(StyleEditState state, Action<string, string, string> onInvalid)
        {
            return DrawSettingsGroup(ref _showPlacementSettings, EditorGui.ChangedLabel("Placement Settings", state.HasPlacementSettingsChanged()),
                () => {
                    state.EditingSettings.placement.useFixedObjectClearance = EditorGUILayout.Toggle(
                        EditorGui.ChangedLabel("Fixed Clearance", state.HasPlacementUseFixedObjectClearanceChanged()),
                        state.EditingSettings.placement.useFixedObjectClearance);

                    if (state.EditingSettings.placement is { useFixedObjectClearance: true, fixedObjectDistance: <= 0f })
                        state.EditingSettings.placement.fixedObjectDistance = 1f;

                    if (state.EditingSettings.placement.useFixedObjectClearance)
                    {
                        state.EditingSettings.placement.fixedObjectDistance = ValidatedField.DrawFloatField(EditorGui.ChangedLabel("Min Distance", state.HasPlacementFixedObjectDistanceChanged()),
                            state.EditingSettings.placement.fixedObjectDistance, state.SavedSettings.placement.fixedObjectDistance, "Fixed Object Distance",
                            value => value > 0f, GreaterThanZero, onInvalid);
                    }
                }
            );
        }

        private static bool DrawBaseSettings(StyleEditState state)
        {
            EditorGUILayout.LabelField(EditorGui.ChangedLabel("Description", state.HasDescriptionChanged()), EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();

            state.EditingSettings.description = EditorGUILayout.TextArea(state.EditingSettings.description, GUILayout.MinHeight(45));

            EditorGUILayout.Space(4);

            state.EditingSettings.algorithm = (SamplingAlgorithm)EditorGUILayout.EnumPopup(EditorGui.ChangedLabel("Algorithm", state.HasAlgorithmChanged()), state.EditingSettings.algorithm);

            return EditorGUI.EndChangeCheck();
        }

        private bool DrawCandidateSettings(StyleEditState state, Action<string, string, string> onInvalid)
        {
            return DrawSettingsGroup(ref _showCandidateSettings, EditorGui.ChangedLabel("Candidate Settings", state.HasCandidateSettingsChanged()),
                () => {
                    state.EditingSettings.candidates.multiplier = ValidatedField.DrawIntField(EditorGui.ChangedLabel("Candidate Multiplier", state.HasCandidateMultiplierChanged()),
                        state.EditingSettings.candidates.multiplier, state.SavedSettings.candidates.multiplier, "Candidate Multiplier",
                        value => value > 0, GreaterThanZero, onInvalid);

                    state.EditingSettings.candidates.minimumCount = ValidatedField.DrawIntField(EditorGui.ChangedLabel("Minimum Candidates", state.HasMinimumCandidatesChanged()),
                        state.EditingSettings.candidates.minimumCount, state.SavedSettings.candidates.minimumCount, "Minimum Candidates",
                        value => value > 0, GreaterThanZero, onInvalid);

                    state.EditingSettings.candidates.shuffle = EditorGUILayout.Toggle(EditorGui.ChangedLabel("Shuffle Candidates", state.HasShuffleCandidatesChanged()),
                        state.EditingSettings.candidates.shuffle);
                }
            );
        }

        private static bool DrawSettingsGroup(ref bool isExpanded, GUIContent label, Action drawContent)
        {
            EditorGUILayout.Space(4);

            isExpanded = EditorGUILayout.BeginFoldoutHeaderGroup(isExpanded, label);
            if (!isExpanded)
            {
                EditorGUILayout.EndFoldoutHeaderGroup();
                return false;
            }

            EditorGUI.indentLevel++;

            EditorGUI.BeginChangeCheck();
            drawContent();
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUI.indentLevel--;
            EditorGUILayout.EndFoldoutHeaderGroup();

            return changed;
        }
    }
}