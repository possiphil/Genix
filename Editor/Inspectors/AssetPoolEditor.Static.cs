using System;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Utilities;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    public sealed partial class AssetPoolEditor
    {

        private static void DrawAddStaticAssetField(Rect rect)
        {
            GUI.Box(rect, GUIContent.none, EditorStyles.objectField);

            Rect textRect = new(
                rect.x + 4f,
                rect.y,
                rect.width - 8f,
                rect.height);

            GUIStyle style = new(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = Vector2.zero,
                normal =
                {
                    textColor = EditorGUIUtility.isProSkin
                        ? new Color(0.75f, 0.75f, 0.75f)
                        : new Color(0.35f, 0.35f, 0.35f)
                }
            };

            GUI.Label(textRect, "Add or drop Asset(s) here", style);
        }

        private void HandleAddStaticAssetFieldClick(Rect rect)
        {
            Event currentEvent = Event.current;

            if (currentEvent.type != EventType.MouseDown ||
                currentEvent.button != 0 ||
                !rect.Contains(currentEvent.mousePosition))
            {
                return;
            }

            _staticAssetAddSlotPickerControlId = GUIUtility.GetControlID(FocusType.Passive);

            EditorGUIUtility.ShowObjectPicker<AssetDefinition>(
                null,
                false,
                string.Empty,
                _staticAssetAddSlotPickerControlId);

            currentEvent.Use();
        }

        private void HandleStaticAssetPickerEvents()
        {
            Event currentEvent = Event.current;

            if (currentEvent.type != EventType.ExecuteCommand)
                return;

            if (currentEvent.commandName != "ObjectSelectorClosed")
                return;

            if (EditorGUIUtility.GetObjectPickerControlID() != _staticAssetAddSlotPickerControlId)
                return;

            AssetDefinition selectedAsset = EditorGUIUtility.GetObjectPickerObject() as AssetDefinition;
            AddStaticAssetElement(selectedAsset);

            _staticAssetAddSlotPickerControlId = -1;

            currentEvent.Use();
        }



        private static void DrawObjectFieldPlaceholder(Rect fieldRect, string text)
        {
            Rect textRect = new(
                fieldRect.x + 6f,
                fieldRect.y + 1f,
                fieldRect.width - 26f,
                fieldRect.height - 2f);

            Color backgroundColor = EditorGUIUtility.isProSkin
                ? new Color(0.22f, 0.22f, 0.22f, 1f)
                : new Color(0.82f, 0.82f, 0.82f, 1f);

            EditorGUI.DrawRect(textRect, backgroundColor);

            GUIStyle style = new(EditorStyles.label)
            {
                normal =
                {
                    textColor = EditorGUIUtility.isProSkin
                        ? new Color(0.75f, 0.75f, 0.75f)
                        : new Color(0.35f, 0.35f, 0.35f)
                }
            };

            EditorGUI.LabelField(textRect, text, style);
        }

        private void AddStaticAssetElement(AssetDefinition asset)
        {
            if (!asset)
                return;

            if (ContainsStaticAsset(asset))
            {
                ShowStaticAssetMessage(
                    $"'{asset.AssetName}' is already in this pool.",
                    MessageType.Warning);

                return;
            }

            int index = _staticAssets.arraySize;
            _staticAssets.InsertArrayElementAtIndex(index);
            _staticAssets.GetArrayElementAtIndex(index).objectReferenceValue = asset;

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        private void ShowStaticAssetMessage(string message, MessageType messageType)
        {
            _staticAssetMessage = message;
            _staticAssetMessageType = messageType;
            _staticAssetMessageUntil = EditorApplication.timeSinceStartup + 3.0;

            Repaint();
        }

        private void DrawStaticAssetMessage()
        {
            if (string.IsNullOrWhiteSpace(_staticAssetMessage))
                return;

            if (EditorApplication.timeSinceStartup > _staticAssetMessageUntil)
                return;

            EditorGUILayout.Space(3f);
            EditorGUILayout.HelpBox(_staticAssetMessage, _staticAssetMessageType);
        }

        private bool ContainsStaticAsset(AssetDefinition asset)
        {
            for (int i = 0; i < _staticAssets.arraySize; i++)
            {
                SerializedProperty assetProperty = _staticAssets.GetArrayElementAtIndex(i);

                if (assetProperty.objectReferenceValue == asset)
                    return true;
            }

            return false;
        }

        private bool HasMissingStaticAssets()
        {
            for (int i = 0; i < _staticAssets.arraySize; i++)
            {
                SerializedProperty assetProperty = _staticAssets.GetArrayElementAtIndex(i);

                if (!assetProperty.objectReferenceValue)
                    return true;
            }

            return false;
        }

    }
}
